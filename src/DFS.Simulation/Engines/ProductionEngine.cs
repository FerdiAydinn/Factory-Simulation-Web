using DFS.Domain.Enums;
using DFS.Simulation.Contracts;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class ProductionEngine
{
    public IReadOnlyList<WorkOrderRuntime> GetOrderedWorkOrders(SimulationContext ctx)
    {
        PriorityRule? globalOverride = ctx.Config.PriorityRuleOverride;
        var pending = ctx.WorkOrders.Where(w => w.DispatchedParts < w.TotalQty);

        if (globalOverride.HasValue)
        {
            return ApplyRule(pending, globalOverride.Value).ToList();
        }

        // Mixed per-order rules: sort by effective rule or EDD fallback
        return pending
            .OrderBy(w => w.DynamicPriority)
            .ThenBy(w => w.Def.DueDateUtc)
            .ThenBy(w => w.Def.CreatedAtUtc)
            .ToList();
    }

    private static IEnumerable<WorkOrderRuntime> ApplyRule(IEnumerable<WorkOrderRuntime> items, PriorityRule rule) =>
        rule switch
        {
            PriorityRule.FIFO => items.OrderBy(w => w.Def.CreatedAtUtc),
            PriorityRule.LIFO => items.OrderByDescending(w => w.Def.CreatedAtUtc),
            PriorityRule.EDD => items.OrderBy(w => w.Def.DueDateUtc),
            PriorityRule.SPT => items.OrderBy(w => w.Product.RouteSteps.Sum(r => r.CycleTimeSec) * w.TotalQty),
            PriorityRule.Manual => items.OrderBy(w => w.DynamicPriority).ThenBy(w => w.Def.DueDateUtc),
            _ => items.OrderBy(w => w.Def.DueDateUtc)
        };
}
