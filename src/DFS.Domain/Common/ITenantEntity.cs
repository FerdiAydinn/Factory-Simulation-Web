namespace DFS.Domain.Common;

/// <summary>
/// Organizasyon bazlı veri izolasyonu gerektiren varlıklar için sözleşme.
/// </summary>
public interface ITenantEntity
{
    Guid OrganizationId { get; set; }
}
