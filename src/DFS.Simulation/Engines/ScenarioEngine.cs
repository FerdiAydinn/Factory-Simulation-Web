using DFS.Simulation.Contracts;

namespace DFS.Simulation.Engines;

public sealed class ScenarioEngine
{
    public FactorySnapshot ApplyOverrides(FactorySnapshot baseline, ScenarioOverrides? overrides)
    {
        if (overrides is null) return baseline;

        var machines = baseline.Machines.Select(m => m with
        {
            DefaultCycleTimeSec = Math.Max(0.5, m.DefaultCycleTimeSec * overrides.CycleTimeMultiplier),
            MtbfHours = Math.Max(1.0, m.MtbfHours * overrides.MaintenanceMtbfMultiplier)
        }).ToList();

        if (overrides.ExtraMachineCopies > 0 && machines.Count > 0)
        {
            var template = machines[0];
            for (int i = 0; i < overrides.ExtraMachineCopies; i++)
            {
                machines.Add(template with
                {
                    Id = Guid.NewGuid(),
                    Code = $"{template.Code}-EK{i + 1}",
                    Name = $"{template.Name} (Ek {i + 1})"
                });
            }
        }

        var wcs = baseline.WorkCenters.Select(wc => wc with
        {
            InputBufferCapacity = overrides.BufferCapacityOverride ?? wc.InputBufferCapacity,
            MachineIds = machines.Where(m => m.WorkCenterId == wc.Id || wc.MachineIds.Contains(m.Id)).Select(m => m.Id).ToList()
        }).ToList();

        var employees = baseline.Employees.ToList();
        for (int i = 0; i < overrides.ExtraOperators; i++)
        {
            employees.Add(new SimEmployeeDef(
                Guid.NewGuid(),
                $"OP-EK-{i + 1}",
                $"Ek Operatör {i + 1}",
                5,
                250,
                true));
        }

        var stocks = baseline.MaterialStocks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value * Math.Max(0, overrides.StockMultiplier));

        var products = baseline.Products.Select(p => p with
        {
            RouteSteps = p.RouteSteps.Select(r => r with
            {
                CycleTimeSec = Math.Max(0.5, r.CycleTimeSec * overrides.CycleTimeMultiplier)
            }).ToList()
        }).ToList();

        return baseline with
        {
            Machines = machines,
            WorkCenters = wcs,
            Employees = employees,
            MaterialStocks = stocks,
            Products = products
        };
    }
}
