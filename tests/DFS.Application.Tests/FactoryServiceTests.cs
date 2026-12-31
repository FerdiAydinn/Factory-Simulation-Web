using DFS.Application.DTOs.Factories;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class FactoryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public FactoryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_fac_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Engineer_Can_Create_Factory_With_Initial_Version_And_Add_Locked_Version()
    {
        var orgId = Guid.NewGuid();
        var service = new FactoryService(_store, new StubTenant(orgId, UserRole.Engineer));

        var created = await service.CreateAsync(new CreateFactoryRequest(
            "fab-10", "Montaj Tesisi", "Açıklama", "İzmir", "Otomotiv", 150, 90));

        created.Code.Should().Be("FAB-10");
        created.VersionCount.Should().Be(1);
        created.ActiveVersionTag.Should().Be("v1.0");

        var v2 = await service.CreateVersionAsync(created.Id, new CreateFactoryVersionRequest("v2.0", "Yeni hat", true));
        v2.VersionNumber.Should().Be(2);
        v2.IsLocked.Should().BeTrue();

        var versions = await service.GetVersionsAsync(created.Id);
        versions.Should().HaveCount(2);
    }

    [Fact]
    public async Task Duplicate_Factory_Code_In_Same_Org_Throws_Conflict()
    {
        var orgId = Guid.NewGuid();
        var service = new FactoryService(_store, new StubTenant(orgId, UserRole.Engineer));

        await service.CreateAsync(new CreateFactoryRequest("FAB-01", "Fabrika 1", null, null));
        Func<Task> act = () => service.CreateAsync(new CreateFactoryRequest("fab-01", "Fabrika 2", null, null));

        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "FACTORY_CODE_EXISTS");
    }

    [Fact]
    public async Task Factories_Are_Isolated_By_Organization_And_Viewer_Cannot_Create()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();

        var svcA = new FactoryService(_store, new StubTenant(orgA, UserRole.Engineer));
        var svcB = new FactoryService(_store, new StubTenant(orgB, UserRole.Engineer));
        var viewerA = new FactoryService(_store, new StubTenant(orgA, UserRole.Viewer));

        await svcA.CreateAsync(new CreateFactoryRequest("F1", "OrgA Fabrika", null, null));
        (await svcB.GetAllAsync()).Should().BeEmpty();
        (await viewerA.GetAllAsync()).Should().HaveCount(1);

        Func<Task> viewerCreate = () => viewerA.CreateAsync(new CreateFactoryRequest("F2", "Yasak", null, null));
        await viewerCreate.Should().ThrowAsync<DomainException>().Where(e => e.Code == "FORBIDDEN");
    }

    private sealed class StubTenant(Guid orgId, UserRole role) : ITenantContext
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? OrganizationId { get; } = orgId;
        public string? Email => "test@dfs.local";
        public UserRole? Role { get; } = role;
        public bool IsAuthenticated => true;
        public Guid RequireOrganizationId() => orgId;
        public Guid RequireUserId() => UserId!.Value;
        public void RequireRole(UserRole minimumRole)
        {
            if (role < minimumRole) throw new DomainException("FORBIDDEN", "Yetkisiz", 403);
        }
    }
}
