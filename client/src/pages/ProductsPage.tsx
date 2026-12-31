import { FormEvent, useCallback, useEffect, useState } from 'react';
import {
  Package,
  Plus,
  Trash2,
  Edit3,
  AlertCircle,
  X,
  ListTree,
  Route as RouteIcon,
  ArrowRight,
} from 'lucide-react';
import {
  api,
  ApiError,
  MachineDto,
  MaterialDto,
  ProductDto,
  WorkCenterDto,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

interface BomDraft {
  materialId: string;
  quantityPerUnit: number;
  scrapFactorPercent: number;
  notes?: string;
}

interface RouteDraft {
  stepNumber: number;
  operationName: string;
  workCenterId: string;
  preferredMachineId?: string;
  setupTimeSec: number;
  cycleTimeSec: number;
  requiredOperators: number;
  transportTimeToNextSec: number;
}

export function ProductsPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [products, setProducts] = useState<ProductDto[]>([]);
  const [selected, setSelected] = useState<ProductDto | null>(null);
  const [materials, setMaterials] = useState<MaterialDto[]>([]);
  const [workCenters, setWorkCenters] = useState<WorkCenterDto[]>([]);
  const [machines, setMachines] = useState<MachineDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<ProductDto | null>(null);

  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [category, setCategory] = useState('Mamul');
  const [unit, setUnit] = useState('Adet');
  const [sellingPrice, setSellingPrice] = useState(1000);
  const [description, setDescription] = useState('');
  const [bomItems, setBomItems] = useState<BomDraft[]>([]);
  const [routeSteps, setRouteSteps] = useState<RouteDraft[]>([]);

  const loadData = useCallback(async () => {
    try {
      const [prdList, matList, wcList, mList] = await Promise.all([
        api.products.list(selectedFactoryId ?? undefined),
        api.inventory.listMaterials(),
        api.workCenters.list(selectedFactoryId ?? undefined),
        api.machines.list(selectedFactoryId ?? undefined),
      ]);
      setProducts(prdList);
      setMaterials(matList);
      setWorkCenters(wcList);
      setMachines(mList);
      if (prdList.length > 0 && !selected) {
        setSelected(prdList[0]);
      } else if (selected) {
        setSelected(prdList.find((p) => p.id === selected.id) ?? prdList[0] ?? null);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürünler yüklenemedi.');
    }
  }, [selectedFactoryId, selected]);

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedFactoryId]);

  function openNew() {
    setEditing(null);
    setCode('');
    setName('');
    setCategory('Mamul');
    setUnit('Adet');
    setSellingPrice(1000);
    setDescription('');
    setBomItems(
      materials.length > 0
        ? [{ materialId: materials[0].id, quantityPerUnit: 1, scrapFactorPercent: 0 }]
        : []
    );
    setRouteSteps(
      workCenters.length > 0
        ? [
            {
              stepNumber: 10,
              operationName: 'Operasyon 1',
              workCenterId: workCenters[0].id,
              setupTimeSec: 180,
              cycleTimeSec: 30,
              requiredOperators: 1,
              transportTimeToNextSec: 5,
            },
          ]
        : []
    );
    setError(null);
    setShowForm(true);
  }

  function openEdit(p: ProductDto) {
    setEditing(p);
    setCode(p.code);
    setName(p.name);
    setCategory(p.category);
    setUnit(p.unit);
    setSellingPrice(p.sellingPrice);
    setDescription(p.description ?? '');
    setBomItems(
      p.bomItems.map((b) => ({
        materialId: b.materialId,
        quantityPerUnit: b.quantityPerUnit,
        scrapFactorPercent: b.scrapFactorPercent,
        notes: b.notes,
      }))
    );
    setRouteSteps(
      p.routeSteps.map((r) => ({
        stepNumber: r.stepNumber,
        operationName: r.operationName,
        workCenterId: r.workCenterId,
        preferredMachineId: r.preferredMachineId,
        setupTimeSec: r.setupTimeSec,
        cycleTimeSec: r.cycleTimeSec,
        requiredOperators: r.requiredOperators,
        transportTimeToNextSec: r.transportTimeToNextSec,
      }))
    );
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
      description,
      category,
      unit,
      sellingPrice,
      isActive: true,
      bomItems,
      routeSteps,
    };
    try {
      const saved = editing
        ? await api.products.update(editing.id, payload)
        : await api.products.create(payload);
      setShowForm(false);
      setSelected(saved);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürün kaydedilemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.products.delete(id);
      if (selected?.id === id) setSelected(null);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürün silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Ürün, BOM ve Operasyon Rotaları</h1>
          <p className="mt-1 text-sm text-slate-400">
            Üretilen ürünleri, malzeme reçetelerini (BOM) ve iş merkezi operasyon rotalarını yönetin.
          </p>
        </div>
        {canEdit && (
          <button
            onClick={openNew}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Plus className="h-4 w-4" />
            Yeni Ürün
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
        <form onSubmit={handleSave} className="rounded-xl border border-slate-800 bg-slate-900/95 p-6 space-y-5 text-xs">
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-100">
              {editing ? `Ürün Düzenle: ${editing.code}` : 'Yeni Ürün Kartı'}
            </h2>
            <button type="button" onClick={() => setShowForm(false)} className="text-slate-400">
              <X className="h-4 w-4" />
            </button>
          </div>

          <div className="grid grid-cols-1 gap-3 md:grid-cols-5">
            <input required placeholder="Ürün Kodu" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} className="rounded border border-slate-700 bg-slate-950 px-3 py-2 font-mono text-slate-100" />
            <input required placeholder="Ürün Adı" value={name} onChange={(e) => setName(e.target.value)} className="md:col-span-2 rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
            <input required placeholder="Kategori" value={category} onChange={(e) => setCategory(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
            <input type="number" min={0} placeholder="Satış Fiyatı (₺)" value={sellingPrice} onChange={(e) => setSellingPrice(Number(e.target.value))} className="rounded border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
          </div>

          {/* BOM Builder */}
          <div className="space-y-2 rounded-lg border border-slate-800 bg-slate-950/60 p-4">
            <div className="flex items-center justify-between">
              <span className="font-semibold text-cyan-300">Ürün Reçetesi (BOM)</span>
              <button
                type="button"
                onClick={() =>
                  materials.length > 0 &&
                  setBomItems([...bomItems, { materialId: materials[0].id, quantityPerUnit: 1, scrapFactorPercent: 0 }])
                }
                className="rounded bg-slate-800 px-2.5 py-1 text-cyan-300 hover:bg-slate-700"
              >
                + Malzeme Ekle
              </button>
            </div>
            {bomItems.map((b, idx) => (
              <div key={idx} className="grid grid-cols-1 gap-2 md:grid-cols-5">
                <select
                  value={b.materialId}
                  onChange={(e) => {
                    const next = [...bomItems];
                    next[idx].materialId = e.target.value;
                    setBomItems(next);
                  }}
                  className="md:col-span-2 rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                >
                  {materials.map((m) => (
                    <option key={m.id} value={m.id}>{m.code} — {m.name} ({m.unit})</option>
                  ))}
                </select>
                <input
                  type="number"
                  min={0.01}
                  step={0.01}
                  value={b.quantityPerUnit}
                  onChange={(e) => {
                    const next = [...bomItems];
                    next[idx].quantityPerUnit = Number(e.target.value);
                    setBomItems(next);
                  }}
                  placeholder="Miktar"
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                />
                <input
                  type="number"
                  min={0}
                  max={99}
                  step={0.5}
                  value={b.scrapFactorPercent}
                  onChange={(e) => {
                    const next = [...bomItems];
                    next[idx].scrapFactorPercent = Number(e.target.value);
                    setBomItems(next);
                  }}
                  placeholder="Fire %"
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                />
                <button
                  type="button"
                  onClick={() => setBomItems(bomItems.filter((_, i) => i !== idx))}
                  className="rounded border border-red-500/30 text-red-400 hover:bg-red-500/10"
                >
                  Kaldır
                </button>
              </div>
            ))}
          </div>

          {/* Route Builder */}
          <div className="space-y-2 rounded-lg border border-slate-800 bg-slate-950/60 p-4">
            <div className="flex items-center justify-between">
              <span className="font-semibold text-amber-300">Operasyon Rotası</span>
              <button
                type="button"
                onClick={() =>
                  workCenters.length > 0 &&
                  setRouteSteps([
                    ...routeSteps,
                    {
                      stepNumber: (routeSteps.length + 1) * 10,
                      operationName: `Operasyon ${routeSteps.length + 1}`,
                      workCenterId: workCenters[0].id,
                      setupTimeSec: 120,
                      cycleTimeSec: 30,
                      requiredOperators: 1,
                      transportTimeToNextSec: 5,
                    },
                  ])
                }
                className="rounded bg-slate-800 px-2.5 py-1 text-amber-300 hover:bg-slate-700"
              >
                + Adım Ekle
              </button>
            </div>
            {routeSteps.map((r, idx) => (
              <div key={idx} className="grid grid-cols-1 gap-2 md:grid-cols-7">
                <input
                  type="number"
                  value={r.stepNumber}
                  onChange={(e) => {
                    const next = [...routeSteps];
                    next[idx].stepNumber = Number(e.target.value);
                    setRouteSteps(next);
                  }}
                  placeholder="Adım"
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                />
                <input
                  required
                  value={r.operationName}
                  onChange={(e) => {
                    const next = [...routeSteps];
                    next[idx].operationName = e.target.value;
                    setRouteSteps(next);
                  }}
                  placeholder="Operasyon Adı"
                  className="md:col-span-2 rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                />
                <select
                  value={r.workCenterId}
                  onChange={(e) => {
                    const next = [...routeSteps];
                    next[idx].workCenterId = e.target.value;
                    setRouteSteps(next);
                  }}
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                >
                  {workCenters.map((wc) => (
                    <option key={wc.id} value={wc.id}>{wc.code}</option>
                  ))}
                </select>
                <select
                  value={r.preferredMachineId ?? ''}
                  onChange={(e) => {
                    const next = [...routeSteps];
                    next[idx].preferredMachineId = e.target.value || undefined;
                    setRouteSteps(next);
                  }}
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                >
                  <option value="">Otomatik Makine</option>
                  {machines.map((m) => (
                    <option key={m.id} value={m.id}>{m.code}</option>
                  ))}
                </select>
                <input
                  type="number"
                  min={1}
                  value={r.cycleTimeSec}
                  onChange={(e) => {
                    const next = [...routeSteps];
                    next[idx].cycleTimeSec = Number(e.target.value);
                    setRouteSteps(next);
                  }}
                  placeholder="Çevrim (sn)"
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-1.5 text-slate-100"
                />
                <button
                  type="button"
                  onClick={() => setRouteSteps(routeSteps.filter((_, i) => i !== idx))}
                  className="rounded border border-red-500/30 text-red-400 hover:bg-red-500/10"
                >
                  Sil
                </button>
              </div>
            ))}
          </div>

          <div className="flex justify-end gap-2">
            <button type="button" onClick={() => setShowForm(false)} className="rounded-lg border border-slate-700 px-4 py-2 text-slate-300">İptal</button>
            <button type="submit" className="rounded-lg bg-cyan-600 px-4 py-2 font-medium text-white hover:bg-cyan-500">Kaydet</button>
          </div>
        </form>
      )}

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        {/* Product List */}
        <div className="space-y-3">
          {products.map((p) => (
            <div
              key={p.id}
              onClick={() => setSelected(p)}
              className={`cursor-pointer rounded-xl border p-4 transition ${
                selected?.id === p.id
                  ? 'border-cyan-500/60 bg-slate-900 ring-1 ring-cyan-500/20'
                  : 'border-slate-800 bg-slate-900/60 hover:border-slate-700'
              }`}
            >
              <div className="flex items-start justify-between">
                <div className="flex items-start gap-2.5">
                  <Package className="mt-0.5 h-4 w-4 text-cyan-400" />
                  <div>
                    <div className="font-mono text-xs text-cyan-300">{p.code}</div>
                    <div className="font-semibold text-slate-100">{p.name}</div>
                    <div className="mt-1.5 flex gap-3 text-[11px] text-slate-400">
                      <span>BOM: {p.bomItems.length}</span>
                      <span>Rota: {p.routeSteps.length} adım</span>
                      <span>Çevrim: {p.totalCycleTimeSec}s</span>
                    </div>
                  </div>
                </div>
                {canEdit && (
                  <div className="flex gap-1" onClick={(e) => e.stopPropagation()}>
                    <button onClick={() => openEdit(p)} className="rounded p-1 text-slate-400 hover:bg-slate-800 hover:text-white">
                      <Edit3 className="h-3.5 w-3.5" />
                    </button>
                    <button onClick={() => handleDelete(p.id)} className="rounded p-1 text-slate-400 hover:bg-red-500/10 hover:text-red-400">
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  </div>
                )}
              </div>
            </div>
          ))}
        </div>

        {/* Selected Product BOM & Route Detail */}
        <div className="lg:col-span-2 space-y-5">
          {selected ? (
            <>
              <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5">
                <div className="flex flex-wrap items-center justify-between gap-4">
                  <div>
                    <span className="font-mono text-xs text-cyan-300">{selected.code}</span>
                    <h2 className="text-lg font-bold text-slate-100">{selected.name}</h2>
                  </div>
                  <div className="flex gap-4 text-xs">
                    <div className="rounded-lg bg-slate-950 px-3 py-2">
                      <div className="text-slate-400">Malzeme Maliyeti</div>
                      <div className="font-mono font-semibold text-emerald-300">{selected.estimatedMaterialCost} ₺</div>
                    </div>
                    <div className="rounded-lg bg-slate-950 px-3 py-2">
                      <div className="text-slate-400">Satış Fiyatı</div>
                      <div className="font-mono font-semibold text-slate-100">{selected.sellingPrice} ₺</div>
                    </div>
                    <div className="rounded-lg bg-slate-950 px-3 py-2">
                      <div className="text-slate-400">Toplam Çevrim</div>
                      <div className="font-mono font-semibold text-cyan-300">{selected.totalCycleTimeSec} sn</div>
                    </div>
                  </div>
                </div>
              </div>

              <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-3">
                <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-slate-300">
                  <ListTree className="h-4 w-4 text-cyan-400" />
                  Ürün Reçetesi (BOM)
                </div>
                <table className="w-full text-left text-xs">
                  <thead className="border-b border-slate-800 text-slate-400">
                    <tr>
                      <th className="py-2">Malzeme</th>
                      <th className="py-2">Birim Miktar</th>
                      <th className="py-2">Fire Payı</th>
                      <th className="py-2 text-right">Birim Maliyet</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800">
                    {selected.bomItems.map((b) => (
                      <tr key={b.id}>
                        <td className="py-2">
                          <span className="font-mono text-cyan-300">{b.materialCode}</span> — {b.materialName}
                        </td>
                        <td className="py-2 font-mono">{b.quantityPerUnit} {b.unit}</td>
                        <td className="py-2 font-mono">%{b.scrapFactorPercent}</td>
                        <td className="py-2 text-right font-mono">{b.unitCost} ₺</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-3">
                <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-slate-300">
                  <RouteIcon className="h-4 w-4 text-amber-400" />
                  Operasyon Rotası
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  {selected.routeSteps.map((step, i) => (
                    <div key={step.id} className="flex items-center gap-2">
                      <div className="rounded-lg border border-slate-700 bg-slate-950 p-3 text-xs">
                        <div className="font-mono text-[10px] text-amber-400">
                          ADIM {step.stepNumber} • {step.workCenterCode}
                        </div>
                        <div className="font-semibold text-slate-100">{step.operationName}</div>
                        <div className="mt-1 font-mono text-[11px] text-slate-400">
                          Çevrim: {step.cycleTimeSec}s • Setup: {step.setupTimeSec}s
                          {step.preferredMachineCode ? ` • ${step.preferredMachineCode}` : ''}
                        </div>
                      </div>
                      {i < selected.routeSteps.length - 1 && (
                        <ArrowRight className="h-4 w-4 text-slate-500" />
                      )}
                    </div>
                  ))}
                </div>
              </div>
            </>
          ) : (
            <div className="rounded-xl border border-dashed border-slate-800 p-10 text-center text-sm text-slate-400">
              Detayları görmek için soldan bir ürün seçin.
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
