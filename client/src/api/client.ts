export type UserRole = 'Viewer' | 'Operator' | 'Engineer' | 'Admin';

export interface CurrentUser {
  id: string;
  organizationId: string;
  organizationName: string;
  organizationCode: string;
  email: string;
  fullName: string;
  role: UserRole;
  preferredLanguage: string;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  user: CurrentUser;
}

export interface UserDto {
  id: string;
  organizationId: string;
  email: string;
  fullName: string;
  role: UserRole;
  preferredLanguage: string;
  isActive: boolean;
  createdAtUtc: string;
  lastLoginAtUtc?: string;
}

export interface OrganizationDto {
  id: string;
  name: string;
  code: string;
  industry?: string;
  defaultLanguage: string;
  isActive: boolean;
  createdAtUtc: string;
}

export interface FactoryDto {
  id: string;
  organizationId: string;
  code: string;
  name: string;
  description?: string;
  location?: string;
  industry: string;
  widthMeters: number;
  lengthMeters: number;
  timeZoneId: string;
  currency: string;
  activeVersionId?: string;
  versionCount: number;
  activeVersionTag?: string;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface FactoryVersionDto {
  id: string;
  factoryId: string;
  versionNumber: number;
  versionTag: string;
  notes?: string;
  isLocked: boolean;
  createdAtUtc: string;
  lockedAtUtc?: string;
  lockedBy?: string;
  createdBy?: string;
}

export interface ReadinessStepDto {
  key: string;
  title: string;
  description: string;
  isReady: boolean;
  count: number;
  route: string;
}

export interface FactoryReadinessDto {
  factoryId: string;
  factoryCode: string;
  factoryName: string;
  isSimulationReady: boolean;
  completedSteps: number;
  totalSteps: number;
  steps: ReadinessStepDto[];
}

export type LayoutObjectType =
  | 'FactoryArea'
  | 'ProductionLine'
  | 'Workstation'
  | 'Machine'
  | 'Conveyor'
  | 'Robot'
  | 'Warehouse'
  | 'BufferZone'
  | 'QualityControl'
  | 'MaintenanceArea'
  | 'ShippingArea';

export type ConnectionDirection = 'Forward' | 'Bidirectional';

export interface LayoutNodeDto {
  id: string;
  type: LayoutObjectType;
  code: string;
  name: string;
  x: number;
  y: number;
  width: number;
  height: number;
  rotationDeg: number;
  colorHex?: string;
  linkedMachineId?: string;
  linkedWorkCenterId?: string;
}

export interface LayoutConnectionDto {
  id: string;
  sourceNodeId: string;
  targetNodeId: string;
  transportTimeSec: number;
  capacity: number;
  direction: ConnectionDirection;
  label?: string;
}

export interface FactoryLayoutDto {
  factoryId: string;
  factoryVersionId: string;
  versionTag: string;
  isVersionLocked: boolean;
  factoryWidthMeters: number;
  factoryLengthMeters: number;
  gridSizeMeters: number;
  nodes: LayoutNodeDto[];
  connections: LayoutConnectionDto[];
  updatedAtUtc: string;
}

export type MachineState =
  | 'Idle'
  | 'Running'
  | 'Setup'
  | 'Failed'
  | 'Maintenance'
  | 'Off'
  | 'WaitingMaterial'
  | 'Blocked'
  | 'WaitingOperator';

export type MachineType =
  | 'CNC'
  | 'Press'
  | 'WeldingRobot'
  | 'AssemblyStation'
  | 'InjectionMolding'
  | 'Packaging'
  | 'QualityTester'
  | 'HeatTreatment'
  | 'Custom';

export interface ProductCycleTimeDto {
  productCode: string;
  cycleTimeSec: number;
}

export interface MachineDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  code: string;
  name: string;
  type: MachineType;
  initialState: MachineState;
  defaultCycleTimeSec: number;
  productCycleTimes: ProductCycleTimeDto[];
  setupTimeSec: number;
  capacity: number;
  requiredOperators: number;
  minOperatorSkillLevel: number;
  energyConsumptionKw: number;
  hourlyCost: number;
  mtbfHours: number;
  mttrMinutes: number;
  scrapRatePercent: number;
  maintenancePeriodHours: number;
  alternativeMachineIds: string[];
  createdAtUtc: string;
}

