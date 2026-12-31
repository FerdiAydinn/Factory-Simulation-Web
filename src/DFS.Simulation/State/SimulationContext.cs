using DFS.Domain.Enums;
using DFS.Simulation.Contracts;

namespace DFS.Simulation.State;

public sealed class MachineRuntime
{
    public required SimMachineDef Def { get; init; }
    public MachineState State { get; set; } = MachineState.Idle;
    public double StateEnteredAtSec { get; set; }
    public string? LastProductCode { get; set; }
    public ActiveJob? CurrentJob { get; set; }

    public double RunningTimeSec { get; set; }
    public double SetupTimeSec { get; set; }
    public double IdleTimeSec { get; set; }
    public double FailedTimeSec { get; set; }
    public double MaintenanceTimeSec { get; set; }
    public double WaitingMaterialTimeSec { get; set; }
    public double WaitingOperatorTimeSec { get; set; }
    public double BlockedTimeSec { get; set; }
    public double OffTimeSec { get; set; }

    public int CompletedParts { get; set; }
    public int ScrapParts { get; set; }
    public int FailureCount { get; set; }
    public double TotalProcessingTimeSec { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public bool PowerOff { get; set; }
}

public sealed class WorkOrderRuntime
{
    public required SimWorkOrderDef Def { get; init; }
    public required SimProductDef Product { get; init; }
    public int TotalQty => Math.Max(1, (int)Math.Ceiling(Def.Quantity));
    public int DispatchedParts { get; set; }
    public int CompletedParts { get; set; }
    public int ScrapParts { get; set; }
    public double? StartedAtSec { get; set; }
    public double? CompletedAtSec { get; set; }
    public int DynamicPriority { get; set; }
}

public sealed class ActiveJob
{
    public required WorkOrderRuntime WorkOrder { get; init; }
    public required SimRouteStepDef Step { get; init; }
    public int StepIndex { get; init; }
    public double PartCreatedAtSec { get; init; }
}

public sealed class EmployeeRuntime
{
    public required SimEmployeeDef Def { get; init; }
    public bool IsBusy { get; set; }
    public bool IsAbsent { get; set; }
    public Guid? AssignedMachineId { get; set; }
}

public sealed class SimulationContext
{
    public required SimulationConfig Config { get; init; }
    public required FactorySnapshot Snapshot { get; init; }
    public Dictionary<Guid, MachineRuntime> Machines { get; } = new();
    public Dictionary<Guid, WorkCenterRuntime> WorkCenters { get; } = new();
    public Dictionary<Guid, EmployeeRuntime> Employees { get; } = new();
    public Dictionary<Guid, double> Stocks { get; } = new();
    public List<WorkOrderRuntime> WorkOrders { get; } = new();
    public Dictionary<Guid, Queue<ActiveJob>> WorkCenterQueues { get; } = new();
    public bool MaterialSupplyStopped { get; set; }
    public bool PowerOutageActive { get; set; }
    public double ExtraScrapPenaltyPercent { get; set; }
    public double AmbientTempC { get; set; } = 22.0;
    public double ElectricityRatePerKwh { get; set; } = 4.2;
    public int CurrentWip { get; set; }
}

public sealed class WorkCenterRuntime
{
    public required SimWorkCenterDef Def { get; init; }
    public int CurrentOutputBufferCount { get; set; }
}
