using DFS.Simulation.Contracts;
using DFS.Simulation.Core;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class MaintenanceEngine
{
    public void ScheduleNextFailure(
        SimulationContext ctx,
        EventScheduler scheduler,
        MachineRuntime machine,
        double currentTimeSec,
        SeededRng rng)
    {
        if (machine.Def.MtbfHours <= 0) return;

        double mtbfSec = machine.Def.MtbfHours * 3600.0;
        double deltaSec = ctx.Config.FailureModel switch
        {
            FailureModelType.Weibull => rng.NextWeibull(mtbfSec, ctx.Config.WeibullShape),
            FailureModelType.UsageBased => mtbfSec * (0.75 + 0.5 * rng.NextDouble()),
            _ => rng.NextExponential(mtbfSec)
        };

        double nextTime = currentTimeSec + Math.Max(60.0, deltaSec);
        if (nextTime <= ctx.Config.DurationHours * 3600.0)
        {
            scheduler.Schedule(nextTime, "MachineFailure", categoryPriority: 10, targetEntityId: machine.Def.Id.ToString());
        }
    }

    public double ComputeRepairDurationSec(MachineRuntime machine, SeededRng rng)
    {
        double meanSec = Math.Max(60.0, machine.Def.MttrMinutes * 60.0);
        return Math.Max(30.0, rng.NextExponential(meanSec));
    }
}
