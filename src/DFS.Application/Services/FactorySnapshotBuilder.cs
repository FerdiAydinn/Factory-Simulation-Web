using DFS.Application.Common;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Simulation.Contracts;

namespace DFS.Application.Services;

public sealed class FactorySnapshotBuilder
{
    private readonly IJsonDataStore _store;

    public FactorySnapshotBuilder(IJsonDataStore store)
    {
        _store = store;
    }

    public async Task<FactorySnapshot> BuildAsync(Guid orgId, Guid factoryId, CancellationToken ct = default)
    {
        var factories = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        var factory = factories.FirstOrDefault(f => f.Id == factoryId && f.OrganizationId == orgId)
            ?? throw new DomainException("FACTORY_NOT_FOUND", "Fabrika bulunamadı.", 404);

        var wcs = (await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct))
            .Where(w => w.OrganizationId == orgId && (w.FactoryId == factoryId || w.FactoryId == null))
            .ToList();

        var machines = (await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct))
            .Where(m => m.OrganizationId == orgId && (m.FactoryId == factoryId || m.FactoryId == null))
            .ToList();

        var employees = (await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct))
            .Where(e => e.OrganizationId == orgId && (e.FactoryId == factoryId || e.FactoryId == null))
            .ToList();

        var materials = (await _store.ReadCollectionAsync<Material>(CollectionPaths.Materials(orgId), ct))
            .ToDictionary(m => m.Id);

        var stocks = (await _store.ReadCollectionAsync<StockItem>(CollectionPaths.Stocks(orgId), ct))
            .Where(s => s.OrganizationId == orgId)
            .GroupBy(s => s.MaterialId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var products = (await _store.ReadCollectionAsync<Product>(CollectionPaths.Products(orgId), ct))
            .Where(p => p.OrganizationId == orgId && (p.FactoryId == factoryId || p.FactoryId == null))
            .ToList();

        var workOrders = (await _store.ReadCollectionAsync<WorkOrder>(CollectionPaths.WorkOrders(orgId), ct))
            .Where(wo => wo.OrganizationId == orgId && (wo.FactoryId == factoryId || wo.FactoryId == null) && wo.Status != Domain.Enums.WorkOrderStatus.Cancelled)
            .ToList();

        var machineToWc = new Dictionary<Guid, Guid>();
        foreach (var wc in wcs)
        {
            foreach (var mid in wc.MachineIds)
            {
                machineToWc[mid] = wc.Id;
            }
        }

        var simMachines = machines.Select(m => new SimMachineDef(
            m.Id, m.Code, m.Name, m.Type, m.InitialState,
            m.DefaultCycleTimeSec, m.SetupTimeSec, m.Capacity,
            m.RequiredOperators, m.MinOperatorSkillLevel,
            m.EnergyConsumptionKw, m.HourlyCost,
            m.MtbfHours, m.MttrMinutes, m.ScrapRatePercent, m.MaintenancePeriodHours,
            machineToWc.TryGetValue(m.Id, out var wcId) ? wcId : wcs.FirstOrDefault()?.Id)).ToList();

        var simWcs = wcs.Select(w => new SimWorkCenterDef(
            w.Id, w.Code, w.Name, w.Capacity, w.RequiredOperators,
            w.InputBufferCapacity, w.OutputBufferCapacity, w.Priority, w.MachineIds)).ToList();

        var simEmps = employees.Select(e => new SimEmployeeDef(
            e.Id, e.EmployeeCode, e.FullName, e.SkillLevel, e.HourlyCost, e.IsActive)).ToList();

        var simProds = products.Select(p => new SimProductDef(
            p.Id, p.Code, p.Name, p.SellingPrice,
            p.BomItems.Select(b =>
            {
                materials.TryGetValue(b.MaterialId, out var mat);
                return new SimBomItemDef(b.MaterialId, mat?.Code ?? "-", b.QuantityPerUnit, b.ScrapFactorPercent, mat?.UnitCost ?? 0);
            }).ToList(),
            p.RouteSteps.OrderBy(r => r.StepNumber).Select(r => new SimRouteStepDef(
                r.StepNumber, r.OperationName, r.WorkCenterId, r.PreferredMachineId,
                r.SetupTimeSec, r.CycleTimeSec, r.RequiredOperators, r.TransportTimeToNextSec)).ToList())).ToList();

        var simWos = workOrders.Select(wo => new SimWorkOrderDef(
            wo.Id, wo.OrderNumber, wo.ProductId, wo.Quantity, wo.PriorityRule,
            wo.ManualPriority, wo.DueDateUtc, wo.CreatedAtUtc)).ToList();

        return new FactorySnapshot(
            factory.Id, factory.Code, factory.Name,
            simMachines, simWcs, simEmps, stocks, simProds, simWos);
    }
}
