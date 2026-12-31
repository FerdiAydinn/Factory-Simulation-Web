using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MachinesController : ControllerBase
{
    private readonly IMachineService _machineService;

    public MachinesController(IMachineService machineService)
    {
        _machineService = machineService;
    }

    [HttpGet("templates")]
    public ActionResult<IReadOnlyList<MachineTemplateDto>> GetTemplates()
        => Ok(_machineService.GetLibraryTemplates());

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MachineDto>>> GetAll([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _machineService.GetAllAsync(factoryId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MachineDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _machineService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<MachineDto>> Create([FromBody] SaveMachineRequest request, CancellationToken ct)
    {
        var created = await _machineService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MachineDto>> Update(Guid id, [FromBody] SaveMachineRequest request, CancellationToken ct)
        => Ok(await _machineService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _machineService.DeleteAsync(id, ct);
        return NoContent();
    }
}
