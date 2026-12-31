using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Identity;

/// <summary>
/// Sistem kullanıcısı; bir organizasyona bağlıdır ve rol bazlı yetkilendirilir.
/// </summary>
public class User : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Viewer;
    public string PreferredLanguage { get; set; } = "tr";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAtUtc { get; set; }
}
