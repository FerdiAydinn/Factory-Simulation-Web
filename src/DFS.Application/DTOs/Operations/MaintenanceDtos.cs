using DFS.Domain.Entities.Operations;

namespace DFS.Application.DTOs.Operations;

public sealed record MaintenanceRecordDto(
    Guid Id,
    Guid MachineId,
    string MachineCode,
    string MachineName,
    MaintenanceType Type,
    MaintenanceStatus Status,
    string Title,
    string? Description,
    DateTime ScheduledAtUtc,
    DateTime? CompletedAtUtc,
    double EstimatedDurationMinutes,
    Guid? SparePartMaterialId,
    string? SparePartCode,
    double SparePartQuantity,
    Guid? AssignedEmployeeId,
    string? AssignedEmployeeName,
    double Cost);

public sealed record CreateMaintenanceRequest(
    Guid MachineId,
    MaintenanceType Type,
    string Title,
    string? Description,
    DateTime ScheduledAtUtc,
    double EstimatedDurationMinutes,
    Guid? SparePartMaterialId,
    double SparePartQuantity,
    Guid? AssignedEmployeeId,
    double Cost);
