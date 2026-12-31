using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DFS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
        => _inventoryService = inventoryService;

    [HttpGet("materials")]
    public async Task<ActionResult<IReadOnlyList<MaterialDto>>> GetMaterials(CancellationToken ct)
        => Ok(await _inventoryService.GetMaterialsAsync(ct));

    [HttpPost("materials")]
    public async Task<ActionResult<MaterialDto>> CreateMaterial([FromBody] SaveMaterialRequest request, CancellationToken ct)
        => Ok(await _inventoryService.CreateMaterialAsync(request, ct));

    [HttpPut("materials/{id:guid}")]
    public async Task<ActionResult<MaterialDto>> UpdateMaterial(Guid id, [FromBody] SaveMaterialRequest request, CancellationToken ct)
        => Ok(await _inventoryService.UpdateMaterialAsync(id, request, ct));

    [HttpDelete("materials/{id:guid}")]
    public async Task<IActionResult> DeleteMaterial(Guid id, CancellationToken ct)
    {
        await _inventoryService.DeleteMaterialAsync(id, ct);
        return NoContent();
    }

    [HttpGet("warehouses")]
    public async Task<ActionResult<IReadOnlyList<WarehouseDto>>> GetWarehouses([FromQuery] Guid? factoryId, CancellationToken ct)
        => Ok(await _inventoryService.GetWarehousesAsync(factoryId, ct));

    [HttpPost("warehouses")]
    public async Task<ActionResult<WarehouseDto>> CreateWarehouse([FromBody] SaveWarehouseRequest request, CancellationToken ct)
        => Ok(await _inventoryService.CreateWarehouseAsync(request, ct));

    [HttpPut("warehouses/{id:guid}")]
    public async Task<ActionResult<WarehouseDto>> UpdateWarehouse(Guid id, [FromBody] SaveWarehouseRequest request, CancellationToken ct)
        => Ok(await _inventoryService.UpdateWarehouseAsync(id, request, ct));

    [HttpDelete("warehouses/{id:guid}")]
    public async Task<IActionResult> DeleteWarehouse(Guid id, CancellationToken ct)
    {
        await _inventoryService.DeleteWarehouseAsync(id, ct);
        return NoContent();
    }

    [HttpGet("stocks")]
    public async Task<ActionResult<IReadOnlyList<StockItemDto>>> GetStocks([FromQuery] Guid? warehouseId, CancellationToken ct)
        => Ok(await _inventoryService.GetStocksAsync(warehouseId, ct));

    [HttpGet("movements")]
    public async Task<ActionResult<IReadOnlyList<StockMovementDto>>> GetMovements([FromQuery] Guid? materialId, CancellationToken ct)
        => Ok(await _inventoryService.GetMovementsAsync(materialId, ct));

    [HttpPost("movements")]
    public async Task<ActionResult<StockMovementDto>> RecordMovement([FromBody] RecordStockMovementRequest request, CancellationToken ct)
        => Ok(await _inventoryService.RecordMovementAsync(request, ct));
}
