import { FormEvent, useCallback, useEffect, useState } from 'react';
import {
  Cpu,
  Plus,
  Trash2,
  Edit3,
  BookOpen,
  AlertCircle,
  X,
  Zap,
  Wrench,
} from 'lucide-react';
import {
  api,
  ApiError,
  MachineDto,
  MachineState,
  MachineTemplateDto,
  MachineType,
  ProductCycleTimeDto,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

const MACHINE_STATES: { value: MachineState; label: string }[] = [
  { value: 'Idle', label: 'Bekliyor' },
  { value: 'Running', label: 'Çalışıyor' },
  { value: 'Setup', label: 'Setup' },
  { value: 'Failed', label: 'Arızalı' },
  { value: 'Maintenance', label: 'Bakımda' },
  { value: 'Off', label: 'Kapalı' },
  { value: 'WaitingMaterial', label: 'Malzeme Bekliyor' },
  { value: 'Blocked', label: 'Bloke' },
  { value: 'WaitingOperator', label: 'Operatör Bekliyor' },
];

const MACHINE_TYPES: { value: MachineType; label: string }[] = [
  { value: 'CNC', label: 'CNC İşleme' },
  { value: 'Press', label: 'Pres' },
  { value: 'WeldingRobot', label: 'Kaynak Robotu' },
  { value: 'AssemblyStation', label: 'Montaj İstasyonu' },
  { value: 'InjectionMolding', label: 'Plastik Enjeksiyon' },
  { value: 'Packaging', label: 'Paketleme' },
  { value: 'QualityTester', label: 'Kalite Test' },
  { value: 'HeatTreatment', label: 'Isıl İşlem' },
  { value: 'Custom', label: 'Özel Makine' },
];

export function MachinesPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [machines, setMachines] = useState<MachineDto[]>([]);
  const [templates, setTemplates] = useState<MachineTemplateDto[]>([]);
  const [showTemplates, setShowTemplates] = useState(false);
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<MachineDto | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Form state
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [type, setType] = useState<MachineType>('CNC');
  const [initialState, setInitialState] = useState<MachineState>('Idle');
  const [defaultCycleTimeSec, setDefaultCycleTimeSec] = useState(30);
  const [setupTimeSec, setSetupTimeSec] = useState(300);
  const [capacity, setCapacity] = useState(1);
  const [requiredOperators, setRequiredOperators] = useState(1);
  const [minOperatorSkillLevel, setMinOperatorSkillLevel] = useState(2);
  const [energyConsumptionKw, setEnergyConsumptionKw] = useState(15);
  const [hourlyCost, setHourlyCost] = useState(450);
  const [mtbfHours, setMtbfHours] = useState(150);
  const [mttrMinutes, setMttrMinutes] = useState(45);
  const [scrapRatePercent, setScrapRatePercent] = useState(1.0);
  const [maintenancePeriodHours, setMaintenancePeriodHours] = useState(250);
  const [productCycleTimes, setProductCycleTimes] = useState<ProductCycleTimeDto[]>([]);
  const [alternativeMachineIds, setAlternativeMachineIds] = useState<string[]>([]);

  const loadData = useCallback(async () => {
    try {
      const [mList, tList] = await Promise.all([
        api.machines.list(selectedFactoryId ?? undefined),
        api.machines.templates(),
      ]);
      setMachines(mList);
      setTemplates(tList);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Makineler yüklenemedi.');
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openNewCustom() {
    setEditing(null);
    setCode('');
    setName('');
    setType('CNC');
    setInitialState('Idle');
    setDefaultCycleTimeSec(30);
    setSetupTimeSec(300);
    setCapacity(1);
    setRequiredOperators(1);
    setMinOperatorSkillLevel(2);
    setEnergyConsumptionKw(15);
    setHourlyCost(450);
    setMtbfHours(150);
    setMttrMinutes(45);
    setScrapRatePercent(1.0);
    setMaintenancePeriodHours(250);
    setProductCycleTimes([]);
    setAlternativeMachineIds([]);
    setError(null);
    setShowForm(true);
  }

  function openFromTemplate(tpl: MachineTemplateDto) {
    setEditing(null);
    const count = machines.filter((m) => m.type === tpl.type).length + 1;
    setCode(`${tpl.templateKey}-${String(count).padStart(2, '0')}`);
    setName(tpl.name);
    setType(tpl.type);
    setInitialState('Idle');
    setDefaultCycleTimeSec(tpl.defaultCycleTimeSec);
    setSetupTimeSec(tpl.setupTimeSec);
    setCapacity(tpl.capacity);
    setRequiredOperators(tpl.requiredOperators);
    setMinOperatorSkillLevel(tpl.minOperatorSkillLevel);
    setEnergyConsumptionKw(tpl.energyConsumptionKw);
    setHourlyCost(tpl.hourlyCost);
    setMtbfHours(tpl.mtbfHours);
    setMttrMinutes(tpl.mttrMinutes);
    setScrapRatePercent(tpl.scrapRatePercent);
    setMaintenancePeriodHours(tpl.maintenancePeriodHours);
    setProductCycleTimes([]);
    setAlternativeMachineIds([]);
    setShowTemplates(false);
    setShowForm(true);
  }

  function openEdit(m: MachineDto) {
    setEditing(m);
    setCode(m.code);
    setName(m.name);
    setType(m.type);
    setInitialState(m.initialState);
    setDefaultCycleTimeSec(m.defaultCycleTimeSec);
    setSetupTimeSec(m.setupTimeSec);
    setCapacity(m.capacity);
    setRequiredOperators(m.requiredOperators);
    setMinOperatorSkillLevel(m.minOperatorSkillLevel);
    setEnergyConsumptionKw(m.energyConsumptionKw);
    setHourlyCost(m.hourlyCost);
    setMtbfHours(m.mtbfHours);
    setMttrMinutes(m.mttrMinutes);
    setScrapRatePercent(m.scrapRatePercent);
    setMaintenancePeriodHours(m.maintenancePeriodHours);
    setProductCycleTimes(m.productCycleTimes);
    setAlternativeMachineIds(m.alternativeMachineIds);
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
      type,
      initialState,
      defaultCycleTimeSec,
      productCycleTimes,
      setupTimeSec,
      capacity,
      requiredOperators,
      minOperatorSkillLevel,
      energyConsumptionKw,
      hourlyCost,
      mtbfHours,
      mttrMinutes,
      scrapRatePercent,
      maintenancePeriodHours,
      alternativeMachineIds,
    };

    try {
      if (editing) {
        await api.machines.update(editing.id, payload);
      } else {
        await api.machines.create(payload);
      }
      setShowForm(false);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Makine kaydedilemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.machines.delete(id);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Makine silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Makine Kütüphanesi</h1>
          <p className="mt-1 text-sm text-slate-400">
            Hazır makine şablonlarından ekleyin veya özel üretim makineleri tanımlayın.
          </p>
        </div>
        {canEdit && (
          <div className="flex gap-2">
            <button
              onClick={() => setShowTemplates(!showTemplates)}
              className="inline-flex items-center gap-2 rounded-lg border border-slate-700 bg-slate-800 px-3.5 py-2 text-sm text-slate-200 hover:bg-slate-700"
            >
              <BookOpen className="h-4 w-4 text-cyan-400" />
              Hazır Kütüphane ({templates.length})
            </button>
            <button
              onClick={openNewCustom}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Plus className="h-4 w-4" />
              Özel Makine
            </button>
          </div>
        )}
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-sm text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Template Library Drawer */}
      {showTemplates && (
        <div className="rounded-xl border border-cyan-500/30 bg-slate-900/95 p-5 space-y-3">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold uppercase tracking-wider text-cyan-300">
              Hazır Endüstriyel Makine Şablonları
            </h2>
            <button
              onClick={() => setShowTemplates(false)}
              className="rounded p-1 text-slate-400 hover:bg-slate-800"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-4">
            {templates.map((tpl) => (
              <div
                key={tpl.templateKey}
                className="flex flex-col justify-between rounded-lg border border-slate-800 bg-slate-950/80 p-3.5 text-xs"
              >
                <div>
                  <div className="font-mono text-[11px] text-cyan-400">{tpl.templateKey}</div>
                  <div className="mt-0.5 font-semibold text-slate-100">{tpl.name}</div>
                  <div className="mt-2 space-y-0.5 text-slate-400">
                    <div>Çevrim: {tpl.defaultCycleTimeSec}s • Setup: {tpl.setupTimeSec}s</div>
                    <div>MTBF: {tpl.mtbfHours}s • Enerji: {tpl.energyConsumptionKw} kW</div>
                    <div>Maliyet: {tpl.hourlyCost} ₺/saat</div>
                  </div>
                </div>
                <button
                  onClick={() => openFromTemplate(tpl)}
                  className="mt-3 w-full rounded bg-cyan-600/20 py-1.5 font-medium text-cyan-300 ring-1 ring-cyan-500/30 hover:bg-cyan-600/30"
                >
                  Şablondan Ekle
                </button>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Create / Edit Machine Form */}
      {showForm && (
        <form
          onSubmit={handleSave}
          className="rounded-xl border border-slate-800 bg-slate-900/95 p-6 space-y-5"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-100">
              {editing ? `Makine Düzenle: ${editing.code}` : 'Yeni Makine Tanımla'}
            </h2>
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded p-1 text-slate-400 hover:bg-slate-800"
            >
              <X className="h-4 w-4" />
            </button>
          </div>

          <div className="grid grid-cols-1 gap-4 md:grid-cols-4 text-xs">
            <div>
              <label className="mb-1 block text-slate-400">Makine Kodu</label>
              <input
                type="text"
                required
                value={code}
                onChange={(e) => setCode(e.target.value.toUpperCase())}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 font-mono text-slate-100"
              />
            </div>
            <div className="md:col-span-2">
              <label className="mb-1 block text-slate-400">Makine Adı</label>
              <input
                type="text"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Tip</label>
              <select
                value={type}
                onChange={(e) => setType(e.target.value as MachineType)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              >
                {MACHINE_TYPES.map((mt) => (
                  <option key={mt.value} value={mt.value}>
                    {mt.label}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="mb-1 block text-slate-400">Başlangıç Durumu</label>
              <select
                value={initialState}
                onChange={(e) => setInitialState(e.target.value as MachineState)}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              >
                {MACHINE_STATES.map((s) => (
                  <option key={s.value} value={s.value}>
                    {s.label}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Çevrim Süresi (sn)</label>
              <input
                type="number"
                min={0.1}
                step={0.1}
                required
                value={defaultCycleTimeSec}
                onChange={(e) => setDefaultCycleTimeSec(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Setup Süresi (sn)</label>
              <input
                type="number"
                min={0}
                required
                value={setupTimeSec}
                onChange={(e) => setSetupTimeSec(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Kapasite (Parça/Çevrim)</label>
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
              <label className="mb-1 block text-slate-400">Min. Yetkinlik (1-5)</label>
              <input
                type="number"
                min={1}
                max={5}
                required
                value={minOperatorSkillLevel}
                onChange={(e) => setMinOperatorSkillLevel(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Enerji Tüketimi (kW)</label>
              <input
                type="number"
                min={0}
                step={0.1}
                required
                value={energyConsumptionKw}
                onChange={(e) => setEnergyConsumptionKw(Number(e.target.value))}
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
              <label className="mb-1 block text-slate-400">MTBF (Saat)</label>
              <input
                type="number"
                min={1}
                step={0.5}
                required
                value={mtbfHours}
                onChange={(e) => setMtbfHours(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">MTTR (Dakika)</label>
              <input
                type="number"
                min={0}
                required
                value={mttrMinutes}
                onChange={(e) => setMttrMinutes(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Fire Oranı (%)</label>
              <input
                type="number"
                min={0}
                max={100}
                step={0.1}
                required
                value={scrapRatePercent}
                onChange={(e) => setScrapRatePercent(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-slate-400">Bakım Periyodu (Saat)</label>
              <input
                type="number"
                min={0}
                required
                value={maintenancePeriodHours}
                onChange={(e) => setMaintenancePeriodHours(Number(e.target.value))}
                className="w-full rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"
              />
            </div>
          </div>

          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded-lg border border-slate-700 px-4 py-2 text-xs text-slate-300 hover:bg-slate-800"
            >
              İptal
            </button>
            <button
              type="submit"
              className="rounded-lg bg-cyan-600 px-4 py-2 text-xs font-medium text-white hover:bg-cyan-500"
            >
              Kaydet
            </button>
          </div>
        </form>
      )}

      {/* Machines Table */}
      <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-800 bg-slate-900 text-xs uppercase text-slate-400">
            <tr>
              <th className="px-4 py-3">Kod / Ad</th>
              <th className="px-4 py-3">Tip</th>
              <th className="px-4 py-3">Çevrim / Setup</th>
              <th className="px-4 py-3">MTBF / MTTR</th>
              <th className="px-4 py-3">Enerji & Maliyet</th>
              <th className="px-4 py-3">Fire</th>
              {canEdit && <th className="px-4 py-3 text-right">İşlem</th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-800 text-xs">
            {machines.map((m) => (
              <tr key={m.id} className="hover:bg-slate-800/40">
                <td className="px-4 py-3">
                  <div className="flex items-center gap-2.5">
                    <Cpu className="h-4 w-4 text-cyan-400" />
                    <div>
                      <div className="font-mono font-semibold text-cyan-300">{m.code}</div>
                      <div className="text-slate-200">{m.name}</div>
                    </div>
                  </div>
                </td>
                <td className="px-4 py-3 text-slate-300">
                  {MACHINE_TYPES.find((t) => t.value === m.type)?.label ?? m.type}
                </td>
                <td className="px-4 py-3 font-mono text-slate-300">
                  {m.defaultCycleTimeSec}s / {m.setupTimeSec}s
                </td>
                <td className="px-4 py-3 text-slate-300">
                  <span className="inline-flex items-center gap-1">
                    <Wrench className="h-3 w-3 text-amber-400" />
                    {m.mtbfHours}sa / {m.mttrMinutes}dk
                  </span>
                </td>
                <td className="px-4 py-3 text-slate-300">
                  <span className="inline-flex items-center gap-1">
                    <Zap className="h-3 w-3 text-yellow-400" />
                    {m.energyConsumptionKw} kW • {m.hourlyCost} ₺/sa
                  </span>
                </td>
                <td className="px-4 py-3 font-mono text-slate-300">%{m.scrapRatePercent}</td>
                {canEdit && (
                  <td className="px-4 py-3 text-right">
                    <button
                      onClick={() => openEdit(m)}
                      className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
                    >
                      <Edit3 className="h-4 w-4" />
                    </button>
                    <button
                      onClick={() => handleDelete(m.id)}
                      className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
