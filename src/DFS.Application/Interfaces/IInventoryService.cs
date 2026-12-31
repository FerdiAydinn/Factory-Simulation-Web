using DFS.Application.DTOs.Resources;

namespace DFS.Application.Interfaces;

public interface IInventoryService
{
    Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync(CancellationToken ct = default);
    Task<MaterialDto> CreateMaterialAsync(SaveMaterialRequest request, CancellationToken ct = default);
    Task<MaterialDto> UpdateMaterialAsync(Guid id, SaveMaterialRequest request, CancellationToken ct = default);
    Task DeleteMaterialAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<WarehouseDto> CreateWarehouseAsync(SaveWarehouseRequest request, CancellationToken ct = default);
    Task<WarehouseDto> UpdateWarehouseAsync(Guid id, SaveWarehouseRequest request, CancellationToken ct = default);
    Task DeleteWarehouseAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<StockItemDto>> GetStocksAsync(Guid? warehouseId = null, CancellationToken ct = default);
    Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(Guid? materialId = null, CancellationToken ct = default);
    Task<StockMovementDto> RecordMovementAsync(RecordStockMovementRequest request, CancellationToken ct = default);
}
