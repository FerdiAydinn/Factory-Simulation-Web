namespace DFS.Application.DTOs.Organizations;

public sealed record OrganizationDto(
    Guid Id,
    string Name,
    string Code,
    string? Industry,
    string DefaultLanguage,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record UpdateOrganizationRequest(
    string Name,
    string? Industry,
    string DefaultLanguage);
