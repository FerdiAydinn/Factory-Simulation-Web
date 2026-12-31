namespace DFS.Application.DTOs.Factories;

public sealed record FactoryDto(
    Guid Id,
    Guid OrganizationId,
    string Code,
    string Name,
    string? Description,
    string? Location,
    string Industry,
    double WidthMeters,
    double LengthMeters,
    string TimeZoneId,
    string Currency,
    Guid? ActiveVersionId,
    int VersionCount,
    string? ActiveVersionTag,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CreateFactoryRequest(
    string Code,
    string Name,
    string? Description,
    string? Location,
    string Industry = "Genel İmalat",
    double WidthMeters = 120,
    double LengthMeters = 80,
    string TimeZoneId = "Europe/Istanbul",
    string Currency = "TRY");

public sealed record UpdateFactoryRequest(
    string Name,
    string? Description,
    string? Location,
    string Industry,
    double WidthMeters,
    double LengthMeters,
    string TimeZoneId,
    string Currency,
    bool IsActive);

public sealed record FactoryVersionDto(
    Guid Id,
    Guid FactoryId,
    int VersionNumber,
    string VersionTag,
    string? Notes,
    bool IsLocked,
    DateTime CreatedAtUtc,
    DateTime? LockedAtUtc,
    string? LockedBy,
    string? CreatedBy);

public sealed record CreateFactoryVersionRequest(
    string? VersionTag,
    string? Notes,
    bool LockImmediately = false);

public sealed record ReadinessStepDto(
    string Key,
    string Title,
    string Description,
    bool IsReady,
    int Count,
    string Route);

public sealed record FactoryReadinessDto(
    Guid FactoryId,
    string FactoryCode,
    string FactoryName,
    bool IsSimulationReady,
    int CompletedSteps,
    int TotalSteps,
    IReadOnlyList<ReadinessStepDto> Steps);
