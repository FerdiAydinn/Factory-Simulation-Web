using DFS.Domain.Common;

namespace DFS.Domain.Entities.Factory;

/// <summary>
/// Fabrika konfigürasyonunun versiyonlanmış anlık görüntüsü.
/// Simülasyonlar kilitli (yayınlanmış) versiyonlar üzerinde çalıştırılır.
/// </summary>
public class FactoryVersion : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid FactoryId { get; set; }
    public int VersionNumber { get; set; }
    public string VersionTag { get; set; } = "v1.0";
    public string? Notes { get; set; }
    public bool IsLocked { get; set; }
    public DateTime? LockedAtUtc { get; set; }
    public string? LockedBy { get; set; }
}
