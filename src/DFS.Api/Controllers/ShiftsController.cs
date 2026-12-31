using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ShiftsController : ControllerBase
{
    private readonly IShiftService _shiftService;

    public ShiftsController(IShiftService shiftService)
        => _shiftService = shiftService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> GetAll([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _shiftService.GetAllAsync(factoryId, ct));

    [HttpPost]
    public async Task<ActionResult<ShiftDto>> Create([FromBody] SaveShiftRequest request, CancellationToken ct)
        => Ok(await _shiftService.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ShiftDto>> Update(Guid id, [FromBody] SaveShiftRequest request, CancellationToken ct)
        => Ok(await _shiftService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _shiftService.DeleteAsync(id, ct);
        return NoContent();
    }
}
