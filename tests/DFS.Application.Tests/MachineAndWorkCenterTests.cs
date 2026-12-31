using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class MachineAndWorkCenterTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public MachineAndWorkCenterTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_prod_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Machine_Assigned_To_WorkCenter_Cannot_Be_Deleted()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var machineSvc = new MachineService(_store, tenant);
        var wcSvc = new WorkCenterService(_store, tenant);

        var m1 = await machineSvc.CreateAsync(new SaveMachineRequest(
            null, "M-01", "Pres 1", MachineType.Press, MachineState.Idle,
            15, new[] { new ProductCycleTimeDto("PRD-A", 12) }, 300, 1, 1, 2, 20, 400, 150, 40, 1.0, 200, null));

        var wc = await wcSvc.CreateAsync(new SaveWorkCenterRequest(
            null, "WC-01", "Pres Hattı", null, 2, 1, 10, 10, 3, new[] { m1.Id }, null, null));

        wc.MachineIds.Should().ContainSingle(id => id == m1.Id);

        Func<Task> act = () => machineSvc.DeleteAsync(m1.Id);
        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "MACHINE_IN_USE" && e.StatusCode == 409);
    }

    [Fact]
    public async Task Library_Templates_Are_Available()
    {
        var svc = new MachineService(_store, new StubTenant(Guid.NewGuid(), UserRole.Viewer));
        svc.GetLibraryTemplates().Should().HaveCountGreaterThanOrEqualTo(6);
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
