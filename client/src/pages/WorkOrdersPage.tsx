import { FormEvent, useCallback, useEffect, useState } from 'react';
import { ClipboardList, Plus, Trash2, AlertCircle, X, Play, Pause, CheckCircle } from 'lucide-react';
import {
  api,
  ApiError,
  PriorityRule,
  ProductDto,
  WorkCenterDto,
  WorkOrderDto,
  WorkOrderStatus,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

const PRIORITY_RULES: { value: PriorityRule; label: string }[] = [
  { value: 'FIFO', label: 'FIFO (İlk Giren İlk Çıkar)' },
  { value: 'LIFO', label: 'LIFO (Son Giren İlk Çıkar)' },
  { value: 'EDD', label: 'EDD (En Yakın Termin)' },
  { value: 'SPT', label: 'SPT (En Kısa İşlem Süresi)' },
  { value: 'Manual', label: 'Manuel Öncelik' },
];

const STATUS_LABELS: Record<WorkOrderStatus, { label: string; cls: string }> = {
  Planned: { label: 'Planlandı', cls: 'bg-slate-700 text-slate-200' },
  Released: { label: 'Serbest', cls: 'bg-cyan-500/15 text-cyan-300' },
  InProgress: { label: 'Üretimde', cls: 'bg-emerald-500/15 text-emerald-300' },
  Paused: { label: 'Duraklatıldı', cls: 'bg-amber-500/15 text-amber-300' },
  Completed: { label: 'Tamamlandı', cls: 'bg-violet-500/15 text-violet-300' },
  Cancelled: { label: 'İptal', cls: 'bg-red-500/15 text-red-300' },
};

export function WorkOrdersPage() {
  const { user } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';
  const canOperate = canEdit || user?.role === 'Operator';

  const [orders, setOrders] = useState<WorkOrderDto[]>([]);
  const [selected, setSelected] = useState<WorkOrderDto | null>(null);
  const [products, setProducts] = useState<ProductDto[]>([]);
  const [workCenters, setWorkCenters] = useState<WorkCenterDto[]>([]);
  const [sortRule, setSortRule] = useState<PriorityRule>('EDD');
  const [error, setError] = useState<string | null>(null);

  const [showForm, setShowForm] = useState(false);
  const [orderNumber, setOrderNumber] = useState('');
  const [productId, setProductId] = useState('');
  const [quantity, setQuantity] = useState(50);
  const [priorityRule, setPriorityRule] = useState<PriorityRule>('EDD');
  const [manualPriority, setManualPriority] = useState(5);
  const [dueDate, setDueDate] = useState('2026-12-15');
  const [assignedWcId, setAssignedWcId] = useState('');

  const loadData = useCallback(async () => {
    try {
      const [woList, prdList, wcList] = await Promise.all([
        api.workOrders.list(selectedFactoryId ?? undefined, sortRule),
        api.products.list(selectedFactoryId ?? undefined),
        api.workCenters.list(selectedFactoryId ?? undefined),
      ]);
      setOrders(woList);
      setProducts(prdList);
      setWorkCenters(wcList);
      if (!productId && prdList.length > 0) setProductId(prdList[0].id);
      if (!assignedWcId && wcList.length > 0) setAssignedWcId(wcList[0].id);
      if (selected) {
        setSelected(woList.find((o) => o.id === selected.id) ?? woList[0] ?? null);
      } else if (woList.length > 0) {
        setSelected(woList[0]);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş emirleri yüklenemedi.');
    }
  }, [selectedFactoryId, sortRule, productId, assignedWcId, selected]);

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedFactoryId, sortRule]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      const created = await api.workOrders.create({
        factoryId: selectedFactoryId ?? undefined,
        orderNumber,
        productId,
        quantity,
        priorityRule,
        manualPriority,
        dueDateUtc: new Date(dueDate).toISOString(),
        assignedWorkCenterId: assignedWcId || undefined,
        status: 'Released',
      });
      setShowForm(false);
      setOrderNumber('');
      setSelected(created);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş emri oluşturulamadı.');
    }
  }

  async function handleStatus(id: string, status: WorkOrderStatus) {
    setError(null);
    try {
      await api.workOrders.changeStatus(id, status);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Durum güncellenemedi.');
    }
  }

  async function handleDelete(id: string) {
    setError(null);
    try {
      await api.workOrders.delete(id);
      if (selected?.id === id) setSelected(null);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'İş emri silinemedi.');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">İş Emirleri ve Çizelgeleme</h1>
          <p className="mt-1 text-sm text-slate-400">
            FIFO, LIFO, EDD, SPT ve manuel öncelik kurallarıyla iş emirlerini yönetin.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <select
            value={sortRule}
            onChange={(e) => setSortRule(e.target.value as PriorityRule)}
            className="rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-xs text-slate-200"
          >
            {PRIORITY_RULES.map((r) => (
              <option key={r.value} value={r.value}>Sıralama: {r.label}</option>
            ))}
          </select>
          {canEdit && (
            <button
              onClick={() => setShowForm(!showForm)}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Plus className="h-4 w-4" />
              Yeni İş Emri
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
            <h2 className="text-sm font-semibold text-slate-100">Yeni İş Emri</h2>
            <button type="button" onClick={() => setShowForm(false)} className="text-slate-400">
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-6">
            <input required placeholder="İş Emri No (IE-2026-004)" value={orderNumber} onChange={(e) => setOrderNumber(e.target.value.toUpperCase())} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 font-mono text-slate-100" />
            <select required value={productId} onChange={(e) => setProductId(e.target.value)} className="md:col-span-2 rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              {products.map((p) => (
                <option key={p.id} value={p.id}>{p.code} — {p.name}</option>
              ))}
            </select>
            <input type="number" min={1} required value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} placeholder="Miktar" className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
            <select value={priorityRule} onChange={(e) => setPriorityRule(e.target.value as PriorityRule)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100">
              {PRIORITY_RULES.map((r) => <option key={r.value} value={r.value}>{r.value}</option>)}
            </select>
            <input type="date" required value={dueDate} onChange={(e) => setDueDate(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-2 text-slate-100" />
          </div>
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-3">
              <select value={assignedWcId} onChange={(e) => setAssignedWcId(e.target.value)} className="rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100">
                <option value="">Varsayılan Hat</option>
                {workCenters.map((w) => <option key={w.id} value={w.id}>{w.code} — {w.name}</option>)}
              </select>
              <label className="flex items-center gap-1.5 text-slate-400">
                Manuel Öncelik:
                <input type="number" min={1} max={100} value={manualPriority} onChange={(e) => setManualPriority(Number(e.target.value))} className="w-16 rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100" />
              </label>
            </div>
            <button type="submit" className="rounded-lg bg-cyan-600 px-4 py-2 font-medium text-white hover:bg-cyan-500">Oluştur</button>
          </div>
        </form>
      )}

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <div className="lg:col-span-2 overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-slate-800 bg-slate-900 uppercase text-slate-400">
              <tr>
                <th className="px-4 py-3">İş Emri / Ürün</th>
                <th className="px-4 py-3">Miktar</th>
                <th className="px-4 py-3">Öncelik / Termin</th>
                <th className="px-4 py-3">Hedef Süre</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-4 py-3 text-right">İşlem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800">
              {orders.map((o) => (
                <tr
                  key={o.id}
                  onClick={() => setSelected(o)}
                  className={`cursor-pointer hover:bg-slate-800/40 ${selected?.id === o.id ? 'bg-slate-800/60' : ''}`}
                >
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-2">
                      <ClipboardList className="h-4 w-4 text-cyan-400" />
                      <div>
                        <div className="font-mono font-semibold text-cyan-300">{o.orderNumber}</div>
                        <div className="text-slate-200">{o.productCode} — {o.productName}</div>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-200">
                    {o.completedQuantity} / {o.quantity}
                  </td>
                  <td className="px-4 py-3 text-slate-300">
                    <span className="font-mono text-amber-300">{o.priorityRule}</span>
                    <div className="text-[11px] text-slate-400">
                      {new Date(o.dueDateUtc).toLocaleDateString('tr-TR')}
                    </div>
                  </td>
                  <td className="px-4 py-3 font-mono text-slate-300">{o.targetDurationMinutes} dk</td>
                  <td className="px-4 py-3">
                    <span className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${STATUS_LABELS[o.status].cls}`}>
                      {STATUS_LABELS[o.status].label}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-right" onClick={(e) => e.stopPropagation()}>
                    <div className="inline-flex items-center gap-1">
                      {canOperate && o.status !== 'InProgress' && o.status !== 'Completed' && (
                        <button onClick={() => handleStatus(o.id, 'InProgress')} title="Başlat" className="rounded p-1 text-emerald-400 hover:bg-emerald-500/10">
                          <Play className="h-3.5 w-3.5" />
                        </button>
                      )}
                      {canOperate && o.status === 'InProgress' && (
                        <>
                          <button onClick={() => handleStatus(o.id, 'Paused')} title="Duraklat" className="rounded p-1 text-amber-400 hover:bg-amber-500/10">
                            <Pause className="h-3.5 w-3.5" />
                          </button>
                          <button onClick={() => handleStatus(o.id, 'Completed')} title="Tamamla" className="rounded p-1 text-violet-400 hover:bg-violet-500/10">
                            <CheckCircle className="h-3.5 w-3.5" />
                          </button>
                        </>
                      )}
                      {canEdit && (
                        <button onClick={() => handleDelete(o.id)} className="rounded p-1 text-slate-400 hover:bg-red-500/10 hover:text-red-400">
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Material Requirements & Operation Logs */}
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4 text-xs">
          <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300">
            Malzeme Gereksinimi & Operasyonlar
          </h2>
          {!selected ? (
            <p className="text-slate-500">Detay için bir iş emri seçin.</p>
          ) : (
            <>
              <div className="rounded-lg border border-slate-800 bg-slate-950/60 p-3">
                <div className="font-mono text-cyan-300">{selected.orderNumber}</div>
                <div className="font-semibold text-slate-100">{selected.productName} ({selected.quantity} adet)</div>
                <div className="mt-1 text-slate-400">Hat: {selected.assignedWorkCenterCode || '-'}</div>
              </div>

              <div>
                <div className="mb-1.5 font-semibold text-slate-300">BOM Malzeme İhtiyacı</div>
                <div className="space-y-1.5">
                  {selected.materialRequirements.map((m) => (
                    <div key={m.materialId} className="flex justify-between rounded border border-slate-800 bg-slate-950 px-2.5 py-1.5">
                      <span className="text-slate-300">{m.materialCode} — {m.materialName}</span>
                      <span className="font-mono font-semibold text-cyan-300">{m.requiredQuantity} {m.unit}</span>
                    </div>
                  ))}
                </div>
              </div>

              <div>
                <div className="mb-1.5 font-semibold text-slate-300">Operasyon Adımları</div>
                <div className="space-y-1.5">
                  {selected.operationLogs.map((l) => (
                    <div key={l.stepNumber} className="rounded border border-slate-800 bg-slate-950 px-2.5 py-1.5">
                      <div className="font-medium text-slate-200">#{l.stepNumber} {l.operationName}</div>
                      <div className="text-[11px] text-slate-400">
                        {l.completedAtUtc ? 'Tamamlandı' : l.startedAtUtc ? 'Devam Ediyor' : 'Bekliyor'}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
