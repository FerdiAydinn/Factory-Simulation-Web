using DFS.Application.DTOs.Auth;

namespace DFS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<CurrentUserResponse> GetCurrentUserAsync(CancellationToken ct = default);
}
