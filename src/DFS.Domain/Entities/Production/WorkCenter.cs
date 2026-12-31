using DFS.Domain.Common;

namespace DFS.Domain.Entities.Production;

/// <summary>
/// Birden fazla makineyi gruplayan, tampon ve vardiya kurallarına sahip iş merkezi / üretim hattı.
/// </summary>
public class WorkCenter : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int Capacity { get; set; } = 1;
    public int RequiredOperators { get; set; } = 1;
    public int InputBufferCapacity { get; set; } = 20;
    public int OutputBufferCapacity { get; set; } = 20;
    public int Priority { get; set; } = 5;

    public List<Guid> MachineIds { get; set; } = new();
    public List<Guid> AlternativeWorkCenterIds { get; set; } = new();
    public List<Guid> ShiftIds { get; set; } = new();
}
