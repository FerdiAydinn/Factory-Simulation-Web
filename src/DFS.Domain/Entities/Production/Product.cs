using DFS.Domain.Common;

namespace DFS.Domain.Entities.Production;

public class BomItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MaterialId { get; set; }
    public double QuantityPerUnit { get; set; } = 1.0;
    public double ScrapFactorPercent { get; set; }
    public string? Notes { get; set; }
}

public class RouteStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int StepNumber { get; set; } = 10;
    public string OperationName { get; set; } = string.Empty;
    public Guid WorkCenterId { get; set; }
    public Guid? PreferredMachineId { get; set; }
    public double SetupTimeSec { get; set; }
    public double CycleTimeSec { get; set; } = 30.0;
    public int RequiredOperators { get; set; } = 1;
    public double TransportTimeToNextSec { get; set; } = 5.0;
    public string? Notes { get; set; }
}

/// <summary>
/// Üretilen ürün kartı, ürün reçetesi (BOM) ve operasyon rotası.
/// </summary>
public class Product : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Mamul";
    public string Unit { get; set; } = "Adet";
    public double SellingPrice { get; set; }
    public bool IsActive { get; set; } = true;

    public List<BomItem> BomItems { get; set; } = new();
    public List<RouteStep> RouteSteps { get; set; } = new();
}
