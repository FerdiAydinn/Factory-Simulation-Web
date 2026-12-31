using DFS.Application.DTOs.Organizations;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;

    public OrganizationsController(IOrganizationService organizationService)
    {
        _organizationService = organizationService;
    }

    [HttpGet("current")]
    public async Task<ActionResult<OrganizationDto>> GetCurrent(CancellationToken ct)
        => Ok(await _organizationService.GetCurrentAsync(ct));

    [HttpPut("current")]
    public async Task<ActionResult<OrganizationDto>> UpdateCurrent([FromBody] UpdateOrganizationRequest request, CancellationToken ct)
        => Ok(await _organizationService.UpdateCurrentAsync(request, ct));
}
