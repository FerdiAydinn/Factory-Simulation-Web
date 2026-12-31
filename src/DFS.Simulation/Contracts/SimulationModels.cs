using DFS.Domain.Enums;

namespace DFS.Simulation.Contracts;

public enum FailureModelType
{
    ExponentialMtbf = 1,
    Weibull = 2,
    UsageBased = 3
}

public enum ManualEventType
{
    FailMachine = 1,
    RepairMachine = 2,
    StartMaintenance = 3,
    OperatorAbsent = 4,
    PowerOutage = 5,
    RestorePower = 6,
    WaterAirOutage = 7,
    StopMaterialSupply = 8,
    ResumeMaterialSupply = 9,
    ChangeWorkOrderPriority = 10,
    SupplyDelay = 11,
    ForkliftFailure = 12,
    ConveyorFailure = 13,
    QualityIssue = 14,
    Overtime = 15,
    UrgentOrder = 16,
    AmbientTempChange = 17
}

public sealed record SimMachineDef(
    Guid Id,
    string Code,
    string Name,
    MachineType Type,
    MachineState InitialState,
    double DefaultCycleTimeSec,
    double SetupTimeSec,
    int Capacity,
    int RequiredOperators,
    int MinOperatorSkillLevel,
    double EnergyConsumptionKw,
    double HourlyCost,
    double MtbfHours,
    double MttrMinutes,
    double ScrapRatePercent,
    double MaintenancePeriodHours,
    Guid? WorkCenterId);

public sealed record SimWorkCenterDef(
    Guid Id,
    string Code,
    string Name,
    int Capacity,
    int RequiredOperators,
    int InputBufferCapacity,
    int OutputBufferCapacity,
    int Priority,
    IReadOnlyList<Guid> MachineIds);

public sealed record SimEmployeeDef(
    Guid Id,
    string Code,
    string FullName,
    int SkillLevel,
    double HourlyCost,
    bool IsAvailable);

public sealed record SimBomItemDef(
    Guid MaterialId,
    string MaterialCode,
    double QuantityPerUnit,
    double ScrapFactorPercent,
    double UnitCost);

public sealed record SimRouteStepDef(
    int StepNumber,
    string OperationName,
    Guid WorkCenterId,
    Guid? PreferredMachineId,
    double SetupTimeSec,
    double CycleTimeSec,
    int RequiredOperators,
    double TransportTimeToNextSec);

public sealed record SimProductDef(
    Guid Id,
    string Code,
    string Name,
    double SellingPrice,
    IReadOnlyList<SimBomItemDef> BomItems,
    IReadOnlyList<SimRouteStepDef> RouteSteps);

public sealed record SimWorkOrderDef(
    Guid Id,
    string OrderNumber,
    Guid ProductId,
    double Quantity,
    PriorityRule PriorityRule,
    int ManualPriority,
    DateTime DueDateUtc,
    DateTime CreatedAtUtc);

public sealed record FactorySnapshot(
    Guid FactoryId,
    string FactoryCode,
    string FactoryName,
    IReadOnlyList<SimMachineDef> Machines,
    IReadOnlyList<SimWorkCenterDef> WorkCenters,
    IReadOnlyList<SimEmployeeDef> Employees,
    Dictionary<Guid, double> MaterialStocks,
    IReadOnlyList<SimProductDef> Products,
    IReadOnlyList<SimWorkOrderDef> WorkOrders);

public sealed record ScenarioOverrides(
    double CycleTimeMultiplier = 1.0,
    int ExtraOperators = 0,
    double StockMultiplier = 1.0,
    int? BufferCapacityOverride = null,
    double MaintenanceMtbfMultiplier = 1.0,
    PriorityRule? PriorityRuleOverride = null,
    int ExtraMachineCopies = 0);

public sealed record SimulationConfig(
    int Seed = 42,
    double DurationHours = 8.0,
    double SpeedMultiplier = 10.0,
    FailureModelType FailureModel = FailureModelType.ExponentialMtbf,
    double WeibullShape = 2.0,
    PriorityRule? PriorityRuleOverride = null);

public sealed record ManualEventRequest(
    ManualEventType EventType,
    Guid? TargetId = null,
    double? NumericValue = null,
    string? Notes = null);

public sealed record RecordedSimEvent(
    double TimestampSec,
    string EventType,
    string? TargetEntityId,
    string Description,
    bool IsManual);

public sealed record MachineLiveState(
    Guid MachineId,
    string Code,
    string Name,
    MachineState State,
    string? CurrentWorkOrderNo,
    string? CurrentProductCode,
    int CompletedParts,
    int ScrapParts,
    int FailureCount,
    double UtilizationPercent);

public sealed record SimulationLiveState(
    double CurrentTimeSec,
    double TargetDurationSec,
    double SpeedMultiplier,
    bool IsRunning,
    bool IsPaused,
    bool IsCompleted,
    int TotalCompletedParts,
    int TotalScrapParts,
    int CurrentWip,
    double AmbientTempC,
    IReadOnlyList<MachineLiveState> Machines,
    IReadOnlyList<RecordedSimEvent> RecentEvents);

public sealed record MachineKpiDto(
    Guid MachineId,
    string Code,
    string Name,
    double AvailabilityPercent,
    double PerformancePercent,
    double QualityPercent,
    double OeePercent,
    double UtilizationPercent,
    int CompletedParts,
    int ScrapParts,
    int FailureCount,
    double EnergyKwh,
    double OperatingCost,
    bool IsBottleneck);

public sealed record KpiReport(
    double OeePercent,
    double AvailabilityPercent,
    double PerformancePercent,
    double QualityPercent,
    double ThroughputPerHour,
    double AvgCycleTimeSec,
    double TaktTimeSec,
    double AvgLeadTimeMinutes,
    int WipCount,
    double MtbfHours,
    double MttrMinutes,
    double UtilizationPercent,
    double ScrapRatePercent,
    double OnTimeDeliveryPercent,
    double UnitCost,
    double TotalEnergyKwh,
    int TotalGoodParts,
    int TotalScrapParts,
    int CompletedWorkOrders,
    int TotalWorkOrders,
    string? BottleneckMachineCode,
    IReadOnlyList<MachineKpiDto> MachineBreakdown);
