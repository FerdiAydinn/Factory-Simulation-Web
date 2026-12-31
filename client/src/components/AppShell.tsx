import { useEffect, useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import {
  LayoutDashboard,
  Factory,
  PenTool,
  Cpu,
  Layers,
  Users,
  CalendarClock,
  Boxes,
  Package,
  ClipboardList,
  Wrench,
  PlayCircle,
  BarChart3,
  FlaskConical,
  Settings,
  LogOut,
  ChevronLeft,
  ChevronRight,
  Globe,
  ShieldCheck,
  HelpCircle,
} from 'lucide-react';
import { useAuthStore, useT } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function AppShell() {
  const [collapsed, setCollapsed] = useState(false);
  const { user, logout, language, setLanguage } = useAuthStore();
  const { factories, selectedFactoryId, loadFactories, selectFactory, clearFactories } =
    useFactoryStore();
  const t = useT();

  useEffect(() => {
    loadFactories();
  }, [loadFactories]);

  const navItems = [
    { to: '/', label: t.nav.dashboard, icon: LayoutDashboard, active: true },
    { to: '/factories', label: t.nav.factories, icon: Factory, active: false },
    { to: '/designer', label: t.nav.designer, icon: PenTool, active: false },
    { to: '/machines', label: t.nav.machines, icon: Cpu, active: false },
    { to: '/work-centers', label: t.nav.workCenters, icon: Layers, active: false },
    { to: '/employees', label: t.nav.employees, icon: Users, active: false },
    { to: '/shifts', label: t.nav.shifts, icon: CalendarClock, active: false },
    { to: '/inventory', label: t.nav.inventory, icon: Boxes, active: false },
    { to: '/products', label: t.nav.products, icon: Package, active: false },
    { to: '/work-orders', label: t.nav.workOrders, icon: ClipboardList, active: false },
    { to: '/maintenance', label: t.nav.maintenance, icon: Wrench, active: false },
    { to: '/simulation', label: t.nav.simulation, icon: PlayCircle, active: false },
    { to: '/reports', label: t.nav.reports, icon: BarChart3, active: false },
    { to: '/scenarios', label: t.nav.scenarios, icon: FlaskConical, active: false },
    { to: '/settings', label: t.nav.settings, icon: Settings, active: true },
    { to: '/info', label: t.nav.info, icon: HelpCircle, active: true },
  ];

  return (
    <div className="flex h-screen w-screen overflow-hidden bg-slate-950 text-slate-100">
      {/* Sidebar */}
      <aside
        className={`flex flex-col border-r border-slate-800 bg-slate-900/95 transition-all duration-200 ${
          collapsed ? 'w-16' : 'w-64'
        }`}
      >
        <div className="flex h-14 items-center justify-between border-b border-slate-800 px-3">
          {!collapsed && (
            <div className="flex items-center gap-2 overflow-hidden">
              <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md bg-cyan-500/15 text-cyan-400 ring-1 ring-cyan-500/30 font-bold text-sm">
                DFS
              </div>
              <div className="truncate">
                <div className="text-xs font-semibold tracking-wider text-slate-200 uppercase">
                  Digital Factory
                </div>
                <div className="text-[10px] text-slate-400">Simulator v0.1</div>
              </div>
            </div>
          )}
          <button
            onClick={() => setCollapsed(!collapsed)}
            className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-slate-100"
            title={collapsed ? 'Genişlet' : 'Daralt'}
          >
            {collapsed ? <ChevronRight className="h-4 w-4" /> : <ChevronLeft className="h-4 w-4" />}
          </button>
        </div>

        <nav className="flex-1 overflow-y-auto py-2 px-2 space-y-0.5">
          {navItems.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/'}
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-md px-2.5 py-2 text-sm transition-colors ${
                    isActive
                      ? 'bg-cyan-500/15 text-cyan-300 font-medium ring-1 ring-cyan-500/30'
                      : 'text-slate-400 hover:bg-slate-800/70 hover:text-slate-200'
                  }`
                }
                title={collapsed ? item.label : undefined}
              >
                <Icon className="h-4 w-4 shrink-0" />
                {!collapsed && (
                  <span className="flex-1 truncate">{item.label}</span>
                )}
              </NavLink>
            );
          })}
        </nav>
      </aside>

      {/* Main Content */}
      <div className="flex flex-1 flex-col overflow-hidden">
        {/* Topbar */}
        <header className="flex h-14 shrink-0 items-center justify-between border-b border-slate-800 bg-slate-900/70 px-6">
          <div className="flex items-center gap-3">
            <span className="rounded bg-slate-800 px-2.5 py-1 text-xs font-mono text-cyan-300 ring-1 ring-slate-700">
              {user?.organizationCode}
            </span>
            <span className="text-sm font-medium text-slate-200">
              {user?.organizationName}
            </span>

            {factories.length > 0 && (
              <div className="ml-3 flex items-center gap-2 border-l border-slate-800 pl-4">
                <Factory className="h-3.5 w-3.5 text-cyan-400" />
                <select
                  value={selectedFactoryId ?? ''}
                  onChange={(e) => selectFactory(e.target.value)}
                  className="rounded-md border border-slate-700 bg-slate-950 px-2.5 py-1 text-xs text-slate-200 focus:border-cyan-500 focus:outline-none"
                >
                  {factories.map((f) => (
                    <option key={f.id} value={f.id}>
                      {f.code} — {f.name} ({f.activeVersionTag ?? 'v1.0'})
                    </option>
                  ))}
                </select>
              </div>
            )}
          </div>

          <div className="flex items-center gap-4">
            <NavLink
              to="/info"
              className="inline-flex items-center gap-1.5 rounded-md border border-cyan-500/30 bg-cyan-500/10 px-2.5 py-1 text-xs font-medium text-cyan-300 hover:bg-cyan-500/20"
              title={t.nav.info}
            >
              <HelpCircle className="h-3.5 w-3.5" />
              <span>{t.nav.info}</span>
            </NavLink>

            {/* Language Switcher */}
            <button
              onClick={() => setLanguage(language === 'tr' ? 'en' : 'tr')}
              className="flex items-center gap-1.5 rounded-md border border-slate-700 bg-slate-800/80 px-2.5 py-1 text-xs font-medium text-slate-300 hover:border-slate-600 hover:text-white"
            >
              <Globe className="h-3.5 w-3.5 text-cyan-400" />
              <span>{language.toUpperCase()}</span>
            </button>

            {/* User Badge */}
            {user && (
              <div className="flex items-center gap-2.5 border-l border-slate-800 pl-4">
                <div className="text-right">
                  <div className="text-xs font-medium text-slate-200">{user.fullName}</div>
                  <div className="flex items-center justify-end gap-1 text-[11px] text-cyan-400">
                    <ShieldCheck className="h-3 w-3" />
                    <span>{t.roles[user.role]}</span>
                  </div>
                </div>
                <button
                  onClick={() => {
                    clearFactories();
                    logout();
                  }}
                  className="rounded-md p-2 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                  title={t.auth.logout}
                >
                  <LogOut className="h-4 w-4" />
                </button>
              </div>
            )}
          </div>
        </header>

        {/* Page Body */}
        <main className="flex-1 overflow-y-auto p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
