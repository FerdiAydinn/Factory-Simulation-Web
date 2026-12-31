using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly IJsonDataStore _store;

    public HealthController(IJsonDataStore store)
    {
        _store = store;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get() => Ok(new
    {
        status = "Healthy",
        service = "DFS.Api",
        storageRoot = _store.GetStorageRootPath(),
        timestampUtc = DateTime.UtcNow
    });
}
