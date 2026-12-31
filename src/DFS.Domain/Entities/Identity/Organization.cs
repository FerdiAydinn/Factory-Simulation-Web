using DFS.Domain.Common;

namespace DFS.Domain.Entities.Identity;

/// <summary>
/// Çoklu kiracı (multi-tenant) izolasyonu sağlayan organizasyon varlığı.
/// </summary>
public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Industry { get; set; }
    public string DefaultLanguage { get; set; } = "tr";
    public bool IsActive { get; set; } = true;
}
