using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class ResourceEngine
{
    public EmployeeRuntime? TryAcquireOperator(SimulationContext ctx, Guid machineId, int requiredOperators, int minSkillLevel)
    {
        if (requiredOperators <= 0) return null;

        var candidate = ctx.Employees.Values
            .Where(e => e.Def.IsAvailable && !e.IsAbsent && !e.IsBusy && e.Def.SkillLevel >= minSkillLevel)
            .OrderBy(e => e.Def.SkillLevel)
            .ThenBy(e => e.Def.Id)
            .FirstOrDefault();

        if (candidate is not null)
        {
            candidate.IsBusy = true;
            candidate.AssignedMachineId = machineId;
        }

        return candidate;
    }

    public void ReleaseOperator(SimulationContext ctx, MachineRuntime machine)
    {
        if (!machine.AssignedOperatorId.HasValue) return;
        if (ctx.Employees.TryGetValue(machine.AssignedOperatorId.Value, out var emp))
        {
            emp.IsBusy = false;
            emp.AssignedMachineId = null;
        }
        machine.AssignedOperatorId = null;
    }

    public bool HasQualifiedOperatorAvailable(SimulationContext ctx, int requiredOperators, int minSkillLevel)
    {
        if (requiredOperators <= 0) return true;
        return ctx.Employees.Values.Any(e =>
            e.Def.IsAvailable && !e.IsAbsent && !e.IsBusy && e.Def.SkillLevel >= minSkillLevel);
    }
}
