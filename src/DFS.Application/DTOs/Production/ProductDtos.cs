namespace DFS.Application.DTOs.Production;

public sealed record BomItemDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    string Unit,
    double QuantityPerUnit,
    double ScrapFactorPercent,
    double UnitCost,
    string? Notes);

public sealed record SaveBomItemRequest(
    Guid MaterialId,
    double QuantityPerUnit,
    double ScrapFactorPercent = 0,
    string? Notes = null);

public sealed record RouteStepDto(
    Guid Id,
    int StepNumber,
    string OperationName,
    Guid WorkCenterId,
    string WorkCenterCode,
    string WorkCenterName,
    Guid? PreferredMachineId,
    string? PreferredMachineCode,
    double SetupTimeSec,
    double CycleTimeSec,
    int RequiredOperators,
    double TransportTimeToNextSec,
    string? Notes);

public sealed record SaveRouteStepRequest(
    int StepNumber,
    string OperationName,
    Guid WorkCenterId,
    Guid? PreferredMachineId,
    double SetupTimeSec,
    double CycleTimeSec,
    int RequiredOperators,
    double TransportTimeToNextSec = 5,
    string? Notes = null);

public sealed record ProductDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string Code,
    string Name,
    string? Description,
    string Category,
    string Unit,
    double SellingPrice,
    double EstimatedMaterialCost,
    double TotalCycleTimeSec,
    double TotalSetupTimeSec,
    bool IsActive,
    IReadOnlyList<BomItemDto> BomItems,
    IReadOnlyList<RouteStepDto> RouteSteps,
    DateTime CreatedAtUtc);

public sealed record SaveProductRequest(
    Guid? FactoryId,
    string Code,
    string Name,
    string? Description,
    string Category,
    string Unit,
    double SellingPrice,
    bool IsActive,
    IReadOnlyList<SaveBomItemRequest>? BomItems,
    IReadOnlyList<SaveRouteStepRequest>? RouteSteps);
