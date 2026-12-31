using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Simulation.Contracts;

namespace DFS.Application.DTOs.Simulation;

public sealed class SimulationRunEntity : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid FactoryId { get; set; }
    public Guid? FactoryVersionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public SimulationConfig Config { get; set; } = new();
    public string Status { get; set; } = "Created";
    public KpiReport? FinalKpis { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed record CreateSimulationRequest(
    Guid FactoryId,
    string Name,
    int Seed = 42,
    double DurationHours = 8.0,
    double SpeedMultiplier = 10.0,
    FailureModelType FailureModel = FailureModelType.ExponentialMtbf,
    PriorityRule? PriorityRuleOverride = null,
    bool RunImmediatelyToEnd = false);

public sealed record SimulationControlRequest(
    string Action, // Start, Pause, Resume, Reset, Step, SetSpeed
    double? SpeedMultiplier = null);

public sealed class ScenarioEntity : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid FactoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ScenarioOverrides Overrides { get; set; } = new();
    public ScenarioBatchSummary? LastBatchResult { get; set; }
}

public sealed record SaveScenarioRequest(
    Guid FactoryId,
    string Name,
    string? Description,
    ScenarioOverrides Overrides);

public sealed record RunScenarioBatchRequest(
    int[] Seeds,
    double DurationHours = 8.0);

public sealed record ScenarioSeedResult(
    int Seed,
    double BaselineOee,
    double ScenarioOee,
    double BaselineThroughput,
    double ScenarioThroughput,
    double BaselineUnitCost,
    double ScenarioUnitCost,
    double BaselineLeadTimeMin,
    double ScenarioLeadTimeMin);

public sealed record ScenarioBatchSummary(
    double AvgBaselineOee,
    double AvgScenarioOee,
    double AvgBaselineThroughput,
    double AvgScenarioThroughput,
    double AvgBaselineUnitCost,
    double AvgScenarioUnitCost,
    IReadOnlyList<ScenarioSeedResult> SeedResults,
    DateTime ExecutedAtUtc);
