using System.Net.Mail;
using DFS.Application.Common;
using DFS.Application.DTOs.Auth;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Identity;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IJsonDataStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly ITenantContext _tenantContext;

    public AuthService(
        IJsonDataStore store,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtGenerator,
        ITenantContext tenantContext)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
        _tenantContext = tenantContext;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        string orgName = request.OrganizationName?.Trim() ?? string.Empty;
        string orgCode = request.OrganizationCode?.Trim().ToUpperInvariant() ?? string.Empty;
        string fullName = request.FullName?.Trim() ?? string.Empty;
        string email = NormalizeEmail(request.Email);

        if (string.IsNullOrWhiteSpace(orgName) || string.IsNullOrWhiteSpace(orgCode))
            throw new DomainException("ORG_INVALID", "Organizasyon adı ve kodu zorunludur.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("NAME_INVALID", "Ad soyad zorunludur.");
        if (!IsValidEmail(email))
            throw new DomainException("EMAIL_INVALID", "Geçerli bir e-posta adresi giriniz.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new DomainException("PASSWORD_WEAK", "Şifre en az 6 karakter olmalıdır.");

        var org = await _store.UpdateCollectionAsync<Organization, Organization>(
            CollectionPaths.Organizations,
            orgs =>
            {
                if (orgs.Any(o => o.Code.Equals(orgCode, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("ORG_CODE_EXISTS", $"'{orgCode}' organizasyon kodu zaten kullanılıyor.", 409);

                var created = new Organization
                {
                    Name = orgName,
                    Code = orgCode,
                    DefaultLanguage = "tr",
                    IsActive = true,
                    CreatedBy = email
                };
                orgs.Add(created);
                return (orgs, created);
            },
            ct);

        User user;
        try
        {
            user = await _store.UpdateCollectionAsync<User, User>(
                CollectionPaths.Users,
                users =>
                {
                    if (users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                        throw new DomainException("EMAIL_EXISTS", "Bu e-posta adresi zaten kayıtlı.", 409);

                    var created = new User
                    {
                        OrganizationId = org.Id,
                        Email = email,
                        FullName = fullName,
                        PasswordHash = _passwordHasher.Hash(request.Password),
                        Role = UserRole.Admin,
                        PreferredLanguage = "tr",
                        IsActive = true,
                        CreatedBy = email,
                        LastLoginAtUtc = DateTime.UtcNow
                    };
                    users.Add(created);
                    return (users, created);
                },
                ct);
        }
        catch
        {
            // Rollback organization if user creation failed (e.g. duplicate email)
            await _store.UpdateCollectionAsync<Organization, bool>(
                CollectionPaths.Organizations,
                orgs =>
                {
                    orgs.RemoveAll(o => o.Id == org.Id);
                    return (orgs, true);
                },
                ct);
            throw;
        }

        var (token, expiresAt) = _jwtGenerator.GenerateToken(user, org);
        return new AuthResponse(token, expiresAt, MapCurrentUser(user, org));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        string email = NormalizeEmail(request.Email);
        var users = await _store.ReadCollectionAsync<User>(CollectionPaths.Users, ct);
        var user = users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new DomainException("INVALID_CREDENTIALS", "E-posta veya şifre hatalı.", 401);

        if (!user.IsActive)
            throw new DomainException("USER_INACTIVE", "Kullanıcı hesabı devre dışı bırakılmış.", 403);

        var orgs = await _store.ReadCollectionAsync<Organization>(CollectionPaths.Organizations, ct);
        var org = orgs.FirstOrDefault(o => o.Id == user.OrganizationId)
            ?? throw new DomainException("ORG_NOT_FOUND", "Kullanıcının organizasyonu bulunamadı.", 403);

        if (!org.IsActive)
            throw new DomainException("ORG_INACTIVE", "Organizasyon hesabı devre dışı.", 403);

        await _store.UpdateCollectionAsync<User, bool>(
            CollectionPaths.Users,
            list =>
            {
                var target = list.FirstOrDefault(u => u.Id == user.Id);
                if (target is not null)
                {
                    target.LastLoginAtUtc = DateTime.UtcNow;
                }
                return (list, true);
            },
            ct);

        var (token, expiresAt) = _jwtGenerator.GenerateToken(user, org);
        return new AuthResponse(token, expiresAt, MapCurrentUser(user, org));
    }

    public async Task<CurrentUserResponse> GetCurrentUserAsync(CancellationToken ct = default)
    {
        Guid userId = _tenantContext.RequireUserId();
        Guid orgId = _tenantContext.RequireOrganizationId();

        var users = await _store.ReadCollectionAsync<User>(CollectionPaths.Users, ct);
        var user = users.FirstOrDefault(u => u.Id == userId && u.OrganizationId == orgId)
            ?? throw new DomainException("USER_NOT_FOUND", "Kullanıcı bulunamadı.", 404);

        var orgs = await _store.ReadCollectionAsync<Organization>(CollectionPaths.Organizations, ct);
        var org = orgs.FirstOrDefault(o => o.Id == orgId)
            ?? throw new DomainException("ORG_NOT_FOUND", "Organizasyon bulunamadı.", 404);

        return MapCurrentUser(user, org);
    }

    private static CurrentUserResponse MapCurrentUser(User user, Organization org) =>
        new(
            user.Id,
            org.Id,
            org.Name,
            org.Code,
            user.Email,
            user.FullName,
            user.Role,
            user.PreferredLanguage);

    private static string NormalizeEmail(string? email) =>
        email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            var addr = new MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}
