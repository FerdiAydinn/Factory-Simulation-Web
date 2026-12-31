using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class LogisticsEngine
{
    public bool CanAcceptIntoWorkCenter(SimulationContext ctx, Guid workCenterId)
    {
        if (!ctx.WorkCenters.TryGetValue(workCenterId, out var wc)) return true;
        if (!ctx.WorkCenterQueues.TryGetValue(workCenterId, out var q)) return true;

        return wc.Def.InputBufferCapacity <= 0 || q.Count < wc.Def.InputBufferCapacity;
    }
}
