import { FormEvent, useCallback, useEffect, useState } from 'react';
import { CalendarClock, Plus, Trash2, Edit3, AlertCircle, X, Coffee } from 'lucide-react';
import { api, ApiError, ShiftBreakDto, ShiftDto } from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

const WEEKDAYS = [
  { key: 'Monday', label: 'Pzt' },
  { key: 'Tuesday', label: 'Sal' },
  { key: 'Wednesday', label: 'Çar' },
  { key: 'Thursday', label: 'Per' },
  { key: 'Friday', label: 'Cum' },
  { key: 'Saturday', label: 'Cmt' },
  { key: 'Sunday', label: 'Paz' },
];

export function ShiftsPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<ShiftDto | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [startTime, setStartTime] = useState('08:00');
  const [endTime, setEndTime] = useState('16:00');
  const [workingDays, setWorkingDays] = useState<string[]>([
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
  ]);
  const [breaks, setBreaks] = useState<ShiftBreakDto[]>([
    { name: 'Çay Molası', startTime: '10:00', durationMinutes: 15, isMealBreak: false },
    { name: 'Öğle Yemeği', startTime: '12:30', durationMinutes: 45, isMealBreak: true },
  ]);
  const [allowOvertime, setAllowOvertime] = useState(true);
  const [maxOvertimeMinutesPerDay, setMaxOvertimeMinutesPerDay] = useState(120);
  const [overtimeMultiplier, setOvertimeMultiplier] = useState(1.5);
  const [allowWeekendWork, setAllowWeekendWork] = useState(false);
  const [handoverMinutes, setHandoverMinutes] = useState(10);

  const loadData = useCallback(async () => {
    try {
      setShifts(await api.shifts.list(selectedFactoryId ?? undefined));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Vardiyalar yüklenemedi.');
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openNew() {
    setEditing(null);
    setCode('');
    setName('');
    setStartTime('08:00');
    setEndTime('16:00');
    setWorkingDays(['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday']);
    setBreaks([
      { name: 'Çay Molası', startTime: '10:00', durationMinutes: 15, isMealBreak: false },
      { name: 'Öğle Yemeği', startTime: '12:30', durationMinutes: 45, isMealBreak: true },
    ]);
    setAllowOvertime(true);
    setMaxOvertimeMinutesPerDay(120);
    setOvertimeMultiplier(1.5);
    setAllowWeekendWork(false);
    setHandoverMinutes(10);
    setError(null);
    setShowForm(true);
  }

  function openEdit(s: ShiftDto) {
    setEditing(s);
    setCode(s.code);
    setName(s.name);
    setStartTime(s.startTime);
    setEndTime(s.endTime);
    setWorkingDays(s.workingDays);
    setBreaks(s.breaks);
    setAllowOvertime(s.allowOvertime);
    setMaxOvertimeMinutesPerDay(s.maxOvertimeMinutesPerDay);
    setOvertimeMultiplier(s.overtimeMultiplier);
    setAllowWeekendWork(s.allowWeekendWork);
    setHandoverMinutes(s.handoverMinutes);
    setError(null);
    setShowForm(true);
  }

  async function handleSave(e: FormEvent) {
    e.preventDefault();
    setError(null);
    const payload = {
      factoryId: selectedFactoryId ?? undefined,
      code,
      name,
      startTime,
      endTime,
      workingDays,
      breaks,
      allowOvertime,
      maxOvertimeMinutesPerDay,
      overtimeMultiplier,
      allowWeekendWork,
      handoverMinutes,
      holidays: editing?.holidays ?? [],
      isActive: true,
    };
    try {
      if (editing) {
        await api.shifts.update(editing.id, payload);
      } else {
        await api.shifts.create(payload);
      }
      setShowForm(false);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Vardiya kaydedilemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.shifts.delete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Vardiya silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Vardiya ve Çalışma Takvimi</h1>
          <p className="mt-1 text-sm text-slate-400">
            Vardiya saatleri, molalar, yemek araları, fazla mesai ve devir-teslim sürelerini tanımlayın.
          </p>
        </div>
        {canEdit && (
          <button
            onClick={openNew}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Plus className="h-4 w-4" />
            Yeni Vardiya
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
        <form
          onSubmit={handleSave}
          className="rounded-xl border border-slate-800 bg-slate-900/95 p-6 space-y-4 text-xs"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-100">
              {editing ? `Vardiya Düzenle: ${editing.code}` : 'Yeni Vardiya'}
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
              <label className="mb-1 block text-slate-400">Kod</label>
              <input
                type="text"
                required
                value={code}
                onChange={(e) => setCode(e.target.value.toUpperCase())}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 font-mono text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Vardiya Adı</label>
              <input
                type="text"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Başlangıç (SS:DD)</label>
              <input
                type="time"
                required
                value={startTime}
                onChange={(e) => setStartTime(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Bitiş (SS:DD)</label>
              <input
                type="time"
                required
                value={endTime}
                onChange={(e) => setEndTime(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>

            <div>
              <label className="mb-1 block text-slate-400">Devir-Teslim (dk)</label>
              <input
                type="number"
                min={0}
                value={handoverMinutes}
                onChange={(e) => setHandoverMinutes(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Max Fazla Mesai (dk/gün)</label>
              <input
                type="number"
                min={0}
                value={maxOvertimeMinutesPerDay}
                onChange={(e) => setMaxOvertimeMinutesPerDay(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Mesai Çarpanı</label>
              <input
                type="number"
                min={1}
                step={0.1}
                value={overtimeMultiplier}
                onChange={(e) => setOvertimeMultiplier(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div className="flex flex-col justify-end gap-2">
              <label className="flex items-center gap-2 text-slate-300">
                <input
                  type="checkbox"
                  checked={allowOvertime}
                  onChange={(e) => setAllowOvertime(e.target.checked)}
                />
                Fazla Mesaiye İzin Ver
              </label>
              <label className="flex items-center gap-2 text-slate-300">
                <input
                  type="checkbox"
                  checked={allowWeekendWork}
                  onChange={(e) => setAllowWeekendWork(e.target.checked)}
                />
                Hafta Sonu Çalışma
              </label>
            </div>
          </div>

          <div>
            <label className="mb-2 block text-slate-400">Çalışma Günleri</label>
            <div className="flex flex-wrap gap-2">
              {WEEKDAYS.map((d) => (
                <button
                  key={d.key}
                  type="button"
                  onClick={() =>
                    setWorkingDays((prev) =>
                      prev.includes(d.key) ? prev.filter((x) => x !== d.key) : [...prev, d.key]
                    )
                  }
                  className={`rounded-md px-3 py-1.5 font-medium ${
                    workingDays.includes(d.key)
                      ? 'bg-cyan-500/20 text-cyan-300 ring-1 ring-cyan-500/40'
                      : 'bg-slate-800 text-slate-400'
                  }`}
                >
                  {d.label}
                </button>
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

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        {shifts.map((s) => (
          <div
            key={s.id}
            className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-3"
          >
            <div className="flex items-start justify-between">
              <div className="flex items-start gap-3">
                <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-cyan-500/15 text-cyan-400">
                  <CalendarClock className="h-5 w-5" />
                </div>
                <div>
                  <div className="flex items-center gap-2">
                    <span className="rounded bg-slate-800 px-2 py-0.5 font-mono text-xs text-cyan-300">
                      {s.code}
                    </span>
                    <h3 className="font-semibold text-slate-100">{s.name}</h3>
                  </div>
                  <div className="mt-1 font-mono text-xs text-slate-400">
                    {s.startTime} — {s.endTime} • Devir: {s.handoverMinutes} dk
                  </div>
                </div>
              </div>
              {canEdit && (
                <div className="flex gap-1">
                  <button
                    onClick={() => openEdit(s)}
                    className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
                  >
                    <Edit3 className="h-4 w-4" />
                  </button>
                  <button
                    onClick={() => handleDelete(s.id)}
                    className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                  >
                    <Trash2 className="h-4 w-4" />
                  </button>
                </div>
              )}
            </div>

            <div className="flex flex-wrap gap-1.5 text-[11px]">
              {s.breaks.map((b, idx) => (
                <span
                  key={idx}
                  className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-0.5 text-slate-300"
                >
                  <Coffee className="h-3 w-3 text-amber-400" />
                  {b.name} ({b.startTime}, {b.durationMinutes}dk)
                </span>
              ))}
            </div>

            <div className="flex items-center justify-between border-t border-slate-800 pt-2.5 text-[11px] text-slate-400">
              <span>
                Fazla Mesai: {s.allowOvertime ? `Max ${s.maxOvertimeMinutesPerDay}dk (${s.overtimeMultiplier}x)` : 'Kapalı'}
              </span>
              <span>Hafta Sonu: {s.allowWeekendWork ? 'Açık' : 'Kapalı'}</span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
