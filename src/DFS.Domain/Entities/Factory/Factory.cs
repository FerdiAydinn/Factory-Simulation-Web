using DFS.Domain.Common;

namespace DFS.Domain.Entities.Factory;

/// <summary>
/// Organizasyona ait sanal fabrika tanımı.
/// </summary>
public class Factory : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public string Industry { get; set; } = "Genel İmalat";
    public double WidthMeters { get; set; } = 120;
    public double LengthMeters { get; set; } = 80;
    public string TimeZoneId { get; set; } = "Europe/Istanbul";
    public string Currency { get; set; } = "TRY";
    public Guid? ActiveVersionId { get; set; }
    public bool IsActive { get; set; } = true;
}
