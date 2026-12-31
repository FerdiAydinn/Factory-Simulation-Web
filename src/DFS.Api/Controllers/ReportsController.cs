using DFS.Api.Services;
using DFS.Application.Common;
using DFS.Application.DTOs.Simulation;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Simulation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;
    private readonly SimulationBackgroundManager _manager;

    public ReportsController(IJsonDataStore store, ITenantContext tenantContext, SimulationBackgroundManager manager)
    {
        _store = store;
        _tenantContext = tenantContext;
        _manager = manager;
    }

    [HttpGet("{runId:guid}/kpis")]
    public async Task<ActionResult<KpiReport>> GetKpis(Guid runId, CancellationToken ct)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var runs = await _store.ReadCollectionAsync<SimulationRunEntity>(CollectionPaths.SimulationRuns(orgId), ct);
        var run = runs.FirstOrDefault(r => r.Id == runId && r.OrganizationId == orgId)
            ?? throw new DomainException("RUN_NOT_FOUND", "Simülasyon kaydı bulunamadı.", 404);

        if (run.FinalKpis is not null)
            return Ok(run.FinalKpis);

        return Ok(_manager.GetLiveKpis(orgId, runId));
    }
}
