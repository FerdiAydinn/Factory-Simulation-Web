using DFS.Application.Common;
using DFS.Application.DTOs.Operations;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Operations;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceRecordDto>> GetAllAsync(CancellationToken ct = default);
    Task<MaintenanceRecordDto> CreateAsync(CreateMaintenanceRequest request, CancellationToken ct = default);
    Task<MaintenanceRecordDto> CompleteAsync(Guid id, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public sealed class MaintenanceService : IMaintenanceService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public MaintenanceService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<MaintenanceRecordDto>> GetAllAsync(CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var records = await _store.ReadCollectionAsync<MaintenanceRecord>(CollectionPaths.MaintenanceRecords(orgId), ct);
        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var employees = (await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct)).ToDictionary(e => e.Id);

        return records
            .Where(r => r.OrganizationId == orgId)
            .OrderByDescending(r => r.ScheduledAtUtc)
            .Select(r => MapDto(r, machines, materials, employees))
            .ToList();
    }

    public async Task<MaintenanceRecordDto> CreateAsync(CreateMaintenanceRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        if (string.IsNullOrWhiteSpace(request.Title))
            throw new DomainException("MAINTENANCE_TITLE_INVALID", "Bakım/arıza başlığı zorunludur.");

        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);
        if (!machines.ContainsKey(request.MachineId))
            throw new DomainException("MACHINE_NOT_FOUND", "Makine bulunamadı.", 404);

        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var employees = (await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct)).ToDictionary(e => e.Id);

        var created = await _store.UpdateCollectionAsync<MaintenanceRecord, MaintenanceRecord>(
            CollectionPaths.MaintenanceRecords(orgId),
            list =>
            {
                var rec = new MaintenanceRecord
                {
                    OrganizationId = orgId,
                    MachineId = request.MachineId,
                    Type = request.Type,
                    Status = request.Type == MaintenanceType.Unplanned ? MaintenanceStatus.InProgress : MaintenanceStatus.Scheduled,
                    Title = request.Title.Trim(),
                    Description = request.Description?.Trim(),
                    ScheduledAtUtc = request.ScheduledAtUtc,
                    EstimatedDurationMinutes = Math.Max(1, request.EstimatedDurationMinutes),
                    SparePartMaterialId = request.SparePartMaterialId,
                    SparePartQuantity = Math.Max(0, request.SparePartQuantity),
                    AssignedEmployeeId = request.AssignedEmployeeId,
                    Cost = Math.Max(0, request.Cost),
                    CreatedBy = actor
                };
                list.Add(rec);
                return (list, rec);
            },
            ct);

        return MapDto(created, machines, materials, employees);
    }

    public async Task<MaintenanceRecordDto> CompleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var updated = await _store.UpdateCollectionAsync<MaintenanceRecord, MaintenanceRecord>(
            CollectionPaths.MaintenanceRecords(orgId),
            list =>
            {
                var target = list.FirstOrDefault(r => r.Id == id && r.OrganizationId == orgId)
                    ?? throw new DomainException("MAINTENANCE_NOT_FOUND", "Bakım kaydı bulunamadı.", 404);
                target.Status = MaintenanceStatus.Completed;
                target.CompletedAtUtc = DateTime.UtcNow;
                target.UpdatedAtUtc = DateTime.UtcNow;
                return (list, target);
            },
            ct);

        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var employees = (await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct)).ToDictionary(e => e.Id);
        return MapDto(updated, machines, materials, employees);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<MaintenanceRecord, bool>(
            CollectionPaths.MaintenanceRecords(orgId),
            list =>
            {
                var target = list.FirstOrDefault(r => r.Id == id && r.OrganizationId == orgId)
                    ?? throw new DomainException("MAINTENANCE_NOT_FOUND", "Bakım kaydı bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    private static MaintenanceRecordDto MapDto(
        MaintenanceRecord r,
        Dictionary<Guid, Machine> machines,
        Dictionary<Guid, Material> materials,
        Dictionary<Guid, Employee> employees)
    {
        machines.TryGetValue(r.MachineId, out var m);
        Material? sp = null;
        if (r.SparePartMaterialId.HasValue) materials.TryGetValue(r.SparePartMaterialId.Value, out sp);
        Employee? emp = null;
        if (r.AssignedEmployeeId.HasValue) employees.TryGetValue(r.AssignedEmployeeId.Value, out emp);

        return new MaintenanceRecordDto(
            r.Id,
            r.MachineId,
            m?.Code ?? "-",
            m?.Name ?? "-",
            r.Type,
            r.Status,
            r.Title,
            r.Description,
            r.ScheduledAtUtc,
            r.CompletedAtUtc,
            r.EstimatedDurationMinutes,
            r.SparePartMaterialId,
            sp?.Code,
            r.SparePartQuantity,
            r.AssignedEmployeeId,
            emp?.FullName,
            r.Cost);
    }
}
