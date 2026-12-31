using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Production;

public sealed record WorkOrderMaterialReqDto(
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    string Unit,
    double RequiredQuantity);

public sealed record WorkOrderOperationLogDto(
    int StepNumber,
    string OperationName,
    Guid WorkCenterId,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    double CompletedQuantity);

public sealed record WorkOrderDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string OrderNumber,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    double Quantity,
    double CompletedQuantity,
    double ScrapQuantity,
    PriorityRule PriorityRule,
    int ManualPriority,
    DateTime DueDateUtc,
    Guid? AssignedWorkCenterId,
    string? AssignedWorkCenterCode,
    double TargetDurationMinutes,
    WorkOrderStatus Status,
    IReadOnlyList<WorkOrderMaterialReqDto> MaterialRequirements,
    IReadOnlyList<WorkOrderOperationLogDto> OperationLogs,
    DateTime CreatedAtUtc);

public sealed record SaveWorkOrderRequest(
    Guid? FactoryId,
    string OrderNumber,
    Guid ProductId,
    double Quantity,
    PriorityRule PriorityRule,
    int ManualPriority,
    DateTime DueDateUtc,
    Guid? AssignedWorkCenterId,
    WorkOrderStatus Status = WorkOrderStatus.Planned);
