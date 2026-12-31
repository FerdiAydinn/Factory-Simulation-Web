using DFS.Application.DTOs.Organizations;

namespace DFS.Application.Interfaces;

public interface IOrganizationService
{
    Task<OrganizationDto> GetCurrentAsync(CancellationToken ct = default);
    Task<OrganizationDto> UpdateCurrentAsync(UpdateOrganizationRequest request, CancellationToken ct = default);
}
