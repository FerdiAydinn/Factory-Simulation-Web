using DFS.Application.DTOs.Factories;
using DFS.Application.DTOs.Layouts;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class LayoutServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public LayoutServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_lay_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Save_And_Reload_Layout_Preserves_All_Nodes_And_Connections()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var factorySvc = new FactoryService(_store, tenant);
        var layoutSvc = new LayoutService(_store, tenant);

        var factory = await factorySvc.CreateAsync(new CreateFactoryRequest("FAB-L1", "Layout Test", null, null));
        var n1 = new LayoutNodeDto(Guid.NewGuid(), LayoutObjectType.Warehouse, "DEP-1", "Depo", 10, 20, 100, 80, 0, null, null, null);
        var n2 = new LayoutNodeDto(Guid.NewGuid(), LayoutObjectType.Machine, "MAK-1", "Pres", 200, 20, 90, 70, 90, "#06b6d4", null, null);
        var conn = new LayoutConnectionDto(Guid.NewGuid(), n1.Id, n2.Id, 8.5, 12, ConnectionDirection.Forward, "Konveyör");

        await layoutSvc.SaveLayoutAsync(factory.Id, new SaveLayoutRequest(
            factory.ActiveVersionId, 1.0, new[] { n1, n2 }, new[] { conn }));

        var loaded = await layoutSvc.GetLayoutAsync(factory.Id);
        loaded.Nodes.Should().HaveCount(2);
        loaded.Connections.Should().ContainSingle(c => c.TransportTimeSec == 8.5 && c.Capacity == 12);
    }

    [Fact]
    public async Task Saving_Layout_On_Locked_Version_Is_Rejected()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var factorySvc = new FactoryService(_store, tenant);
        var layoutSvc = new LayoutService(_store, tenant);

        var factory = await factorySvc.CreateAsync(new CreateFactoryRequest("FAB-L2", "Locked Test", null, null));
        await factorySvc.LockVersionAsync(factory.Id, factory.ActiveVersionId!.Value);

        Func<Task> act = () => layoutSvc.SaveLayoutAsync(factory.Id, new SaveLayoutRequest(
            factory.ActiveVersionId, 1.0, Array.Empty<LayoutNodeDto>(), Array.Empty<LayoutConnectionDto>()));

        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "VERSION_LOCKED" && e.StatusCode == 409);
    }

    [Fact]
    public async Task Self_Loop_Connection_Is_Rejected()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var factorySvc = new FactoryService(_store, tenant);
        var layoutSvc = new LayoutService(_store, tenant);

        var factory = await factorySvc.CreateAsync(new CreateFactoryRequest("FAB-L3", "Loop Test", null, null));
        var n1 = new LayoutNodeDto(Guid.NewGuid(), LayoutObjectType.Machine, "M1", "M1", 0, 0, 80, 60, 0, null, null, null);
        var badConn = new LayoutConnectionDto(Guid.NewGuid(), n1.Id, n1.Id, 5, 1, ConnectionDirection.Forward, null);

        Func<Task> act = () => layoutSvc.SaveLayoutAsync(factory.Id, new SaveLayoutRequest(
            factory.ActiveVersionId, 1.0, new[] { n1 }, new[] { badConn }));

        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "CONNECTION_SELF_LOOP");
    }

    private sealed class StubTenant(Guid orgId, UserRole role) : ITenantContext
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? OrganizationId { get; } = orgId;
        public string? Email => "eng@dfs.local";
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
