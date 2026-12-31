import { useCallback, useEffect, useState } from 'react';
import { BarChart3, Play, AlertCircle, Flame, Zap, DollarSign, Gauge } from 'lucide-react';
import { api, ApiError, KpiReport, SimulationRunEntity } from '../api/client';
import { useFactoryStore } from '../store/useFactoryStore';

export function ReportsPage() {
  const { selectedFactoryId } = useFactoryStore();
  const [runs, setRuns] = useState<SimulationRunEntity[]>([]);
  const [selectedRunId, setSelectedRunId] = useState<string>('');
  const [kpis, setKpis] = useState<KpiReport | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadRuns = useCallback(async () => {
    if (!selectedFactoryId) return;
    try {
      const list = await api.simulations.list(selectedFactoryId);
      setRuns(list);
      if (list.length > 0 && !selectedRunId) {
        setSelectedRunId(list[0].id);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Raporlar yüklenemedi.');
    }
  }, [selectedFactoryId, selectedRunId]);

  useEffect(() => {
    loadRuns();
  }, [loadRuns]);

  useEffect(() => {
    if (!selectedRunId) {
      setKpis(null);
      return;
    }
    api.reports.getKpis(selectedRunId).then(setKpis).catch(() => {});
  }, [selectedRunId]);

  async function runQuickReport() {
    if (!selectedFactoryId) return;
    setError(null);
    try {
      const run = await api.simulations.create({
        factoryId: selectedFactoryId,
        name: `Analiz Koşusu (${new Date().toLocaleTimeString('tr-TR')})`,
        seed: 42,
        durationHours: 8,
        speedMultiplier: 100,
        failureModel: 'ExponentialMtbf',
        runImmediatelyToEnd: true,
      });
      await loadRuns();
      setSelectedRunId(run.id);
      if (run.finalKpis) setKpis(run.finalKpis);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Analiz çalıştırılamadı.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Analiz ve KPI Raporları</h1>
          <p className="mt-1 text-sm text-slate-400">
            OEE, Kullanılabilirlik, Performans, Kalite, Darboğaz, Enerji ve Birim Maliyet analizleri.
          </p>
        </div>
        <div className="flex items-center gap-3">
          {runs.length > 0 && (
            <select
              value={selectedRunId}
              onChange={(e) => setSelectedRunId(e.target.value)}
              className="rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-xs text-slate-200"
            >
              {runs.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name} ({r.status})
                </option>
              ))}
            </select>
          )}
          <button
            onClick={runQuickReport}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Play className="h-4 w-4" />
            8 Saatlik Analiz Çalıştır
          </button>
        </div>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-sm text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {!kpis ? (
        <div className="rounded-xl border border-dashed border-slate-800 p-12 text-center text-sm text-slate-400">
          KPI raporlarını görüntülemek için bir simülasyon seçin veya sağ üstten 8 saatlik analiz çalıştırın.
        </div>
      ) : (
        <>
          {/* Primary 16 KPI Grid */}
          <div className="grid grid-cols-2 gap-3 md:grid-cols-4 xl:grid-cols-8 text-xs">
            {[
              { label: 'OEE', val: `%${kpis.oeePercent}`, cls: 'text-cyan-300' },
              { label: 'Availability', val: `%${kpis.availabilityPercent}`, cls: 'text-emerald-300' },
              { label: 'Performance', val: `%${kpis.performancePercent}`, cls: 'text-blue-300' },
              { label: 'Quality', val: `%${kpis.qualityPercent}`, cls: 'text-violet-300' },
              { label: 'Throughput', val: `${kpis.throughputPerHour}/sa`, cls: 'text-slate-100' },
              { label: 'Cycle Time', val: `${kpis.avgCycleTimeSec}s`, cls: 'text-slate-100' },
              { label: 'Takt Time', val: `${kpis.taktTimeSec}s`, cls: 'text-slate-100' },
              { label: 'Lead Time', val: `${kpis.avgLeadTimeMinutes} dk`, cls: 'text-slate-100' },
              { label: 'WIP', val: `${kpis.wipCount}`, cls: 'text-amber-300' },
              { label: 'MTBF', val: `${kpis.mtbfHours} sa`, cls: 'text-slate-100' },
              { label: 'MTTR', val: `${kpis.mttrMinutes} dk`, cls: 'text-slate-100' },
              { label: 'Utilization', val: `%${kpis.utilizationPercent}`, cls: 'text-cyan-300' },
              { label: 'Scrap Rate', val: `%${kpis.scrapRatePercent}`, cls: 'text-red-300' },
              { label: 'On-Time Del.', val: `%${kpis.onTimeDeliveryPercent}`, cls: 'text-emerald-300' },
              { label: 'Birim Maliyet', val: `${kpis.unitCost} ₺`, cls: 'text-amber-300' },
              { label: 'Enerji', val: `${kpis.totalEnergyKwh} kWh`, cls: 'text-yellow-300' },
            ].map((item) => (
              <div key={item.label} className="rounded-xl border border-slate-800 bg-slate-900/80 p-3.5">
                <div className="text-[11px] text-slate-400">{item.label}</div>
                <div className={`mt-1.5 font-mono text-base font-bold ${item.cls}`}>{item.val}</div>
              </div>
            ))}
          </div>

          {/* Bottleneck & Summary Cards */}
          <div className="grid grid-cols-1 gap-4 md:grid-cols-4 text-xs">
            <div className="rounded-xl border border-amber-500/30 bg-amber-500/10 p-4">
              <div className="flex items-center gap-2 text-amber-300 font-semibold">
                <Flame className="h-4 w-4" /> Darboğaz Makine
              </div>
              <div className="mt-2 font-mono text-xl font-bold text-white">
                {kpis.bottleneckMachineCode || '-'}
              </div>
            </div>
            <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-4">
              <div className="flex items-center gap-2 text-slate-400 font-semibold">
                <Gauge className="h-4 w-4 text-emerald-400" /> Toplam Üretim
              </div>
              <div className="mt-2 font-mono text-xl font-bold text-emerald-300">
                {kpis.totalGoodParts} sağlam / {kpis.totalScrapParts} fire
              </div>
            </div>
            <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-4">
              <div className="flex items-center gap-2 text-slate-400 font-semibold">
                <Zap className="h-4 w-4 text-yellow-400" /> Toplam Enerji
              </div>
              <div className="mt-2 font-mono text-xl font-bold text-yellow-300">
                {kpis.totalEnergyKwh} kWh
              </div>
            </div>
            <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-4">
              <div className="flex items-center gap-2 text-slate-400 font-semibold">
                <DollarSign className="h-4 w-4 text-cyan-400" /> İş Emirleri
              </div>
              <div className="mt-2 font-mono text-xl font-bold text-slate-100">
                {kpis.completedWorkOrders} / {kpis.totalWorkOrders} tamamlandı
              </div>
            </div>
          </div>

          {/* Machine Breakdown & Utilization Bars */}
          <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
            <div className="flex items-center gap-2 text-sm font-semibold text-slate-200">
              <BarChart3 className="h-4 w-4 text-cyan-400" />
              Makine Bazlı OEE, Kullanım ve Darboğaz Analizi
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="border-b border-slate-800 uppercase text-slate-400">
                  <tr>
                    <th className="py-2.5">Makine</th>
                    <th className="py-2.5">Avail.</th>
                    <th className="py-2.5">Perf.</th>
                    <th className="py-2.5">Qual.</th>
                    <th className="py-2.5">OEE</th>
                    <th className="py-2.5">Kullanım (Darboğaz)</th>
                    <th className="py-2.5">Üretim / Fire</th>
                    <th className="py-2.5">Enerji / Maliyet</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {kpis.machineBreakdown.map((m) => (
                    <tr key={m.machineId} className={m.isBottleneck ? 'bg-amber-500/5' : ''}>
                      <td className="py-2.5">
                        <span className="font-mono font-semibold text-cyan-300">{m.code}</span> — {m.name}
                        {m.isBottleneck && (
                          <span className="ml-2 rounded bg-amber-500/20 px-1.5 py-0.5 text-[10px] text-amber-300">
                            DARBOĞAZ
                          </span>
                        )}
                      </td>
                      <td className="py-2.5 font-mono">%{m.availabilityPercent}</td>
                      <td className="py-2.5 font-mono">%{m.performancePercent}</td>
                      <td className="py-2.5 font-mono">%{m.qualityPercent}</td>
                      <td className="py-2.5 font-mono font-semibold text-cyan-300">%{m.oeePercent}</td>
                      <td className="py-2.5 w-44">
                        <div className="flex items-center gap-2">
                          <div className="h-2 flex-1 overflow-hidden rounded-full bg-slate-800">
                            <div
                              className={`h-full ${m.isBottleneck ? 'bg-amber-500' : 'bg-cyan-500'}`}
                              style={{ width: `${Math.min(100, m.utilizationPercent)}%` }}
                            />
                          </div>
                          <span className="font-mono w-10">%{m.utilizationPercent}</span>
                        </div>
                      </td>
                      <td className="py-2.5 font-mono">
                        {m.completedParts} / <span className="text-red-400">{m.scrapParts}</span>
                      </td>
                      <td className="py-2.5 font-mono text-slate-300">
                        {m.energyKwh} kWh • {m.operatingCost} ₺
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
