using DFS.Api.Services;
using DFS.Application.Common;
using DFS.Application.DTOs.Simulation;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Enums;
using DFS.Simulation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SimulationsController : ControllerBase
{
    private readonly SimulationBackgroundManager _manager;
    private readonly FactorySnapshotBuilder _snapshotBuilder;
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public SimulationsController(
        SimulationBackgroundManager manager,
        FactorySnapshotBuilder snapshotBuilder,
        IJsonDataStore store,
        ITenantContext tenantContext)
    {
        _manager = manager;
        _snapshotBuilder = snapshotBuilder;
        _store = store;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SimulationRunEntity>>> GetRuns([FromQuery] Guid? factoryId, CancellationToken ct)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        var runs = await _store.ReadCollectionAsync<SimulationRunEntity>(CollectionPaths.SimulationRuns(orgId), ct);
        return Ok(runs
            .Where(r => r.OrganizationId == orgId && (!factoryId.HasValue || r.FactoryId == factoryId))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SimulationRunEntity>> Create([FromBody] CreateSimulationRequest request, CancellationToken ct)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        var snapshot = await _snapshotBuilder.BuildAsync(orgId, request.FactoryId, ct);
        var run = await _manager.CreateRunAsync(orgId, _tenantContext.Email ?? "system", request, snapshot, ct);
        return Ok(run);
    }

    [HttpPost("{runId:guid}/control")]
    public async Task<ActionResult<SimulationLiveState>> Control(Guid runId, [FromBody] SimulationControlRequest request, CancellationToken ct)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();
        return Ok(await _manager.ControlAsync(orgId, runId, request, ct));
    }

    [HttpPost("{runId:guid}/inject-event")]
    public async Task<ActionResult<SimulationLiveState>> InjectEvent(Guid runId, [FromBody] ManualEventRequest request, CancellationToken ct)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();
        return Ok(await _manager.InjectManualEventAsync(orgId, runId, request, ct));
    }

    [HttpGet("{runId:guid}/state")]
    public ActionResult<SimulationLiveState> GetState(Guid runId)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        return Ok(_manager.GetLiveState(orgId, runId));
    }
}