export interface MachineTemplateDto {
  templateKey: string;
  name: string;
  type: MachineType;
  defaultCycleTimeSec: number;
  setupTimeSec: number;
  capacity: number;
  requiredOperators: number;
  minOperatorSkillLevel: number;
  energyConsumptionKw: number;
  hourlyCost: number;
  mtbfHours: number;
  mttrMinutes: number;
  scrapRatePercent: number;
  maintenancePeriodHours: number;
}

export interface WorkCenterDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  code: string;
  name: string;
  description?: string;
  capacity: number;
  requiredOperators: number;
  inputBufferCapacity: number;
  outputBufferCapacity: number;
  priority: number;
  machineIds: string[];
  alternativeWorkCenterIds: string[];
  shiftIds: string[];
  createdAtUtc: string;
}

export type AbsenceType = 'AnnualLeave' | 'SickLeave' | 'UnplannedAbsence' | 'Training';

export interface AbsenceRecordDto {
  id: string;
  type: AbsenceType;
  startDate: string;
  endDate: string;
  reason?: string;
}

export interface EmployeeDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  employeeCode: string;
  fullName: string;
  department: string;
  roleTitle: string;
  skillLevel: number;
  skills: string[];
  hourlyCost: number;
  overtimeHourlyCost: number;
  shiftIds: string[];
  absences: AbsenceRecordDto[];
  isActive: boolean;
  createdAtUtc: string;
}

export interface ShiftBreakDto {
  name: string;
  startTime: string;
  durationMinutes: number;
  isMealBreak: boolean;
}

export interface HolidayEntryDto {
  date: string;
  name: string;
  isWorkingHoliday: boolean;
}

export interface ShiftDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  code: string;
  name: string;
  startTime: string;
  endTime: string;
  workingDays: string[];
  breaks: ShiftBreakDto[];
  allowOvertime: boolean;
  maxOvertimeMinutesPerDay: number;
  overtimeMultiplier: number;
  allowWeekendWork: boolean;
  handoverMinutes: number;
  holidays: HolidayEntryDto[];
  isActive: boolean;
  createdAtUtc: string;
}

export type MaterialType =
  | 'RawMaterial'
  | 'SemiFinished'
  | 'FinishedGood'
  | 'Auxiliary'
  | 'Consumable'
  | 'SparePart';

export type StockMovementType =
  | 'Inbound'
  | 'Outbound'
  | 'ProductionConsumption'
  | 'ProductionOutput'
  | 'Adjustment';

export interface MaterialDto {
  id: string;
  code: string;
  name: string;
  type: MaterialType;
  unit: string;
  minimumStock: number;
  safetyStock: number;
  leadTimeHours: number;
  unitCost: number;
  createdAtUtc: string;
}

export interface WarehouseDto {
  id: string;
  factoryId?: string;
  code: string;
  name: string;
  location?: string;
  capacity: number;
  isActive: boolean;
}

export interface StockItemDto {
  id: string;
  warehouseId: string;
  warehouseCode: string;
  warehouseName: string;
  materialId: string;
  materialCode: string;
  materialName: string;
  materialType: MaterialType;
  unit: string;
  lotNumber: string;
  quantity: number;
  reservedQuantity: number;
  minimumStock: number;
  safetyStock: number;
  isBelowMinimum: boolean;
  isBelowSafety: boolean;
}

export interface StockMovementDto {
  id: string;
  warehouseId: string;
  warehouseCode: string;
  materialId: string;
  materialCode: string;
  materialName: string;
  type: StockMovementType;
  quantity: number;
  lotNumber: string;
  referenceNo?: string;
  notes?: string;
  createdAtUtc: string;
  createdBy?: string;
}

export interface BomItemDto {
  id: string;
  materialId: string;
  materialCode: string;
  materialName: string;
  unit: string;
  quantityPerUnit: number;
  scrapFactorPercent: number;
  unitCost: number;
  notes?: string;
}

