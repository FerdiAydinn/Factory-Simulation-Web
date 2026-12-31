import { FormEvent, useCallback, useEffect, useState } from 'react';
import { FlaskConical, Plus, Play, Trash2, AlertCircle, X } from 'lucide-react';
import { api, ApiError, PriorityRule, ScenarioEntity } from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function ScenariosPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [scenarios, setScenarios] = useState<ScenarioEntity[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [runningId, setRunningId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [cycleMult, setCycleMult] = useState(0.85);
  const [extraOps, setExtraOps] = useState(1);
  const [stockMult, setStockMult] = useState(1.0);
  const [mtbfMult, setMtbfMult] = useState(1.2);
  const [extraMachines, setExtraMachines] = useState(0);
  const [priorityOverride, setPriorityOverride] = useState<PriorityRule | ''>('');
  const [seedsText, setSeedsText] = useState('42, 101, 202, 303, 404');

  const loadData = useCallback(async () => {
    if (!selectedFactoryId) return;
    try {
      setScenarios(await api.scenarios.list(selectedFactoryId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Senaryolar yüklenemedi.');
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    if (!selectedFactoryId) return;
    setError(null);
    try {
      await api.scenarios.create({
        factoryId: selectedFactoryId,
        name,
        description: description || undefined,
        overrides: {
          cycleTimeMultiplier: cycleMult,
          extraOperators: extraOps,
          stockMultiplier: stockMult,
          maintenanceMtbfMultiplier: mtbfMult,
          extraMachineCopies: extraMachines,
          priorityRuleOverride: priorityOverride || undefined,
        },
      });
      setShowForm(false);
      setName('');
      setDescription('');
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Senaryo oluşturulamadı.');
    }
  }

  async function handleRunBatch(id: string) {
    setError(null);
    setRunningId(id);
    try {
      const seeds = seedsText
        .split(',')
        .map((s) => parseInt(s.trim(), 10))
        .filter((n) => !Number.isNaN(n));
      await api.scenarios.runBatch(id, seeds.length > 0 ? seeds : [42, 101, 202], 8);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Senaryo çalıştırılamadı.');
    } finally {
      setRunningId(null);
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.scenarios.delete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Senaryo silinemedi.');
    }
  }

  if (!selectedFactoryId) {
    return (
      <div className="rounded-xl border border-dashed border-slate-800 p-12 text-center text-sm text-slate-400">
        Lütfen üst çubuktan bir fabrika seçin.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Senaryo Laboratuvarı (What-If)</h1>
          <p className="mt-1 text-sm text-slate-400">
            Ana fabrika konfigürasyonunu bozmadan alternatif senaryoları çoklu tohumla çalıştırıp kıyaslayın.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <input
            type="text"
            value={seedsText}
            onChange={(e) => setSeedsText(e.target.value)}
            placeholder="Tohumlar: 42, 101, 202"
            className="w-48 rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 font-mono text-xs text-slate-200"
          />
          {canEdit && (
            <button
              onClick={() => setShowForm(!showForm)}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Plus className="h-4 w-4" />
              Yeni Senaryo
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
        <form onSubmit={handleCreate} className="rounded-xl border border-slate-800 bg-slate-900/95 p-5 space-y-4 text-xs">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold text-slate-100">Yeni What-If Senaryosu</h2>
            <button type="button" onClick={() => setShowForm(false)} className="text-slate-400">
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
            <input required placeholder="Senaryo Adı (ör. +1 Ek Makine & %15 Hız)" value={name} onChange={(e) => setName(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
            <input placeholder="Açıklama" value={description} onChange={(e) => setDescription(e.target.value)} className="md:col-span-2 rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
          </div>
          <div className="grid grid-cols-2 gap-3 md:grid-cols-6">
            <div>
              <label className="mb-1 block text-slate-400">Çevrim Çarpanı</label>
              <input type="number" step={0.05} min={0.2} value={cycleMult} onChange={(e) => setCycleMult(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100" />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Ek Operatör</label>
              <input type="number" min={0} value={extraOps} onChange={(e) => setExtraOps(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100" />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Ek Makine</label>
              <input type="number" min={0} value={extraMachines} onChange={(e) => setExtraMachines(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100" />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Stok Çarpanı</label>
              <input type="number" step={0.1} min={0.1} value={stockMult} onChange={(e) => setStockMult(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100" />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">MTBF Çarpanı</label>
              <input type="number" step={0.1} min={0.2} value={mtbfMult} onChange={(e) => setMtbfMult(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100" />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Öncelik Kuralı</label>
              <select value={priorityOverride} onChange={(e) => setPriorityOverride(e.target.value as PriorityRule | '')} className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-slate-100">
                <option value="">Varsayılan</option>
                <option value="FIFO">FIFO</option>
                <option value="EDD">EDD</option>
                <option value="SPT">SPT</option>
              </select>
            </div>
          </div>
          <div className="flex justify-end">
            <button type="submit" className="rounded-lg bg-cyan-600 px-4 py-2 font-medium text-white hover:bg-cyan-500">Kaydet</button>
          </div>
        </form>
      )}

      <div className="space-y-4">
        {scenarios.map((s) => (
          <div key={s.id} className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-4">
              <div className="flex items-start gap-3">
                <FlaskConical className="mt-0.5 h-5 w-5 text-cyan-400" />
                <div>
                  <h3 className="font-semibold text-slate-100">{s.name}</h3>
                  {s.description && <p className="text-xs text-slate-400">{s.description}</p>}
                  <div className="mt-1.5 flex flex-wrap gap-2 text-[11px] font-mono text-slate-300">
                    <span className="rounded bg-slate-800 px-2 py-0.5">Çevrim ×{s.overrides.cycleTimeMultiplier}</span>
                    <span className="rounded bg-slate-800 px-2 py-0.5">+{s.overrides.extraOperators} Operatör</span>
                    <span className="rounded bg-slate-800 px-2 py-0.5">+{s.overrides.extraMachineCopies} Makine</span>
                    <span className="rounded bg-slate-800 px-2 py-0.5">MTBF ×{s.overrides.maintenanceMtbfMultiplier}</span>
                  </div>
                </div>
              </div>
              <div className="flex items-center gap-2">
                {canEdit && (
                  <>
                    <button
                      disabled={runningId === s.id}
                      onClick={() => handleRunBatch(s.id)}
                      className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3.5 py-2 text-xs font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
                    >
                      <Play className="h-3.5 w-3.5" />
                      {runningId === s.id ? 'Çalıştırılıyor...' : 'Çoklu Tohum Kıyasla'}
                    </button>
                    <button
                      onClick={() => handleDelete(s.id)}
                      className="rounded p-2 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </>
                )}
              </div>
            </div>

            {s.lastBatchResult && (
              <div className="grid grid-cols-1 gap-3 border-t border-slate-800 pt-4 md:grid-cols-3 text-xs">
                <div className="rounded-lg border border-slate-800 bg-slate-950 p-3">
                  <div className="text-slate-400">Ortalama OEE</div>
                  <div className="mt-1 font-mono text-sm">
                    <span className="text-slate-400">Mevcut: %{s.lastBatchResult.avgBaselineOee}</span>
                    {' → '}
                    <span className="font-bold text-cyan-300">Senaryo: %{s.lastBatchResult.avgScenarioOee}</span>
                  </div>
                </div>
                <div className="rounded-lg border border-slate-800 bg-slate-950 p-3">
                  <div className="text-slate-400">Ortalama Throughput</div>
                  <div className="mt-1 font-mono text-sm">
                    <span className="text-slate-400">Mevcut: {s.lastBatchResult.avgBaselineThroughput}/sa</span>
                    {' → '}
                    <span className="font-bold text-emerald-300">Senaryo: {s.lastBatchResult.avgScenarioThroughput}/sa</span>
                  </div>
                </div>
                <div className="rounded-lg border border-slate-800 bg-slate-950 p-3">
                  <div className="text-slate-400">Ortalama Birim Maliyet</div>
                  <div className="mt-1 font-mono text-sm">
                    <span className="text-slate-400">Mevcut: {s.lastBatchResult.avgBaselineUnitCost} ₺</span>
                    {' → '}
                    <span className="font-bold text-amber-300">Senaryo: {s.lastBatchResult.avgScenarioUnitCost} ₺</span>
                  </div>
                </div>
              </div>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}
