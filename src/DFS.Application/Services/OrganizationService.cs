using DFS.Application.Common;
using DFS.Application.DTOs.Organizations;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Identity;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class OrganizationService : IOrganizationService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public OrganizationService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<OrganizationDto> GetCurrentAsync(CancellationToken ct = default)
    {
        Guid orgId = _tenantContext.RequireOrganizationId();
        var orgs = await _store.ReadCollectionAsync<Organization>(CollectionPaths.Organizations, ct);
        var org = orgs.FirstOrDefault(o => o.Id == orgId)
            ?? throw new DomainException("ORG_NOT_FOUND", "Organizasyon bulunamadı.", 404);

        return MapDto(org);
    }

    public async Task<OrganizationDto> UpdateCurrentAsync(UpdateOrganizationRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Admin);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new DomainException("ORG_NAME_INVALID", "Organizasyon adı zorunludur.");

        var updated = await _store.UpdateCollectionAsync<Organization, Organization>(
            CollectionPaths.Organizations,
            orgs =>
            {
                var org = orgs.FirstOrDefault(o => o.Id == orgId)
                    ?? throw new DomainException("ORG_NOT_FOUND", "Organizasyon bulunamadı.", 404);

                org.Name = request.Name.Trim();
                org.Industry = request.Industry?.Trim();
                org.DefaultLanguage = string.IsNullOrWhiteSpace(request.DefaultLanguage) ? "tr" : request.DefaultLanguage;
                org.UpdatedAtUtc = DateTime.UtcNow;
                org.UpdatedBy = actor;
                return (orgs, org);
            },
            ct);

        return MapDto(updated);
    }

    private static OrganizationDto MapDto(Organization o) =>
        new(o.Id, o.Name, o.Code, o.Industry, o.DefaultLanguage, o.IsActive, o.CreatedAtUtc);
}