export interface RouteStepDto {
  id: string;
  stepNumber: number;
  operationName: string;
  workCenterId: string;
  workCenterCode: string;
  workCenterName: string;
  preferredMachineId?: string;
  preferredMachineCode?: string;
  setupTimeSec: number;
  cycleTimeSec: number;
  requiredOperators: number;
  transportTimeToNextSec: number;
  notes?: string;
}

export interface ProductDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  code: string;
  name: string;
  description?: string;
  category: string;
  unit: string;
  sellingPrice: number;
  estimatedMaterialCost: number;
  totalCycleTimeSec: number;
  totalSetupTimeSec: number;
  isActive: boolean;
  bomItems: BomItemDto[];
  routeSteps: RouteStepDto[];
  createdAtUtc: string;
}

export type PriorityRule = 'FIFO' | 'LIFO' | 'EDD' | 'SPT' | 'Manual';
export type WorkOrderStatus = 'Planned' | 'Released' | 'InProgress' | 'Paused' | 'Completed' | 'Cancelled';

export interface WorkOrderMaterialReqDto {
  materialId: string;
  materialCode: string;
  materialName: string;
  unit: string;
  requiredQuantity: number;
}

export interface WorkOrderOperationLogDto {
  stepNumber: number;
  operationName: string;
  workCenterId: string;
  startedAtUtc?: string;
  completedAtUtc?: string;
  completedQuantity: number;
}

export interface WorkOrderDto {
  id: string;
  organizationId: string;
  factoryId?: string;
  orderNumber: string;
  productId: string;
  productCode: string;
  productName: string;
  quantity: number;
  completedQuantity: number;
  scrapQuantity: number;
  priorityRule: PriorityRule;
  manualPriority: number;
  dueDateUtc: string;
  assignedWorkCenterId?: string;
  assignedWorkCenterCode?: string;
  targetDurationMinutes: number;
  status: WorkOrderStatus;
  materialRequirements: WorkOrderMaterialReqDto[];
  operationLogs: WorkOrderOperationLogDto[];
  createdAtUtc: string;
}

export type MaintenanceType = 'Planned' | 'Unplanned';
export type MaintenanceStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';

export interface MaintenanceRecordDto {
  id: string;
  machineId: string;
  machineCode: string;
  machineName: string;
  type: MaintenanceType;
  status: MaintenanceStatus;
  title: string;
  description?: string;
  scheduledAtUtc: string;
  completedAtUtc?: string;
  estimatedDurationMinutes: number;
  sparePartMaterialId?: string;
  sparePartCode?: string;
  sparePartQuantity: number;
  assignedEmployeeId?: string;
  assignedEmployeeName?: string;
  cost: number;
}

export type FailureModelType = 'ExponentialMtbf' | 'Weibull' | 'UsageBased';
export type ManualEventType =
  | 'FailMachine'
  | 'RepairMachine'
  | 'StartMaintenance'
  | 'OperatorAbsent'
  | 'PowerOutage'
  | 'RestorePower'
  | 'WaterAirOutage'
  | 'StopMaterialSupply'
  | 'ResumeMaterialSupply'
  | 'ChangeWorkOrderPriority'
  | 'QualityIssue'
  | 'AmbientTempChange';

export interface RecordedSimEvent {
  timestampSec: number;
  eventType: string;
  targetEntityId?: string;
  description: string;
  isManual: boolean;
}

export interface MachineLiveState {
  machineId: string;
  code: string;
  name: string;
  state: MachineState;
  currentWorkOrderNo?: string;
  currentProductCode?: string;
  completedParts: number;
  scrapParts: number;
  failureCount: number;
  utilizationPercent: number;
}

export interface SimulationLiveState {
  currentTimeSec: number;
  targetDurationSec: number;
  speedMultiplier: number;
  isRunning: boolean;
  isPaused: boolean;
  isCompleted: boolean;
  totalCompletedParts: number;
  totalScrapParts: number;
  currentWip: number;
  ambientTempC: number;
  machines: MachineLiveState[];
  recentEvents: RecordedSimEvent[];
}

export interface MachineKpiDto {
  machineId: string;
  code: string;
  name: string;
  availabilityPercent: number;
  performancePercent: number;
  qualityPercent: number;
  oeePercent: number;
  utilizationPercent: number;
  completedParts: number;
  scrapParts: number;
  failureCount: number;
  energyKwh: number;
  operatingCost: number;
  isBottleneck: boolean;
}

