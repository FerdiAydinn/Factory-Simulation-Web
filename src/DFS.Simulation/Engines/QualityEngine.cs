using DFS.Simulation.Core;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class QualityEngine
{
    public bool InspectPart(SimulationContext ctx, MachineRuntime machine, SeededRng rng)
    {
        double totalScrapPct = Math.Clamp(machine.Def.ScrapRatePercent + ctx.ExtraScrapPenaltyPercent, 0, 100);
        if (totalScrapPct <= 0) return true;

        bool isScrap = rng.NextDouble() * 100.0 < totalScrapPct;
        return !isScrap;
    }
}
