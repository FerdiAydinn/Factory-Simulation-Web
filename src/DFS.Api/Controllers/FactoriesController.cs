using DFS.Application.DTOs.Factories;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class FactoriesController : ControllerBase
{
    private readonly IFactoryService _factoryService;

    public FactoriesController(IFactoryService factoryService)
    {
        _factoryService = factoryService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FactoryDto>>> GetAll(CancellationToken ct)
        => Ok(await _factoryService.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FactoryDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _factoryService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<FactoryDto>> Create([FromBody] CreateFactoryRequest request, CancellationToken ct)
    {
        var created = await _factoryService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FactoryDto>> Update(Guid id, [FromBody] UpdateFactoryRequest request, CancellationToken ct)
        => Ok(await _factoryService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _factoryService.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<ActionResult<IReadOnlyList<FactoryVersionDto>>> GetVersions(Guid id, CancellationToken ct)
        => Ok(await _factoryService.GetVersionsAsync(id, ct));

    [HttpPost("{id:guid}/versions")]
    public async Task<ActionResult<FactoryVersionDto>> CreateVersion(
        Guid id,
        [FromBody] CreateFactoryVersionRequest request,
        CancellationToken ct)
        => Ok(await _factoryService.CreateVersionAsync(id, request, ct));

    [HttpPost("{id:guid}/versions/{versionId:guid}/lock")]
    public async Task<ActionResult<FactoryVersionDto>> LockVersion(Guid id, Guid versionId, CancellationToken ct)
        => Ok(await _factoryService.LockVersionAsync(id, versionId, ct));

    [HttpPost("{id:guid}/versions/{versionId:guid}/activate")]
    public async Task<ActionResult<FactoryDto>> SetActiveVersion(Guid id, Guid versionId, CancellationToken ct)
        => Ok(await _factoryService.SetActiveVersionAsync(id, versionId, ct));

    [HttpGet("{id:guid}/readiness")]
    public async Task<ActionResult<FactoryReadinessDto>> GetReadiness(Guid id, CancellationToken ct)
        => Ok(await _factoryService.GetReadinessAsync(id, ct));
}
