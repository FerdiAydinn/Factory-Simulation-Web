using DFS.Domain.Enums;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class MachineEngine
{
    public void TransitionState(MachineRuntime machine, MachineState newState, double currentTimeSec)
    {
        if (machine.State == newState) return;

        double elapsed = Math.Max(0, currentTimeSec - machine.StateEnteredAtSec);
        AccumulateTime(machine, machine.State, elapsed);

        machine.State = newState;
        machine.StateEnteredAtSec = currentTimeSec;
    }

    public void FlushRemainingTime(SimulationContext ctx, double currentTimeSec)
    {
        foreach (var m in ctx.Machines.Values)
        {
            double elapsed = Math.Max(0, currentTimeSec - m.StateEnteredAtSec);
            AccumulateTime(m, m.State, elapsed);
            m.StateEnteredAtSec = currentTimeSec;
        }
    }

    private static void AccumulateTime(MachineRuntime m, MachineState state, double elapsed)
    {
        switch (state)
        {
            case MachineState.Running:
                m.RunningTimeSec += elapsed;
                m.TotalProcessingTimeSec += elapsed;
                break;
            case MachineState.Setup:
                m.SetupTimeSec += elapsed;
                break;
            case MachineState.Idle:
                m.IdleTimeSec += elapsed;
                break;
            case MachineState.Failed:
                m.FailedTimeSec += elapsed;
                break;
            case MachineState.Maintenance:
                m.MaintenanceTimeSec += elapsed;
                break;
            case MachineState.WaitingMaterial:
                m.WaitingMaterialTimeSec += elapsed;
                break;
            case MachineState.WaitingOperator:
                m.WaitingOperatorTimeSec += elapsed;
                break;
            case MachineState.Blocked:
                m.BlockedTimeSec += elapsed;
                break;
            case MachineState.Off:
                m.OffTimeSec += elapsed;
                break;
        }
    }
}
