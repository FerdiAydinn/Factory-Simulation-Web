using DFS.Application.Common;
using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public InventoryService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync(CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        var list = await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct);
        return list.Where(m => m.OrganizationId == orgId).OrderBy(m => m.Code).Select(MapMaterial).ToList();
    }

    public async Task<MaterialDto> CreateMaterialAsync(SaveMaterialRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";
        ValidateMaterial(request);
        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Material, Material>(
            CollectionPaths.Materials(orgId),
            list =>
            {
                if (list.Any(m => m.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("MATERIAL_CODE_EXISTS", $"'{code}' malzeme kodu zaten kayıtlı.", 409);
                var entity = new Material { OrganizationId = orgId, CreatedBy = actor };
                ApplyMaterial(entity, request, code);
                list.Add(entity);
                return (list, entity);
            },
            ct);
        return MapMaterial(created);
    }

    public async Task<MaterialDto> UpdateMaterialAsync(Guid id, SaveMaterialRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";
        ValidateMaterial(request);
        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Material, Material>(
            CollectionPaths.Materials(orgId),
            list =>
            {
                var target = list.FirstOrDefault(m => m.Id == id && m.OrganizationId == orgId)
                    ?? throw new DomainException("MATERIAL_NOT_FOUND", "Malzeme bulunamadı.", 404);
                if (list.Any(m => m.Id != id && m.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("MATERIAL_CODE_EXISTS", $"'{code}' malzeme kodu başka bir kartta kullanılıyor.", 409);
                ApplyMaterial(target, request, code);
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);
        return MapMaterial(updated);
    }

    public async Task DeleteMaterialAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var stocks = await _store.ReadCollectionAsync<StockItem>(CollectionPaths.Stocks(orgId), ct);
        if (stocks.Any(s => s.MaterialId == id && s.Quantity > 0))
            throw new DomainException("MATERIAL_IN_USE", "Stoğu bulunan malzeme kartı silinemez.", 409);

        var products = await _store.ReadCollectionAsync<DFS.Domain.Entities.Production.Product>(CollectionPaths.Products(orgId), ct);
        if (products.Any(p => p.BomItems.Any(b => b.MaterialId == id)))
            throw new DomainException("MATERIAL_IN_BOM", "Bir ürün reçetesinde (BOM) kullanılan malzeme silinemez.", 409);

        await _store.UpdateCollectionAsync<Material, bool>(
            CollectionPaths.Materials(orgId),
            list =>
            {
                var target = list.FirstOrDefault(m => m.Id == id && m.OrganizationId == orgId)
                    ?? throw new DomainException("MATERIAL_NOT_FOUND", "Malzeme bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        var list = await _store.ReadCollectionAsync<Warehouse>(CollectionPaths.Warehouses(orgId), ct);
        return list
            .Where(w => w.OrganizationId == orgId && (!factoryId.HasValue || w.FactoryId == factoryId || w.FactoryId == null))
            .OrderBy(w => w.Code)
            .Select(MapWarehouse)
            .ToList();
    }

    public async Task<WarehouseDto> CreateWarehouseAsync(SaveWarehouseRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
            throw new DomainException("WAREHOUSE_FIELDS_INVALID", "Depo kodu ve adı zorunludur.");
        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Warehouse, Warehouse>(
            CollectionPaths.Warehouses(orgId),
            list =>
            {
                if (list.Any(w => w.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("WAREHOUSE_CODE_EXISTS", $"'{code}' depo kodu zaten kayıtlı.", 409);
                var entity = new Warehouse
                {
                    OrganizationId = orgId,
                    FactoryId = request.FactoryId,
                    Code = code,
                    Name = request.Name.Trim(),
                    Location = request.Location?.Trim(),
                    Capacity = request.Capacity > 0 ? request.Capacity : 10000,
                    IsActive = request.IsActive,
                    CreatedBy = actor
                };
                list.Add(entity);
                return (list, entity);
            },
            ct);
        return MapWarehouse(created);
    }

    public async Task<WarehouseDto> UpdateWarehouseAsync(Guid id, SaveWarehouseRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
            throw new DomainException("WAREHOUSE_FIELDS_INVALID", "Depo kodu ve adı zorunludur.");
        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Warehouse, Warehouse>(
            CollectionPaths.Warehouses(orgId),
            list =>
            {
                var target = list.FirstOrDefault(w => w.Id == id && w.OrganizationId == orgId)
                    ?? throw new DomainException("WAREHOUSE_NOT_FOUND", "Depo bulunamadı.", 404);
                target.FactoryId = request.FactoryId;
                target.Code = code;
                target.Name = request.Name.Trim();
                target.Location = request.Location?.Trim();
                target.Capacity = request.Capacity > 0 ? request.Capacity : target.Capacity;
                target.IsActive = request.IsActive;
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);
        return MapWarehouse(updated);
    }

    public async Task DeleteWarehouseAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var stocks = await _store.ReadCollectionAsync<StockItem>(CollectionPaths.Stocks(orgId), ct);
        if (stocks.Any(s => s.WarehouseId == id && s.Quantity > 0))
            throw new DomainException("WAREHOUSE_IN_USE", "İçerisinde stok bulunan depo silinemez.", 409);

        await _store.UpdateCollectionAsync<Warehouse, bool>(
            CollectionPaths.Warehouses(orgId),
            list =>
            {
                var target = list.FirstOrDefault(w => w.Id == id && w.OrganizationId == orgId)
                    ?? throw new DomainException("WAREHOUSE_NOT_FOUND", "Depo bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    public async Task<IReadOnlyList<StockItemDto>> GetStocksAsync(Guid? warehouseId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var stocks = await _store.ReadCollectionAsync<StockItem>(CollectionPaths.Stocks(orgId), ct);
        var warehouses = (await _store.ReadCollectionAsync<Warehouse>(CollectionPaths.Warehouses(orgId), ct))
            .ToDictionary(w => w.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct))
            .ToDictionary(m => m.Id);

        return stocks
            .Where(s => s.OrganizationId == orgId && (!warehouseId.HasValue || s.WarehouseId == warehouseId))
            .Select(s =>
            {
                warehouses.TryGetValue(s.WarehouseId, out var wh);
                materials.TryGetValue(s.MaterialId, out var mat);
                double min = mat?.MinimumStock ?? 0;
                double safety = mat?.SafetyStock ?? 0;
                return new StockItemDto(
                    s.Id,
                    s.WarehouseId,
                    wh?.Code ?? "-",
                    wh?.Name ?? "-",
                    s.MaterialId,
                    mat?.Code ?? "-",
                    mat?.Name ?? "-",
                    mat?.Type ?? MaterialType.RawMaterial,
                    mat?.Unit ?? "Adet",
                    s.LotNumber,
                    s.Quantity,
                    s.ReservedQuantity,
                    min,
                    safety,
                    s.Quantity < min,
                    s.Quantity < safety);
            })
            .OrderBy(s => s.WarehouseCode)
            .ThenBy(s => s.MaterialCode)
            .ToList();
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(Guid? materialId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var movements = await _store.ReadCollectionAsync<StockMovement>(CollectionPaths.StockMovements(orgId), ct);
        var warehouses = (await _store.ReadCollectionAsync<Warehouse>(CollectionPaths.Warehouses(orgId), ct))
            .ToDictionary(w => w.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct))
            .ToDictionary(m => m.Id);

        return movements
            .Where(m => m.OrganizationId == orgId && (!materialId.HasValue || m.MaterialId == materialId))
            .OrderByDescending(m => m.CreatedAtUtc)
            .Select(m =>
            {
                warehouses.TryGetValue(m.WarehouseId, out var wh);
                materials.TryGetValue(m.MaterialId, out var mat);
                return new StockMovementDto(
                    m.Id,
                    m.WarehouseId,
                    wh?.Code ?? "-",
                    m.MaterialId,
                    mat?.Code ?? "-",
                    mat?.Name ?? "-",
                    m.Type,
                    m.Quantity,
                    m.LotNumber,
                    m.ReferenceNo,
                    m.Notes,
                    m.CreatedAtUtc,
                    m.CreatedBy);
            })
            .ToList();
    }

    public async Task<StockMovementDto> RecordMovementAsync(RecordStockMovementRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        if (request.Quantity <= 0)
            throw new DomainException("MOVEMENT_QTY_INVALID", "Miktar sıfırdan büyük olmalıdır.");

        var warehouses = await _store.ReadCollectionAsync<Warehouse>(CollectionPaths.Warehouses(orgId), ct);
        var wh = warehouses.FirstOrDefault(w => w.Id == request.WarehouseId && w.OrganizationId == orgId)
            ?? throw new DomainException("WAREHOUSE_NOT_FOUND", "Depo bulunamadı.", 404);

        var materials = await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct);
        var mat = materials.FirstOrDefault(m => m.Id == request.MaterialId && m.OrganizationId == orgId)
            ?? throw new DomainException("MATERIAL_NOT_FOUND", "Malzeme bulunamadı.", 404);

        string lot = string.IsNullOrWhiteSpace(request.LotNumber) ? "LOT-GENEL" : request.LotNumber.Trim().ToUpperInvariant();
        bool isDeduction = request.Type is StockMovementType.Outbound or StockMovementType.ProductionConsumption;

        await _store.UpdateCollectionAsync<StockItem, bool>(
            CollectionPaths.Stocks(orgId),
            stocks =>
            {
                var item = stocks.FirstOrDefault(s =>
                    s.WarehouseId == wh.Id &&
                    s.MaterialId == mat.Id &&
                    s.LotNumber.Equals(lot, StringComparison.OrdinalIgnoreCase));

                if (isDeduction)
                {
                    if (item is null || item.Quantity < request.Quantity)
                        throw new DomainException("INSUFFICIENT_STOCK", $"Yetersiz stok: '{mat.Code}' ({lot}) mevcut={item?.Quantity ?? 0}, istenen={request.Quantity}.", 409);
                    item.Quantity -= request.Quantity;
                    item.UpdatedAtUtc = DateTime.UtcNow;
                }
                else
                {
                    if (item is null)
                    {
                        item = new StockItem
                        {
                            OrganizationId = orgId,
                            WarehouseId = wh.Id,
                            MaterialId = mat.Id,
                            LotNumber = lot,
                            Quantity = request.Quantity,
                            CreatedBy = actor
                        };
                        stocks.Add(item);
                    }
                    else
                    {
                        item.Quantity += request.Quantity;
                        item.UpdatedAtUtc = DateTime.UtcNow;
                    }
                }
                return (stocks, true);
            },
            ct);

        var movement = await _store.UpdateCollectionAsync<StockMovement, StockMovement>(
            CollectionPaths.StockMovements(orgId),
            list =>
            {
                var entry = new StockMovement
                {
                    OrganizationId = orgId,
                    WarehouseId = wh.Id,
                    MaterialId = mat.Id,
                    Type = request.Type,
                    Quantity = request.Quantity,
                    LotNumber = lot,
                    ReferenceNo = request.ReferenceNo?.Trim(),
                    Notes = request.Notes?.Trim(),
                    CreatedBy = actor
                };
                list.Add(entry);
                return (list, entry);
            },
            ct);

        return new StockMovementDto(
            movement.Id,
            wh.Id,
            wh.Code,
            mat.Id,
            mat.Code,
            mat.Name,
            movement.Type,
            movement.Quantity,
            movement.LotNumber,
            movement.ReferenceNo,
            movement.Notes,
            movement.CreatedAtUtc,
            movement.CreatedBy);
    }

    private static void ValidateMaterial(SaveMaterialRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            throw new DomainException("MATERIAL_FIELDS_INVALID", "Malzeme kodu ve adı zorunludur.");
        if (req.MinimumStock < 0 || req.SafetyStock < 0 || req.LeadTimeHours < 0 || req.UnitCost < 0)
            throw new DomainException("MATERIAL_VALUE_NEGATIVE", "Stok, süre ve maliyet değerleri negatif olamaz.");
    }

    private static void ApplyMaterial(Material target, SaveMaterialRequest req, string normalizedCode)
    {
        target.Code = normalizedCode;
        target.Name = req.Name.Trim();
        target.Type = req.Type;
        target.Unit = string.IsNullOrWhiteSpace(req.Unit) ? "Adet" : req.Unit.Trim();
        target.MinimumStock = req.MinimumStock;
        target.SafetyStock = req.SafetyStock;
        target.LeadTimeHours = req.LeadTimeHours;
        target.UnitCost = req.UnitCost;
    }

    private static MaterialDto MapMaterial(Material m) =>
        new(m.Id, m.Code, m.Name, m.Type, m.Unit, m.MinimumStock, m.SafetyStock, m.LeadTimeHours, m.UnitCost, m.CreatedAtUtc);

    private static WarehouseDto MapWarehouse(Warehouse w) =>
        new(w.Id, w.FactoryId, w.Code, w.Name, w.Location, w.Capacity, w.IsActive);
}
