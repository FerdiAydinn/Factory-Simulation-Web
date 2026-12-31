using DFS.Application.Common;
using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Entities.Production;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class WorkCenterService : IWorkCenterService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public WorkCenterService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<WorkCenterDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var workCenters = await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct);
        return workCenters
            .Where(wc => wc.OrganizationId == orgId && (!factoryId.HasValue || wc.FactoryId == factoryId || wc.FactoryId == null))
            .OrderBy(wc => wc.Priority)
            .ThenBy(wc => wc.Code)
            .Select(MapDto)
            .ToList();
    }

    public async Task<WorkCenterDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var workCenters = await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct);
        var wc = workCenters.FirstOrDefault(x => x.Id == id && x.OrganizationId == orgId)
            ?? throw new DomainException("WORKCENTER_NOT_FOUND", "İş merkezi bulunamadı.", 404);

        return MapDto(wc);
    }

    public async Task<WorkCenterDto> CreateAsync(SaveWorkCenterRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await EnsureDependenciesAsync(orgId, request.FactoryId, request.MachineIds, ct);

        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<WorkCenter, WorkCenter>(
            CollectionPaths.WorkCenters(orgId),
            list =>
            {
                if (list.Any(wc => wc.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("WORKCENTER_CODE_EXISTS", $"'{code}' iş merkezi kodu zaten kayıtlı.", 409);

                ValidateAlternatives(Guid.Empty, request.AlternativeWorkCenterIds, list);

                var entity = new WorkCenter
                {
                    OrganizationId = orgId,
                    CreatedBy = actor
                };
                ApplyFields(entity, request, code);
                list.Add(entity);
                return (list, entity);
            },
            ct);

        return MapDto(created);
    }

    public async Task<WorkCenterDto> UpdateAsync(Guid id, SaveWorkCenterRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await EnsureDependenciesAsync(orgId, request.FactoryId, request.MachineIds, ct);

        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<WorkCenter, WorkCenter>(
            CollectionPaths.WorkCenters(orgId),
            list =>
            {
                var target = list.FirstOrDefault(wc => wc.Id == id && wc.OrganizationId == orgId)
                    ?? throw new DomainException("WORKCENTER_NOT_FOUND", "İş merkezi bulunamadı.", 404);

                if (list.Any(wc => wc.Id != id && wc.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("WORKCENTER_CODE_EXISTS", $"'{code}' iş merkezi kodu başka bir kayıtta kullanılıyor.", 409);

                ValidateAlternatives(id, request.AlternativeWorkCenterIds, list);

                ApplyFields(target, request, code);
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);

        return MapDto(updated);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<WorkCenter, bool>(
            CollectionPaths.WorkCenters(orgId),
            list =>
            {
                var target = list.FirstOrDefault(wc => wc.Id == id && wc.OrganizationId == orgId)
                    ?? throw new DomainException("WORKCENTER_NOT_FOUND", "İş merkezi bulunamadı.", 404);

                list.Remove(target);
                foreach (var wc in list)
                {
                    wc.AlternativeWorkCenterIds.Remove(id);
                }
                return (list, true);
            },
            ct);
    }

    private async Task EnsureDependenciesAsync(
        Guid orgId,
        Guid? factoryId,
        IReadOnlyList<Guid>? machineIds,
        CancellationToken ct)
    {
        if (factoryId.HasValue)
        {
            var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
            if (!factories.Any(f => f.Id == factoryId.Value && f.OrganizationId == orgId))
                throw new DomainException("FACTORY_NOT_FOUND", "Belirtilen fabrika bulunamadı.", 404);
        }

        if (machineIds is { Count: > 0 })
        {
            var machines = await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct);
            foreach (var mid in machineIds)
            {
                if (!machines.Any(m => m.Id == mid && m.OrganizationId == orgId))
                    throw new DomainException("MACHINE_NOT_FOUND", "İş merkezine atanan makine bulunamadı.", 404);
            }
        }
    }

    private static void ValidateRequest(SaveWorkCenterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            throw new DomainException("WORKCENTER_FIELDS_INVALID", "İş merkezi kodu ve adı zorunludur.");
        if (req.Capacity < 1)
            throw new DomainException("WORKCENTER_CAPACITY_INVALID", "İş merkezi kapasitesi en az 1 olmalıdır.");
        if (req.RequiredOperators < 0 || req.InputBufferCapacity < 0 || req.OutputBufferCapacity < 0)
            throw new DomainException("WORKCENTER_BUFFER_INVALID", "Operatör ve tampon kapasiteleri negatif olamaz.");
        if (req.Priority is < 1 or > 10)
            throw new DomainException("WORKCENTER_PRIORITY_INVALID", "Üretim önceliği 1 ile 10 arasında olmalıdır.");
    }

    private static void ValidateAlternatives(Guid selfId, IReadOnlyList<Guid>? altIds, List<WorkCenter> existing)
    {
        if (altIds is null) return;
        foreach (var altId in altIds)
        {
            if (altId == selfId)
                throw new DomainException("ALT_WC_SELF", "Bir iş merkezi kendisinin alternatifi olamaz.");
            if (!existing.Any(wc => wc.Id == altId))
                throw new DomainException("ALT_WC_NOT_FOUND", "Belirtilen alternatif iş merkezi bulunamadı.", 404);
        }
    }

    private static void ApplyFields(WorkCenter target, SaveWorkCenterRequest req, string normalizedCode)
    {
        target.FactoryId = req.FactoryId;
        target.Code = normalizedCode;
        target.Name = req.Name.Trim();
        target.Description = req.Description?.Trim();
        target.Capacity = req.Capacity;
        target.RequiredOperators = req.RequiredOperators;
        target.InputBufferCapacity = req.InputBufferCapacity;
        target.OutputBufferCapacity = req.OutputBufferCapacity;
        target.Priority = req.Priority;
        target.MachineIds = req.MachineIds?.Distinct().ToList() ?? new List<Guid>();
        target.AlternativeWorkCenterIds = req.AlternativeWorkCenterIds?.Distinct().ToList() ?? new List<Guid>();
        target.ShiftIds = req.ShiftIds?.Distinct().ToList() ?? new List<Guid>();
    }

    private static WorkCenterDto MapDto(WorkCenter wc) =>
        new(
            wc.Id,
            wc.OrganizationId,
            wc.FactoryId,
            wc.Code,
            wc.Name,
            wc.Description,
            wc.Capacity,
            wc.RequiredOperators,
            wc.InputBufferCapacity,
            wc.OutputBufferCapacity,
            wc.Priority,
            wc.MachineIds,
            wc.AlternativeWorkCenterIds,
            wc.ShiftIds,
            wc.CreatedAtUtc);
}
