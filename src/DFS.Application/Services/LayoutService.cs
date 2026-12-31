using DFS.Application.Common;
using DFS.Application.DTOs.Layouts;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class LayoutService : ILayoutService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public LayoutService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<FactoryLayoutDto> GetLayoutAsync(
        Guid factoryId,
        Guid? versionId = null,
        CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var (factory, version) = await ResolveFactoryAndVersionAsync(orgId, factoryId, versionId, ct);
        var layouts = await _store.ReadCollectionAsync<FactoryLayout>(CollectionPaths.Layouts(orgId), ct);

        var layout = layouts.FirstOrDefault(l =>
            l.FactoryId == factory.Id &&
            l.FactoryVersionId == version.Id &&
            l.OrganizationId == orgId);

        if (layout is null)
        {
            return new FactoryLayoutDto(
                factory.Id,
                version.Id,
                version.VersionTag,
                version.IsLocked,
                factory.WidthMeters,
                factory.LengthMeters,
                1.0,
                Array.Empty<LayoutNodeDto>(),
                Array.Empty<LayoutConnectionDto>(),
                version.UpdatedAtUtc);
        }

        return MapDto(layout, factory, version);
    }

    public async Task<FactoryLayoutDto> SaveLayoutAsync(
        Guid factoryId,
        SaveLayoutRequest request,
        CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var (factory, version) = await ResolveFactoryAndVersionAsync(orgId, factoryId, request.FactoryVersionId, ct);
        if (version.IsLocked)
        {
            throw new DomainException(
                "VERSION_LOCKED",
                $"'{version.VersionTag}' versiyonu kilitli olduğu için yerleşim değiştirilemez. Yeni bir taslak versiyon oluşturun.",
                409);
        }

        ValidateLayout(request);

        var saved = await _store.UpdateCollectionAsync<FactoryLayout, FactoryLayout>(
            CollectionPaths.Layouts(orgId),
            layouts =>
            {
                var existing = layouts.FirstOrDefault(l =>
                    l.FactoryId == factory.Id &&
                    l.FactoryVersionId == version.Id &&
                    l.OrganizationId == orgId);

                if (existing is null)
                {
                    existing = new FactoryLayout
                    {
                        OrganizationId = orgId,
                        FactoryId = factory.Id,
                        FactoryVersionId = version.Id,
                        CreatedBy = actor
                    };
                    layouts.Add(existing);
                }

                existing.GridSizeMeters = request.GridSizeMeters > 0 ? request.GridSizeMeters : 1.0;
                existing.Nodes = request.Nodes.Select(n => new LayoutNode
                {
                    Id = n.Id == Guid.Empty ? Guid.NewGuid() : n.Id,
                    Type = n.Type,
                    Code = n.Code.Trim().ToUpperInvariant(),
                    Name = n.Name.Trim(),
                    X = n.X,
                    Y = n.Y,
                    Width = n.Width,
                    Height = n.Height,
                    RotationDeg = n.RotationDeg,
                    ColorHex = n.ColorHex,
                    LinkedMachineId = n.LinkedMachineId,
                    LinkedWorkCenterId = n.LinkedWorkCenterId
                }).ToList();

                existing.Connections = request.Connections.Select(c => new LayoutConnection
                {
                    Id = c.Id == Guid.Empty ? Guid.NewGuid() : c.Id,
                    SourceNodeId = c.SourceNodeId,
                    TargetNodeId = c.TargetNodeId,
                    TransportTimeSec = c.TransportTimeSec,
                    Capacity = c.Capacity,
                    Direction = c.Direction,
                    Label = c.Label?.Trim()
                }).ToList();

                existing.UpdatedAtUtc = DateTime.UtcNow;
                existing.UpdatedBy = actor;
                return (layouts, existing);
            },
            ct);

        return MapDto(saved, factory, version);
    }

    private async Task<(Factory Factory, FactoryVersion Version)> ResolveFactoryAndVersionAsync(
        Guid orgId,
        Guid factoryId,
        Guid? versionId,
        CancellationToken ct)
    {
        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        var factory = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
            ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

        Guid targetVersionId = versionId ?? factory.ActiveVersionId
            ?? throw new DomainException("VERSION_NOT_FOUND", "Fabrika için aktif versiyon bulunamadı.", 404);

        var versions = await _store.ReadCollectionAsync<FactoryVersion>(CollectionPaths.FactoryVersions(orgId), ct);
        var version = versions.FirstOrDefault(v =>
            v.Id == targetVersionId &&
            v.FactoryId == factory.Id &&
            v.OrganizationId == orgId)
            ?? throw new DomainException("VERSION_NOT_FOUND", "Fabrika versiyonu bulunamadı.", 404);

        return (factory, version);
    }

    private static void ValidateLayout(SaveLayoutRequest request)
    {
        var nodeIds = new HashSet<Guid>();
        var nodeCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var node in request.Nodes)
        {
            if (node.Id == Guid.Empty)
                throw new DomainException("NODE_ID_INVALID", "Yerleşim nesnesi kimliği geçersiz.");
            if (!nodeIds.Add(node.Id))
                throw new DomainException("NODE_ID_DUPLICATE", "Tekrarlayan yerleşim nesnesi kimliği.");
            if (string.IsNullOrWhiteSpace(node.Code) || string.IsNullOrWhiteSpace(node.Name))
                throw new DomainException("NODE_FIELDS_INVALID", "Tüm yerleşim nesnelerinde kod ve ad zorunludur.");
            if (!nodeCodes.Add(node.Code.Trim()))
                throw new DomainException("NODE_CODE_DUPLICATE", $"'{node.Code}' nesne kodu yerleşimde birden fazla kez kullanılamaz.");
            if (node.Width <= 0 || node.Height <= 0)
                throw new DomainException("NODE_SIZE_INVALID", "Nesne genişlik ve yüksekliği sıfırdan büyük olmalıdır.");
        }

        foreach (var conn in request.Connections)
        {
            if (!nodeIds.Contains(conn.SourceNodeId) || !nodeIds.Contains(conn.TargetNodeId))
                throw new DomainException("CONNECTION_NODE_MISSING", "Bağlantıdaki kaynak veya hedef istasyon yerleşimde bulunamadı.");
            if (conn.SourceNodeId == conn.TargetNodeId)
                throw new DomainException("CONNECTION_SELF_LOOP", "Bir istasyon kendisine bağlanamaz.");
            if (conn.TransportTimeSec < 0)
                throw new DomainException("CONNECTION_TIME_INVALID", "Taşıma süresi negatif olamaz.");
            if (conn.Capacity < 1)
                throw new DomainException("CONNECTION_CAPACITY_INVALID", "Bağlantı kapasitesi en az 1 olmalıdır.");
        }
    }

    private static FactoryLayoutDto MapDto(FactoryLayout l, Factory f, FactoryVersion v) =>
        new(
            f.Id,
            v.Id,
            v.VersionTag,
            v.IsLocked,
            f.WidthMeters,
            f.LengthMeters,
            l.GridSizeMeters,
            l.Nodes.Select(n => new LayoutNodeDto(
                n.Id, n.Type, n.Code, n.Name, n.X, n.Y, n.Width, n.Height,
                n.RotationDeg, n.ColorHex, n.LinkedMachineId, n.LinkedWorkCenterId)).ToList(),
            l.Connections.Select(c => new LayoutConnectionDto(
                c.Id, c.SourceNodeId, c.TargetNodeId, c.TransportTimeSec,
                c.Capacity, c.Direction, c.Label)).ToList(),
            l.UpdatedAtUtc);
}
