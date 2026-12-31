namespace DFS.Domain.Enums;

/// <summary>
/// 2D/3D Fabrika Tasarımcısında desteklenen 11 yerleşim nesnesi tipi.
/// </summary>
public enum LayoutObjectType
{
    FactoryArea = 1,
    ProductionLine = 2,
    Workstation = 3,
    Machine = 4,
    Conveyor = 5,
    Robot = 6,
    Warehouse = 7,
    BufferZone = 8,
    QualityControl = 9,
    MaintenanceArea = 10,
    ShippingArea = 11
}

public enum ConnectionDirection
{
    Forward = 1,
    Bidirectional = 2
}
