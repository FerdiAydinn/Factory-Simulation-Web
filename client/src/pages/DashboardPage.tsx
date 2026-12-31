import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Building2, Cpu, Database, Factory, ArrowRight, CheckCircle2, HelpCircle } from 'lucide-react';
import { api, FactoryReadinessDto, OrganizationDto } from '../api/client';
import { useAuthStore, useT } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function DashboardPage() {
  const { user } = useAuthStore();
  const { factories, selectedFactoryId } = useFactoryStore();
  const t = useT();
  const [org, setOrg] = useState<OrganizationDto | null>(null);
  const [storageRoot, setStorageRoot] = useState<string>('');
  const [readiness, setReadiness] = useState<FactoryReadinessDto | null>(null);
  const activeFactory = factories.find((f) => f.id === selectedFactoryId) ?? factories[0];

  useEffect(() => {
    api.organizations.getCurrent().then(setOrg).catch(() => {});
    api.health().then((h) => setStorageRoot(h.storageRoot)).catch(() => {});
  }, []);

  useEffect(() => {
    if (activeFactory?.id) {
      api.factories.readiness(activeFactory.id).then(setReadiness).catch(() => {});
    }
  }, [activeFactory?.id]);

  const cards = [
    {
      title: t.dashboard.activeOrg,
      value: org?.name ?? user?.organizationName ?? '-',
      sub: org?.industry || org?.code || '',
      icon: Building2,
      color: 'text-cyan-400',
    },
    {
      title: t.dashboard.activeFactory,
      value: activeFactory ? `${activeFactory.code} — ${activeFactory.name}` : '-',
      sub: activeFactory
        ? `${factories.length} ${t.dashboard.factoryCount} • ${activeFactory.activeVersionTag ?? 'v1.0'}`
        : `${factories.length} ${t.dashboard.factoryCount}`,
      icon: Factory,
      color: 'text-emerald-400',
    },
    {
      title: t.dashboard.storageEngine,
      value: t.dashboard.storageDesc,
      sub: storageRoot || 'App_Data/db',
      icon: Database,
      color: 'text-amber-400',
    },
    {
      title: t.dashboard.simEngine,
      value: 'DFS.Simulation',
      sub: t.dashboard.simEngineDesc,
      icon: Cpu,
      color: 'text-violet-400',
    },
  ];

  const phases = [
    { num: 1, name: 'Proje Altyapısı & Kullanıcı Yönetimi', done: true },
    { num: 2, name: 'Fabrika ve Organizasyon Yönetimi', done: true },
    { num: 3, name: '2D Fabrika Tasarımcısı (Konva)', done: true },
    { num: 4, name: 'Makine ve İş Merkezi Yönetimi', done: true },
    { num: 5, name: 'Çalışan ve Vardiya Yönetimi', done: true },
    { num: 6, name: 'Stok ve Malzeme Yönetimi', done: true },
    { num: 7, name: 'Ürün, BOM ve Rota Yönetimi', done: true },
    { num: 8, name: 'İş Emri Yönetimi', done: true },
    { num: 9, name: 'C# Discrete Event Simulation Motoru', done: true },
    { num: 10, name: 'Arıza ve Bakım Modülü', done: true },
    { num: 11, name: 'Canlı Simülasyon Ekranı (SignalR)', done: true },
    { num: 12, name: 'KPI ve Raporlama', done: true },
    { num: 13, name: 'Senaryo Laboratuvarı', done: true },
    { num: 14, name: 'İleri 3D Özellikler (Three.js)', done: true },
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">
            {t.dashboard.welcome}, {user?.fullName}
          </h1>
          <p className="mt-1 text-sm text-slate-400">{t.dashboard.orgSummary}</p>
        </div>
        <span className="inline-flex items-center gap-2 rounded-full border border-emerald-500/30 bg-emerald-500/10 px-3.5 py-1 text-xs font-medium text-emerald-300">
          <CheckCircle2 className="h-3.5 w-3.5" />
          {t.dashboard.phaseBadge}
        </span>
      </div>

      {/* KPI / Status Cards */}
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-4">
        {cards.map((c) => {
          const Icon = c.icon;
          return (
            <div
              key={c.title}
              className="rounded-xl border border-slate-800 bg-slate-900/80 p-5"
            >
              <div className="flex items-center justify-between">
                <span className="text-xs font-medium uppercase tracking-wider text-slate-400">
                  {c.title}
                </span>
                <Icon className={`h-5 w-5 ${c.color}`} />
              </div>
              <div className="mt-3 truncate text-lg font-semibold text-slate-100">
                {c.value}
              </div>
              <div className="mt-1 truncate text-xs text-slate-400 font-mono">
                {c.sub}
              </div>
            </div>
          );
        })}
      </div>

      {/* Quick Actions & Roadmap */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300">
            {t.dashboard.quickActions}
          </h2>
          <div className="mt-4 space-y-2.5">
            <Link
              to="/factories"
              className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950/70 px-4 py-3 text-sm text-slate-200 hover:border-cyan-500/40 hover:text-cyan-300"
            >
              <span>{t.dashboard.manageFactories}</span>
              <ArrowRight className="h-4 w-4" />
            </Link>
            <Link
              to="/settings"
              className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950/70 px-4 py-3 text-sm text-slate-200 hover:border-cyan-500/40 hover:text-cyan-300"
            >
              <span>{t.dashboard.manageUsers}</span>
              <ArrowRight className="h-4 w-4" />
            </Link>
            <Link
              to="/settings"
              className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950/70 px-4 py-3 text-sm text-slate-200 hover:border-cyan-500/40 hover:text-cyan-300"
            >
              <span>{t.dashboard.orgSettings}</span>
              <ArrowRight className="h-4 w-4" />
            </Link>
            <Link
              to="/info"
              className="flex items-center justify-between rounded-lg border border-cyan-500/30 bg-cyan-500/10 px-4 py-3 text-sm text-cyan-200 hover:bg-cyan-500/20"
            >
              <span className="inline-flex items-center gap-2">
                <HelpCircle className="h-4 w-4" />
                Kullanım Kılavuzu & Hazırlık ({readiness ? `${readiness.completedSteps}/${readiness.totalSteps}` : '...'})
              </span>
              <ArrowRight className="h-4 w-4" />
            </Link>
          </div>
        </div>

        <div className="lg:col-span-2 rounded-xl border border-slate-800 bg-slate-900/80 p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300">
            {t.dashboard.roadmapTitle}
          </h2>
          <div className="mt-4 grid grid-cols-1 gap-2 sm:grid-cols-2">
            {phases.map((p) => (
              <div
                key={p.num}
                className={`flex items-center gap-2.5 rounded-lg border px-3 py-2 text-xs ${
                  p.done
                    ? 'border-emerald-500/30 bg-emerald-500/10 text-emerald-200'
                    : 'border-slate-800 bg-slate-950/50 text-slate-400'
                }`}
              >
                <span
                  className={`flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-[10px] font-bold ${
                    p.done
                      ? 'bg-emerald-500 text-slate-950'
                      : 'bg-slate-800 text-slate-400'
                  }`}
                >
                  {p.num}
                </span>
                <span className="truncate">{p.name}</span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
