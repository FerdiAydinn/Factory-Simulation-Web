using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetAll([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _employeeService.GetAllAsync(factoryId, ct));

    [HttpGet("qualified")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetQualified([FromQuery] Guid machineId, CancellationToken ct)
        => Ok(await _employeeService.GetQualifiedForMachineAsync(machineId, ct));

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] SaveEmployeeRequest request, CancellationToken ct)
        => Ok(await _employeeService.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EmployeeDto>> Update(Guid id, [FromBody] SaveEmployeeRequest request, CancellationToken ct)
        => Ok(await _employeeService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _employeeService.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/absences")]
    public async Task<ActionResult<EmployeeDto>> AddAbsence(Guid id, [FromBody] AddAbsenceRequest request, CancellationToken ct)
        => Ok(await _employeeService.AddAbsenceAsync(id, request, ct));

    [HttpDelete("{id:guid}/absences/{absenceId:guid}")]
    public async Task<ActionResult<EmployeeDto>> RemoveAbsence(Guid id, Guid absenceId, CancellationToken ct)
        => Ok(await _employeeService.RemoveAbsenceAsync(id, absenceId, ct));
}
