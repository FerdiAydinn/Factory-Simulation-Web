using DFS.Application.Common;
using DFS.Application.DTOs.Users;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Identity;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IJsonDataStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantContext _tenantContext;

    public UserService(
        IJsonDataStore store,
        IPasswordHasher passwordHasher,
        ITenantContext tenantContext)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<UserDto>> GetOrganizationUsersAsync(CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Admin);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var users = await _store.ReadCollectionAsync<User>(CollectionPaths.Users, ct);
        return users
            .Where(u => u.OrganizationId == orgId)
            .OrderBy(u => u.FullName)
            .Select(MapDto)
            .ToList();
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Admin);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        string email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        string fullName = request.FullName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("EMAIL_INVALID", "Geçerli bir e-posta adresi giriniz.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("NAME_INVALID", "Ad soyad zorunludur.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new DomainException("PASSWORD_WEAK", "Şifre en az 6 karakter olmalıdır.");

        var created = await _store.UpdateCollectionAsync<User, User>(
            CollectionPaths.Users,
            users =>
            {
                if (users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("EMAIL_EXISTS", "Bu e-posta adresi zaten kayıtlı.", 409);

                var user = new User
                {
                    OrganizationId = orgId,
                    Email = email,
                    FullName = fullName,
                    PasswordHash = _passwordHasher.Hash(request.Password),
                    Role = request.Role,
                    PreferredLanguage = string.IsNullOrWhiteSpace(request.PreferredLanguage) ? "tr" : request.PreferredLanguage,
                    IsActive = true,
                    CreatedBy = actor
                };
                users.Add(user);
                return (users, user);
            },
            ct);

        return MapDto(created);
    }

    public async Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Admin);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new DomainException("NAME_INVALID", "Ad soyad zorunludur.");

        var updated = await _store.UpdateCollectionAsync<User, User>(
            CollectionPaths.Users,
            users =>
            {
                var target = users.FirstOrDefault(u => u.Id == userId && u.OrganizationId == orgId)
                    ?? throw new DomainException("USER_NOT_FOUND", "Kullanıcı bulunamadı.", 404);

                bool isRemovingAdmin = target.Role == UserRole.Admin && (request.Role != UserRole.Admin || !request.IsActive);
                if (isRemovingAdmin)
                {
                    int remainingAdmins = users.Count(u =>
                        u.OrganizationId == orgId &&
                        u.Id != userId &&
                        u.IsActive &&
                        u.Role == UserRole.Admin);

                    if (remainingAdmins == 0)
                        throw new DomainException("LAST_ADMIN_PROTECTED", "Organizasyondaki son aktif yönetici pasif yapılamaz veya rolü düşürülemez.");
                }

                target.FullName = request.FullName.Trim();
                target.Role = request.Role;
                target.PreferredLanguage = string.IsNullOrWhiteSpace(request.PreferredLanguage) ? "tr" : request.PreferredLanguage;
                target.IsActive = request.IsActive;
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;

                if (!string.IsNullOrWhiteSpace(request.NewPassword))
                {
                    if (request.NewPassword.Length < 6)
                        throw new DomainException("PASSWORD_WEAK", "Yeni şifre en az 6 karakter olmalıdır.");
                    target.PasswordHash = _passwordHasher.Hash(request.NewPassword);
                }

                return (users, target);
            },
            ct);

        return MapDto(updated);
    }

    public async Task DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Admin);
        Guid orgId = _tenantContext.RequireOrganizationId();
        Guid currentUserId = _tenantContext.RequireUserId();

        if (userId == currentUserId)
            throw new DomainException("SELF_DELETE_FORBIDDEN", "Kendi hesabınızı silemezsiniz.");

        await _store.UpdateCollectionAsync<User, bool>(
            CollectionPaths.Users,
            users =>
            {
                var target = users.FirstOrDefault(u => u.Id == userId && u.OrganizationId == orgId)
                    ?? throw new DomainException("USER_NOT_FOUND", "Kullanıcı bulunamadı.", 404);

                if (target.Role == UserRole.Admin)
                {
                    int remainingAdmins = users.Count(u =>
                        u.OrganizationId == orgId &&
                        u.Id != userId &&
                        u.IsActive &&
                        u.Role == UserRole.Admin);

                    if (remainingAdmins == 0)
                        throw new DomainException("LAST_ADMIN_PROTECTED", "Organizasyondaki son yönetici silinemez.");
                }

                users.Remove(target);
                return (users, true);
            },
            ct);
    }

    private static UserDto MapDto(User u) =>
        new(
            u.Id,
            u.OrganizationId,
            u.Email,
            u.FullName,
            u.Role,
            u.PreferredLanguage,
            u.IsActive,
            u.CreatedAtUtc,
            u.LastLoginAtUtc);
}
