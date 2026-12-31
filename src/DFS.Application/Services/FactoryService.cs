using DFS.Application.Common;
using DFS.Application.DTOs.Factories;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class FactoryService : IFactoryService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public FactoryService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<FactoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);

        return factories
            .OrderBy(f => f.Code)
            .Select(f => MapFactory(f, versions))
            .ToList();
    }

    public async Task<FactoryDto> GetByIdAsync(Guid factoryId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        var factory = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
            ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);
        return MapFactory(factory, versions);
    }

    public async Task<FactoryDto> CreateAsync(CreateFactoryRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        string code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        string name = request.Name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("FACTORY_CODE_INVALID", "Fabrika kodu zorunludur.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("FACTORY_NAME_INVALID", "Fabrika adı zorunludur.");
        if (request.WidthMeters <= 0 || request.LengthMeters <= 0)
            throw new DomainException("FACTORY_DIMENSIONS_INVALID", "Fabrika genişlik ve uzunluk değerleri sıfırdan büyük olmalıdır.");

        var initialVersion = new FactoryVersion
        {
            OrganizationId = orgId,
            VersionNumber = 1,
            VersionTag = "v1.0",
            Notes = "İlk fabrika konfigürasyonu",
            IsLocked = false,
            CreatedBy = actor
        };

        var created = await _store.UpdateCollectionAsync<Factory, Factory>(
            CollectionPaths.Factories(orgId),
            factories =>
            {
                if (factories.Any(f => f.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("FACTORY_CODE_EXISTS", $"'{code}' fabrika kodu zaten kullanılıyor.", 409);

                var factory = new Factory
                {
                    OrganizationId = orgId,
                    Code = code,
                    Name = name,
                    Description = request.Description?.Trim(),
                    Location = request.Location?.Trim(),
                    Industry = string.IsNullOrWhiteSpace(request.Industry) ? "Genel İmalat" : request.Industry.Trim(),
                    WidthMeters = request.WidthMeters,
                    LengthMeters = request.LengthMeters,
                    TimeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Europe/Istanbul" : request.TimeZoneId.Trim(),
                    Currency = string.IsNullOrWhiteSpace(request.Currency) ? "TRY" : request.Currency.Trim().ToUpperInvariant(),
                    ActiveVersionId = initialVersion.Id,
                    IsActive = true,
                    CreatedBy = actor
                };
                initialVersion.FactoryId = factory.Id;
                factories.Add(factory);
                return (factories, factory);
            },
            ct);

        var versions = await _store.UpdateCollectionAsync<FactoryVersion, List<FactoryVersion>>(
            CollectionPaths.FactoryVersions(orgId),
            list =>
            {
                list.Add(initialVersion);
                return (list, list);
            },
            ct);

        return MapFactory(created, versions);
    }

    public async Task<FactoryDto> UpdateAsync(Guid factoryId, UpdateFactoryRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new DomainException("FACTORY_NAME_INVALID", "Fabrika adı zorunludur.");
        if (request.WidthMeters <= 0 || request.LengthMeters <= 0)
            throw new DomainException("FACTORY_DIMENSIONS_INVALID", "Fabrika genişlik ve uzunluk değerleri sıfırdan büyük olmalıdır.");

        var updated = await _store.UpdateCollectionAsync<Factory, Factory>(
            CollectionPaths.Factories(orgId),
            factories =>
            {
                var target = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
                    ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

                target.Name = request.Name.Trim();
                target.Description = request.Description?.Trim();
                target.Location = request.Location?.Trim();
                target.Industry = string.IsNullOrWhiteSpace(request.Industry) ? "Genel İmalat" : request.Industry.Trim();
                target.WidthMeters = request.WidthMeters;
                target.LengthMeters = request.LengthMeters;
                target.TimeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Europe/Istanbul" : request.TimeZoneId.Trim();
                target.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "TRY" : request.Currency.Trim().ToUpperInvariant();
                target.IsActive = request.IsActive;
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;

                return (factories, target);
            },
            ct);

        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);
        return MapFactory(updated, versions);
    }

    public async Task DeleteAsync(Guid factoryId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<Factory, bool>(
            CollectionPaths.Factories(orgId),
            factories =>
            {
                var target = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
                    ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

                factories.Remove(target);
                return (factories, true);
            },
            ct);

        // Cascade delete versions and layouts for this factory
        await _store.UpdateCollectionAsync<FactoryVersion, bool>(
            CollectionPaths.FactoryVersions(orgId),
            versions =>
            {
                versions.RemoveAll(v => v.FactoryId == factoryId && v.OrganizationId == orgId);
                return (versions, true);
            },
            ct);

        await _store.UpdateCollectionAsync<FactoryLayout, bool>(
            CollectionPaths.Layouts(orgId),
            layouts =>
            {
                layouts.RemoveAll(l => l.FactoryId == factoryId && l.OrganizationId == orgId);
                return (layouts, true);
            },
            ct);
    }

    public async Task<IReadOnlyList<FactoryVersionDto>> GetVersionsAsync(Guid factoryId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await EnsureFactoryExistsAsync(orgId, factoryId, ct);

        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);
        return versions
            .Where(v => v.FactoryId == factoryId && v.OrganizationId == orgId)
            .OrderByDescending(v => v.VersionNumber)
            .Select(MapVersion)
            .ToList();
    }

    public async Task<FactoryVersionDto> CreateVersionAsync(
        Guid factoryId,
        CreateFactoryVersionRequest request,
        CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        await EnsureFactoryExistsAsync(orgId, factoryId, ct);

        var created = await _store.UpdateCollectionAsync<FactoryVersion, FactoryVersion>(
            CollectionPaths.FactoryVersions(orgId),
            versions =>
            {
                var factoryVersions = versions.Where(v => v.FactoryId == factoryId && v.OrganizationId == orgId).ToList();
                int nextNumber = factoryVersions.Count > 0 ? factoryVersions.Max(v => v.VersionNumber) + 1 : 1;
                string tag = string.IsNullOrWhiteSpace(request.VersionTag)
                    ? $"v{nextNumber}.0"
                    : request.VersionTag.Trim();

                if (factoryVersions.Any(v => v.VersionTag.Equals(tag, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("VERSION_TAG_EXISTS", $"'{tag}' versiyon etiketi bu fabrikada zaten mevcut.", 409);

                var version = new FactoryVersion
                {
                    OrganizationId = orgId,
                    FactoryId = factoryId,
                    VersionNumber = nextNumber,
                    VersionTag = tag,
                    Notes = request.Notes?.Trim(),
                    IsLocked = request.LockImmediately,
                    LockedAtUtc = request.LockImmediately ? DateTime.UtcNow : null,
                    LockedBy = request.LockImmediately ? actor : null,
                    CreatedBy = actor
                };

                versions.Add(version);
                return (versions, version);
            },
            ct);

        await _store.UpdateCollectionAsync<Factory, bool>(
            CollectionPaths.Factories(orgId),
            factories =>
            {
                var factory = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId);
                if (factory is not null)
                {
                    factory.ActiveVersionId = created.Id;
                    factory.UpdatedAtUtc = DateTime.UtcNow;
                    factory.UpdatedBy = actor;
                }
                return (factories, true);
            },
            ct);

        return MapVersion(created);
    }

    public async Task<FactoryVersionDto> LockVersionAsync(Guid factoryId, Guid versionId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        await EnsureFactoryExistsAsync(orgId, factoryId, ct);

        var updated = await _store.UpdateCollectionAsync<FactoryVersion, FactoryVersion>(
            CollectionPaths.FactoryVersions(orgId),
            versions =>
            {
                var target = versions.FirstOrDefault(v =>
                    v.Id == versionId && v.FactoryId == factoryId && v.OrganizationId == orgId)
                    ?? throw new DomainException("VERSION_NOT_FOUND", "Fabrika versiyonu bulunamadı.", 404);

                if (!target.IsLocked)
                {
                    target.IsLocked = true;
                    target.LockedAtUtc = DateTime.UtcNow;
                    target.LockedBy = actor;
                    target.UpdatedAtUtc = DateTime.UtcNow;
                    target.UpdatedBy = actor;
                }

                return (versions, target);
            },
            ct);

        return MapVersion(updated);
    }

    public async Task<FactoryDto> SetActiveVersionAsync(Guid factoryId, Guid versionId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);
        bool versionExists = versions.Any(v => v.Id == versionId && v.FactoryId == factoryId && v.OrganizationId == orgId);
        if (!versionExists)
            throw new DomainException("VERSION_NOT_FOUND", "Belirtilen fabrika versiyonu bulunamadı.", 404);

        var updated = await _store.UpdateCollectionAsync<Factory, Factory>(
            CollectionPaths.Factories(orgId),
            factories =>
            {
                var target = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
                    ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

                target.ActiveVersionId = versionId;
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (factories, target);
            },
            ct);

        return MapFactory(updated, versions);
    }

    public async Task<FactoryReadinessDto> GetReadinessAsync(Guid factoryId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        var factory = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
            ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

        var layouts = (await _store.ReadCollectionAsync<FactoryLayout>(CollectionPaths.Layouts(orgId), ct))
            .Where(l => l.FactoryId == factoryId && l.FactoryVersionId == factory.ActiveVersionId)
            .ToList();
        int nodeCount = layouts.FirstOrDefault()?.Nodes.Count ?? 0;

        int machineCount = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct))
            .Count(m => m.OrganizationId == orgId && (m.FactoryId == factoryId || m.FactoryId == null));

        int wcCount = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct))
            .Count(w => w.OrganizationId == orgId && (w.FactoryId == factoryId || w.FactoryId == null));

        int empCount = (await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct))
            .Count(e => e.OrganizationId == orgId && e.IsActive && (e.FactoryId == factoryId || e.FactoryId == null));

        int shiftCount = (await _store.ReadCollectionAsync<Shift>(CollectionPaths.Shifts(orgId), ct))
            .Count(s => s.OrganizationId == orgId && s.IsActive && (s.FactoryId == factoryId || s.FactoryId == null));

        int stockCount = (await _store.ReadCollectionAsync<StockItem>(CollectionPaths.Stocks(orgId), ct))
            .Count(s => s.OrganizationId == orgId && s.Quantity > 0);

        int productCount = (await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct))
            .Count(p => p.OrganizationId == orgId && p.RouteSteps.Count > 0 && (p.FactoryId == factoryId || p.FactoryId == null));

        int woCount = (await _store.ReadCollectionAsync<WorkOrder>(CollectionPaths.WorkOrders(orgId), ct))
            .Count(w => w.OrganizationId == orgId && w.Status != WorkOrderStatus.Cancelled && (w.FactoryId == factoryId || w.FactoryId == null));

        var steps = new List<ReadinessStepDto>
        {
            new("layout", "2D Fabrika Yerleşimi", "En az 1 istasyon/makine yerleşimi tasarlanmış olmalı.", nodeCount > 0, nodeCount, "/designer"),
            new("machines", "Makine Kütüphanesi", "Çevrim süresi ve MTBF/MTTR tanımlı makineler eklenmeli.", machineCount > 0, machineCount, "/machines"),
            new("workCenters", "İş Merkezleri", "Makineleri gruplayan en az 1 iş merkezi tanımlanmalı.", wcCount > 0, wcCount, "/work-centers"),
            new("employees", "Çalışanlar & Yetkinlik", "Makine yetkinlik seviyesini karşılayan aktif operatörler olmalı.", empCount > 0, empCount, "/employees"),
            new("shifts", "Vardiya Takvimi", "Çalışma saatleri ve molalar için vardiya tanımlanmalı.", shiftCount > 0, shiftCount, "/shifts"),
            new("stocks", "Depo & Başlangıç Stokları", "Üretimde tüketilecek hammadde/malzeme stoğu bulunmalı.", stockCount > 0, stockCount, "/inventory"),
            new("products", "Ürün, BOM & Rota", "En az 1 ürünün reçetesi ve operasyon rotası tanımlanmalı.", productCount > 0, productCount, "/products"),
            new("workOrders", "İş Emirleri", "Simülasyonda üretilecek aktif iş emri açılmış olmalı.", woCount > 0, woCount, "/work-orders")
        };

        int completed = steps.Count(s => s.IsReady);
        return new FactoryReadinessDto(
            factory.Id,
            factory.Code,
            factory.Name,
            completed == steps.Count,
            completed,
            steps.Count,
            steps);
    }

    private async Task EnsureFactoryExistsAsync(Guid orgId, Guid factoryId, CancellationToken ct)
    {
        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        if (!factories.Any(f => f.Id == factoryId && f.OrganizationId == orgId))
            throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);
    }

    private static FactoryDto MapFactory(Factory f, IReadOnlyList<FactoryVersion> allVersions)
    {
        var factoryVersions = allVersions.Where(v => v.FactoryId == f.Id).ToList();
        var active = factoryVersions.FirstOrDefault(v => v.Id == f.ActiveVersionId);
        return new FactoryDto(
            f.Id,
            f.OrganizationId,
            f.Code,
            f.Name,
            f.Description,
            f.Location,
            f.Industry,
            f.WidthMeters,
            f.LengthMeters,
            f.TimeZoneId,
            f.Currency,
            f.ActiveVersionId,
            factoryVersions.Count,
            active?.VersionTag,
            f.IsActive,
            f.CreatedAtUtc,
            f.UpdatedAtUtc);
    }

    private static FactoryVersionDto MapVersion(FactoryVersion v) =>
        new(
            v.Id,
            v.FactoryId,
            v.VersionNumber,
            v.VersionTag,
            v.Notes,
            v.IsLocked,
            v.CreatedAtUtc,
            v.LockedAtUtc,
            v.LockedBy,
            v.CreatedBy);
}
