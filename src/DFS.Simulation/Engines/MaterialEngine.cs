using DFS.Simulation.Contracts;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class MaterialEngine
{
    public bool TryConsumeForPart(SimulationContext ctx, SimProductDef product)
    {
        if (ctx.MaterialSupplyStopped) return false;

        foreach (var item in product.BomItems)
        {
            double needed = item.QuantityPerUnit * (1.0 + item.ScrapFactorPercent / 100.0);
            if (!ctx.Stocks.TryGetValue(item.MaterialId, out double avail) || avail < needed)
            {
                return false;
            }
        }

        foreach (var item in product.BomItems)
        {
            double needed = item.QuantityPerUnit * (1.0 + item.ScrapFactorPercent / 100.0);
            ctx.Stocks[item.MaterialId] -= needed;
        }

        return true;
    }
}
