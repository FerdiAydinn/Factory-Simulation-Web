using DFS.Domain.Entities.Identity;

namespace DFS.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user, Organization organization);
}