export interface KpiReport {
  oeePercent: number;
  availabilityPercent: number;
  performancePercent: number;
  qualityPercent: number;
  throughputPerHour: number;
  avgCycleTimeSec: number;
  taktTimeSec: number;
  avgLeadTimeMinutes: number;
  wipCount: number;
  mtbfHours: number;
  mttrMinutes: number;
  utilizationPercent: number;
  scrapRatePercent: number;
  onTimeDeliveryPercent: number;
  unitCost: number;
  totalEnergyKwh: number;
  totalGoodParts: number;
  totalScrapParts: number;
  completedWorkOrders: number;
  totalWorkOrders: number;
  bottleneckMachineCode?: string;
  machineBreakdown: MachineKpiDto[];
}

export interface SimulationRunEntity {
  id: string;
  factoryId: string;
  name: string;
  status: string;
  finalKpis?: KpiReport;
  createdAtUtc: string;
  completedAtUtc?: string;
}

export interface ScenarioOverrides {
  cycleTimeMultiplier: number;
  extraOperators: number;
  stockMultiplier: number;
  bufferCapacityOverride?: number;
  maintenanceMtbfMultiplier: number;
  priorityRuleOverride?: PriorityRule;
  extraMachineCopies: number;
}

export interface ScenarioSeedResult {
  seed: number;
  baselineOee: number;
  scenarioOee: number;
  baselineThroughput: number;
  scenarioThroughput: number;
  baselineUnitCost: number;
  scenarioUnitCost: number;
  baselineLeadTimeMin: number;
  scenarioLeadTimeMin: number;
}

export interface ScenarioBatchSummary {
  avgBaselineOee: number;
  avgScenarioOee: number;
  avgBaselineThroughput: number;
  avgScenarioThroughput: number;
  avgBaselineUnitCost: number;
  avgScenarioUnitCost: number;
  seedResults: ScenarioSeedResult[];
  executedAtUtc: string;
}

export interface ScenarioEntity {
  id: string;
  factoryId: string;
  name: string;
  description?: string;
  overrides: ScenarioOverrides;
  lastBatchResult?: ScenarioBatchSummary;
  createdAtUtc: string;
}

export class ApiError extends Error {
  code: string;
  status: number;
  constructor(status: number, code: string, message: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = localStorage.getItem('dfs_token');
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(options.headers as Record<string, string> | undefined),
  };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(path, { ...options, headers });
  if (res.status === 204) {
    return undefined as T;
  }

  const text = await res.text();
  const data = text ? JSON.parse(text) : null;

  if (!res.ok) {
    if (res.status === 401 && !path.includes('/auth/login')) {
      localStorage.removeItem('dfs_token');
      localStorage.removeItem('dfs_user');
    }
    throw new ApiError(
      res.status,
      data?.code ?? 'API_ERROR',
      data?.message ?? `HTTP ${res.status}`
    );
  }

  return data as T;
}

