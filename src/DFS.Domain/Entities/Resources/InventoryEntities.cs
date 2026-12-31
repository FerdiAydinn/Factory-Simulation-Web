using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Resources;

public class Material : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public MaterialType Type { get; set; } = MaterialType.RawMaterial;
    public string Unit { get; set; } = "Adet";
    public double MinimumStock { get; set; }
    public double SafetyStock { get; set; }
    public double LeadTimeHours { get; set; } = 24;
    public double UnitCost { get; set; }
}

public class Warehouse : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public double Capacity { get; set; } = 10000;
    public bool IsActive { get; set; } = true;
}

public class StockItem : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid MaterialId { get; set; }
    public string LotNumber { get; set; } = "LOT-GENEL";
    public double Quantity { get; set; }
    public double ReservedQuantity { get; set; }
}

public class StockMovement : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid MaterialId { get; set; }
    public StockMovementType Type { get; set; }
    public double Quantity { get; set; }
    public string LotNumber { get; set; } = "LOT-GENEL";
    public string? ReferenceNo { get; set; }
    public string? Notes { get; set; }
}
