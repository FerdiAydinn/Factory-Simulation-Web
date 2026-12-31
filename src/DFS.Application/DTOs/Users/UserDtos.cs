using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Users;

public sealed record UserDto(
    Guid Id,
    Guid OrganizationId,
    string Email,
    string FullName,
    UserRole Role,
    string PreferredLanguage,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);

public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    UserRole Role,
    string PreferredLanguage = "tr");

public sealed record UpdateUserRequest(
    string FullName,
    UserRole Role,
    string PreferredLanguage,
    bool IsActive,
    string? NewPassword = null);
