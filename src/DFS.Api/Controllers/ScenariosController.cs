using DFS.Application.DTOs.Simulation;
using DFS.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ScenariosController : ControllerBase
{
    private readonly IScenarioService _service;

    public ScenariosController(IScenarioService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ScenarioEntity>>> GetAll([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _service.GetAllAsync(factoryId, ct));

    [HttpPost]
    public async Task<ActionResult<ScenarioEntity>> Create([FromBody] SaveScenarioRequest request, CancellationToken ct)
        => Ok(await _service.CreateAsync(request, ct));

    [HttpPost("{id:guid}/run-batch")]
    public async Task<ActionResult<ScenarioEntity>> RunBatch(Guid id, [FromBody] RunScenarioBatchRequest request, CancellationToken ct)
        => Ok(await _service.RunBatchAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
