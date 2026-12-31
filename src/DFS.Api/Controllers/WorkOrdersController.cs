using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/work-orders")]
[Authorize]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly IWorkOrderService _workOrderService;

    public WorkOrdersController(IWorkOrderService workOrderService)
        => _workOrderService = workOrderService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkOrderDto>>> GetAll(
        [FromQuery] Guid? factoryId,
        [FromQuery] PriorityRule? sortByRule,
        CancellationToken ct)
        => Ok(await _workOrderService.GetAllAsync(factoryId, sortByRule, ct));

    [HttpPost]
    public async Task<ActionResult<WorkOrderDto>> Create([FromBody] SaveWorkOrderRequest request, CancellationToken ct)
        => Ok(await _workOrderService.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<WorkOrderDto>> Update(Guid id, [FromBody] SaveWorkOrderRequest request, CancellationToken ct)
        => Ok(await _workOrderService.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/status")]
    public async Task<ActionResult<WorkOrderDto>> ChangeStatus(Guid id, [FromQuery] WorkOrderStatus status, CancellationToken ct)
        => Ok(await _workOrderService.ChangeStatusAsync(id, status, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _workOrderService.DeleteAsync(id, ct);
        return NoContent();
    }
}
