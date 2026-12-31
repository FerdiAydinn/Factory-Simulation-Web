using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Resources;

public sealed record MaterialDto(
    Guid Id,
    string Code,
    string Name,
    MaterialType Type,
    string Unit,
    double MinimumStock,
    double SafetyStock,
    double LeadTimeHours,
    double UnitCost,
    DateTime CreatedAtUtc);

public sealed record SaveMaterialRequest(
    string Code,
    string Name,
    MaterialType Type,
    string Unit,
    double MinimumStock,
    double SafetyStock,
    double LeadTimeHours,
    double UnitCost);

public sealed record WarehouseDto(
    Guid Id,
    Guid? FactoryId,
    string Code,
    string Name,
    string? Location,
    double Capacity,
    bool IsActive);

public sealed record SaveWarehouseRequest(
    Guid? FactoryId,
    string Code,
    string Name,
    string? Location,
    double Capacity,
    bool IsActive = true);

public sealed record StockItemDto(
    Guid Id,
    Guid WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    MaterialType MaterialType,
    string Unit,
    string LotNumber,
    double Quantity,
    double ReservedQuantity,
    double MinimumStock,
    double SafetyStock,
    bool IsBelowMinimum,
    bool IsBelowSafety);

public sealed record StockMovementDto(
    Guid Id,
    Guid WarehouseId,
    string WarehouseCode,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    StockMovementType Type,
    double Quantity,
    string LotNumber,
    string? ReferenceNo,
    string? Notes,
    DateTime CreatedAtUtc,
    string? CreatedBy);

public sealed record RecordStockMovementRequest(
    Guid WarehouseId,
    Guid MaterialId,
    StockMovementType Type,
    double Quantity,
    string LotNumber = "LOT-GENEL",
    string? ReferenceNo = null,
    string? Notes = null);
