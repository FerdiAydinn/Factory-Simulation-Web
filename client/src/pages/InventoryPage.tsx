import { FormEvent, useCallback, useEffect, useState } from 'react';
import {
  Boxes,
  Plus,
  Trash2,
  AlertTriangle,
  AlertCircle,
  ArrowUpDown,
  Warehouse,
  Package,
  X,
} from 'lucide-react';
import {
  api,
  ApiError,
  MaterialDto,
  MaterialType,
  StockItemDto,
  StockMovementDto,
  StockMovementType,
  WarehouseDto,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

const MATERIAL_TYPES: { value: MaterialType; label: string }[] = [
  { value: 'RawMaterial', label: 'Hammadde' },
  { value: 'SemiFinished', label: 'Yarı Mamul' },
  { value: 'FinishedGood', label: 'Mamul' },
  { value: 'Auxiliary', label: 'Yardımcı Malzeme' },
  { value: 'Consumable', label: 'Sarf Malzemesi' },
  { value: 'SparePart', label: 'Yedek Parça' },
];

const MOVEMENT_TYPES: { value: StockMovementType; label: string }[] = [
  { value: 'Inbound', label: 'Malzeme Girişi (+)' },
  { value: 'Outbound', label: 'Malzeme Çıkışı (-)' },
  { value: 'ProductionConsumption', label: 'Üretim Tüketimi (-)' },
  { value: 'ProductionOutput', label: 'Üretim Girişi (+)' },
  { value: 'Adjustment', label: 'Sayım Düzeltme (+)' },
];

export function InventoryPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEditMaster = user?.role === 'Admin' || user?.role === 'Engineer';
  const canMoveStock = canEditMaster || user?.role === 'Operator';

  const [tab, setTab] = useState<'stocks' | 'materials' | 'warehouses' | 'movements'>('stocks');
  const [stocks, setStocks] = useState<StockItemDto[]>([]);
  const [materials, setMaterials] = useState<MaterialDto[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseDto[]>([]);
  const [movements, setMovements] = useState<StockMovementDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  // Movement modal
  const [showMoveForm, setShowMoveForm] = useState(false);
  const [movWhId, setMovWhId] = useState('');
  const [movMatId, setMovMatId] = useState('');
  const [movType, setMovType] = useState<StockMovementType>('Inbound');
  const [movQty, setMovQty] = useState(100);
  const [movLot, setMovLot] = useState('LOT-GENEL');
  const [movRef, setMovRef] = useState('');

  // Material form
  const [showMatForm, setShowMatForm] = useState(false);
  const [matCode, setMatCode] = useState('');
  const [matName, setMatName] = useState('');
  const [matType, setMatType] = useState<MaterialType>('RawMaterial');
  const [matUnit, setMatUnit] = useState('Adet');
  const [matMin, setMatMin] = useState(50);
  const [matSafety, setMatSafety] = useState(20);
  const [matLead, setMatLead] = useState(24);
  const [matCost, setMatCost] = useState(100);

  // Warehouse form
  const [showWhForm, setShowWhForm] = useState(false);
  const [whCode, setWhCode] = useState('');
  const [whName, setWhName] = useState('');
  const [whLoc, setWhLoc] = useState('');
  const [whCap, setWhCap] = useState(10000);

  const loadAll = useCallback(async () => {
    try {
      const [s, m, w, mv] = await Promise.all([
        api.inventory.listStocks(),
        api.inventory.listMaterials(),
        api.inventory.listWarehouses(selectedFactoryId ?? undefined),
        api.inventory.listMovements(),
      ]);
      setStocks(s);
      setMaterials(m);
      setWarehouses(w);
      setMovements(mv);
      if (!movWhId && w.length > 0) setMovWhId(w[0].id);
      if (!movMatId && m.length > 0) setMovMatId(m[0].id);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Stok verileri yüklenemedi.');
    }
  }, [selectedFactoryId, movWhId, movMatId]);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  async function handleRecordMovement(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.inventory.recordMovement({
        warehouseId: movWhId,
        materialId: movMatId,
        type: movType,
        quantity: movQty,
        lotNumber: movLot,
        referenceNo: movRef || undefined,
      });
      setShowMoveForm(false);
      await loadAll();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Stok hareketi kaydedilemedi.');
    }
  }

  async function handleCreateMaterial(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.inventory.createMaterial({
        code: matCode,
        name: matName,
        type: matType,
        unit: matUnit,
        minimumStock: matMin,
        safetyStock: matSafety,
        leadTimeHours: matLead,
        unitCost: matCost,
      });
      setShowMatForm(false);
      setMatCode('');
      setMatName('');
      await loadAll();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Malzeme kaydedilemedi.');
    }
  }

  async function handleCreateWarehouse(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.inventory.createWarehouse({
        factoryId: selectedFactoryId ?? undefined,
        code: whCode,
        name: whName,
        location: whLoc,
        capacity: whCap,
        isActive: true,
      });
      setShowWhForm(false);
      setWhCode('');
      setWhName('');
      await loadAll();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Depo kaydedilemedi.');
    }
  }

  async function handleDeleteMaterial(id: string) {
    setError(null);
    try {
      await api.inventory.deleteMaterial(id);
      await loadAll();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Malzeme silinemedi.');
    }
  }

  async function handleDeleteWarehouse(id: string) {
    setError(null);
    try {
      await api.inventory.deleteWarehouse(id);
      await loadAll();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Depo silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Stok ve Malzeme Yönetimi</h1>
          <p className="mt-1 text-sm text-slate-400">
            Hammadde, yarı mamul, mamul, yedek parça kartları, depolar, lotlar ve stok hareketleri.
          </p>
        </div>
        <div className="flex gap-2">
          {canMoveStock && (
            <button
              onClick={() => setShowMoveForm(!showMoveForm)}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <ArrowUpDown className="h-4 w-4" />
              Stok Hareketi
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

      {showMoveForm && (
        <form
          onSubmit={handleRecordMovement}
          className="rounded-xl border border-cyan-500/30 bg-slate-900/95 p-5 space-y-4 text-xs"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold text-cyan-300">Yeni Stok Hareketi</h2>
            <button type="button" onClick={() => setShowMoveForm(false)} className="text-slate-400">
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-6">
            <select
              required
              value={movWhId}
              onChange={(e) => setMovWhId(e.target.value)}
              className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100"
            >
              {warehouses.map((w) => (
                <option key={w.id} value={w.id}>{w.code} — {w.name}</option>
              ))}
            </select>
            <select
              required
              value={movMatId}
              onChange={(e) => setMovMatId(e.target.value)}
              className="md:col-span-2 rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100"
            >
              {materials.map((m) => (
                <option key={m.id} value={m.id}>{m.code} — {m.name}</option>
              ))}
            </select>
            <select
              value={movType}
              onChange={(e) => setMovType(e.target.value as StockMovementType)}
              className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100"
            >
              {MOVEMENT_TYPES.map((t) => (
                <option key={t.value} value={t.value}>{t.label}</option>
              ))}
            </select>
            <input
              type="number"
              min={0.01}
              step={0.01}
              required
              value={movQty}
              onChange={(e) => setMovQty(Number(e.target.value))}
              placeholder="Miktar"
              className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100"
            />
            <input
              type="text"
              value={movLot}
              onChange={(e) => setMovLot(e.target.value.toUpperCase())}
              placeholder="Lot No"
              className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 font-mono text-slate-100"
            />
          </div>
          <div className="flex justify-end gap-2">
            <input
              type="text"
              value={movRef}
              onChange={(e) => setMovRef(e.target.value)}
              placeholder="İrsaliye / İş Emri Ref."
              className="rounded border border-slate-700 bg-slate-950 px-3 py-1.5 text-slate-100"
            />
            <button type="submit" className="rounded bg-cyan-600 px-4 py-1.5 font-medium text-white hover:bg-cyan-500">
              Uygula
            </button>
          </div>
        </form>
      )}

      {/* Tabs */}
      <div className="flex gap-2 border-b border-slate-800 pb-2 text-sm">
        <button
          onClick={() => setTab('stocks')}
          className={`inline-flex items-center gap-1.5 rounded-md px-3.5 py-2 font-medium ${
            tab === 'stocks' ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30' : 'text-slate-400 hover:text-slate-200'
          }`}
        >
          <Boxes className="h-4 w-4" />
          Stok Durumu ({stocks.length})
        </button>
        <button
          onClick={() => setTab('materials')}
          className={`inline-flex items-center gap-1.5 rounded-md px-3.5 py-2 font-medium ${
            tab === 'materials' ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30' : 'text-slate-400 hover:text-slate-200'
          }`}
        >
          <Package className="h-4 w-4" />
          Malzeme Kartları ({materials.length})
        </button>
        <button
          onClick={() => setTab('warehouses')}
          className={`inline-flex items-center gap-1.5 rounded-md px-3.5 py-2 font-medium ${
            tab === 'warehouses' ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30' : 'text-slate-400 hover:text-slate-200'
          }`}
        >
          <Warehouse className="h-4 w-4" />
          Depolar ({warehouses.length})
        </button>
        <button
          onClick={() => setTab('movements')}
          className={`inline-flex items-center gap-1.5 rounded-md px-3.5 py-2 font-medium ${
            tab === 'movements' ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30' : 'text-slate-400 hover:text-slate-200'
          }`}
        >
          <ArrowUpDown className="h-4 w-4" />
          Stok Hareketleri ({movements.length})
        </button>
      </div>

      {tab === 'stocks' && (
        <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
              <tr>
                <th className="px-4 py-3">Depo</th>
                <th className="px-4 py-3">Malzeme</th>
                <th className="px-4 py-3">Tip</th>
                <th className="px-4 py-3">Lot</th>
                <th className="px-4 py-3">Miktar</th>
                <th className="px-4 py-3">Min / Emniyet</th>
                <th className="px-4 py-3">Durum</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800">
              {stocks.map((s) => (
                <tr key={s.id} className="hover:bg-slate-800/40">
                  <td className="px-4 py-3 font-mono text-slate-300">{s.warehouseCode}</td>
                  <td className="px-4 py-3">
                    <div className="font-mono text-cyan-300">{s.materialCode}</div>
                    <div className="text-slate-200">{s.materialName}</div>
                  </td>
                  <td className="px-4 py-3 text-slate-400">
                    {MATERIAL_TYPES.find((t) => t.value === s.materialType)?.label}
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-400">{s.lotNumber}</td>
                  <td className="px-4 py-3 font-mono font-semibold text-slate-100">
                    {s.quantity} {s.unit}
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-400">
                    {s.minimumStock} / {s.safetyStock}
                  </td>
                  <td className="px-4 py-3">
                    {s.isBelowSafety ? (
                      <span className="inline-flex items-center gap-1 rounded bg-red-500/15 px-2 py-0.5 text-red-300">
                        <AlertTriangle className="h-3 w-3" /> Kritik (Emniyet Altı)
                      </span>
                    ) : s.isBelowMinimum ? (
                      <span className="inline-flex items-center gap-1 rounded bg-amber-500/15 px-2 py-0.5 text-amber-300">
                        <AlertTriangle className="h-3 w-3" /> Düşük Stok
                      </span>
                    ) : (
                      <span className="rounded bg-emerald-500/15 px-2 py-0.5 text-emerald-300">Yeterli</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'materials' && (
        <div className="space-y-4">
          {canEditMaster && (
            <div className="flex justify-end">
              <button
                onClick={() => setShowMatForm(!showMatForm)}
                className="inline-flex items-center gap-1.5 rounded-lg bg-cyan-600 px-3.5 py-2 text-xs font-medium text-white hover:bg-cyan-500"
              >
                <Plus className="h-4 w-4" /> Yeni Malzeme Kartı
              </button>
            </div>
          )}

          {showMatForm && (
            <form onSubmit={handleCreateMaterial} className="grid grid-cols-1 gap-3 rounded-xl border border-slate-800 bg-slate-900 p-4 text-xs md:grid-cols-4">
              <input required placeholder="Kod (HM-01)" value={matCode} onChange={(e) => setMatCode(e.target.value.toUpperCase())} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 font-mono text-slate-100" />
              <input required placeholder="Malzeme Adı" value={matName} onChange={(e) => setMatName(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <select value={matType} onChange={(e) => setMatType(e.target.value as MaterialType)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
                {MATERIAL_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
              </select>
              <input required placeholder="Birim (kg, Adet)" value={matUnit} onChange={(e) => setMatUnit(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <input type="number" min={0} placeholder="Min Stok" value={matMin} onChange={(e) => setMatMin(Number(e.target.value))} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <input type="number" min={0} placeholder="Emniyet Stok" value={matSafety} onChange={(e) => setMatSafety(Number(e.target.value))} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <input type="number" min={0} placeholder="Tedarik (saat)" value={matLead} onChange={(e) => setMatLead(Number(e.target.value))} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <div className="flex gap-2">
                <input type="number" min={0} step={0.1} placeholder="Birim Maliyet" value={matCost} onChange={(e) => setMatCost(Number(e.target.value))} className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
                <button type="submit" className="rounded bg-emerald-600 px-3 py-2 font-medium text-white">Ekle</button>
              </div>
            </form>
          )}

          <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
                <tr>
                  <th className="px-4 py-3">Kod / Ad</th>
                  <th className="px-4 py-3">Tip</th>
                  <th className="px-4 py-3">Birim</th>
                  <th className="px-4 py-3">Tedarik Süresi</th>
                  <th className="px-4 py-3">Birim Maliyet</th>
                  {canEditMaster && <th className="px-4 py-3 text-right">İşlem</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800">
                {materials.map((m) => (
                  <tr key={m.id} className="hover:bg-slate-800/40">
                    <td className="px-4 py-3">
                      <span className="font-mono text-cyan-300">{m.code}</span> — <span className="text-slate-100">{m.name}</span>
                    </td>
                    <td className="px-4 py-3 text-slate-300">{MATERIAL_TYPES.find((t) => t.value === m.type)?.label}</td>
                    <td className="px-4 py-3 text-slate-300">{m.unit}</td>
                    <td className="px-4 py-3 font-mono text-slate-300">{m.leadTimeHours} saat</td>
                    <td className="px-4 py-3 font-mono text-slate-300">{m.unitCost} ₺</td>
                    {canEditMaster && (
                      <td className="px-4 py-3 text-right">
                        <button onClick={() => handleDeleteMaterial(m.id)} className="rounded p-1 text-slate-400 hover:bg-red-500/10 hover:text-red-400">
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
      )}

      {tab === 'warehouses' && (
        <div className="space-y-4">
          {canEditMaster && (
            <div className="flex justify-end">
              <button
                onClick={() => setShowWhForm(!showWhForm)}
                className="inline-flex items-center gap-1.5 rounded-lg bg-cyan-600 px-3.5 py-2 text-xs font-medium text-white hover:bg-cyan-500"
              >
                <Plus className="h-4 w-4" /> Yeni Depo
              </button>
            </div>
          )}

          {showWhForm && (
            <form onSubmit={handleCreateWarehouse} className="grid grid-cols-1 gap-3 rounded-xl border border-slate-800 bg-slate-900 p-4 text-xs md:grid-cols-5">
              <input required placeholder="Depo Kodu" value={whCode} onChange={(e) => setWhCode(e.target.value.toUpperCase())} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 font-mono text-slate-100" />
              <input required placeholder="Depo Adı" value={whName} onChange={(e) => setWhName(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <input placeholder="Konum (Hol B)" value={whLoc} onChange={(e) => setWhLoc(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <input type="number" min={1} placeholder="Kapasite" value={whCap} onChange={(e) => setWhCap(Number(e.target.value))} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
              <button type="submit" className="rounded bg-emerald-600 px-3 py-2 font-medium text-white">Depo Ekle</button>
            </form>
          )}

          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
            {warehouses.map((w) => (
              <div key={w.id} className="flex items-center justify-between rounded-xl border border-slate-800 bg-slate-900/80 p-4 text-xs">
                <div>
                  <div className="font-mono text-cyan-300">{w.code}</div>
                  <div className="text-sm font-semibold text-slate-100">{w.name}</div>
                  <div className="mt-1 text-slate-400">{w.location || '-'} • Kapasite: {w.capacity}</div>
                </div>
                {canEditMaster && (
                  <button onClick={() => handleDeleteWarehouse(w.id)} className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400">
                    <Trash2 className="h-4 w-4" />
                  </button>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {tab === 'movements' && (
        <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
              <tr>
                <th className="px-4 py-3">Tarih</th>
                <th className="px-4 py-3">Depo</th>
                <th className="px-4 py-3">Malzeme</th>
                <th className="px-4 py-3">Hareket</th>
                <th className="px-4 py-3">Miktar</th>
                <th className="px-4 py-3">Lot / Ref</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800">
              {movements.map((mv) => (
                <tr key={mv.id} className="hover:bg-slate-800/40">
                  <td className="px-4 py-3 font-mono text-slate-400">
                    {new Date(mv.createdAtUtc).toLocaleString('tr-TR')}
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-300">{mv.warehouseCode}</td>
                  <td className="px-4 py-3">
                    <span className="font-mono text-cyan-300">{mv.materialCode}</span> — {mv.materialName}
                  </td>
                  <td className="px-4 py-3 text-slate-200">
                    {MOVEMENT_TYPES.find((t) => t.value === mv.type)?.label ?? mv.type}
                  </td>
                  <td className="px-4 py-3 font-mono font-semibold text-slate-100">{mv.quantity}</td>
                  <td className="px-4 py-3 font-mono text-slate-400">
                    {mv.lotNumber} {mv.referenceNo ? `• ${mv.referenceNo}` : ''}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
