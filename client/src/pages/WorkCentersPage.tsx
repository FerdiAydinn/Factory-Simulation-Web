import { FormEvent, useCallback, useEffect, useState } from 'react';
import { Layers, Plus, Trash2, Edit3, AlertCircle, X, Cpu } from 'lucide-react';
import { api, ApiError, MachineDto, WorkCenterDto } from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function WorkCentersPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [workCenters, setWorkCenters] = useState<WorkCenterDto[]>([]);
  const [machines, setMachines] = useState<MachineDto[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<WorkCenterDto | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [capacity, setCapacity] = useState(1);
  const [requiredOperators, setRequiredOperators] = useState(1);
  const [inputBufferCapacity, setInputBufferCapacity] = useState(20);
  const [outputBufferCapacity, setOutputBufferCapacity] = useState(20);
  const [priority, setPriority] = useState(5);
  const [machineIds, setMachineIds] = useState<string[]>([]);

  const loadData = useCallback(async () => {
    try {
      const [wcList, mList] = await Promise.all([
        api.workCenters.list(selectedFactoryId ?? undefined),
        api.machines.list(selectedFactoryId ?? undefined),
      ]);
      setWorkCenters(wcList);
      setMachines(mList);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş merkezleri yüklenemedi.');
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openNew() {
    setEditing(null);
    setCode('');
    setName('');
    setDescription('');
    setCapacity(1);
    setRequiredOperators(1);
    setInputBufferCapacity(20);
    setOutputBufferCapacity(20);
    setPriority(5);
    setMachineIds([]);
    setError(null);
    setShowForm(true);
  }

  function openEdit(wc: WorkCenterDto) {
    setEditing(wc);
    setCode(wc.code);
    setName(wc.name);
    setDescription(wc.description ?? '');
    setCapacity(wc.capacity);
    setRequiredOperators(wc.requiredOperators);
    setInputBufferCapacity(wc.inputBufferCapacity);
    setOutputBufferCapacity(wc.outputBufferCapacity);
    setPriority(wc.priority);
    setMachineIds(wc.machineIds);
    setError(null);
    setShowForm(true);
  }

  function toggleMachine(id: string) {
    setMachineIds((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]
    );
  }

  async function handleSave(e: FormEvent) {
    e.preventDefault();
    setError(null);
    const payload = {
      factoryId: selectedFactoryId ?? undefined,
      code,
      name,
      description,
      capacity,
      requiredOperators,
      inputBufferCapacity,
      outputBufferCapacity,
      priority,
      machineIds,
      alternativeWorkCenterIds: editing?.alternativeWorkCenterIds ?? [],
      shiftIds: editing?.shiftIds ?? [],
    };
    try {
      if (editing) {
        await api.workCenters.update(editing.id, payload);
      } else {
        await api.workCenters.create(payload);
      }
      setShowForm(false);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş merkezi kaydedilemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.workCenters.delete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş merkezi silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">İş Merkezleri ve Üretim Hatları</h1>
          <p className="mt-1 text-sm text-slate-400">
            Makineleri iş merkezlerine gruplayın, giriş/çıkış tamponlarını ve üretim önceliklerini tanımlayın.
          </p>
        </div>
        {canEdit && (
          <button
            onClick={openNew}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Plus className="h-4 w-4" />
            Yeni İş Merkezi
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
              {editing ? `İş Merkezi Düzenle: ${editing.code}` : 'Yeni İş Merkezi'}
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
            <div className="md:col-span-2">
              <label className="mb-1 block text-slate-400">Ad</label>
              <input
                type="text"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Öncelik (1-10)</label>
              <input
                type="number"
                min={1}
                max={10}
                required
                value={priority}
                onChange={(e) => setPriority(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>

            <div>
              <label className="mb-1 block text-slate-400">Kapasite</label>
              <input
                type="number"
                min={1}
                required
                value={capacity}
                onChange={(e) => setCapacity(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Operatör Gereksinimi</label>
              <input
                type="number"
                min={0}
                required
                value={requiredOperators}
                onChange={(e) => setRequiredOperators(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Giriş Tamponu</label>
              <input
                type="number"
                min={0}
                required
                value={inputBufferCapacity}
                onChange={(e) => setInputBufferCapacity(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Çıkış Tamponu</label>
              <input
                type="number"
                min={0}
                required
                value={outputBufferCapacity}
                onChange={(e) => setOutputBufferCapacity(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
          </div>

          <div>
            <label className="mb-1 block text-slate-400">Açıklama</label>
            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
            />
          </div>

          <div>
            <label className="mb-2 block text-slate-400">Atanan Makineler</label>
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2 md:grid-cols-3">
              {machines.map((m) => (
                <label
                  key={m.id}
                  className={`flex cursor-pointer items-center gap-2 rounded-lg border p-2.5 ${
                    machineIds.includes(m.id)
                      ? 'border-cyan-500/50 bg-cyan-500/10 text-cyan-200'
                      : 'border-slate-800 bg-slate-950 text-slate-400'
                  }`}
                >
                  <input
                    type="checkbox"
                    checked={machineIds.includes(m.id)}
                    onChange={() => toggleMachine(m.id)}
                  />
                  <span className="font-mono text-[11px]">{m.code}</span>
                  <span className="truncate">{m.name}</span>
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

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        {workCenters.map((wc) => {
          const assigned = machines.filter((m) => wc.machineIds.includes(m.id));
          return (
            <div
              key={wc.id}
              className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-3"
            >
              <div className="flex items-start justify-between">
                <div className="flex items-start gap-3">
                  <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-cyan-500/15 text-cyan-400">
                    <Layers className="h-5 w-5" />
                  </div>
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="rounded bg-slate-800 px-2 py-0.5 font-mono text-xs text-cyan-300">
                        {wc.code}
                      </span>
                      <h3 className="font-semibold text-slate-100">{wc.name}</h3>
                    </div>
                    {wc.description && (
                      <p className="mt-1 text-xs text-slate-400">{wc.description}</p>
                    )}
                  </div>
                </div>
                {canEdit && (
                  <div className="flex gap-1">
                    <button
                      onClick={() => openEdit(wc)}
                      className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
                    >
                      <Edit3 className="h-4 w-4" />
                    </button>
                    <button
                      onClick={() => handleDelete(wc.id)}
                      className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </div>
                )}
              </div>

              <div className="grid grid-cols-4 gap-2 rounded-lg border border-slate-800 bg-slate-950/60 p-2.5 text-center text-[11px]">
                <div>
                  <div className="text-slate-500">Kapasite</div>
                  <div className="font-mono font-semibold text-slate-200">{wc.capacity}</div>
                </div>
                <div>
                  <div className="text-slate-500">Operatör</div>
                  <div className="font-mono font-semibold text-slate-200">{wc.requiredOperators}</div>
                </div>
                <div>
                  <div className="text-slate-500">Giriş/Çıkış</div>
                  <div className="font-mono font-semibold text-slate-200">
                    {wc.inputBufferCapacity}/{wc.outputBufferCapacity}
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Öncelik</div>
                  <div className="font-mono font-semibold text-cyan-300">P{wc.priority}</div>
                </div>
              </div>

              <div className="flex flex-wrap gap-1.5">
                {assigned.map((m) => (
                  <span
                    key={m.id}
                    className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-800/80 px-2 py-0.5 text-[11px] text-slate-200"
                  >
                    <Cpu className="h-3 w-3 text-cyan-400" />
                    {m.code}
                  </span>
                ))}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
