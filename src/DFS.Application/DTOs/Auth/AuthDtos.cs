using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string OrganizationName,
    string OrganizationCode,
    string FullName,
    string Email,
    string Password);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    CurrentUserResponse User);

public sealed record CurrentUserResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    string OrganizationCode,
    string Email,
    string FullName,
    UserRole Role,
    string PreferredLanguage);
