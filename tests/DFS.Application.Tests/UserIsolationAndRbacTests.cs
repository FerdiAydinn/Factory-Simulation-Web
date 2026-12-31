using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Users;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using DFS.Infrastructure.Security;
using DFS.Simulation.Core;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DFS.Application.Tests;

public sealed class UserIsolationAndRbacTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;
    private readonly PasswordHasher _hasher = new();
    private readonly JwtTokenGenerator _jwt;

    public UserIsolationAndRbacTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_unit_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "Test-Secret-Key-For-Unit-Tests-32-Chars!",
                ["Jwt:Issuer"] = "DFS.Test",
                ["Jwt:Audience"] = "DFS.Test"
            })
            .Build();
        _jwt = new JwtTokenGenerator(config);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Admin_Of_OrgA_Cannot_See_Or_Delete_Users_Of_OrgB()
    {
        var anonymousCtx = new TestTenantContext();
        var auth = new AuthService(_store, _hasher, _jwt, anonymousCtx);

        var orgA = await auth.RegisterAsync(new RegisterRequest("Org A", "ORGA", "Admin A", "a@orga.com", "Pass123!"));
        var orgB = await auth.RegisterAsync(new RegisterRequest("Org B", "ORGB", "Admin B", "b@orgb.com", "Pass123!"));

        var orgACtx = new TestTenantContext(orgA.User.Id, orgA.User.OrganizationId, orgA.User.Email, UserRole.Admin);
        var userServiceA = new UserService(_store, _hasher, orgACtx);

        var usersInA = await userServiceA.GetOrganizationUsersAsync();
        usersInA.Should().ContainSingle(u => u.Email == "a@orga.com");
        usersInA.Should().NotContain(u => u.Email == "b@orgb.com");

        Func<Task> act = () => userServiceA.DeleteUserAsync(orgB.User.Id);
        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "USER_NOT_FOUND");
    }

    [Fact]
    public async Task Engineer_Cannot_Create_Users()
    {
        var engCtx = new TestTenantContext(Guid.NewGuid(), Guid.NewGuid(), "eng@orga.com", UserRole.Engineer);
        var userService = new UserService(_store, _hasher, engCtx);

        Func<Task> act = () => userService.CreateUserAsync(new CreateUserRequest("new@orga.com", "New User", "Pass123!", UserRole.Operator));
        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "FORBIDDEN" && e.StatusCode == 403);
    }

    [Fact]
    public async Task Last_Active_Admin_Cannot_Be_Demoted()
    {
        var auth = new AuthService(_store, _hasher, _jwt, new TestTenantContext());
        var org = await auth.RegisterAsync(new RegisterRequest("Org C", "ORGC", "Admin C", "c@orgc.com", "Pass123!"));

        var adminCtx = new TestTenantContext(org.User.Id, org.User.OrganizationId, org.User.Email, UserRole.Admin);
        var userService = new UserService(_store, _hasher, adminCtx);

        Func<Task> act = () => userService.UpdateUserAsync(
            org.User.Id,
            new UpdateUserRequest("Admin C", UserRole.Engineer, "tr", true));

        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "LAST_ADMIN_PROTECTED");
    }

    [Fact]
    public void EventScheduler_Orders_Events_Deterministically_At_Same_Timestamp()
    {
        var scheduler = new EventScheduler();
        scheduler.Schedule(10.0, "MaterialArrival", categoryPriority: 20);
        scheduler.Schedule(10.0, "MachineFailure", categoryPriority: 5);
        scheduler.Schedule(5.0, "ShiftStart", categoryPriority: 10);

        scheduler.DequeueNext()!.EventType.Should().Be("ShiftStart");
        scheduler.DequeueNext()!.EventType.Should().Be("MachineFailure");
        scheduler.DequeueNext()!.EventType.Should().Be("MaterialArrival");
    }

    private sealed class TestTenantContext : ITenantContext
    {
        public TestTenantContext(Guid? userId = null, Guid? orgId = null, string? email = null, UserRole? role = null)
        {
            UserId = userId;
            OrganizationId = orgId;
            Email = email;
            Role = role;
        }

        public Guid? UserId { get; }
        public Guid? OrganizationId { get; }
        public string? Email { get; }
        public UserRole? Role { get; }
        public bool IsAuthenticated => UserId.HasValue && OrganizationId.HasValue;

        public Guid RequireOrganizationId() => OrganizationId ?? throw new DomainException("UNAUTHORIZED", "No org", 401);
        public Guid RequireUserId() => UserId ?? throw new DomainException("UNAUTHORIZED", "No user", 401);
        public void RequireRole(UserRole minimumRole)
        {
            if (!IsAuthenticated || Role is null) throw new DomainException("UNAUTHORIZED", "No auth", 401);
            if (Role.Value < minimumRole) throw new DomainException("FORBIDDEN", "Forbidden", 403);
        }
    }
}
