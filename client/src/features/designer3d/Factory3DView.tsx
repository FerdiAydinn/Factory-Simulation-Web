import { useEffect, useRef } from 'react';
import * as THREE from 'three';
import { LayoutNodeDto, MachineLiveState, MachineState } from '../../api/client';

interface Props {
  nodes: LayoutNodeDto[];
  machineStates?: MachineLiveState[];
}

const STATE_HEX: Record<MachineState, number> = {
  Running: 0x10b981,
  Idle: 0x64748b,
  Setup: 0x3b82f6,
  Failed: 0xef4444,
  Maintenance: 0xf97316,
  Off: 0x1e293b,
  WaitingMaterial: 0xf59e0b,
  Blocked: 0xa855f7,
  WaitingOperator: 0xeab308,
};

export function Factory3DView({ nodes, machineStates = [] }: Props) {
  const mountRef = useRef<HTMLDivElement>(null);
  const meshesRef = useRef<Map<string, THREE.Mesh>>(new Map());

  useEffect(() => {
    const container = mountRef.current;
    if (!container) return;

    const width = container.clientWidth || 800;
    const height = container.clientHeight || 480;

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x020617);

    const camera = new THREE.PerspectiveCamera(45, width / height, 1, 5000);
    let angle = 0.65;
    let radius = 850;
    let camY = 480;

    const updateCam = () => {
      camera.position.set(
        450 + Math.cos(angle) * radius,
        camY,
        240 + Math.sin(angle) * radius
      );
      camera.lookAt(450, 0, 240);
    };
    updateCam();

    const renderer = new THREE.WebGLRenderer({ antialias: true });
    renderer.setSize(width, height);
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    container.innerHTML = '';
    container.appendChild(renderer.domElement);

    const ambient = new THREE.AmbientLight(0xffffff, 0.65);
    scene.add(ambient);
    const dirLight = new THREE.DirectionalLight(0xffffff, 0.9);
    dirLight.position.set(600, 900, 400);
    scene.add(dirLight);

    // Factory floor & grid
    const floorGeo = new THREE.PlaneGeometry(1400, 900);
    const floorMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.9 });
    const floor = new THREE.Mesh(floorGeo, floorMat);
    floor.rotation.x = -Math.PI / 2;
    floor.position.set(450, 0, 240);
    scene.add(floor);

    const grid = new THREE.GridHelper(1400, 35, 0x1e293b, 0x1e293b);
    grid.position.set(450, 0.5, 240);
    scene.add(grid);

    // Extrude layout nodes into 3D meshes
    const meshMap = new Map<string, THREE.Mesh>();
    for (const n of nodes) {
      const h =
        n.type === 'FactoryArea' || n.type === 'ProductionLine'
          ? 6
          : n.type === 'Conveyor'
          ? 14
          : n.type === 'Warehouse'
          ? 70
          : 44;

      const geo = new THREE.BoxGeometry(n.width, h, n.height);
      const baseColor = n.colorHex ? new THREE.Color(n.colorHex) : new THREE.Color(0x06b6d4);
      const mat = new THREE.MeshStandardMaterial({
        color: baseColor,
        roughness: 0.45,
        metalness: 0.2,
      });
      const mesh = new THREE.Mesh(geo, mat);
      mesh.position.set(n.x + n.width / 2, h / 2, n.y + n.height / 2);
      mesh.rotation.y = (-n.rotationDeg * Math.PI) / 180;
      scene.add(mesh);
      meshMap.set(n.code.toUpperCase(), mesh);
    }
    meshesRef.current = meshMap;

    // Simple drag-to-orbit & wheel-to-zoom
    let dragging = false;
    let lastX = 0;
    const onDown = (e: PointerEvent) => {
      dragging = true;
      lastX = e.clientX;
    };
    const onMove = (e: PointerEvent) => {
      if (!dragging) return;
      angle += (e.clientX - lastX) * 0.008;
      lastX = e.clientX;
      updateCam();
    };
    const onUp = () => {
      dragging = false;
    };
    const onWheel = (e: WheelEvent) => {
      e.preventDefault();
      radius = Math.min(1600, Math.max(250, radius + e.deltaY * 0.6));
      camY = Math.min(950, Math.max(150, camY + e.deltaY * 0.25));
      updateCam();
    };

    const dom = renderer.domElement;
    dom.addEventListener('pointerdown', onDown);
    window.addEventListener('pointermove', onMove);
    window.addEventListener('pointerup', onUp);
    dom.addEventListener('wheel', onWheel, { passive: false });

    let animId = 0;
    const animate = () => {
      animId = requestAnimationFrame(animate);
      renderer.render(scene, camera);
    };
    animate();

    return () => {
      cancelAnimationFrame(animId);
      dom.removeEventListener('pointerdown', onDown);
      window.removeEventListener('pointermove', onMove);
      window.removeEventListener('pointerup', onUp);
      dom.removeEventListener('wheel', onWheel);
      renderer.dispose();
    };
  }, [nodes]);

  // Live state color updates
  useEffect(() => {
    for (const ms of machineStates) {
      const mesh = meshesRef.current.get(ms.code.toUpperCase());
      if (mesh && mesh.material instanceof THREE.MeshStandardMaterial) {
        mesh.material.color.setHex(STATE_HEX[ms.state] ?? 0x06b6d4);
      }
    }
  }, [machineStates]);

  return (
    <div className="relative h-full w-full overflow-hidden rounded-xl border border-slate-800 bg-slate-950">
      <div ref={mountRef} className="h-full w-full" />
      <div className="pointer-events-none absolute bottom-3 left-3 rounded bg-slate-900/85 px-3 py-1.5 text-[11px] text-slate-300">
        3D Görünüm (Three.js) — Döndürmek için sürükleyin, yakınlaştırmak için kaydırın
      </div>
    </div>
  );
}
