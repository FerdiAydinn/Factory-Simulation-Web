using DFS.Domain.Enums;

namespace DFS.Application.Interfaces;

/// <summary>
/// Aktif HTTP isteğindeki kimliği doğrulanmış kullanıcı ve organizasyon bağlamı.
/// </summary>
public interface ITenantContext
{
    Guid? UserId { get; }
    Guid? OrganizationId { get; }
    string? Email { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }

    Guid RequireOrganizationId();
    Guid RequireUserId();
    void RequireRole(UserRole minimumRole);
}
