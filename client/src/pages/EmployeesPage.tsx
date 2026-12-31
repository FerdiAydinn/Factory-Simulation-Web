import { FormEvent, useCallback, useEffect, useState } from 'react';
import {
  Users,
  Plus,
  Trash2,
  Edit3,
  AlertCircle,
  X,
  CalendarOff,
  Award,
  Cpu,
} from 'lucide-react';
import {
  AbsenceType,
  api,
  ApiError,
  EmployeeDto,
  MachineDto,
  ShiftDto,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

const ABSENCE_TYPES: { value: AbsenceType; label: string }[] = [
  { value: 'AnnualLeave', label: 'Yıllık İzin' },
  { value: 'SickLeave', label: 'Rapor / Hastalık' },
  { value: 'UnplannedAbsence', label: 'Plansız Devamsızlık' },
  { value: 'Training', label: 'Eğitim' },
];

export function EmployeesPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';
  const canLogAbsence = canEdit || user?.role === 'Operator';

  const [employees, setEmployees] = useState<EmployeeDto[]>([]);
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [machines, setMachines] = useState<MachineDto[]>([]);
  const [filterMachineId, setFilterMachineId] = useState<string>('');

  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<EmployeeDto | null>(null);
  const [absenceTarget, setAbsenceTarget] = useState<EmployeeDto | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Employee form
  const [employeeCode, setEmployeeCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [department, setDepartment] = useState('Üretim');
  const [roleTitle, setRoleTitle] = useState('Operatör');
  const [skillLevel, setSkillLevel] = useState(3);
  const [skillsText, setSkillsText] = useState('');
  const [hourlyCost, setHourlyCost] = useState(220);
  const [overtimeHourlyCost, setOvertimeHourlyCost] = useState(330);
  const [shiftIds, setShiftIds] = useState<string[]>([]);
  const [isActive, setIsActive] = useState(true);

  // Absence form
  const [absType, setAbsType] = useState<AbsenceType>('AnnualLeave');
  const [absStart, setAbsStart] = useState('2026-12-10');
  const [absEnd, setAbsEnd] = useState('2026-12-11');
  const [absReason, setAbsReason] = useState('');

  const loadData = useCallback(async () => {
    try {
      const [empList, shiftList, machineList] = await Promise.all([
        filterMachineId
          ? api.employees.qualifiedForMachine(filterMachineId)
          : api.employees.list(selectedFactoryId ?? undefined),
        api.shifts.list(selectedFactoryId ?? undefined),
        api.machines.list(selectedFactoryId ?? undefined),
      ]);
      setEmployees(empList);
      setShifts(shiftList);
      setMachines(machineList);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Çalışanlar yüklenemedi.');
    }
  }, [selectedFactoryId, filterMachineId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openNew() {
    setEditing(null);
    setEmployeeCode('');
    setFullName('');
    setDepartment('Üretim');
    setRoleTitle('Operatör');
    setSkillLevel(3);
    setSkillsText('');
    setHourlyCost(220);
    setOvertimeHourlyCost(330);
    setShiftIds([]);
    setIsActive(true);
    setError(null);
    setShowForm(true);
  }

  function openEdit(e: EmployeeDto) {
    setEditing(e);
    setEmployeeCode(e.employeeCode);
    setFullName(e.fullName);
    setDepartment(e.department);
    setRoleTitle(e.roleTitle);
    setSkillLevel(e.skillLevel);
    setSkillsText(e.skills.join(', '));
    setHourlyCost(e.hourlyCost);
    setOvertimeHourlyCost(e.overtimeHourlyCost);
    setShiftIds(e.shiftIds);
    setIsActive(e.isActive);
    setError(null);
    setShowForm(true);
  }

  async function handleSave(ev: FormEvent) {
    ev.preventDefault();
    setError(null);
    const payload = {
      factoryId: selectedFactoryId ?? undefined,
      employeeCode,
      fullName,
      department,
      roleTitle,
      skillLevel,
      skills: skillsText
        .split(',')
        .map((s) => s.trim())
        .filter(Boolean),
      hourlyCost,
      overtimeHourlyCost,
      shiftIds,
      isActive,
    };
    try {
      if (editing) {
        await api.employees.update(editing.id, payload);
      } else {
        await api.employees.create(payload);
      }
      setShowForm(false);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Çalışan kaydedilemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.employees.delete(id);
      if (absenceTarget?.id === id) setAbsenceTarget(null);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Çalışan silinemedi.');
    }
  }

  async function handleAddAbsence(ev: FormEvent) {
    ev.preventDefault();
    if (!absenceTarget) return;
    setError(null);
    try {
      const updated = await api.employees.addAbsence(absenceTarget.id, {
        type: absType,
        startDate: absStart,
        endDate: absEnd,
        reason: absReason,
      });
      setAbsenceTarget(updated);
      setAbsReason('');
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Devamsızlık eklenemedi.');
    }
  }

  async function handleRemoveAbsence(employeeId: string, absenceId: string) {
    setError(null);
    try {
      const updated = await api.employees.removeAbsence(employeeId, absenceId);
      setAbsenceTarget(updated);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Devamsızlık silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Çalışan ve Yetkinlik Yönetimi</h1>
          <p className="mt-1 text-sm text-slate-400">
            Personel kartlarını, 1-5 yetkinlik seviyelerini, maliyetlerini ve devamsızlık kayıtlarını yönetin.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center gap-2 rounded-lg border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs">
            <Cpu className="h-3.5 w-3.5 text-cyan-400" />
            <select
              value={filterMachineId}
              onChange={(e) => setFilterMachineId(e.target.value)}
              className="bg-transparent text-slate-200 focus:outline-none"
            >
              <option value="" className="bg-slate-900">Tüm Çalışanlar</option>
              {machines.map((m) => (
                <option key={m.id} value={m.id} className="bg-slate-900">
                  Yetkinlik Filtresi: {m.code} (Min Lv.{m.minOperatorSkillLevel})
                </option>
              ))}
            </select>
          </div>
          {canEdit && (
            <button
              onClick={openNew}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Plus className="h-4 w-4" />
              Yeni Çalışan
            </button>
          )}
        </div>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-sm text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {showForm && (
        <form
          onSubmit={handleSave}
          className="rounded-xl border border-slate-800 bg-slate-900/95 p-6 space-y-4 text-xs"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-100">
              {editing ? `Çalışan Düzenle: ${editing.employeeCode}` : 'Yeni Çalışan Kartı'}
            </h2>
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded p-1 text-slate-400 hover:bg-slate-800"
            >
              <X className="h-4 w-4" />
            </button>
          </div>

          <div className="grid grid-cols-1 gap-4 md:grid-cols-4">
            <div>
              <label className="mb-1 block text-slate-400">Sicil Kodu</label>
              <input
                type="text"
                required
                value={employeeCode}
                onChange={(e) => setEmployeeCode(e.target.value.toUpperCase())}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 font-mono text-slate-100"
              />
            </div>
            <div className="md:col-span-2">
              <label className="mb-1 block text-slate-400">Ad Soyad</label>
              <input
                type="text"
                required
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Yetkinlik Seviyesi (1-5)</label>
              <input
                type="number"
                min={1}
                max={5}
                required
                value={skillLevel}
                onChange={(e) => setSkillLevel(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>

            <div>
              <label className="mb-1 block text-slate-400">Departman</label>
              <input
                type="text"
                required
                value={department}
                onChange={(e) => setDepartment(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Unvan / Görev</label>
              <input
                type="text"
                required
                value={roleTitle}
                onChange={(e) => setRoleTitle(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Saatlik Maliyet (₺)</label>
              <input
                type="number"
                min={0}
                required
                value={hourlyCost}
                onChange={(e) => setHourlyCost(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Mesai Maliyeti (₺/sa)</label>
              <input
                type="number"
                min={0}
                required
                value={overtimeHourlyCost}
                onChange={(e) => setOvertimeHourlyCost(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
          </div>

          <div>
            <label className="mb-1 block text-slate-400">Yetkinlik Etiketleri (virgülle ayırın)</label>
            <input
              type="text"
              value={skillsText}
              onChange={(e) => setSkillsText(e.target.value)}
              placeholder="CNC-5X, Kaynak, Kalite Kontrol"
              className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
            />
          </div>

          <div>
            <label className="mb-2 block text-slate-400">Atanan Vardiyalar</label>
            <div className="flex flex-wrap gap-2">
              {shifts.map((s) => (
                <label
                  key={s.id}
                  className={`flex cursor-pointer items-center gap-2 rounded-lg border px-3 py-1.5 ${
                    shiftIds.includes(s.id)
                      ? 'border-cyan-500/50 bg-cyan-500/10 text-cyan-200'
                      : 'border-slate-800 bg-slate-950 text-slate-400'
                  }`}
                >
                  <input
                    type="checkbox"
                    checked={shiftIds.includes(s.id)}
                    onChange={() =>
                      setShiftIds((prev) =>
                        prev.includes(s.id) ? prev.filter((x) => x !== s.id) : [...prev, s.id]
                      )
                    }
                  />
                  <span>
                    {s.code} ({s.startTime}-{s.endTime})
                  </span>
                </label>
              ))}
            </div>
          </div>

          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded-lg border border-slate-700 px-4 py-2 text-slate-300 hover:bg-slate-800"
            >
              İptal
            </button>
            <button
              type="submit"
              className="rounded-lg bg-cyan-600 px-4 py-2 font-medium text-white hover:bg-cyan-500"
            >
              Kaydet
            </button>
          </div>
        </form>
      )}

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <div className="lg:col-span-2 overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
              <tr>
                <th className="px-4 py-3">Sicil / Ad Soyad</th>
                <th className="px-4 py-3">Yetkinlik</th>
                <th className="px-4 py-3">Maliyet</th>
                <th className="px-4 py-3">İzin / Devamsızlık</th>
                <th className="px-4 py-3 text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800">
              {employees.map((e) => (
                <tr key={e.id} className="hover:bg-slate-800/40">
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-2.5">
                      <Users className="h-4 w-4 text-cyan-400" />
                      <div>
                        <div className="font-mono font-semibold text-cyan-300">{e.employeeCode}</div>
                        <div className="text-sm font-medium text-slate-100">{e.fullName}</div>
                        <div className="text-[11px] text-slate-400">
                          {e.department} • {e.roleTitle}
                        </div>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    <div className="inline-flex items-center gap-1 rounded bg-amber-500/15 px-2 py-0.5 font-semibold text-amber-300">
                      <Award className="h-3 w-3" />
                      Seviye {e.skillLevel}/5
                    </div>
                    <div className="mt-1 flex flex-wrap gap-1">
                      {e.skills.map((sk) => (
                        <span
                          key={sk}
                          className="rounded bg-slate-800 px-1.5 py-0.5 text-[10px] text-slate-300"
                        >
                          {sk}
                        </span>
                      ))}
                    </div>
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-300">
                    {e.hourlyCost} ₺/sa
                    <div className="text-[10px] text-slate-500">Mesai: {e.overtimeHourlyCost} ₺</div>
                  </td>
                  <td className="px-4 py-3">
                    <button
                      onClick={() => setAbsenceTarget(e)}
                      className="inline-flex items-center gap-1 rounded border border-slate-700 px-2 py-1 text-[11px] text-slate-300 hover:border-cyan-500/40 hover:text-cyan-300"
                    >
                      <CalendarOff className="h-3 w-3" />
                      {e.absences.length} kayıt
                    </button>
                  </td>
                  <td className="px-4 py-3 text-right">
                    {canEdit && (
                      <>
                        <button
                          onClick={() => openEdit(e)}
                          className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
                        >
                          <Edit3 className="h-4 w-4" />
                        </button>
                        <button
                          onClick={() => handleDelete(e.id)}
                          className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Absence Drawer */}
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
          <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300">
            İzin & Devamsızlık Kayıtları
          </h2>
          {!absenceTarget ? (
            <p className="text-xs text-slate-500">
              İzin veya devamsızlık eklemek için listeden bir çalışanın kayıt butonuna tıklayın.
            </p>
          ) : (
            <div className="space-y-4 text-xs">
              <div className="rounded-lg border border-slate-800 bg-slate-950/60 p-3">
                <div className="font-mono text-cyan-300">{absenceTarget.employeeCode}</div>
                <div className="font-semibold text-slate-100">{absenceTarget.fullName}</div>
              </div>

              {canLogAbsence && (
                <form onSubmit={handleAddAbsence} className="space-y-2.5">
                  <select
                    value={absType}
                    onChange={(e) => setAbsType(e.target.value as AbsenceType)}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                  >
                    {ABSENCE_TYPES.map((t) => (
                      <option key={t.value} value={t.value}>
                        {t.label}
                      </option>
                    ))}
                  </select>
                  <div className="grid grid-cols-2 gap-2">
                    <input
                      type="date"
                      required
                      value={absStart}
                      onChange={(e) => setAbsStart(e.target.value)}
                      className="rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100"
                    />
                    <input
                      type="date"
                      required
                      value={absEnd}
                      onChange={(e) => setAbsEnd(e.target.value)}
                      className="rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100"
                    />
                  </div>
                  <input
                    type="text"
                    placeholder="Açıklama (opsiyonel)"
                    value={absReason}
                    onChange={(e) => setAbsReason(e.target.value)}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                  />
                  <button
                    type="submit"
                    className="w-full rounded bg-cyan-600 py-1.5 font-medium text-white hover:bg-cyan-500"
                  >
                    Kayıt Ekle
                  </button>
                </form>
              )}

              <div className="space-y-2">
                {absenceTarget.absences.map((a) => (
                  <div
                    key={a.id}
                    className="flex items-center justify-between rounded border border-slate-800 bg-slate-950 p-2.5"
                  >
                    <div>
                      <div className="font-medium text-slate-200">
                        {ABSENCE_TYPES.find((t) => t.value === a.type)?.label ?? a.type}
                      </div>
                      <div className="text-[11px] text-slate-400">
                        {a.startDate} → {a.endDate}
                      </div>
                      {a.reason && <div className="text-[11px] text-slate-500">{a.reason}</div>}
                    </div>
                    {canLogAbsence && (
                      <button
                        onClick={() => handleRemoveAbsence(absenceTarget.id, a.id)}
                        className="rounded p-1 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    )}
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
