import { useCallback, useEffect, useRef, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import { Stage, Layer, Rect, Text, Group, Arrow } from 'react-konva';
import {
  Play,
  Pause,
  RotateCcw,
  StepForward,
  ZapOff,
  Zap,
  AlertTriangle,
  PackageX,
  PackageCheck,
  UserX,
  Box,
  Layers,
  AlertCircle,
  Thermometer,
} from 'lucide-react';
import {
  api,
  ApiError,
  FactoryLayoutDto,
  FailureModelType,
  MachineLiveState,
  MachineState,
  SimulationLiveState,
  SimulationRunEntity,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';
import { Factory3DView } from '../features/designer3d/Factory3DView';

const STATE_COLORS: Record<MachineState, string> = {
  Running: '#10b981',
  Idle: '#475569',
  Setup: '#3b82f6',
  Failed: '#ef4444',
  Maintenance: '#f97316',
  Off: '#1e293b',
  WaitingMaterial: '#f59e0b',
  Blocked: '#a855f7',
  WaitingOperator: '#eab308',
};

const STATE_LABELS: Record<MachineState, string> = {
  Running: 'Çalışıyor',
  Idle: 'Bekliyor',
  Setup: 'Setup',
  Failed: 'Arızalı',
  Maintenance: 'Bakımda',
  Off: 'Kapalı',
  WaitingMaterial: 'Malzeme Bekliyor',
  Blocked: 'Bloke',
  WaitingOperator: 'Operatör Bekliyor',
};

const SPEEDS = [1, 2, 5, 10, 50, 100];

export function SimulationPage() {
  const { user, token } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canOperate = user?.role === 'Admin' || user?.role === 'Engineer' || user?.role === 'Operator';

  const [layout, setLayout] = useState<FactoryLayoutDto | null>(null);
  const [runs, setRuns] = useState<SimulationRunEntity[]>([]);
  const [activeRunId, setActiveRunId] = useState<string | null>(null);
  const [liveState, setLiveState] = useState<SimulationLiveState | null>(null);
  const [selectedMachine, setSelectedMachine] = useState<MachineLiveState | null>(null);
  const [viewMode, setViewMode] = useState<'2d' | '3d'>('2d');
  const [error, setError] = useState<string | null>(null);

  // New run config
  const [seed, setSeed] = useState(42);
  const [durationHours, setDurationHours] = useState(8);
  const [speed, setSpeed] = useState(10);
  const [failureModel, setFailureModel] = useState<FailureModelType>('ExponentialMtbf');

  const hubRef = useRef<signalR.HubConnection | null>(null);

  const loadBase = useCallback(async () => {
    if (!selectedFactoryId) return;
    try {
      const [lay, runList] = await Promise.all([
        api.layout.get(selectedFactoryId),
        api.simulations.list(selectedFactoryId),
      ]);
      setLayout(lay);
      setRuns(runList);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Simülasyon verisi yüklenemedi.');
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadBase();
  }, [loadBase]);

  // SignalR live connection for activeRunId
  useEffect(() => {
    if (!activeRunId || !token) return;

    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/simulation', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .build();

    conn.on('SimulationStateUpdated', (state: SimulationLiveState) => {
      setLiveState(state);
    });

    conn
      .start()
      .then(() => conn.invoke('JoinRun', activeRunId))
      .catch(() => {});

    hubRef.current = conn;
    return () => {
      conn.invoke('LeaveRun', activeRunId).catch(() => {});
      conn.stop().catch(() => {});
    };
  }, [activeRunId, token]);

  async function handleCreateAndStart() {
    if (!selectedFactoryId) return;
    setError(null);
    try {
      const run = await api.simulations.create({
        factoryId: selectedFactoryId,
        name: `Canlı Simülasyon (${new Date().toLocaleTimeString('tr-TR')})`,
        seed,
        durationHours,
        speedMultiplier: speed,
        failureModel,
      });
      setActiveRunId(run.id);
      const state = await api.simulations.control(run.id, 'Start');
      setLiveState(state);
      await loadBase();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Simülasyon başlatılamadı.');
    }
  }

  async function sendControl(action: string, newSpeed?: number) {
    if (!activeRunId) return;
    setError(null);
    try {
      const state = await api.simulations.control(activeRunId, action, newSpeed);
      setLiveState(state);
      if (newSpeed) setSpeed(newSpeed);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Komut uygulanamadı.');
    }
  }

  async function inject(
    eventType: Parameters<typeof api.simulations.injectEvent>[1]['eventType'],
    targetId?: string,
    numericValue?: number
  ) {
    if (!activeRunId) return;
    setError(null);
    try {
      const state = await api.simulations.injectEvent(activeRunId, { eventType, targetId, numericValue });
      setLiveState(state);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Olay tetiklenemedi.');
    }
  }

  if (!selectedFactoryId) {
    return (
      <div className="rounded-xl border border-dashed border-slate-800 p-12 text-center text-sm text-slate-400">
        Lütfen üst çubuktan bir fabrika seçin.
      </div>
    );
  }

  const machineMap = new Map((liveState?.machines ?? []).map((m) => [m.code.toUpperCase(), m]));
  const currentSelected = selectedMachine
    ? liveState?.machines.find((m) => m.machineId === selectedMachine.machineId) ?? selectedMachine
    : null;

  return (
    <div className="space-y-4">
      {/* Top Control Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-900/90 p-4">
        <div className="flex flex-wrap items-center gap-3 text-xs">
          <div className="flex items-center gap-1.5">
            <span className="text-slate-400">Tohum:</span>
            <input
              type="number"
              value={seed}
              onChange={(e) => setSeed(Number(e.target.value))}
              className="w-20 rounded border border-slate-700 bg-slate-950 px-2 py-1 font-mono text-slate-100"
            />
          </div>
          <div className="flex items-center gap-1.5">
            <span className="text-slate-400">Süre (sa):</span>
            <input
              type="number"
              min={0.5}
              step={0.5}
              value={durationHours}
              onChange={(e) => setDurationHours(Number(e.target.value))}
              className="w-16 rounded border border-slate-700 bg-slate-950 px-2 py-1 font-mono text-slate-100"
            />
          </div>
          <select
            value={failureModel}
            onChange={(e) => setFailureModel(e.target.value as FailureModelType)}
            className="rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
          >
            <option value="ExponentialMtbf">MTBF (Üstel)</option>
            <option value="Weibull">Weibull Modeli</option>
            <option value="UsageBased">Kullanım Bazlı</option>
          </select>

          <button
            onClick={handleCreateAndStart}
            className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3.5 py-1.5 font-semibold text-white hover:bg-emerald-500"
          >
            <Play className="h-3.5 w-3.5" />
            Yeni Simülasyon Başlat
          </button>
        </div>

        <div className="flex flex-wrap items-center gap-2 text-xs">
          {activeRunId && canOperate && (
            <>
              {liveState?.isRunning ? (
                <button
                  onClick={() => sendControl('Pause')}
                  className="inline-flex items-center gap-1 rounded bg-amber-600 px-2.5 py-1.5 text-white hover:bg-amber-500"
                >
                  <Pause className="h-3.5 w-3.5" /> Duraklat
                </button>
              ) : (
                <button
                  onClick={() => sendControl('Resume')}
                  className="inline-flex items-center gap-1 rounded bg-emerald-600 px-2.5 py-1.5 text-white hover:bg-emerald-500"
                >
                  <Play className="h-3.5 w-3.5" /> Devam
                </button>
              )}
              <button
                onClick={() => sendControl('Step')}
                className="inline-flex items-center gap-1 rounded border border-slate-700 px-2.5 py-1.5 text-slate-200 hover:bg-slate-800"
              >
                <StepForward className="h-3.5 w-3.5" /> Adım
              </button>
              <button
                onClick={() => sendControl('Reset')}
                className="inline-flex items-center gap-1 rounded border border-slate-700 px-2.5 py-1.5 text-slate-200 hover:bg-slate-800"
              >
                <RotateCcw className="h-3.5 w-3.5" /> Sıfırla
              </button>
              <div className="flex items-center gap-1 border-l border-slate-800 pl-2">
                {SPEEDS.map((sp) => (
                  <button
                    key={sp}
                    onClick={() => sendControl('SetSpeed', sp)}
                    className={`rounded px-2 py-1 font-mono ${
                      speed === sp ? 'bg-cyan-600 text-white' : 'bg-slate-800 text-slate-300 hover:bg-slate-700'
                    }`}
                  >
                    {sp}x
                  </button>
                ))}
              </div>
            </>
          )}

          <div className="flex rounded-lg border border-slate-700 bg-slate-950 p-0.5 ml-2">
            <button
              onClick={() => setViewMode('2d')}
              className={`inline-flex items-center gap-1 rounded px-2.5 py-1 ${
                viewMode === '2d' ? 'bg-cyan-600 text-white' : 'text-slate-400'
              }`}
            >
              <Layers className="h-3.5 w-3.5" /> 2D
            </button>
            <button
              onClick={() => setViewMode('3d')}
              className={`inline-flex items-center gap-1 rounded px-2.5 py-1 ${
                viewMode === '3d' ? 'bg-cyan-600 text-white' : 'text-slate-400'
              }`}
            >
              <Box className="h-3.5 w-3.5" /> 3D
            </button>
          </div>
        </div>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Live Counters */}
      <div className="grid grid-cols-2 gap-3 md:grid-cols-5 text-xs">
        <div className="rounded-lg border border-slate-800 bg-slate-900/80 p-3">
          <div className="text-slate-400">Simülasyon Zamanı</div>
          <div className="mt-1 font-mono text-base font-bold text-cyan-300">
            {liveState ? `${Math.floor(liveState.currentTimeSec / 60)} dk (${Math.round(liveState.currentTimeSec)}s)` : '0s'}
          </div>
        </div>
        <div className="rounded-lg border border-slate-800 bg-slate-900/80 p-3">
          <div className="text-slate-400">Üretilen Sağlam</div>
          <div className="mt-1 font-mono text-base font-bold text-emerald-400">
            {liveState?.totalCompletedParts ?? 0} adet
          </div>
        </div>
        <div className="rounded-lg border border-slate-800 bg-slate-900/80 p-3">
          <div className="text-slate-400">Fire</div>
          <div className="mt-1 font-mono text-base font-bold text-red-400">
            {liveState?.totalScrapParts ?? 0} adet
          </div>
        </div>
        <div className="rounded-lg border border-slate-800 bg-slate-900/80 p-3">
          <div className="text-slate-400">Aktif WIP</div>
          <div className="mt-1 font-mono text-base font-bold text-amber-300">
            {liveState?.currentWip ?? 0} parça
          </div>
        </div>
        <div className="rounded-lg border border-slate-800 bg-slate-900/80 p-3">
          <div className="text-slate-400">Ortam Sıcaklığı / Durum</div>
          <div className="mt-1 flex items-center justify-between font-mono text-sm font-semibold">
            <span className={liveState && liveState.ambientTempC > 30 ? 'text-red-400' : 'text-cyan-300'}>
              {liveState?.ambientTempC ?? 22}°C
            </span>
            <span className="text-slate-300">
              {liveState?.isCompleted ? 'Tamamlandı' : liveState?.isRunning ? 'Çalışıyor' : liveState?.isPaused ? 'Duraklatıldı' : `${runs.length} kayıt`}
            </span>
          </div>
        </div>
      </div>

      {/* Main Canvas + Manual Event & Machine Detail Panel */}
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-4 h-[520px]">
        <div className="lg:col-span-3 h-full overflow-hidden rounded-xl border border-slate-800 bg-slate-950">
          {viewMode === '3d' ? (
            <Factory3DView nodes={layout?.nodes ?? []} machineStates={liveState?.machines ?? []} />
          ) : (
            <Stage width={960} height={510}>
              <Layer>
                {(layout?.connections ?? []).map((c) => {
                  const src = layout?.nodes.find((n) => n.id === c.sourceNodeId);
                  const dst = layout?.nodes.find((n) => n.id === c.targetNodeId);
                  if (!src || !dst) return null;
                  return (
                    <Arrow
                      key={c.id}
                      points={[src.x + src.width / 2, src.y + src.height / 2, dst.x + dst.width / 2, dst.y + dst.height / 2]}
                      stroke="#38bdf8"
                      fill="#38bdf8"
                      strokeWidth={2}
                      pointerLength={7}
                      pointerWidth={7}
                    />
                  );
                })}

                {(layout?.nodes ?? []).map((n) => {
                  const ms = machineMap.get(n.code.toUpperCase());
                  const fill = ms ? STATE_COLORS[ms.state] : n.colorHex || '#334155';
                  return (
                    <Group
                      key={n.id}
                      x={n.x}
                      y={n.y}
                      onClick={() => ms && setSelectedMachine(ms)}
                    >
                      <Rect
                        width={n.width}
                        height={n.height}
                        fill={fill}
                        cornerRadius={6}
                        stroke={currentSelected?.code === n.code ? '#22d3ee' : '#0f172a'}
                        strokeWidth={currentSelected?.code === n.code ? 3 : 1.5}
                      />
                      <Text x={6} y={6} text={n.code} fontSize={10} fontStyle="bold" fill="#fff" />
                      <Text x={6} y={20} width={n.width - 12} text={n.name} fontSize={10} fill="#f1f5f9" />
                      {ms && (
                        <Text
                          x={6}
                          y={n.height - 16}
                          text={`${STATE_LABELS[ms.state]} (${ms.completedParts})`}
                          fontSize={9}
                          fill="#e2e8f0"
                        />
                      )}
                    </Group>
                  );
                })}
              </Layer>
            </Stage>
          )}
        </div>

        {/* Right Panel: Machine Detail + Manual Event Injection + Live Log */}
        <div className="flex flex-col gap-3 overflow-y-auto rounded-xl border border-slate-800 bg-slate-900/90 p-4 text-xs">
          {currentSelected && (
            <div className="rounded-lg border border-cyan-500/30 bg-slate-950 p-3 space-y-2">
              <div className="flex items-center justify-between">
                <span className="font-mono font-bold text-cyan-300">{currentSelected.code}</span>
                <span
                  className="rounded px-2 py-0.5 text-[10px] font-semibold text-white"
                  style={{ backgroundColor: STATE_COLORS[currentSelected.state] }}
                >
                  {STATE_LABELS[currentSelected.state]}
                </span>
              </div>
              <div className="text-slate-200">{currentSelected.name}</div>
              <div className="grid grid-cols-2 gap-1 text-[11px] text-slate-400">
                <div>Üretilen: {currentSelected.completedParts}</div>
                <div>Fire: {currentSelected.scrapParts}</div>
                <div>Arıza: {currentSelected.failureCount}</div>
                <div>Kullanım: %{currentSelected.utilizationPercent}</div>
              </div>
              {activeRunId && canOperate && (
                <div className="flex gap-1.5 pt-1">
                  <button
                    onClick={() => inject('FailMachine', currentSelected.machineId)}
                    className="flex-1 rounded bg-red-600/20 py-1 text-[11px] text-red-300 ring-1 ring-red-500/30 hover:bg-red-600/30"
                  >
                    Arızalandır
                  </button>
                  <button
                    onClick={() => inject('StartMaintenance', currentSelected.machineId)}
                    className="flex-1 rounded bg-orange-600/20 py-1 text-[11px] text-orange-300 ring-1 ring-orange-500/30 hover:bg-orange-600/30"
                  >
                    Bakıma Al
                  </button>
                  <button
                    onClick={() => inject('RepairMachine', currentSelected.machineId)}
                    className="flex-1 rounded bg-emerald-600/20 py-1 text-[11px] text-emerald-300 ring-1 ring-emerald-500/30 hover:bg-emerald-600/30"
                  >
                    Tamir Et
                  </button>
                </div>
              )}
            </div>
          )}

          <div>
            <div className="mb-2 font-semibold uppercase tracking-wider text-slate-400">
              Manuel Fabrika Olayları
            </div>
            <div className="grid grid-cols-2 gap-1.5">
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('PowerOutage')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-red-300 hover:bg-slate-800 disabled:opacity-40">
                <ZapOff className="h-3 w-3" /> Enerji Kes
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('RestorePower')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-emerald-300 hover:bg-slate-800 disabled:opacity-40">
                <Zap className="h-3 w-3" /> Enerji Ver
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('StopMaterialSupply')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-amber-300 hover:bg-slate-800 disabled:opacity-40">
                <PackageX className="h-3 w-3" /> Malz. Durdur
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('ResumeMaterialSupply')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-emerald-300 hover:bg-slate-800 disabled:opacity-40">
                <PackageCheck className="h-3 w-3" /> Malz. Aç
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('OperatorAbsent')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-yellow-300 hover:bg-slate-800 disabled:opacity-40">
                <UserX className="h-3 w-3" /> Devamsızlık
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('QualityIssue')} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-orange-300 hover:bg-slate-800 disabled:opacity-40">
                <AlertTriangle className="h-3 w-3" /> Kalite Sorunu
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('AmbientTempChange', undefined, 38)} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-rose-300 hover:bg-slate-800 disabled:opacity-40">
                <Thermometer className="h-3 w-3" /> Sıcaklık 38°C
              </button>
              <button disabled={!activeRunId || !canOperate} onClick={() => inject('AmbientTempChange', undefined, 22)} className="inline-flex items-center gap-1 rounded border border-slate-700 bg-slate-950 px-2 py-1.5 text-[11px] text-cyan-300 hover:bg-slate-800 disabled:opacity-40">
                <Thermometer className="h-3 w-3" /> Sıcaklık 22°C
              </button>
            </div>
          </div>

          <div className="flex-1 overflow-y-auto">
            <div className="mb-1.5 font-semibold uppercase tracking-wider text-slate-400">
              Canlı Olay Günlüğü
            </div>
            <div className="space-y-1">
              {(liveState?.recentEvents ?? []).slice().reverse().map((ev, i) => (
                <div
                  key={i}
                  className={`rounded border px-2 py-1 text-[11px] ${
                    ev.isManual
                      ? 'border-amber-500/30 bg-amber-500/10 text-amber-200'
                      : 'border-slate-800 bg-slate-950 text-slate-300'
                  }`}
                >
                  <span className="font-mono text-slate-500">[{ev.timestampSec}s]</span> {ev.description}
                </div>
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
