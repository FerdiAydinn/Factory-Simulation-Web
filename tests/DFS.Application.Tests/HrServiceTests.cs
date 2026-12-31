using DFS.Application.DTOs.Production;
using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class HrServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public HrServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_hr_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Qualified_Operator_Check_Filters_By_Machine_MinOperatorSkillLevel()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var machineSvc = new MachineService(_store, tenant);
        var empSvc = new EmployeeService(_store, tenant);

        var machine = await machineSvc.CreateAsync(new SaveMachineRequest(
            null, "CNC-Q1", "Hassas CNC", MachineType.CNC, MachineState.Idle,
            40, null, 300, 1, 1, 4, 20, 500, 200, 30, 1.0, 250, null));

        await empSvc.CreateAsync(new SaveEmployeeRequest(null, "E-1", "Düşük Yetkinlik", "Üretim", "Operatör", 2, null, 200, 300, null));
        var expert = await empSvc.CreateAsync(new SaveEmployeeRequest(null, "E-2", "Uzman Operatör", "Üretim", "Kıdemli", 5, null, 300, 450, null));

        var qualified = await empSvc.GetQualifiedForMachineAsync(machine.Id);
        qualified.Should().ContainSingle(e => e.Id == expert.Id);
    }

    [Fact]
    public async Task SkillLevel_Outside_1_To_5_Throws_DomainException()
    {
        var empSvc = new EmployeeService(_store, new StubTenant(Guid.NewGuid(), UserRole.Engineer));
        Func<Task> act = () => empSvc.CreateAsync(new SaveEmployeeRequest(
            null, "E-9", "Test", "Üretim", "Op", 6, null, 200, 300, null));

        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "SKILL_LEVEL_INVALID");
    }

    [Fact]
    public async Task Shift_Assigned_To_Employee_Cannot_Be_Deleted()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var shiftSvc = new ShiftService(_store, tenant);
        var empSvc = new EmployeeService(_store, tenant);

        var shift = await shiftSvc.CreateAsync(new SaveShiftRequest(
            null, "V1", "Sabah", "08:00", "16:00",
            new[] { DayOfWeek.Monday }, null, true, 120, 1.5, false, 10, null));

        await empSvc.CreateAsync(new SaveEmployeeRequest(
            null, "E-10", "Ali", "Üretim", "Op", 3, null, 200, 300, new[] { shift.Id }));

        Func<Task> act = () => shiftSvc.DeleteAsync(shift.Id);
        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "SHIFT_IN_USE");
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
