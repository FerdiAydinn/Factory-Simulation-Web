import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AppShell } from './components/AppShell';
import { LoginPage } from './pages/LoginPage';
import { DashboardPage } from './pages/DashboardPage';
import { SettingsPage } from './pages/SettingsPage';
import { FactoriesPage } from './pages/FactoriesPage';
import { Designer2DPage } from './pages/Designer2DPage';
import { MachinesPage } from './pages/MachinesPage';
import { WorkCentersPage } from './pages/WorkCentersPage';
import { EmployeesPage } from './pages/EmployeesPage';
import { ShiftsPage } from './pages/ShiftsPage';
import { InventoryPage } from './pages/InventoryPage';
import { ProductsPage } from './pages/ProductsPage';
import { WorkOrdersPage } from './pages/WorkOrdersPage';
import { MaintenancePage } from './pages/MaintenancePage';
import { SimulationPage } from './pages/SimulationPage';
import { ReportsPage } from './pages/ReportsPage';
import { ScenariosPage } from './pages/ScenariosPage';
import { InfoPage } from './pages/InfoPage';
import { useAuthStore } from './store/useAuthStore';

function ProtectedRoutes() {
  const token = useAuthStore((s) => s.token);

  if (!token) {
    return <Navigate to="/login" replace />;
  }

  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/factories" element={<FactoriesPage />} />
        <Route path="/designer" element={<Designer2DPage />} />
        <Route path="/machines" element={<MachinesPage />} />
        <Route path="/work-centers" element={<WorkCentersPage />} />
        <Route path="/employees" element={<EmployeesPage />} />
        <Route path="/shifts" element={<ShiftsPage />} />
        <Route path="/inventory" element={<InventoryPage />} />
        <Route path="/products" element={<ProductsPage />} />
        <Route path="/work-orders" element={<WorkOrdersPage />} />
        <Route path="/maintenance" element={<MaintenancePage />} />
        <Route path="/simulation" element={<SimulationPage />} />
        <Route path="/reports" element={<ReportsPage />} />
        <Route path="/scenarios" element={<ScenariosPage />} />
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/info" element={<InfoPage />} />
      </Route>
    </Routes>
  );
}

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/*" element={<ProtectedRoutes />} />
      </Routes>
    </BrowserRouter>
  );
}
