using DFS.Application.DTOs.Layouts;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/factories/{factoryId:guid}/layout")]
[Authorize]
public sealed class LayoutController : ControllerBase
{
    private readonly ILayoutService _layoutService;

    public LayoutController(ILayoutService layoutService)
    {
        _layoutService = layoutService;
    }

    [HttpGet]
    public async Task<ActionResult<FactoryLayoutDto>> Get(
        Guid factoryId,
        [FromQuery] Guid? versionId,
        CancellationToken ct)
        => Ok(await _layoutService.GetLayoutAsync(factoryId, versionId, ct));

    [HttpPut]
    public async Task<ActionResult<FactoryLayoutDto>> Save(
        Guid factoryId,
        [FromBody] SaveLayoutRequest request,
        CancellationToken ct)
        => Ok(await _layoutService.SaveLayoutAsync(factoryId, request, ct));
}
