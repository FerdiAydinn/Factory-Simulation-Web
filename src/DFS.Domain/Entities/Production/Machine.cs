using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Production;

public class ProductCycleTime
{
    public string ProductCode { get; set; } = string.Empty;
    public double CycleTimeSec { get; set; }
}

/// <summary>
/// Hazır kütüphaneden veya özel olarak tanımlanan üretim makinesi.
/// </summary>
public class Machine : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public MachineType Type { get; set; } = MachineType.CNC;
    public bool IsTemplate { get; set; }
    public MachineState InitialState { get; set; } = MachineState.Idle;

    public double DefaultCycleTimeSec { get; set; } = 30.0;
    public List<ProductCycleTime> ProductCycleTimes { get; set; } = new();
    public double SetupTimeSec { get; set; } = 300.0;
    public int Capacity { get; set; } = 1;

    public int RequiredOperators { get; set; } = 1;
    public int MinOperatorSkillLevel { get; set; } = 2;

    public double EnergyConsumptionKw { get; set; } = 15.0;
    public double HourlyCost { get; set; } = 450.0;

    public double MtbfHours { get; set; } = 120.0;
    public double MttrMinutes { get; set; } = 45.0;
    public double ScrapRatePercent { get; set; } = 1.5;
    public double MaintenancePeriodHours { get; set; } = 250.0;

    public List<Guid> AlternativeMachineIds { get; set; } = new();
}
