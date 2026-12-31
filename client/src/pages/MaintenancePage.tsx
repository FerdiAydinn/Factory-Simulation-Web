import { FormEvent, useCallback, useEffect, useState } from 'react';
import { Wrench, Plus, CheckCircle2, Trash2, AlertCircle, X, AlertTriangle } from 'lucide-react';
import {
  api,
  ApiError,
  EmployeeDto,
  MachineDto,
  MaintenanceRecordDto,
  MaintenanceType,
  MaterialDto,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function MaintenancePage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canOperate = user?.role === 'Admin' || user?.role === 'Engineer' || user?.role === 'Operator';
  const canDelete = user?.role === 'Admin' || user?.role === 'Engineer';

  const [records, setRecords] = useState<MaintenanceRecordDto[]>([]);
  const [machines, setMachines] = useState<MachineDto[]>([]);
  const [materials, setMaterials] = useState<MaterialDto[]>([]);
  const [employees, setEmployees] = useState<EmployeeDto[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [machineId, setMachineId] = useState('');
  const [type, setType] = useState<MaintenanceType>('Planned');
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [scheduledDate, setScheduledDate] = useState('2026-12-10');
  const [estMinutes, setEstMinutes] = useState(45);
  const [sparePartId, setSparePartId] = useState('');
  const [spareQty] = useState(1);
  const [employeeId, setEmployeeId] = useState('');
  const [cost, setCost] = useState(500);

  const loadData = useCallback(async () => {
    try {
      const [rList, mList, matList, empList] = await Promise.all([
        api.maintenance.list(),
        api.machines.list(selectedFactoryId ?? undefined),
        api.inventory.listMaterials(),
        api.employees.list(selectedFactoryId ?? undefined),
      ]);
      setRecords(rList);
      setMachines(mList);
      setMaterials(matList.filter((m) => m.type === 'SparePart' || m.type === 'Consumable'));
      setEmployees(empList);
      if (!machineId && mList.length > 0) setMachineId(mList[0].id);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Bakım kayıtları yüklenemedi.');
    }
  }, [selectedFactoryId, machineId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.maintenance.create({
        machineId,
        type,
        title,
        description: description || undefined,
        scheduledAtUtc: new Date(scheduledDate).toISOString(),
        estimatedDurationMinutes: estMinutes,
        sparePartMaterialId: sparePartId || undefined,
        sparePartQuantity: sparePartId ? spareQty : 0,
        assignedEmployeeId: employeeId || undefined,
        cost,
      });
      setShowForm(false);
      setTitle('');
      setDescription('');
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Kayıt oluşturulamadı.');
    }
  }

  async function handleComplete(id: string) {
    setError(null);
    try {
      await api.maintenance.complete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Tamamlanamadı.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.maintenance.delete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Arıza ve Bakım Yönetimi</h1>
          <p className="mt-1 text-sm text-slate-400">
            Planlı periyodik bakımları, plansız arıza müdahalelerini ve yedek parça kullanımını takip edin.
          </p>
        </div>
        {canOperate && (
          <button
            onClick={() => setShowForm(!showForm)}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Plus className="h-4 w-4" />
            Yeni Bakım / Arıza Kaydı
          </button>
        )}
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-sm text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {showForm && (
        <form onSubmit={handleCreate} className="rounded-xl border border-slate-800 bg-slate-900/95 p-5 space-y-4 text-xs">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold text-slate-100">Yeni Bakım / Arıza Kaydı</h2>
            <button type="button" onClick={() => setShowForm(false)} className="text-slate-400">
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-4">
            <select required value={machineId} onChange={(e) => setMachineId(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              {machines.map((m) => <option key={m.id} value={m.id}>{m.code} — {m.name}</option>)}
            </select>
            <select value={type} onChange={(e) => setType(e.target.value as MaintenanceType)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              <option value="Planned">Planlı Bakım</option>
              <option value="Unplanned">Plansız Arıza</option>
            </select>
            <input required placeholder="Başlık" value={title} onChange={(e) => setTitle(e.target.value)} className="md:col-span-2 rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
            <input type="date" required value={scheduledDate} onChange={(e) => setScheduledDate(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
            <input type="number" min={1} value={estMinutes} onChange={(e) => setEstMinutes(Number(e.target.value))} placeholder="Tahmini Süre (dk)" className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
            <select value={sparePartId} onChange={(e) => setSparePartId(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              <option value="">Yedek Parça Yok</option>
              {materials.map((m) => <option key={m.id} value={m.id}>{m.code} — {m.name}</option>)}
            </select>
            <select value={employeeId} onChange={(e) => setEmployeeId(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              <option value="">Teknisyen Seçin</option>
              {employees.map((e) => <option key={e.id} value={e.id}>{e.employeeCode} — {e.fullName}</option>)}
            </select>
          </div>
          <div className="flex justify-between items-center">
            <input type="number" min={0} value={cost} onChange={(e) => setCost(Number(e.target.value))} placeholder="Maliyet (₺)" className="w-40 rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100" />
            <button type="submit" className="rounded-lg bg-cyan-600 px-4 py-2 font-medium text-white hover:bg-cyan-500">Kaydet</button>
          </div>
        </form>
      )}

      <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
        <table className="w-full text-left text-xs">
          <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
            <tr>
              <th className="px-4 py-3">Makine</th>
              <th className="px-4 py-3">Tür</th>
              <th className="px-4 py-3">Başlık</th>
              <th className="px-4 py-3">Plan / Süre</th>
              <th className="px-4 py-3">Yedek Parça & Teknisyen</th>
              <th className="px-4 py-3">Durum</th>
              <th className="px-4 py-3 text-right">İşlem</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-800">
            {records.map((r) => (
              <tr key={r.id} className="hover:bg-slate-800/40">
                <td className="px-4 py-3">
                  <div className="font-mono text-cyan-300">{r.machineCode}</div>
                  <div className="text-slate-300">{r.machineName}</div>
                </td>
                <td className="px-4 py-3">
                  {r.type === 'Unplanned' ? (
                    <span className="inline-flex items-center gap-1 rounded bg-red-500/15 px-2 py-0.5 text-red-300">
                      <AlertTriangle className="h-3 w-3" /> Plansız Arıza
                    </span>
                  ) : (
                    <span className="inline-flex items-center gap-1 rounded bg-cyan-500/15 px-2 py-0.5 text-cyan-300">
                      <Wrench className="h-3 w-3" /> Planlı Bakım
                    </span>
                  )}
                </td>
                <td className="px-4 py-3">
                  <div className="font-medium text-slate-100">{r.title}</div>
                  {r.description && <div className="text-[11px] text-slate-400">{r.description}</div>}
                </td>
                <td className="px-4 py-3 font-mono text-slate-300">
                  {new Date(r.scheduledAtUtc).toLocaleDateString('tr-TR')} • {r.estimatedDurationMinutes} dk
                </td>
                <td className="px-4 py-3 text-slate-300">
                  <div>{r.sparePartCode ? `${r.sparePartCode} (${r.sparePartQuantity} ad)` : '-'}</div>
                  <div className="text-[11px] text-slate-400">{r.assignedEmployeeName || '-'}</div>
                </td>
                <td className="px-4 py-3">
                  <span className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${
                    r.status === 'Completed'
                      ? 'bg-emerald-500/15 text-emerald-300'
                      : r.status === 'InProgress'
                      ? 'bg-amber-500/15 text-amber-300'
                      : 'bg-slate-700 text-slate-200'
                  }`}>
                    {r.status === 'Completed' ? 'Tamamlandı' : r.status === 'InProgress' ? 'Devam Ediyor' : 'Planlandı'}
                  </span>
                </td>
                <td className="px-4 py-3 text-right">
                  {canOperate && r.status !== 'Completed' && (
                    <button onClick={() => handleComplete(r.id)} title="Tamamla" className="rounded p-1.5 text-emerald-400 hover:bg-emerald-500/10">
                      <CheckCircle2 className="h-4 w-4" />
                    </button>
                  )}
                  {canDelete && (
                    <button onClick={() => handleDelete(r.id)} className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400">
                      <Trash2 className="h-4 w-4" />
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
