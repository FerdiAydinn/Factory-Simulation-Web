using DFS.Application.DTOs.Users;

namespace DFS.Application.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetOrganizationUsersAsync(CancellationToken ct = default);
    Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken ct = default);
    Task DeleteUserAsync(Guid userId, CancellationToken ct = default);
}
