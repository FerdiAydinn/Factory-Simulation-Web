using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/work-centers")]
[Authorize]
public sealed class WorkCentersController : ControllerBase
{
    private readonly IWorkCenterService _workCenterService;

    public WorkCentersController(IWorkCenterService workCenterService)
    {
        _workCenterService = workCenterService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkCenterDto>>> GetAll([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _workCenterService.GetAllAsync(factoryId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkCenterDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _workCenterService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<WorkCenterDto>> Create([FromBody] SaveWorkCenterRequest request, CancellationToken ct)
    {
        var created = await _workCenterService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<WorkCenterDto>> Update(Guid id, [FromBody] SaveWorkCenterRequest request, CancellationToken ct)
        => Ok(await _workCenterService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _workCenterService.DeleteAsync(id, ct);
        return NoContent();
    }
}
