using DFS.Application.Common;
using DFS.Application.DTOs.Production;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class WorkOrderService : IWorkOrderService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public WorkOrderService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<WorkOrderDto>> GetAllAsync(
        Guid? factoryId = null,
        PriorityRule? sortByRule = null,
        CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var orders = await _store.ReadCollectionAsync<WorkOrder>(CollectionPaths.WorkOrders(orgId), ct);
        var products = (await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct)).ToDictionary(p => p.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);

        var filtered = orders
            .Where(o => o.OrganizationId == orgId && (!factoryId.HasValue || o.FactoryId == factoryId || o.FactoryId == null));

        IEnumerable<WorkOrder> ordered = sortByRule switch
        {
            PriorityRule.FIFO => filtered.OrderBy(o => o.CreatedAtUtc),
            PriorityRule.LIFO => filtered.OrderByDescending(o => o.CreatedAtUtc),
            PriorityRule.EDD => filtered.OrderBy(o => o.DueDateUtc),
            PriorityRule.SPT => filtered.OrderBy(o => o.TargetDurationMinutes),
            PriorityRule.Manual => filtered.OrderBy(o => o.ManualPriority).ThenBy(o => o.DueDateUtc),
            _ => filtered.OrderBy(o => o.DueDateUtc)
        };

        return ordered.Select(o => MapDto(o, products, materials, wcs)).ToList();
    }

    public async Task<WorkOrderDto> CreateAsync(SaveWorkOrderRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var (product, materials, wcs) = await ValidateAndLoadRefsAsync(orgId, request, ct);
        string orderNo = request.OrderNumber.Trim().ToUpperInvariant();

        double targetMinutes = CalculateTargetMinutes(product, request.Quantity);

        var created = await _store.UpdateCollectionAsync<WorkOrder, WorkOrder>(
            CollectionPaths.WorkOrders(orgId),
            list =>
            {
                if (list.Any(o => o.OrderNumber.Equals(orderNo, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("WORKORDER_EXISTS", $"'{orderNo}' iş emri numarası zaten kayıtlı.", 409);

                var entity = new WorkOrder
                {
                    OrganizationId = orgId,
                    FactoryId = request.FactoryId,
                    OrderNumber = orderNo,
                    ProductId = product.Id,
                    Quantity = request.Quantity,
                    PriorityRule = request.PriorityRule,
                    ManualPriority = Math.Clamp(request.ManualPriority, 1, 100),
                    DueDateUtc = request.DueDateUtc,
                    AssignedWorkCenterId = request.AssignedWorkCenterId ?? product.RouteSteps.FirstOrDefault()?.WorkCenterId,
                    TargetDurationMinutes = targetMinutes,
                    Status = request.Status,
                    CreatedBy = actor,
                    OperationLogs = product.RouteSteps.OrderBy(r => r.StepNumber).Select(r => new WorkOrderOperationLog
                    {
                        StepNumber = r.StepNumber,
                        OperationName = r.OperationName,
                        WorkCenterId = r.WorkCenterId
                    }).ToList()
                };
                list.Add(entity);
                return (list, entity);
            },
            ct);

        var productsDict = new Dictionary<Guid, Product> { [product.Id] = product };
        return MapDto(created, productsDict, materials, wcs);
    }

    public async Task<WorkOrderDto> UpdateAsync(Guid id, SaveWorkOrderRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        var (product, materials, wcs) = await ValidateAndLoadRefsAsync(orgId, request, ct);
        string orderNo = request.OrderNumber.Trim().ToUpperInvariant();
        double targetMinutes = CalculateTargetMinutes(product, request.Quantity);

        var updated = await _store.UpdateCollectionAsync<WorkOrder, WorkOrder>(
            CollectionPaths.WorkOrders(orgId),
            list =>
            {
                var target = list.FirstOrDefault(o => o.Id == id && o.OrganizationId == orgId)
                    ?? throw new DomainException("WORKORDER_NOT_FOUND", "İş emri bulunamadı.", 404);

                if (list.Any(o => o.Id != id && o.OrderNumber.Equals(orderNo, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("WORKORDER_EXISTS", $"'{orderNo}' iş emri numarası başka bir kayıtta kullanılıyor.", 409);

                target.FactoryId = request.FactoryId;
                target.OrderNumber = orderNo;
                target.ProductId = product.Id;
                target.Quantity = request.Quantity;
                target.PriorityRule = request.PriorityRule;
                target.ManualPriority = Math.Clamp(request.ManualPriority, 1, 100);
                target.DueDateUtc = request.DueDateUtc;
                target.AssignedWorkCenterId = request.AssignedWorkCenterId ?? product.RouteSteps.FirstOrDefault()?.WorkCenterId;
                target.TargetDurationMinutes = targetMinutes;
                target.Status = request.Status;
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);

        var productsDict = new Dictionary<Guid, Product> { [product.Id] = product };
        return MapDto(updated, productsDict, materials, wcs);
    }

    public async Task<WorkOrderDto> ChangeStatusAsync(Guid id, WorkOrderStatus newStatus, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var updated = await _store.UpdateCollectionAsync<WorkOrder, WorkOrder>(
            CollectionPaths.WorkOrders(orgId),
            list =>
            {
                var target = list.FirstOrDefault(o => o.Id == id && o.OrganizationId == orgId)
                    ?? throw new DomainException("WORKORDER_NOT_FOUND", "İş emri bulunamadı.", 404);
                target.Status = newStatus;
                if (newStatus == WorkOrderStatus.InProgress && target.OperationLogs.Count > 0 && target.OperationLogs[0].StartedAtUtc is null)
                    target.OperationLogs[0].StartedAtUtc = DateTime.UtcNow;
                if (newStatus == WorkOrderStatus.Completed)
                {
                    target.CompletedQuantity = target.Quantity;
                    foreach (var log in target.OperationLogs)
                    {
                        log.StartedAtUtc ??= DateTime.UtcNow;
                        log.CompletedAtUtc ??= DateTime.UtcNow;
                        log.CompletedQuantity = target.Quantity;
                    }
                }
                target.UpdatedAtUtc = DateTime.UtcNow;
                return (list, target);
            },
            ct);

        var products = (await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct)).ToDictionary(p => p.Id);
        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);
        return MapDto(updated, products, materials, wcs);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<WorkOrder, bool>(
            CollectionPaths.WorkOrders(orgId),
            list =>
            {
                var target = list.FirstOrDefault(o => o.Id == id && o.OrganizationId == orgId)
                    ?? throw new DomainException("WORKORDER_NOT_FOUND", "İş emri bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    private async Task<(Product Product, Dictionary<Guid, Material> Materials, Dictionary<Guid, WorkCenter> Wcs)>
        ValidateAndLoadRefsAsync(Guid orgId, SaveWorkOrderRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.OrderNumber))
            throw new DomainException("WORKORDER_NO_INVALID", "İş emri numarası zorunludur.");
        if (req.Quantity <= 0)
            throw new DomainException("WORKORDER_QTY_INVALID", "Üretim miktarı sıfırdan büyük olmalıdır.");

        var products = await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct);
        var product = products.FirstOrDefault(p => p.Id == req.ProductId && p.OrganizationId == orgId)
            ?? throw new DomainException("PRODUCT_NOT_FOUND", "Seçilen ürün bulunamadı.", 404);

        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct)).ToDictionary(w => w.Id);
        if (req.AssignedWorkCenterId.HasValue && !wcs.ContainsKey(req.AssignedWorkCenterId.Value))
            throw new DomainException("WORKCENTER_NOT_FOUND", "Atanan iş merkezi bulunamadı.", 404);

        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct)).ToDictionary(m => m.Id);
        return (product, materials, wcs);
    }

    private static double CalculateTargetMinutes(Product p, double qty)
    {
        double setupSec = p.RouteSteps.Sum(r => r.SetupTimeSec);
        double cycleSec = p.RouteSteps.Sum(r => r.CycleTimeSec) * qty;
        return Math.Round((setupSec + cycleSec) / 60.0, 1);
    }

    private static WorkOrderDto MapDto(
        WorkOrder o,
        Dictionary<Guid, Product> products,
        Dictionary<Guid, Material> materials,
        Dictionary<Guid, WorkCenter> wcs)
    {
        products.TryGetValue(o.ProductId, out var prod);
        WorkCenter? wc = null;
        if (o.AssignedWorkCenterId.HasValue) wcs.TryGetValue(o.AssignedWorkCenterId.Value, out wc);

        var matReqs = prod is null
            ? new List<WorkOrderMaterialReqDto>()
            : prod.BomItems.Select(b =>
            {
                materials.TryGetValue(b.MaterialId, out var mat);
                double reqQty = Math.Round(o.Quantity * b.QuantityPerUnit * (1.0 + b.ScrapFactorPercent / 100.0), 2);
                return new WorkOrderMaterialReqDto(
                    b.MaterialId,
                    mat?.Code ?? "-",
                    mat?.Name ?? "-",
                    mat?.Unit ?? "Adet",
                    reqQty);
            }).ToList();

        return new WorkOrderDto(
            o.Id,
            o.OrganizationId,
            o.FactoryId,
            o.OrderNumber,
            o.ProductId,
            prod?.Code ?? "-",
            prod?.Name ?? "-",
            o.Quantity,
            o.CompletedQuantity,
            o.ScrapQuantity,
            o.PriorityRule,
            o.ManualPriority,
            o.DueDateUtc,
            o.AssignedWorkCenterId,
            wc?.Code,
            o.TargetDurationMinutes,
            o.Status,
            matReqs,
            o.OperationLogs.Select(l => new WorkOrderOperationLogDto(
                l.StepNumber, l.OperationName, l.WorkCenterId,
                l.StartedAtUtc, l.CompletedAtUtc, l.CompletedQuantity)).ToList(),
            o.CreatedAtUtc);
    }
}
