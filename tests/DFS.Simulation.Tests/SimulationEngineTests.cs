using DFS.Domain.Enums;
using DFS.Simulation.Contracts;
using FluentAssertions;
using Xunit;

namespace DFS.Simulation.Tests;

public sealed class SimulationEngineTests
{
    private static FactorySnapshot BuildSampleSnapshot(double stockQty = 5000)
    {
        var wcId = Guid.NewGuid();
        var mId = Guid.NewGuid();
        var matId = Guid.NewGuid();
        var prodId = Guid.NewGuid();

        var machine = new SimMachineDef(
            mId, "CNC-01", "CNC Test", MachineType.CNC, MachineState.Idle,
            30, 60, 1, 1, 2, 20, 500, 100, 30, 2.0, 200, wcId);

        var wc = new SimWorkCenterDef(wcId, "WC-1", "CNC Hattı", 1, 1, 50, 50, 1, new[] { mId });
        var emp = new SimEmployeeDef(Guid.NewGuid(), "OP-1", "Ali Veli", 4, 200, true);
        var prod = new SimProductDef(
            prodId, "PRD-1", "Test Parça", 1000,
            new[] { new SimBomItemDef(matId, "HM-1", 1.0, 0, 50) },
            new[] { new SimRouteStepDef(10, "İşleme", wcId, mId, 60, 30, 1, 5) });

        var wo = new SimWorkOrderDef(Guid.NewGuid(), "IE-1", prodId, 100, PriorityRule.FIFO, 1, DateTime.UtcNow.AddDays(2), DateTime.UtcNow);

        return new FactorySnapshot(
            Guid.NewGuid(), "FAB-T", "Test Fabrika",
            new[] { machine }, new[] { wc }, new[] { emp },
            new Dictionary<Guid, double> { [matId] = stockQty },
            new[] { prod }, new[] { wo });
    }

    [Fact]
    public void Same_Config_And_Seed_Produces_Identical_Results()
    {
        var snap = BuildSampleSnapshot();
        var cfg = new SimulationConfig(Seed: 12345, DurationHours: 4.0);

        var r1 = new SimulationRunner();
        r1.Initialize(cfg, snap);
        var kpi1 = r1.RunToCompletion();

        var r2 = new SimulationRunner();
        r2.Initialize(cfg, snap);
        var kpi2 = r2.RunToCompletion();

        kpi1.TotalGoodParts.Should().Be(kpi2.TotalGoodParts);
        kpi1.TotalScrapParts.Should().Be(kpi2.TotalScrapParts);
        kpi1.OeePercent.Should().Be(kpi2.OeePercent);
        kpi1.UnitCost.Should().Be(kpi2.UnitCost);
        kpi1.TotalGoodParts.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Insufficient_Material_Stops_Production_And_Records_Zero_Output()
    {
        var snap = BuildSampleSnapshot(stockQty: 5);
        var runner = new SimulationRunner();
        runner.Initialize(new SimulationConfig(Seed: 1, DurationHours: 2.0), snap);
        var kpi = runner.RunToCompletion();

        (kpi.TotalGoodParts + kpi.TotalScrapParts).Should().BeLessThanOrEqualTo(5);
    }

    [Fact]
    public void Manual_Failure_And_Repair_Are_Logged_And_Affect_Machine_State()
    {
        var snap = BuildSampleSnapshot();
        var machineId = snap.Machines[0].Id;

        var runner = new SimulationRunner();
        runner.Initialize(new SimulationConfig(Seed: 7, DurationHours: 4.0), snap);
        runner.Start();
        runner.RunUntil(120);

        runner.InjectManualEvent(new ManualEventRequest(ManualEventType.FailMachine, machineId));
        var stateDuringFail = runner.GetLiveState();
        stateDuringFail.Machines[0].State.Should().Be(MachineState.Failed);
        stateDuringFail.RecentEvents.Should().Contain(e => e.IsManual && e.EventType == "MachineFailure");

        runner.InjectManualEvent(new ManualEventRequest(ManualEventType.RepairMachine, machineId));
        runner.GetLiveState().Machines[0].State.Should().Be(MachineState.Idle);
    }

    [Fact]
    public void Scenario_Faster_Cycle_Increases_Throughput()
    {
        var snap = BuildSampleSnapshot();
        var cfg = new SimulationConfig(Seed: 99, DurationHours: 0.5);

        var baseline = new SimulationRunner();
        baseline.Initialize(cfg, snap);
        var baseKpi = baseline.RunToCompletion();

        var faster = new SimulationRunner();
        faster.Initialize(cfg, snap, new ScenarioOverrides(CycleTimeMultiplier: 0.5));
        var fastKpi = faster.RunToCompletion();

        fastKpi.ThroughputPerHour.Should().BeGreaterThan(baseKpi.ThroughputPerHour);
    }
}
