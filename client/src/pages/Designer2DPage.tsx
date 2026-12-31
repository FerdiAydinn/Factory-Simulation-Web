import { useCallback, useEffect, useRef, useState } from 'react';
import { Stage, Layer, Rect, Text, Group, Arrow, Line } from 'react-konva';
import type Konva from 'konva';
import {
  Save,
  RotateCcw,
  ZoomIn,
  ZoomOut,
  MousePointer2,
  GitCommitHorizontal,
  Grid,
  Trash2,
  Lock,
  CheckCircle2,
  AlertCircle,
  RotateCw,
} from 'lucide-react';
import {
  api,
  ApiError,
  ConnectionDirection,
  FactoryLayoutDto,
  LayoutConnectionDto,
  LayoutNodeDto,
  LayoutObjectType,
} from '../api/client';
import { useAuthStore } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';
import { getPaletteDef, LAYOUT_PALETTE } from '../features/designer2d/layoutCatalog';

const GRID_STEP = 20;

export function Designer2DPage() {
  const { user, language } = useAuthStore();
  const { selectedFactoryId } = useFactoryStore();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [layoutMeta, setLayoutMeta] = useState<FactoryLayoutDto | null>(null);
  const [nodes, setNodes] = useState<LayoutNodeDto[]>([]);
  const [connections, setConnections] = useState<LayoutConnectionDto[]>([]);
  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(null);
  const [selectedConnId, setSelectedConnId] = useState<string | null>(null);

  const [mode, setMode] = useState<'select' | 'connect'>('select');
  const [connectSourceId, setConnectSourceId] = useState<string | null>(null);
  const [snapToGrid, setSnapToGrid] = useState(true);
  const [scale, setScale] = useState(1);
  const [stagePos, setStagePos] = useState({ x: 0, y: 0 });
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const containerRef = useRef<HTMLDivElement>(null);
  const stageRef = useRef<Konva.Stage>(null);
  const [stageSize, setStageSize] = useState({ width: 900, height: 600 });

  const isLocked = layoutMeta?.isVersionLocked ?? false;
  const readOnly = !canEdit || isLocked;

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;
    const obs = new ResizeObserver((entries) => {
      for (const entry of entries) {
        setStageSize({
          width: Math.max(300, entry.contentRect.width),
          height: Math.max(300, entry.contentRect.height),
        });
      }
    });
    obs.observe(el);
    return () => obs.disconnect();
  }, []);

  const loadLayout = useCallback(async () => {
    if (!selectedFactoryId) return;
    setFeedback(null);
    try {
      const data = await api.layout.get(selectedFactoryId);
      setLayoutMeta(data);
      setNodes(data.nodes);
      setConnections(data.connections);
      setSelectedNodeId(null);
      setSelectedConnId(null);
      setConnectSourceId(null);
      setDirty(false);
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : 'Yerleşim yüklenemedi.' });
    }
  }, [selectedFactoryId]);

  useEffect(() => {
    loadLayout();
  }, [loadLayout]);

  function snap(val: number): number {
    return snapToGrid ? Math.round(val / GRID_STEP) * GRID_STEP : Math.round(val);
  }

  function addNode(type: LayoutObjectType, x: number, y: number) {
    if (readOnly) return;
    const def = getPaletteDef(type);
    const nextIdx = nodes.filter((n) => n.type === type).length + 1;
    const code = `${def.prefix}-${String(nextIdx).padStart(2, '0')}`;
    const newNode: LayoutNodeDto = {
      id: crypto.randomUUID(),
      type,
      code,
      name: `${language === 'tr' ? def.labelTr : def.labelEn} ${nextIdx}`,
      x: snap(x - def.defaultWidth / 2),
      y: snap(y - def.defaultHeight / 2),
      width: def.defaultWidth,
      height: def.defaultHeight,
      rotationDeg: 0,
      colorHex: def.color,
    };
    setNodes((prev) => [...prev, newNode]);
    setSelectedNodeId(newNode.id);
    setSelectedConnId(null);
    setDirty(true);
  }

  function handleNodeClick(nodeId: string) {
    if (mode === 'connect' && !readOnly) {
      if (!connectSourceId) {
        setConnectSourceId(nodeId);
        return;
      }
      if (connectSourceId === nodeId) {
        setConnectSourceId(null);
        return;
      }
      const newConn: LayoutConnectionDto = {
        id: crypto.randomUUID(),
        sourceNodeId: connectSourceId,
        targetNodeId: nodeId,
        transportTimeSec: 5,
        capacity: 10,
        direction: 'Forward',
      };
      setConnections((prev) => [...prev, newConn]);
      setConnectSourceId(null);
      setSelectedConnId(newConn.id);
      setSelectedNodeId(null);
      setDirty(true);
      return;
    }

    setSelectedNodeId(nodeId);
    setSelectedConnId(null);
  }

  function updateSelectedNode(patch: Partial<LayoutNodeDto>) {
    if (!selectedNodeId || readOnly) return;
    setNodes((prev) => prev.map((n) => (n.id === selectedNodeId ? { ...n, ...patch } : n)));
    setDirty(true);
  }

  function updateSelectedConn(patch: Partial<LayoutConnectionDto>) {
    if (!selectedConnId || readOnly) return;
    setConnections((prev) => prev.map((c) => (c.id === selectedConnId ? { ...c, ...patch } : c)));
    setDirty(true);
  }

  function deleteSelected() {
    if (readOnly) return;
    if (selectedNodeId) {
      setNodes((prev) => prev.filter((n) => n.id !== selectedNodeId));
      setConnections((prev) =>
        prev.filter((c) => c.sourceNodeId !== selectedNodeId && c.targetNodeId !== selectedNodeId)
      );
      setSelectedNodeId(null);
      setDirty(true);
    } else if (selectedConnId) {
      setConnections((prev) => prev.filter((c) => c.id !== selectedConnId));
      setSelectedConnId(null);
      setDirty(true);
    }
  }

  async function handleSave() {
    if (!selectedFactoryId || readOnly) return;
    setSaving(true);
    setFeedback(null);
    try {
      const saved = await api.layout.save(selectedFactoryId, {
        factoryVersionId: layoutMeta?.factoryVersionId,
        gridSizeMeters: layoutMeta?.gridSizeMeters ?? 1.0,
        nodes,
        connections,
      });
      setLayoutMeta(saved);
      setNodes(saved.nodes);
      setConnections(saved.connections);
      setDirty(false);
      setFeedback({ type: 'ok', text: 'Fabrika yerleşimi kaydedildi.' });
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : 'Kayıt başarısız.' });
    } finally {
      setSaving(false);
    }
  }

  const selectedNode = nodes.find((n) => n.id === selectedNodeId) ?? null;
  const selectedConn = connections.find((c) => c.id === selectedConnId) ?? null;

  if (!selectedFactoryId) {
    return (
      <div className="rounded-xl border border-dashed border-slate-800 p-12 text-center text-sm text-slate-400">
        Lütfen üst çubuktan bir fabrika seçin veya Fabrikalar sayfasından yeni fabrika oluşturun.
      </div>
    );
  }

  // Grid lines for visible canvas area
  const gridLines: number[] = [];
  for (let i = 0; i <= 2000; i += GRID_STEP * 2) {
    gridLines.push(i);
  }

  return (
    <div className="flex h-[calc(100vh-7rem)] flex-col gap-3">
      {/* Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-900/90 px-4 py-2.5">
        <div className="flex items-center gap-2">
          <button
            onClick={() => {
              setMode('select');
              setConnectSourceId(null);
            }}
            className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium ${
              mode === 'select'
                ? 'bg-cyan-500/20 text-cyan-300 ring-1 ring-cyan-500/40'
                : 'text-slate-400 hover:bg-slate-800'
            }`}
          >
            <MousePointer2 className="h-3.5 w-3.5" />
            Seç / Taşı
          </button>

          <button
            disabled={readOnly}
            onClick={() => {
              setMode('connect');
              setConnectSourceId(null);
            }}
            className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium disabled:opacity-40 ${
              mode === 'connect'
                ? 'bg-amber-500/20 text-amber-300 ring-1 ring-amber-500/40'
                : 'text-slate-400 hover:bg-slate-800'
            }`}
          >
            <GitCommitHorizontal className="h-3.5 w-3.5" />
            {connectSourceId ? 'Hedef İstasyonu Tıkla...' : 'Bağlantı Çiz'}
          </button>

          <button
            onClick={() => setSnapToGrid(!snapToGrid)}
            className={`inline-flex items-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs ${
              snapToGrid ? 'bg-slate-800 text-cyan-300' : 'text-slate-400 hover:bg-slate-800'
            }`}
          >
            <Grid className="h-3.5 w-3.5" />
            Izgara
          </button>

          <div className="ml-2 flex items-center gap-1 border-l border-slate-800 pl-3">
            <button
              onClick={() => setScale((s) => Math.max(0.4, +(s - 0.1).toFixed(2)))}
              className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
              title="Uzaklaştır"
            >
              <ZoomOut className="h-4 w-4" />
            </button>
            <span className="w-12 text-center font-mono text-xs text-slate-300">
              {Math.round(scale * 100)}%
            </span>
            <button
              onClick={() => setScale((s) => Math.min(2.2, +(s + 0.1).toFixed(2)))}
              className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
              title="Yakınlaştır"
            >
              <ZoomIn className="h-4 w-4" />
            </button>
            <button
              onClick={() => {
                setScale(1);
                setStagePos({ x: 0, y: 0 });
              }}
              className="rounded px-2 py-1 text-[11px] text-slate-400 hover:bg-slate-800"
            >
              Sıfırla
            </button>
          </div>
        </div>

        <div className="flex items-center gap-2">
          {layoutMeta && (
            <span className="rounded bg-slate-800 px-2.5 py-1 font-mono text-xs text-slate-300">
              {layoutMeta.versionTag}
            </span>
          )}
          <button
            onClick={loadLayout}
            className="inline-flex items-center gap-1.5 rounded-lg border border-slate-700 px-3 py-1.5 text-xs text-slate-300 hover:bg-slate-800"
          >
            <RotateCcw className="h-3.5 w-3.5" />
            Yenile
          </button>
          <button
            disabled={readOnly || saving}
            onClick={handleSave}
            className="inline-flex items-center gap-1.5 rounded-lg bg-cyan-600 px-4 py-1.5 text-xs font-semibold text-white hover:bg-cyan-500 disabled:opacity-40"
          >
            <Save className="h-3.5 w-3.5" />
            {saving ? 'Kaydediliyor...' : dirty ? 'Kaydet *' : 'Kaydet'}
          </button>
        </div>
      </div>

      {isLocked && (
        <div className="flex items-center gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 px-4 py-2 text-xs text-amber-200">
          <Lock className="h-4 w-4 shrink-0" />
          <span>
            Bu versiyon ({layoutMeta?.versionTag}) kilitli olduğu için salt okunur moddadır. Düzenleme yapmak için Fabrikalar sayfasından yeni bir taslak versiyon oluşturun.
          </span>
        </div>
      )}

      {feedback && (
        <div
          className={`flex items-center gap-2 rounded-lg border px-4 py-2 text-xs ${
            feedback.type === 'ok'
              ? 'border-emerald-500/30 bg-emerald-500/10 text-emerald-200'
              : 'border-red-500/30 bg-red-500/10 text-red-200'
          }`}
        >
          {feedback.type === 'ok' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0" />
          ) : (
            <AlertCircle className="h-4 w-4 shrink-0" />
          )}
          <span>{feedback.text}</span>
        </div>
      )}

      {/* Main 3-Pane Workspace */}
      <div className="flex flex-1 gap-3 overflow-hidden">
        {/* Left Palette (11 Objects) */}
        <div className="w-56 shrink-0 overflow-y-auto rounded-xl border border-slate-800 bg-slate-900/90 p-3 space-y-1.5">
          <div className="mb-2 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
            Fabrika Nesneleri (11)
          </div>
          {LAYOUT_PALETTE.map((item) => (
            <div
              key={item.type}
              draggable={!readOnly}
              onDragStart={(e) => {
                e.dataTransfer.setData('application/dfs-node-type', item.type);
              }}
              onClick={() => addNode(item.type, 250, 220)}
              className={`flex items-center gap-2.5 rounded-lg border border-slate-800 bg-slate-950/70 px-2.5 py-2 text-xs transition ${
                readOnly
                  ? 'cursor-not-allowed opacity-50'
                  : 'cursor-grab hover:border-cyan-500/40 hover:bg-slate-800/70'
              }`}
            >
              <span
                className="h-3 w-3 shrink-0 rounded-sm"
                style={{ backgroundColor: item.color }}
              />
              <span className="flex-1 truncate text-slate-200">
                {language === 'tr' ? item.labelTr : item.labelEn}
              </span>
              <span className="font-mono text-[10px] text-slate-500">{item.prefix}</span>
            </div>
          ))}
        </div>

        {/* Center Konva Canvas */}
        <div
          ref={containerRef}
          onDragOver={(e) => e.preventDefault()}
          onDrop={(e) => {
            e.preventDefault();
            const type = e.dataTransfer.getData('application/dfs-node-type') as LayoutObjectType;
            if (!type || !containerRef.current) return;
            const rect = containerRef.current.getBoundingClientRect();
            const canvasX = (e.clientX - rect.left - stagePos.x) / scale;
            const canvasY = (e.clientY - rect.top - stagePos.y) / scale;
            addNode(type, canvasX, canvasY);
          }}
          className="relative flex-1 overflow-hidden rounded-xl border border-slate-800 bg-slate-950"
        >
          <Stage
            ref={stageRef}
            width={stageSize.width}
            height={stageSize.height}
            scaleX={scale}
            scaleY={scale}
            x={stagePos.x}
            y={stagePos.y}
            draggable={mode === 'select'}
            onDragEnd={(e) => {
              if (e.target === e.target.getStage()) {
                setStagePos({ x: e.target.x(), y: e.target.y() });
              }
            }}
            onWheel={(e) => {
              e.evt.preventDefault();
              const delta = e.evt.deltaY > 0 ? -0.08 : 0.08;
              setScale((s) => Math.min(2.2, Math.max(0.4, +(s + delta).toFixed(2))));
            }}
            onMouseDown={(e) => {
              if (e.target === e.target.getStage()) {
                setSelectedNodeId(null);
                setSelectedConnId(null);
              }
            }}
          >
            <Layer>
              {/* Grid */}
              {gridLines.map((pos) => (
                <Line
                  key={`v-${pos}`}
                  points={[pos, 0, pos, 1400]}
                  stroke="#1e293b"
                  strokeWidth={1}
                  listening={false}
                />
              ))}
              {gridLines.map((pos) => (
                <Line
                  key={`h-${pos}`}
                  points={[0, pos, 2000, pos]}
                  stroke="#1e293b"
                  strokeWidth={1}
                  listening={false}
                />
              ))}

              {/* Connections */}
              {connections.map((conn) => {
                const src = nodes.find((n) => n.id === conn.sourceNodeId);
                const dst = nodes.find((n) => n.id === conn.targetNodeId);
                if (!src || !dst) return null;

                const x1 = src.x + src.width / 2;
                const y1 = src.y + src.height / 2;
                const x2 = dst.x + dst.width / 2;
                const y2 = dst.y + dst.height / 2;
                const isSelected = conn.id === selectedConnId;
                const midX = (x1 + x2) / 2;
                const midY = (y1 + y2) / 2;

                return (
                  <Group
                    key={conn.id}
                    onClick={() => {
                      setSelectedConnId(conn.id);
                      setSelectedNodeId(null);
                    }}
                  >
                    <Arrow
                      points={[x1, y1, x2, y2]}
                      stroke={isSelected ? '#fbbf24' : '#38bdf8'}
                      fill={isSelected ? '#fbbf24' : '#38bdf8'}
                      strokeWidth={isSelected ? 3 : 2}
                      pointerLength={8}
                      pointerWidth={8}
                      pointerAtBeginning={conn.direction === 'Bidirectional'}
                      hitStrokeWidth={12}
                    />
                    <Rect
                      x={midX - 28}
                      y={midY - 10}
                      width={56}
                      height={20}
                      fill="#0f172a"
                      stroke={isSelected ? '#fbbf24' : '#334155'}
                      strokeWidth={1}
                      cornerRadius={4}
                    />
                    <Text
                      x={midX - 28}
                      y={midY - 5}
                      width={56}
                      align="center"
                      text={`${conn.transportTimeSec}s`}
                      fontSize={10}
                      fill="#e2e8f0"
                    />
                  </Group>
                );
              })}

              {/* Nodes */}
              {nodes.map((node) => {
                const def = getPaletteDef(node.type);
                const fill = node.colorHex || def.color;
                const isSelected = node.id === selectedNodeId;
                const isConnectSrc = node.id === connectSourceId;

                return (
                  <Group
                    key={node.id}
                    x={node.x + node.width / 2}
                    y={node.y + node.height / 2}
                    offsetX={node.width / 2}
                    offsetY={node.height / 2}
                    rotation={node.rotationDeg}
                    draggable={!readOnly && mode === 'select'}
                    onClick={() => handleNodeClick(node.id)}
                    onDragEnd={(e) => {
                      const newX = snap(e.target.x() - node.width / 2);
                      const newY = snap(e.target.y() - node.height / 2);
                      e.target.position({ x: newX + node.width / 2, y: newY + node.height / 2 });
                      setNodes((prev) =>
                        prev.map((n) => (n.id === node.id ? { ...n, x: newX, y: newY } : n))
                      );
                      setDirty(true);
                    }}
                  >
                    <Rect
                      width={node.width}
                      height={node.height}
                      fill={fill}
                      opacity={0.88}
                      cornerRadius={6}
                      stroke={
                        isConnectSrc
                          ? '#fbbf24'
                          : isSelected
                          ? '#22d3ee'
                          : '#0f172a'
                      }
                      strokeWidth={isSelected || isConnectSrc ? 3 : 1.5}
                    />
                    <Text
                      x={6}
                      y={6}
                      width={node.width - 12}
                      text={node.code}
                      fontSize={10}
                      fontStyle="bold"
                      fill="#ffffff"
                    />
                    <Text
                      x={6}
                      y={22}
                      width={node.width - 12}
                      height={node.height - 26}
                      text={node.name}
                      fontSize={11}
                      fill="#f8fafc"
                    />
                  </Group>
                );
              })}
            </Layer>
          </Stage>
        </div>

        {/* Right Inspector */}
        <div className="w-72 shrink-0 overflow-y-auto rounded-xl border border-slate-800 bg-slate-900/90 p-4 space-y-4">
          <div className="text-xs font-semibold uppercase tracking-wider text-slate-400">
            Özellikler
          </div>

          {selectedNode && (
            <div className="space-y-3 text-xs">
              <div>
                <label className="mb-1 block text-slate-400">Kod</label>
                <input
                  type="text"
                  disabled={readOnly}
                  value={selectedNode.code}
                  onChange={(e) => updateSelectedNode({ code: e.target.value.toUpperCase() })}
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 font-mono text-slate-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-slate-400">Ad</label>
                <input
                  type="text"
                  disabled={readOnly}
                  value={selectedNode.name}
                  onChange={(e) => updateSelectedNode({ name: e.target.value })}
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                />
              </div>
              <div className="grid grid-cols-2 gap-2">
                <div>
                  <label className="mb-1 block text-slate-400">X</label>
                  <input
                    type="number"
                    disabled={readOnly}
                    value={Math.round(selectedNode.x)}
                    onChange={(e) => updateSelectedNode({ x: Number(e.target.value) })}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
                  />
                </div>
                <div>
                  <label className="mb-1 block text-slate-400">Y</label>
                  <input
                    type="number"
                    disabled={readOnly}
                    value={Math.round(selectedNode.y)}
                    onChange={(e) => updateSelectedNode({ y: Number(e.target.value) })}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
                  />
                </div>
                <div>
                  <label className="mb-1 block text-slate-400">Genişlik</label>
                  <input
                    type="number"
                    min={20}
                    disabled={readOnly}
                    value={Math.round(selectedNode.width)}
                    onChange={(e) => updateSelectedNode({ width: Math.max(20, Number(e.target.value)) })}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
                  />
                </div>
                <div>
                  <label className="mb-1 block text-slate-400">Yükseklik</label>
                  <input
                    type="number"
                    min={20}
                    disabled={readOnly}
                    value={Math.round(selectedNode.height)}
                    onChange={(e) => updateSelectedNode({ height: Math.max(20, Number(e.target.value)) })}
                    className="w-full rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
                  />
                </div>
              </div>
              <div>
                <label className="mb-1 block text-slate-400">Yön (Derece)</label>
                <div className="flex gap-2">
                  <input
                    type="number"
                    disabled={readOnly}
                    value={selectedNode.rotationDeg}
                    onChange={(e) => updateSelectedNode({ rotationDeg: Number(e.target.value) })}
                    className="flex-1 rounded border border-slate-700 bg-slate-950 px-2 py-1 text-slate-100"
                  />
                  <button
                    type="button"
                    disabled={readOnly}
                    onClick={() =>
                      updateSelectedNode({ rotationDeg: (selectedNode.rotationDeg + 90) % 360 })
                    }
                    className="inline-flex items-center gap-1 rounded border border-slate-700 px-2 py-1 text-slate-300 hover:bg-slate-800"
                  >
                    <RotateCw className="h-3.5 w-3.5" />
                    90°
                  </button>
                </div>
              </div>
              {!readOnly && (
                <button
                  onClick={deleteSelected}
                  className="mt-2 flex w-full items-center justify-center gap-1.5 rounded-lg border border-red-500/30 bg-red-500/10 py-2 text-red-300 hover:bg-red-500/20"
                >
                  <Trash2 className="h-3.5 w-3.5" />
                  Nesneyi Sil
                </button>
              )}
            </div>
          )}

          {selectedConn && (
            <div className="space-y-3 text-xs">
              <div>
                <label className="mb-1 block text-slate-400">Taşıma Süresi (sn)</label>
                <input
                  type="number"
                  min={0}
                  step={0.5}
                  disabled={readOnly}
                  value={selectedConn.transportTimeSec}
                  onChange={(e) =>
                    updateSelectedConn({ transportTimeSec: Math.max(0, Number(e.target.value)) })
                  }
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-slate-400">Kapasite</label>
                <input
                  type="number"
                  min={1}
                  disabled={readOnly}
                  value={selectedConn.capacity}
                  onChange={(e) =>
                    updateSelectedConn({ capacity: Math.max(1, Number(e.target.value)) })
                  }
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-slate-400">Yön</label>
                <select
                  disabled={readOnly}
                  value={selectedConn.direction}
                  onChange={(e) =>
                    updateSelectedConn({ direction: e.target.value as ConnectionDirection })
                  }
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                >
                  <option value="Forward">Tek Yönlü (Giriş → Çıkış)</option>
                  <option value="Bidirectional">Çift Yönlü</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-slate-400">Etiket</label>
                <input
                  type="text"
                  disabled={readOnly}
                  value={selectedConn.label ?? ''}
                  onChange={(e) => updateSelectedConn({ label: e.target.value })}
                  className="w-full rounded border border-slate-700 bg-slate-950 px-2.5 py-1.5 text-slate-100"
                />
              </div>
              {!readOnly && (
                <button
                  onClick={deleteSelected}
                  className="mt-2 flex w-full items-center justify-center gap-1.5 rounded-lg border border-red-500/30 bg-red-500/10 py-2 text-red-300 hover:bg-red-500/20"
                >
                  <Trash2 className="h-3.5 w-3.5" />
                  Bağlantıyı Sil
                </button>
              )}
            </div>
          )}

          {!selectedNode && !selectedConn && (
            <div className="space-y-2 text-xs text-slate-400">
              <p>Sol paletten bir nesneyi kanvasa sürükleyip bırakın veya tıklayarak ekleyin.</p>
              <p>İstasyonları bağlamak için üstten <strong className="text-slate-200">Bağlantı Çiz</strong> moduna geçin.</p>
              <div className="mt-4 rounded-lg border border-slate-800 bg-slate-950/60 p-3 space-y-1 font-mono text-[11px]">
                <div>Nesne Sayısı: {nodes.length}</div>
                <div>Bağlantı Sayısı: {connections.length}</div>
                {layoutMeta && (
                  <div>
                    Alan: {layoutMeta.factoryWidthMeters}m × {layoutMeta.factoryLengthMeters}m
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
