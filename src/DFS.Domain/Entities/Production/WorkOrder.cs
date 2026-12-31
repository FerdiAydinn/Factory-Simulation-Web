using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Production;

public class WorkOrderOperationLog
{
    public int StepNumber { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public Guid WorkCenterId { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public double CompletedQuantity { get; set; }
}

/// <summary>
/// Üretim iş emri tanımı; öncelik kuralı, termin, rota ve operasyon kayıtlarını içerir.
/// </summary>
public class WorkOrder : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public double Quantity { get; set; }
    public double CompletedQuantity { get; set; }
    public double ScrapQuantity { get; set; }

    public PriorityRule PriorityRule { get; set; } = PriorityRule.FIFO;
    public int ManualPriority { get; set; } = 5;
    public DateTime DueDateUtc { get; set; } = DateTime.UtcNow.AddDays(3);
    public Guid? AssignedWorkCenterId { get; set; }
    public double TargetDurationMinutes { get; set; }

    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Planned;
    public List<WorkOrderOperationLog> OperationLogs { get; set; } = new();
}
