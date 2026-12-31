using DFS.Simulation.Contracts;
using DFS.Simulation.State;

namespace DFS.Simulation.Engines;

public sealed class KPIEngine
{
    public KpiReport ComputeReport(SimulationContext ctx, double totalElapsedSec)
    {
        double elapsedHours = Math.Max(1e-6, totalElapsedSec / 3600.0);
        var machineKpis = new List<MachineKpiDto>();

        double sumAvailability = 0;
        double sumPerformance = 0;
        double sumQuality = 0;
        double sumUtil = 0;
        double totalEnergyKwh = 0;
        double totalOperatingCost = 0;
        int totalFailures = 0;
        double totalDownSec = 0;

        foreach (var m in ctx.Machines.Values.OrderBy(x => x.Def.Code))
        {
            double plannedTime = Math.Max(1.0, totalElapsedSec - m.OffTimeSec);
            double downTime = m.FailedTimeSec + m.MaintenanceTimeSec;
            double operatingTime = Math.Max(0, plannedTime - downTime);

            double availability = Math.Clamp(operatingTime / plannedTime, 0, 1);

            int totalParts = m.CompletedParts + m.ScrapParts;
            double idealTime = totalParts * m.Def.DefaultCycleTimeSec;
            double performance = operatingTime > 0 ? Math.Clamp(idealTime / operatingTime, 0, 1) : 0;

            double quality = totalParts > 0 ? Math.Clamp((double)m.CompletedParts / totalParts, 0, 1) : 1.0;
            double oee = availability * performance * quality;
            double utilization = Math.Clamp((m.RunningTimeSec + m.SetupTimeSec) / plannedTime, 0, 1);

            double activeHours = (m.RunningTimeSec + m.SetupTimeSec) / 3600.0;
            double energyKwh = activeHours * m.Def.EnergyConsumptionKw;
            double opCost = (plannedTime / 3600.0) * m.Def.HourlyCost;

            totalEnergyKwh += energyKwh;
            totalOperatingCost += opCost;
            totalFailures += m.FailureCount;
            totalDownSec += downTime;

            sumAvailability += availability;
            sumPerformance += performance;
            sumQuality += quality;
            sumUtil += utilization;

            machineKpis.Add(new MachineKpiDto(
                m.Def.Id,
                m.Def.Code,
                m.Def.Name,
                Math.Round(availability * 100.0, 2),
                Math.Round(performance * 100.0, 2),
                Math.Round(quality * 100.0, 2),
                Math.Round(oee * 100.0, 2),
                Math.Round(utilization * 100.0, 2),
                m.CompletedParts,
                m.ScrapParts,
                m.FailureCount,
                Math.Round(energyKwh, 2),
                Math.Round(opCost, 2),
                false));
        }

        // Identify bottleneck as highest utilization machine (or lowest OEE with active load)
        string? bottleneckCode = machineKpis
            .OrderByDescending(x => x.UtilizationPercent)
            .FirstOrDefault()?.Code;

        var finalMachineKpis = machineKpis
            .Select(x => x with { IsBottleneck = x.Code == bottleneckCode })
            .ToList();

        int mCount = Math.Max(1, machineKpis.Count);
        double avgAvail = (sumAvailability / mCount) * 100.0;
        double avgPerf = (sumPerformance / mCount) * 100.0;
        double avgQual = (sumQuality / mCount) * 100.0;
        double avgOee = (avgAvail / 100.0) * (avgPerf / 100.0) * (avgQual / 100.0) * 100.0;
        double avgUtil = (sumUtil / mCount) * 100.0;

        int totalGood = ctx.WorkOrders.Sum(w => w.CompletedParts);
        int totalScrap = ctx.WorkOrders.Sum(w => w.ScrapParts);
        int allProduced = totalGood + totalScrap;

        double throughputPerHour = totalGood / elapsedHours;
        double taktTimeSec = totalGood > 0 ? totalElapsedSec / totalGood : 0;

        double avgCycleSec = ctx.Machines.Values.Any(m => m.CompletedParts > 0)
            ? ctx.Machines.Values.Sum(m => m.TotalProcessingTimeSec) / Math.Max(1, ctx.Machines.Values.Sum(m => m.CompletedParts))
            : 0;

        var completedWos = ctx.WorkOrders.Where(w => w.CompletedAtSec.HasValue && w.StartedAtSec.HasValue).ToList();
        double avgLeadMin = completedWos.Count > 0
            ? completedWos.Average(w => (w.CompletedAtSec!.Value - w.StartedAtSec!.Value) / 60.0)
            : 0;

        double mtbfHours = totalFailures > 0
            ? (ctx.Machines.Values.Sum(m => m.RunningTimeSec) / 3600.0) / totalFailures
            : ctx.Machines.Values.Average(m => m.Def.MtbfHours);
        double mttrMin = totalFailures > 0
            ? (totalDownSec / 60.0) / totalFailures
            : ctx.Machines.Values.Average(m => m.Def.MttrMinutes);

        double scrapRate = allProduced > 0 ? ((double)totalScrap / allProduced) * 100.0 : 0;
        int totalWo = ctx.WorkOrders.Count;
        double onTimePct = totalWo > 0 ? ((double)completedWos.Count / totalWo) * 100.0 : 100.0;
        double unitCost = totalGood > 0 ? totalOperatingCost / totalGood : 0;

        return new KpiReport(
            Math.Round(avgOee, 2),
            Math.Round(avgAvail, 2),
            Math.Round(avgPerf, 2),
            Math.Round(avgQual, 2),
            Math.Round(throughputPerHour, 2),
            Math.Round(avgCycleSec, 2),
            Math.Round(taktTimeSec, 2),
            Math.Round(avgLeadMin, 2),
            ctx.CurrentWip,
            Math.Round(mtbfHours, 2),
            Math.Round(mttrMin, 2),
            Math.Round(avgUtil, 2),
            Math.Round(scrapRate, 2),
            Math.Round(onTimePct, 2),
            Math.Round(unitCost, 2),
            Math.Round(totalEnergyKwh, 2),
            totalGood,
            totalScrap,
            completedWos.Count,
            totalWo,
            bottleneckCode,
            finalMachineKpis);
    }
}
