using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Api.Security;

public sealed class HttpTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            string? val = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(val, out var id) ? id : null;
        }
    }

    public Guid? OrganizationId
    {
        get
        {
            string? val = Principal?.FindFirstValue("org_id");
            return Guid.TryParse(val, out var id) ? id : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public UserRole? Role
    {
        get
        {
            string? val = Principal?.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<UserRole>(val, ignoreCase: true, out var role) ? role : null;
        }
    }

    public Guid RequireOrganizationId() =>
        OrganizationId ?? throw new DomainException("UNAUTHORIZED", "Organizasyon kimliği doğrulanamadı.", 401);

    public Guid RequireUserId() =>
        UserId ?? throw new DomainException("UNAUTHORIZED", "Kullanıcı kimliği doğrulanamadı.", 401);

    public void RequireRole(UserRole minimumRole)
    {
        if (!IsAuthenticated || Role is null)
            throw new DomainException("UNAUTHORIZED", "Oturum açmanız gerekmektedir.", 401);

        if (Role.Value < minimumRole)
            throw new DomainException("FORBIDDEN", $"Bu işlem için en az '{minimumRole}' yetkisi gereklidir.", 403);
    }
}