export const api = {
  auth: {
    login: (email: string, password: string) =>
      request<AuthResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
      }),
    register: (payload: {
      organizationName: string;
      organizationCode: string;
      fullName: string;
      email: string;
      password: string;
    }) =>
      request<AuthResponse>('/api/auth/register', {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    me: () => request<CurrentUser>('/api/auth/me'),
  },
  organizations: {
    getCurrent: () => request<OrganizationDto>('/api/organizations/current'),
    updateCurrent: (payload: { name: string; industry?: string; defaultLanguage: string }) =>
      request<OrganizationDto>('/api/organizations/current', {
        method: 'PUT',
        body: JSON.stringify(payload),
      }),
  },
  users: {
    list: () => request<UserDto[]>('/api/users'),
    create: (payload: {
      email: string;
      fullName: string;
      password: string;
      role: UserRole;
      preferredLanguage?: string;
    }) =>
      request<UserDto>('/api/users', {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    update: (
      id: string,
      payload: {
        fullName: string;
        role: UserRole;
        preferredLanguage: string;
        isActive: boolean;
        newPassword?: string;
      }
    ) =>
      request<UserDto>(`/api/users/${id}`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      }),
    delete: (id: string) =>
      request<void>(`/api/users/${id}`, {
        method: 'DELETE',
      }),
  },
  factories: {
    list: () => request<FactoryDto[]>('/api/factories'),
    get: (id: string) => request<FactoryDto>(`/api/factories/${id}`),
    create: (payload: {
      code: string;
      name: string;
      description?: string;
      location?: string;
      industry: string;
      widthMeters: number;
      lengthMeters: number;
      timeZoneId?: string;
      currency?: string;
    }) =>
      request<FactoryDto>('/api/factories', {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    update: (
      id: string,
      payload: {
        name: string;
        description?: string;
        location?: string;
        industry: string;
        widthMeters: number;
        lengthMeters: number;
        timeZoneId: string;
        currency: string;
        isActive: boolean;
      }
    ) =>
      request<FactoryDto>(`/api/factories/${id}`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      }),
    delete: (id: string) =>
      request<void>(`/api/factories/${id}`, {
        method: 'DELETE',
      }),
    listVersions: (factoryId: string) =>
      request<FactoryVersionDto[]>(`/api/factories/${factoryId}/versions`),
    createVersion: (
      factoryId: string,
      payload: { versionTag?: string; notes?: string; lockImmediately?: boolean }
    ) =>
      request<FactoryVersionDto>(`/api/factories/${factoryId}/versions`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    lockVersion: (factoryId: string, versionId: string) =>
      request<FactoryVersionDto>(`/api/factories/${factoryId}/versions/${versionId}/lock`, {
        method: 'POST',
      }),
    activateVersion: (factoryId: string, versionId: string) =>
      request<FactoryDto>(`/api/factories/${factoryId}/versions/${versionId}/activate`, {
        method: 'POST',
      }),
    readiness: (factoryId: string) =>
      request<FactoryReadinessDto>(`/api/factories/${factoryId}/readiness`),
  },
  layout: {
    get: (factoryId: string, versionId?: string) =>
      request<FactoryLayoutDto>(
        `/api/factories/${factoryId}/layout${versionId ? `?versionId=${versionId}` : ''}`
      ),
    save: (
      factoryId: string,
      payload: {
        factoryVersionId?: string;
        gridSizeMeters: number;
        nodes: LayoutNodeDto[];
        connections: LayoutConnectionDto[];
      }
    ) =>
      request<FactoryLayoutDto>(`/api/factories/${factoryId}/layout`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      }),
  },
  machines: {
    templates: () => request<MachineTemplateDto[]>('/api/machines/templates'),
    list: (factoryId?: string) =>
      request<MachineDto[]>(`/api/machines${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: Omit<MachineDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<MachineDto>('/api/machines', { method: 'POST', body: JSON.stringify(payload) }),
    update: (id: string, payload: Omit<MachineDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<MachineDto>(`/api/machines/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    delete: (id: string) => request<void>(`/api/machines/${id}`, { method: 'DELETE' }),
  },
  workCenters: {
    list: (factoryId?: string) =>
      request<WorkCenterDto[]>(`/api/work-centers${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: Omit<WorkCenterDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<WorkCenterDto>('/api/work-centers', { method: 'POST', body: JSON.stringify(payload) }),
    update: (id: string, payload: Omit<WorkCenterDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<WorkCenterDto>(`/api/work-centers/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    delete: (id: string) => request<void>(`/api/work-centers/${id}`, { method: 'DELETE' }),
  },
  employees: {
    list: (factoryId?: string) =>
      request<EmployeeDto[]>(`/api/employees${factoryId ? `?factoryId=${factoryId}` : ''}`),
    qualifiedForMachine: (machineId: string) =>
      request<EmployeeDto[]>(`/api/employees/qualified?machineId=${machineId}`),
    create: (payload: Omit<EmployeeDto, 'id' | 'organizationId' | 'absences' | 'createdAtUtc'>) =>
      request<EmployeeDto>('/api/employees', { method: 'POST', body: JSON.stringify(payload) }),
    update: (id: string, payload: Omit<EmployeeDto, 'id' | 'organizationId' | 'absences' | 'createdAtUtc'>) =>
      request<EmployeeDto>(`/api/employees/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    delete: (id: string) => request<void>(`/api/employees/${id}`, { method: 'DELETE' }),
    addAbsence: (
      employeeId: string,
      payload: { type: AbsenceType; startDate: string; endDate: string; reason?: string }
    ) =>
      request<EmployeeDto>(`/api/employees/${employeeId}/absences`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    removeAbsence: (employeeId: string, absenceId: string) =>
      request<EmployeeDto>(`/api/employees/${employeeId}/absences/${absenceId}`, {
        method: 'DELETE',
      }),
  },
  shifts: {
    list: (factoryId?: string) =>
      request<ShiftDto[]>(`/api/shifts${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: Omit<ShiftDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<ShiftDto>('/api/shifts', { method: 'POST', body: JSON.stringify(payload) }),
    update: (id: string, payload: Omit<ShiftDto, 'id' | 'organizationId' | 'createdAtUtc'>) =>
      request<ShiftDto>(`/api/shifts/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    delete: (id: string) => request<void>(`/api/shifts/${id}`, { method: 'DELETE' }),
  },
  inventory: {
    listMaterials: () => request<MaterialDto[]>('/api/inventory/materials'),
    createMaterial: (payload: Omit<MaterialDto, 'id' | 'createdAtUtc'>) =>
      request<MaterialDto>('/api/inventory/materials', { method: 'POST', body: JSON.stringify(payload) }),
    updateMaterial: (id: string, payload: Omit<MaterialDto, 'id' | 'createdAtUtc'>) =>
      request<MaterialDto>(`/api/inventory/materials/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    deleteMaterial: (id: string) => request<void>(`/api/inventory/materials/${id}`, { method: 'DELETE' }),
    listWarehouses: (factoryId?: string) =>
      request<WarehouseDto[]>(`/api/inventory/warehouses${factoryId ? `?factoryId=${factoryId}` : ''}`),
    createWarehouse: (payload: Omit<WarehouseDto, 'id'>) =>
      request<WarehouseDto>('/api/inventory/warehouses', { method: 'POST', body: JSON.stringify(payload) }),
    deleteWarehouse: (id: string) => request<void>(`/api/inventory/warehouses/${id}`, { method: 'DELETE' }),
    listStocks: (warehouseId?: string) =>
      request<StockItemDto[]>(`/api/inventory/stocks${warehouseId ? `?warehouseId=${warehouseId}` : ''}`),
    listMovements: () => request<StockMovementDto[]>('/api/inventory/movements'),
    recordMovement: (payload: {
      warehouseId: string;
      materialId: string;
      type: StockMovementType;
      quantity: number;
      lotNumber?: string;
      referenceNo?: string;
      notes?: string;
    }) =>
      request<StockMovementDto>('/api/inventory/movements', {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
  },
  products: {
    list: (factoryId?: string) =>
      request<ProductDto[]>(`/api/products${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: {
      factoryId?: string;
      code: string;
      name: string;
      description?: string;
      category: string;
      unit: string;
      sellingPrice: number;
      isActive: boolean;
      bomItems: { materialId: string; quantityPerUnit: number; scrapFactorPercent: number; notes?: string }[];
      routeSteps: {
        stepNumber: number;
        operationName: string;
        workCenterId: string;
        preferredMachineId?: string;
        setupTimeSec: number;
        cycleTimeSec: number;
        requiredOperators: number;
        transportTimeToNextSec: number;
      }[];
    }) => request<ProductDto>('/api/products', { method: 'POST', body: JSON.stringify(payload) }),
    update: (
      id: string,
      payload: {
        factoryId?: string;
        code: string;
        name: string;
        description?: string;
        category: string;
        unit: string;
        sellingPrice: number;
        isActive: boolean;
        bomItems: { materialId: string; quantityPerUnit: number; scrapFactorPercent: number; notes?: string }[];
        routeSteps: {
          stepNumber: number;
          operationName: string;
          workCenterId: string;
          preferredMachineId?: string;
          setupTimeSec: number;
          cycleTimeSec: number;
          requiredOperators: number;
          transportTimeToNextSec: number;
        }[];
      }
    ) => request<ProductDto>(`/api/products/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
    delete: (id: string) => request<void>(`/api/products/${id}`, { method: 'DELETE' }),
  },
  workOrders: {
    list: (factoryId?: string, sortByRule?: PriorityRule) => {
      const q = new URLSearchParams();
      if (factoryId) q.set('factoryId', factoryId);
      if (sortByRule) q.set('sortByRule', sortByRule);
      const qs = q.toString();
      return request<WorkOrderDto[]>(`/api/work-orders${qs ? `?${qs}` : ''}`);
    },
    create: (payload: {
      factoryId?: string;
      orderNumber: string;
      productId: string;
      quantity: number;
      priorityRule: PriorityRule;
      manualPriority: number;
      dueDateUtc: string;
      assignedWorkCenterId?: string;
      status: WorkOrderStatus;
    }) => request<WorkOrderDto>('/api/work-orders', { method: 'POST', body: JSON.stringify(payload) }),
    changeStatus: (id: string, status: WorkOrderStatus) =>
      request<WorkOrderDto>(`/api/work-orders/${id}/status?status=${status}`, { method: 'POST' }),
    delete: (id: string) => request<void>(`/api/work-orders/${id}`, { method: 'DELETE' }),
  },
  maintenance: {
    list: () => request<MaintenanceRecordDto[]>('/api/maintenance'),
    create: (payload: {
      machineId: string;
      type: MaintenanceType;
      title: string;
      description?: string;
      scheduledAtUtc: string;
      estimatedDurationMinutes: number;
      sparePartMaterialId?: string;
      sparePartQuantity: number;
      assignedEmployeeId?: string;
      cost: number;
    }) => request<MaintenanceRecordDto>('/api/maintenance', { method: 'POST', body: JSON.stringify(payload) }),
    complete: (id: string) =>
      request<MaintenanceRecordDto>(`/api/maintenance/${id}/complete`, { method: 'POST' }),
    delete: (id: string) => request<void>(`/api/maintenance/${id}`, { method: 'DELETE' }),
  },
  simulations: {
    list: (factoryId?: string) =>
      request<SimulationRunEntity[]>(`/api/simulations${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: {
      factoryId: string;
      name: string;
      seed: number;
      durationHours: number;
      speedMultiplier: number;
      failureModel: FailureModelType;
      priorityRuleOverride?: PriorityRule;
      runImmediatelyToEnd?: boolean;
    }) => request<SimulationRunEntity>('/api/simulations', { method: 'POST', body: JSON.stringify(payload) }),
    control: (runId: string, action: string, speedMultiplier?: number) =>
      request<SimulationLiveState>(`/api/simulations/${runId}/control`, {
        method: 'POST',
        body: JSON.stringify({ action, speedMultiplier }),
      }),
    injectEvent: (
      runId: string,
      payload: { eventType: ManualEventType; targetId?: string; numericValue?: number; notes?: string }
    ) =>
      request<SimulationLiveState>(`/api/simulations/${runId}/inject-event`, {
        method: 'POST',
        body: JSON.stringify(payload),
      }),
    getState: (runId: string) => request<SimulationLiveState>(`/api/simulations/${runId}/state`),
  },
  reports: {
    getKpis: (runId: string) => request<KpiReport>(`/api/reports/${runId}/kpis`),
  },
  scenarios: {
    list: (factoryId?: string) =>
      request<ScenarioEntity[]>(`/api/scenarios${factoryId ? `?factoryId=${factoryId}` : ''}`),
    create: (payload: {
      factoryId: string;
      name: string;
      description?: string;
      overrides: ScenarioOverrides;
    }) => request<ScenarioEntity>('/api/scenarios', { method: 'POST', body: JSON.stringify(payload) }),
    runBatch: (id: string, seeds: number[], durationHours: number) =>
      request<ScenarioEntity>(`/api/scenarios/${id}/run-batch`, {
        method: 'POST',
        body: JSON.stringify({ seeds, durationHours }),
      }),
    delete: (id: string) => request<void>(`/api/scenarios/${id}`, { method: 'DELETE' }),
  },
  health: () => request<{ status: string; storageRoot: string }>('/api/health'),
};
