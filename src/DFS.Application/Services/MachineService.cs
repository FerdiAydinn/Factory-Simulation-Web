using DFS.Application.Common;
using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Entities.Production;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class MachineService : IMachineService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    private static readonly IReadOnlyList<MachineTemplateDto> LibraryTemplates = new[]
    {
        new MachineTemplateDto("CNC-5X", "5-Eksen CNC İşleme Merkezi", MachineType.CNC, 45, 600, 1, 1, 3, 24.5, 680, 180, 45, 1.2, 250),
        new MachineTemplateDto("PRS-250", "Hidrolik Pres 250 Ton", MachineType.Press, 12, 900, 1, 1, 2, 32.0, 520, 140, 60, 1.8, 200),
        new MachineTemplateDto("RBT-WLD", "6-Eksen Kaynak Robotu", MachineType.WeldingRobot, 22, 300, 1, 0, 1, 14.0, 490, 220, 35, 0.8, 300),
        new MachineTemplateDto("ASM-STD", "Yarı Otomatik Montaj İstasyonu", MachineType.AssemblyStation, 35, 180, 1, 2, 2, 4.5, 310, 320, 20, 0.5, 400),
        new MachineTemplateDto("INJ-180", "Plastik Enjeksiyon Makinesi 180T", MachineType.InjectionMolding, 18, 1200, 2, 1, 3, 28.0, 590, 160, 50, 2.0, 220),
        new MachineTemplateDto("PKG-AUTO", "Otomatik Paketleme Hattı", MachineType.Packaging, 8, 240, 4, 1, 1, 9.0, 260, 260, 25, 0.3, 350),
        new MachineTemplateDto("QC-CMM", "CMM Optik Kalite Test İstasyonu", MachineType.QualityTester, 25, 120, 1, 1, 4, 3.2, 420, 400, 30, 0.0, 500),
        new MachineTemplateDto("HT-OVN", "Endüstriyel Isıl İşlem Fırını", MachineType.HeatTreatment, 180, 300, 10, 1, 3, 55.0, 750, 240, 90, 0.6, 300)
    };

    public MachineService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public IReadOnlyList<MachineTemplateDto> GetLibraryTemplates() => LibraryTemplates;

    public async Task<IReadOnlyList<MachineDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var machines = await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct);
        return machines
            .Where(m => m.OrganizationId == orgId && (!factoryId.HasValue || m.FactoryId == factoryId || m.FactoryId == null))
            .OrderBy(m => m.Code)
            .Select(MapDto)
            .ToList();
    }

    public async Task<MachineDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var machines = await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct);
        var machine = machines.FirstOrDefault(m => m.Id == id && m.OrganizationId == orgId)
            ?? throw new DomainException("MACHINE_NOT_FOUND", "Makine bulunamadı.", 404);

        return MapDto(machine);
    }

    public async Task<MachineDto> CreateAsync(SaveMachineRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await EnsureFactoryIfSpecifiedAsync(orgId, request.FactoryId, ct);

        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Machine, Machine>(
            CollectionPaths.Machines(orgId),
            machines =>
            {
                if (machines.Any(m => m.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("MACHINE_CODE_EXISTS", $"'{code}' makine kodu zaten kayıtlı.", 409);

                ValidateAlternativeIds(Guid.Empty, request.AlternativeMachineIds, machines);

                var entity = new Machine
                {
                    OrganizationId = orgId,
                    CreatedBy = actor
                };
                ApplyFields(entity, request, code);
                machines.Add(entity);
                return (machines, entity);
            },
            ct);

        return MapDto(created);
    }

    public async Task<MachineDto> UpdateAsync(Guid id, SaveMachineRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await EnsureFactoryIfSpecifiedAsync(orgId, request.FactoryId, ct);

        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Machine, Machine>(
            CollectionPaths.Machines(orgId),
            machines =>
            {
                var target = machines.FirstOrDefault(m => m.Id == id && m.OrganizationId == orgId)
                    ?? throw new DomainException("MACHINE_NOT_FOUND", "Makine bulunamadı.", 404);

                if (machines.Any(m => m.Id != id && m.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("MACHINE_CODE_EXISTS", $"'{code}' makine kodu başka bir makinede kullanılıyor.", 409);

                ValidateAlternativeIds(id, request.AlternativeMachineIds, machines);

                ApplyFields(target, request, code);
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (machines, target);
            },
            ct);

        return MapDto(updated);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var workCenters = await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct);
        if (workCenters.Any(wc => wc.MachineIds.Contains(id)))
        {
            throw new DomainException(
                "MACHINE_IN_USE",
                "Bu makine bir iş merkezine atanmış olduğu için silinemez. Önce iş merkezinden çıkarın.",
                409);
        }

        await _store.UpdateCollectionAsync<Machine, bool>(
            CollectionPaths.Machines(orgId),
            machines =>
            {
                var target = machines.FirstOrDefault(m => m.Id == id && m.OrganizationId == orgId)
                    ?? throw new DomainException("MACHINE_NOT_FOUND", "Makine bulunamadı.", 404);

                machines.Remove(target);
                foreach (var m in machines)
                {
                    m.AlternativeMachineIds.Remove(id);
                }
                return (machines, true);
            },
            ct);
    }

    private async Task EnsureFactoryIfSpecifiedAsync(Guid orgId, Guid? factoryId, CancellationToken ct)
    {
        if (!factoryId.HasValue) return;
        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        if (!factories.Any(f => f.Id == factoryId.Value && f.OrganizationId == orgId))
            throw new DomainException("FACTORY_NOT_FOUND", "Belirtilen fabrika bulunamadı.", 404);
    }

    private static void ValidateRequest(SaveMachineRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            throw new DomainException("MACHINE_FIELDS_INVALID", "Makine kodu ve adı zorunludur.");
        if (req.DefaultCycleTimeSec <= 0)
            throw new DomainException("CYCLE_TIME_INVALID", "Varsayılan çevrim süresi sıfırdan büyük olmalıdır.");
        if (req.SetupTimeSec < 0 || req.EnergyConsumptionKw < 0 || req.HourlyCost < 0 || req.MttrMinutes < 0 || req.MaintenancePeriodHours < 0)
            throw new DomainException("MACHINE_PARAM_NEGATIVE", "Süre, enerji ve maliyet değerleri negatif olamaz.");
        if (req.Capacity < 1)
            throw new DomainException("MACHINE_CAPACITY_INVALID", "Makine kapasitesi en az 1 olmalıdır.");
        if (req.RequiredOperators < 0 || req.MinOperatorSkillLevel is < 1 or > 5)
            throw new DomainException("OPERATOR_REQ_INVALID", "Yetkinlik seviyesi 1 ile 5 arasında olmalıdır.");
        if (req.MtbfHours <= 0)
            throw new DomainException("MTBF_INVALID", "MTBF değeri sıfırdan büyük olmalıdır.");
        if (req.ScrapRatePercent is < 0 or > 100)
            throw new DomainException("SCRAP_RATE_INVALID", "Fire oranı %0 ile %100 arasında olmalıdır.");
    }

    private static void ValidateAlternativeIds(Guid selfId, IReadOnlyList<Guid>? altIds, List<Machine> existing)
    {
        if (altIds is null) return;
        foreach (var altId in altIds)
        {
            if (altId == selfId)
                throw new DomainException("ALT_MACHINE_SELF", "Bir makine kendisinin alternatifi olamaz.");
            if (!existing.Any(m => m.Id == altId))
                throw new DomainException("ALT_MACHINE_NOT_FOUND", "Belirtilen alternatif makine bulunamadı.", 404);
        }
    }

    private static void ApplyFields(Machine target, SaveMachineRequest req, string normalizedCode)
    {
        target.FactoryId = req.FactoryId;
        target.Code = normalizedCode;
        target.Name = req.Name.Trim();
        target.Type = req.Type;
        target.InitialState = req.InitialState;
        target.DefaultCycleTimeSec = req.DefaultCycleTimeSec;
        target.ProductCycleTimes = (req.ProductCycleTimes ?? Array.Empty<ProductCycleTimeDto>())
            .Where(p => !string.IsNullOrWhiteSpace(p.ProductCode) && p.CycleTimeSec > 0)
            .Select(p => new ProductCycleTime
            {
                ProductCode = p.ProductCode.Trim().ToUpperInvariant(),
                CycleTimeSec = p.CycleTimeSec
            })
            .ToList();
        target.SetupTimeSec = req.SetupTimeSec;
        target.Capacity = req.Capacity;
        target.RequiredOperators = req.RequiredOperators;
        target.MinOperatorSkillLevel = req.MinOperatorSkillLevel;
        target.EnergyConsumptionKw = req.EnergyConsumptionKw;
        target.HourlyCost = req.HourlyCost;
        target.MtbfHours = req.MtbfHours;
        target.MttrMinutes = req.MttrMinutes;
        target.ScrapRatePercent = req.ScrapRatePercent;
        target.MaintenancePeriodHours = req.MaintenancePeriodHours;
        target.AlternativeMachineIds = req.AlternativeMachineIds?.Distinct().ToList() ?? new List<Guid>();
    }

    private static MachineDto MapDto(Machine m) =>
        new(
            m.Id,
            m.OrganizationId,
            m.FactoryId,
            m.Code,
            m.Name,
            m.Type,
            m.InitialState,
            m.DefaultCycleTimeSec,
            m.ProductCycleTimes.Select(p => new ProductCycleTimeDto(p.ProductCode, p.CycleTimeSec)).ToList(),
            m.SetupTimeSec,
            m.Capacity,
            m.RequiredOperators,
            m.MinOperatorSkillLevel,
            m.EnergyConsumptionKw,
            m.HourlyCost,
            m.MtbfHours,
            m.MttrMinutes,
            m.ScrapRatePercent,
            m.MaintenancePeriodHours,
            m.AlternativeMachineIds,
            m.CreatedAtUtc);
}
