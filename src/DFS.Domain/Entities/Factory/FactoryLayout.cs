using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Factory;

/// <summary>
/// Bir fabrikanın belirli bir versiyonuna ait 2D/3D yerleşim planı.
/// </summary>
public class FactoryLayout : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid FactoryId { get; set; }
    public Guid FactoryVersionId { get; set; }
    public double GridSizeMeters { get; set; } = 1.0;
    public List<LayoutNode> Nodes { get; set; } = new();
    public List<LayoutConnection> Connections { get; set; } = new();
}

public class LayoutNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public LayoutObjectType Type { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 80;
    public double Height { get; set; } = 60;
    public double RotationDeg { get; set; }
    public string? ColorHex { get; set; }
    public Guid? LinkedMachineId { get; set; }
    public Guid? LinkedWorkCenterId { get; set; }
}

public class LayoutConnection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceNodeId { get; set; }
    public Guid TargetNodeId { get; set; }
    public double TransportTimeSec { get; set; } = 5.0;
    public int Capacity { get; set; } = 10;
    public ConnectionDirection Direction { get; set; } = ConnectionDirection.Forward;
    public string? Label { get; set; }
}
