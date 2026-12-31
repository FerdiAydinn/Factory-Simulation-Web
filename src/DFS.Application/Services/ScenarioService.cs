using DFS.Application.Common;
using DFS.Application.DTOs.Simulation;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Simulation;
using DFS.Simulation.Contracts;

namespace DFS.Application.Services;

public interface IScenarioService
{
    Task<IReadOnlyList<ScenarioEntity>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<ScenarioEntity> CreateAsync(SaveScenarioRequest request, CancellationToken ct = default);
    Task<ScenarioEntity> RunBatchAsync(Guid scenarioId, RunScenarioBatchRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public sealed class ScenarioService : IScenarioService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;
    private readonly FactorySnapshotBuilder _snapshotBuilder;

    public ScenarioService(IJsonDataStore store, ITenantContext tenantContext, FactorySnapshotBuilder snapshotBuilder)
    {
        _store = store;
        _tenantContext = tenantContext;
        _snapshotBuilder = snapshotBuilder;
    }

    public async Task<IReadOnlyList<ScenarioEntity>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        var list = await _store.ReadCollectionAsync<ScenarioEntity>(CollectionPaths.Scenarios(orgId), ct);
        return list
            .Where(s => s.OrganizationId == orgId && (!factoryId.HasValue || s.FactoryId == factoryId))
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToList();
    }

    public async Task<ScenarioEntity> CreateAsync(SaveScenarioRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new DomainException("SCENARIO_NAME_INVALID", "Senaryo adı zorunludur.");

        return await _store.UpdateCollectionAsync<ScenarioEntity, ScenarioEntity>(
            CollectionPaths.Scenarios(orgId),
            list =>
            {
                var entity = new ScenarioEntity
                {
                    OrganizationId = orgId,
                    FactoryId = request.FactoryId,
                    Name = request.Name.Trim(),
                    Description = request.Description?.Trim(),
                    Overrides = request.Overrides,
                    CreatedBy = _tenantContext.Email
                };
                list.Add(entity);
                return (list, entity);
            },
            ct);
    }

    public async Task<ScenarioEntity> RunBatchAsync(Guid scenarioId, RunScenarioBatchRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var scenarios = await _store.ReadCollectionAsync<ScenarioEntity>(CollectionPaths.Scenarios(orgId), ct);
        var scenario = scenarios.FirstOrDefault(s => s.Id == scenarioId && s.OrganizationId == orgId)
            ?? throw new DomainException("SCENARIO_NOT_FOUND", "Senaryo bulunamadı.", 404);

        var snapshot = await _snapshotBuilder.BuildAsync(orgId, scenario.FactoryId, ct);
        int[] seeds = request.Seeds is { Length: > 0 } ? request.Seeds : new[] { 42, 101, 202 };
        double dur = request.DurationHours > 0 ? request.DurationHours : 8.0;

        var results = new List<ScenarioSeedResult>();
        foreach (int seed in seeds)
        {
            var baseRunner = new SimulationRunner();
            baseRunner.Initialize(new SimulationConfig(seed, dur, 100.0), snapshot);
            var baseKpi = baseRunner.RunToCompletion();

            var scenRunner = new SimulationRunner();
            scenRunner.Initialize(
                new SimulationConfig(seed, dur, 100.0, PriorityRuleOverride: scenario.Overrides.PriorityRuleOverride),
                snapshot,
                scenario.Overrides);
            var scenKpi = scenRunner.RunToCompletion();

            results.Add(new ScenarioSeedResult(
                seed,
                baseKpi.OeePercent,
                scenKpi.OeePercent,
                baseKpi.ThroughputPerHour,
                scenKpi.ThroughputPerHour,
                baseKpi.UnitCost,
                scenKpi.UnitCost,
                baseKpi.AvgLeadTimeMinutes,
                scenKpi.AvgLeadTimeMinutes));
        }

        var summary = new ScenarioBatchSummary(
            Math.Round(results.Average(r => r.BaselineOee), 2),
            Math.Round(results.Average(r => r.ScenarioOee), 2),
            Math.Round(results.Average(r => r.BaselineThroughput), 2),
            Math.Round(results.Average(r => r.ScenarioThroughput), 2),
            Math.Round(results.Average(r => r.BaselineUnitCost), 2),
            Math.Round(results.Average(r => r.ScenarioUnitCost), 2),
            results,
            DateTime.UtcNow);

        return await _store.UpdateCollectionAsync<ScenarioEntity, ScenarioEntity>(
            CollectionPaths.Scenarios(orgId),
            list =>
            {
                var target = list.First(s => s.Id == scenarioId);
                target.LastBatchResult = summary;
                target.UpdatedAtUtc = DateTime.UtcNow;
                return (list, target);
            },
            ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        await _store.UpdateCollectionAsync<ScenarioEntity, bool>(
            CollectionPaths.Scenarios(orgId),
            list =>
            {
                list.RemoveAll(s => s.Id == id && s.OrganizationId == orgId);
                return (list, true);
            },
            ct);
    }
}
