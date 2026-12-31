using DFS.Application.Common;
using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public ProductService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var products = await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);
        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);

        return products
            .Where(p => p.OrganizationId == orgId && (!factoryId.HasValue || p.FactoryId == factoryId || p.FactoryId == null))
            .OrderBy(p => p.Code)
            .Select(p => MapDto(p, materials, wcs, machines))
            .ToList();
    }

    public async Task<ProductDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var products = await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct);
        var product = products.FirstOrDefault(p => p.Id == id && p.OrganizationId == orgId)
            ?? throw new DomainException("PRODUCT_NOT_FOUND", "Ürün bulunamadı.", 404);

        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);
        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);

        return MapDto(product, materials, wcs, machines);
    }

    public async Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var (materials, wcs, machines) = await ValidateRequestAndRefsAsync(orgId, request, ct);
        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Product, Product>(
            CollectionPaths.Products(orgId),
            list =>
            {
                if (list.Any(p => p.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("PRODUCT_CODE_EXISTS", $"'{code}' ürün kodu zaten kayıtlı.", 409);

                var entity = new Product { OrganizationId = orgId, CreatedBy = actor };
                ApplyFields(entity, request, code);
                list.Add(entity);
                return (list, entity);
            },
            ct);

        return MapDto(created, materials, wcs, machines);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, SaveProductRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var (materials, wcs, machines) = await ValidateRequestAndRefsAsync(orgId, request, ct);
        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Product, Product>(
            CollectionPaths.Products(orgId),
            list =>
            {
                var target = list.FirstOrDefault(p => p.Id == id && p.OrganizationId == orgId)
                    ?? throw new DomainException("PRODUCT_NOT_FOUND", "Ürün bulunamadı.", 404);

                if (list.Any(p => p.Id != id && p.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("PRODUCT_CODE_EXISTS", $"'{code}' ürün kodu başka bir üründe kullanılıyor.", 409);

                ApplyFields(target, request, code);
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);

        return MapDto(updated, materials, wcs, machines);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<Product, bool>(
            CollectionPaths.Products(orgId),
            list =>
            {
                var target = list.FirstOrDefault(p => p.Id == id && p.OrganizationId == orgId)
                    ?? throw new DomainException("PRODUCT_NOT_FOUND", "Ürün bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    private async Task<(Dictionary<Guid, Material> Materials, Dictionary<Guid, WorkCenter> Wcs, Dictionary<Guid, Machine> Machines)>
        ValidateRequestAndRefsAsync(Guid orgId, SaveProductRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            throw new DomainException("PRODUCT_FIELDS_INVALID", "Ürün kodu ve adı zorunludur.");
        if (req.SellingPrice < 0)
            throw new DomainException("PRODUCT_PRICE_INVALID", "Satış fiyatı negatif olamaz.");

        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);
        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct)).ToDictionary(m => m.Id);

        if (req.BomItems is not null)
        {
            foreach (var b in req.BomItems)
            {
                if (!materials.ContainsKey(b.MaterialId))
                    throw new DomainException("BOM_MATERIAL_NOT_FOUND", "Reçetedeki malzeme bulunamadı.", 404);
                if (b.QuantityPerUnit <= 0)
                    throw new DomainException("BOM_QTY_INVALID", "Reçete miktarı sıfırdan büyük olmalıdır.");
                if (b.ScrapFactorPercent is < 0 or >= 100)
                    throw new DomainException("BOM_SCRAP_INVALID", "Fire oranı %0 ile %100 arasında olmalıdır.");
            }
        }

        if (req.RouteSteps is not null)
        {
            var stepNumbers = new HashSet<int>();
            foreach (var r in req.RouteSteps)
            {
                if (string.IsNullOrWhiteSpace(r.OperationName))
                    throw new DomainException("ROUTE_OP_INVALID", "Operasyon adı zorunludur.");
                if (!stepNumbers.Add(r.StepNumber))
                    throw new DomainException("ROUTE_STEP_DUPLICATE", $"Rota adım numarası ({r.StepNumber}) tekrar edemez.");
                if (!wcs.ContainsKey(r.WorkCenterId))
                    throw new DomainException("ROUTE_WC_NOT_FOUND", "Rotadaki iş merkezi bulunamadı.", 404);
                if (r.PreferredMachineId.HasValue && !machines.ContainsKey(r.PreferredMachineId.Value))
                    throw new DomainException("ROUTE_MACHINE_NOT_FOUND", "Rotadaki makine bulunamadı.", 404);
                if (r.CycleTimeSec <= 0 || r.SetupTimeSec < 0 || r.TransportTimeToNextSec < 0)
                    throw new DomainException("ROUTE_TIME_INVALID", "Rota çevrim süresi pozitif, setup/taşıma süreleri negatif olmamalıdır.");
            }
        }

        return (materials, wcs, machines);
    }

    private static void ApplyFields(Product target, SaveProductRequest req, string normalizedCode)
    {
        target.FactoryId = req.FactoryId;
        target.Code = normalizedCode;
        target.Name = req.Name.Trim();
        target.Description = req.Description?.Trim();
        target.Category = string.IsNullOrWhiteSpace(req.Category) ? "Mamul" : req.Category.Trim();
        target.Unit = string.IsNullOrWhiteSpace(req.Unit) ? "Adet" : req.Unit.Trim();
        target.SellingPrice = req.SellingPrice;
        target.IsActive = req.IsActive;

        target.BomItems = (req.BomItems ?? Array.Empty<SaveBomItemRequest>())
            .Select(b => new BomItem
            {
                MaterialId = b.MaterialId,
                QuantityPerUnit = b.QuantityPerUnit,
                ScrapFactorPercent = b.ScrapFactorPercent,
                Notes = b.Notes?.Trim()
            })
            .ToList();

        target.RouteSteps = (req.RouteSteps ?? Array.Empty<SaveRouteStepRequest>())
            .OrderBy(r => r.StepNumber)
            .Select(r => new RouteStep
            {
                StepNumber = r.StepNumber,
                OperationName = r.OperationName.Trim(),
                WorkCenterId = r.WorkCenterId,
                PreferredMachineId = r.PreferredMachineId,
                SetupTimeSec = r.SetupTimeSec,
                CycleTimeSec = r.CycleTimeSec,
                RequiredOperators = Math.Max(0, r.RequiredOperators),
                TransportTimeToNextSec = r.TransportTimeToNextSec,
                Notes = r.Notes?.Trim()
            })
            .ToList();
    }

    private static ProductDto MapDto(
        Product p,
        Dictionary<Guid, Material> materials,
        Dictionary<Guid, WorkCenter> wcs,
        Dictionary<Guid, Machine> machines)
    {
        var bomDtos = p.BomItems.Select(b =>
        {
            materials.TryGetValue(b.MaterialId, out var mat);
            return new BomItemDto(
                b.Id,
                b.MaterialId,
                mat?.Code ?? "-",
                mat?.Name ?? "-",
                mat?.Unit ?? "Adet",
                b.QuantityPerUnit,
                b.ScrapFactorPercent,
                mat?.UnitCost ?? 0,
                b.Notes);
        }).ToList();

        double estMatCost = bomDtos.Sum(b => b.QuantityPerUnit * (1.0 + b.ScrapFactorPercent / 100.0) * b.UnitCost);

        var routeDtos = p.RouteSteps.OrderBy(r => r.StepNumber).Select(r =>
        {
            wcs.TryGetValue(r.WorkCenterId, out var wc);
            Machine? m = null;
            if (r.PreferredMachineId.HasValue) machines.TryGetValue(r.PreferredMachineId.Value, out m);
            return new RouteStepDto(
                r.Id,
                r.StepNumber,
                r.OperationName,
                r.WorkCenterId,
                wc?.Code ?? "-",
                wc?.Name ?? "-",
                r.PreferredMachineId,
                m?.Code,
                r.SetupTimeSec,
                r.CycleTimeSec,
                r.RequiredOperators,
                r.TransportTimeToNextSec,
                r.Notes);
        }).ToList();

        return new ProductDto(
            p.Id,
            p.OrganizationId,
            p.FactoryId,
            p.Code,
            p.Name,
            p.Description,
            p.Category,
            p.Unit,
            p.SellingPrice,
            Math.Round(estMatCost, 2),
            routeDtos.Sum(r => r.CycleTimeSec),
            routeDtos.Sum(r => r.SetupTimeSec),
            p.IsActive,
            bomDtos,
            routeDtos,
            p.CreatedAtUtc);
    }
}
