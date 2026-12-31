using DFS.Domain.Common;

namespace DFS.Domain.Entities.Operations;

public enum MaintenanceType
{
    Planned = 1,
    Unplanned = 2
}

public enum MaintenanceStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public class MaintenanceRecord : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid MachineId { get; set; }
    public MaintenanceType Type { get; set; } = MaintenanceType.Planned;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public double EstimatedDurationMinutes { get; set; } = 45;
    public Guid? SparePartMaterialId { get; set; }
    public double SparePartQuantity { get; set; }
    public Guid? AssignedEmployeeId { get; set; }
    public double Cost { get; set; }
}
