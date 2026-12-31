using DFS.Domain.Enums;
using DFS.Simulation.Contracts;
using DFS.Simulation.Core;
using DFS.Simulation.Engines;
using DFS.Simulation.State;

namespace DFS.Simulation;

/// <summary>
/// Bağımsız C# Ayrık Olay Simülasyon (DES) Motoru yürütücüsü.
/// Tüm 12 alt motoru deterministik öncelik kuyruğu ve tohumlu rastgelelik ile koordine eder.
/// </summary>
public sealed class SimulationRunner
{
    private readonly SimulationClock _clock;
    private readonly EventScheduler _scheduler = new();
    private readonly MachineEngine _machineEngine = new();
    private readonly ProductionEngine _productionEngine = new();
    private readonly ResourceEngine _resourceEngine = new();
    private readonly MaterialEngine _materialEngine = new();
    private readonly MaintenanceEngine _maintenanceEngine = new();
    private readonly QualityEngine _qualityEngine = new();
    private readonly LogisticsEngine _logisticsEngine = new();
    private readonly KPIEngine _kpiEngine = new();
    private readonly ScenarioEngine _scenarioEngine = new();
    private readonly SimulationRecorder _recorder = new();

    private SeededRng _rng = new(42);
    private SimulationContext? _ctx;
    private FactorySnapshot? _baselineSnapshot;
    private ScenarioOverrides? _overrides;
    private SimulationConfig _config = new();

    public bool IsRunning { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsCompleted { get; private set; }
    public double CurrentTimeSec => _clock.CurrentTimeSec;
    public double TargetDurationSec => _config.DurationHours * 3600.0;
    public SimulationRecorder Recorder => _recorder;

    public SimulationRunner()
    {
        _clock = new SimulationClock();
    }

    public void Initialize(SimulationConfig config, FactorySnapshot baselineSnapshot, ScenarioOverrides? overrides = null)
    {
        _config = config;
        _baselineSnapshot = baselineSnapshot;
        _overrides = overrides;

        Reset();
    }

    public void Reset()
    {
        if (_baselineSnapshot is null)
            throw new InvalidOperationException("Simülasyon başlatılmadan önce Initialize çağrılmalıdır.");

        _clock.Reset();
        _clock.SpeedMultiplier = _config.SpeedMultiplier;
        _scheduler.Clear();
        _recorder.Clear();
        _rng = new SeededRng(_config.Seed);
        IsRunning = false;
        IsPaused = false;
        IsCompleted = false;

        var effectiveSnapshot = _scenarioEngine.ApplyOverrides(_baselineSnapshot, _overrides);
        _ctx = new SimulationContext { Config = _config, Snapshot = effectiveSnapshot };

        foreach (var wc in effectiveSnapshot.WorkCenters)
        {
            _ctx.WorkCenters[wc.Id] = new WorkCenterRuntime { Def = wc };
            _ctx.WorkCenterQueues[wc.Id] = new Queue<ActiveJob>();
        }

        foreach (var m in effectiveSnapshot.Machines)
        {
            var rt = new MachineRuntime { Def = m, State = m.InitialState, StateEnteredAtSec = 0 };
            _ctx.Machines[m.Id] = rt;
            _maintenanceEngine.ScheduleNextFailure(_ctx, _scheduler, rt, 0, _rng);
        }

        foreach (var emp in effectiveSnapshot.Employees)
        {
            _ctx.Employees[emp.Id] = new EmployeeRuntime { Def = emp };
        }

        foreach (var kvp in effectiveSnapshot.MaterialStocks)
        {
            _ctx.Stocks[kvp.Key] = kvp.Value;
        }

        var prodMap = effectiveSnapshot.Products.ToDictionary(p => p.Id);
        foreach (var wo in effectiveSnapshot.WorkOrders)
        {
            if (prodMap.TryGetValue(wo.ProductId, out var prod) && prod.RouteSteps.Count > 0)
            {
                _ctx.WorkOrders.Add(new WorkOrderRuntime
                {
                    Def = wo,
                    Product = prod,
                    DynamicPriority = wo.ManualPriority
                });
            }
        }

        _recorder.RecordEvent(0, "SimulationInitialized", null, $"Simülasyon hazırlandı (Tohum={_config.Seed}, Süre={_config.DurationHours}sa)");

        // Kick off initial work order dispatching
        _scheduler.Schedule(0, "DispatchTick", categoryPriority: 50);
    }

    public void SetSpeed(double multiplier)
    {
        if (multiplier > 0)
        {
            _clock.SpeedMultiplier = multiplier;
        }
    }

    public void Start()
    {
        IsRunning = true;
        IsPaused = false;
    }

    public void Pause()
    {
        IsRunning = false;
        IsPaused = true;
        _recorder.RecordEvent(_clock.CurrentTimeSec, "SimulationPaused", null, "Simülasyon duraklatıldı.", isManual: true);
    }

    public void Resume()
    {
        if (!IsCompleted)
        {
            IsRunning = true;
            IsPaused = false;
            _recorder.RecordEvent(_clock.CurrentTimeSec, "SimulationResumed", null, "Simülasyon devam ettirildi.", isManual: true);
        }
    }

    public bool StepNextEvent()
    {
        if (_ctx is null || IsCompleted) return false;

        var next = _scheduler.DequeueNext();
        if (next is null || next.TimestampSec > TargetDurationSec)
        {
            CompleteSimulation();
            return false;
        }

        _clock.AdvanceTo(next.TimestampSec);
        ProcessEvent(next);
        return true;
    }

    public void RunUntil(double targetTimeSec)
    {
        if (_ctx is null || IsCompleted) return;
        double cappedTarget = Math.Min(targetTimeSec, TargetDurationSec);

        while (true)
        {
            var next = _scheduler.DequeueNext();
            if (next is null)
            {
                _clock.AdvanceTo(cappedTarget);
                if (cappedTarget >= TargetDurationSec) CompleteSimulation();
                break;
            }

            if (next.TimestampSec > cappedTarget)
            {
                // Re-enqueue by scheduling with same timestamp? Better: advance clock only if <= target;
                // Since PriorityQueue doesn't have Peek before dequeue, let's re-schedule preserving payload
                _scheduler.Schedule(next.TimestampSec, next.EventType, next.CategoryPriority, next.TargetEntityId, next.Payload);
                _clock.AdvanceTo(cappedTarget);
                if (cappedTarget >= TargetDurationSec) CompleteSimulation();
                break;
            }

            _clock.AdvanceTo(next.TimestampSec);
            ProcessEvent(next);
        }
    }

    public KpiReport RunToCompletion()
    {
        Start();
        RunUntil(TargetDurationSec);
        return GetKpiReport();
    }

    public void InjectManualEvent(ManualEventRequest req)
    {
        if (_ctx is null) return;
        double now = _clock.CurrentTimeSec;

        switch (req.EventType)
        {
            case ManualEventType.FailMachine when req.TargetId.HasValue:
                if (_ctx.Machines.TryGetValue(req.TargetId.Value, out var fm))
                {
                    TriggerFailure(fm, now, isManual: true);
                }
                break;

            case ManualEventType.RepairMachine when req.TargetId.HasValue:
                if (_ctx.Machines.TryGetValue(req.TargetId.Value, out var rm))
                {
                    CompleteRepair(rm, now, isManual: true);
                }
                break;

            case ManualEventType.StartMaintenance when req.TargetId.HasValue:
                if (_ctx.Machines.TryGetValue(req.TargetId.Value, out var mm))
                {
                    _resourceEngine.ReleaseOperator(_ctx, mm);
                    _machineEngine.TransitionState(mm, MachineState.Maintenance, now);
                    double dur = (req.NumericValue ?? mm.Def.MttrMinutes) * 60.0;
                    _scheduler.Schedule(now + Math.Max(60, dur), "RepairComplete", 15, mm.Def.Id.ToString());
                    _recorder.RecordEvent(now, "ManualMaintenance", mm.Def.Code, $"{mm.Def.Code} bakıma alındı.", isManual: true);
                }
                break;

            case ManualEventType.OperatorAbsent:
                var activeEmp = req.TargetId.HasValue && _ctx.Employees.TryGetValue(req.TargetId.Value, out var targetEmp)
                    ? targetEmp
                    : _ctx.Employees.Values.FirstOrDefault(e => !e.IsAbsent);
                if (activeEmp is not null)
                {
                    activeEmp.IsAbsent = true;
                    _recorder.RecordEvent(now, "OperatorAbsent", activeEmp.Def.Code, $"{activeEmp.Def.FullName} devamsız işaretlendi.", isManual: true);
                }
                break;

            case ManualEventType.PowerOutage:
                _ctx.PowerOutageActive = true;
                foreach (var m in _ctx.Machines.Values)
                {
                    m.PowerOff = true;
                    _resourceEngine.ReleaseOperator(_ctx, m);
                    _machineEngine.TransitionState(m, MachineState.Off, now);
                }
                _recorder.RecordEvent(now, "PowerOutage", null, "Fabrika genelinde enerji kesintisi!", isManual: true);
                break;

            case ManualEventType.RestorePower:
                _ctx.PowerOutageActive = false;
                foreach (var m in _ctx.Machines.Values)
                {
                    m.PowerOff = false;
                    if (m.State == MachineState.Off)
                        _machineEngine.TransitionState(m, MachineState.Idle, now);
                }
                _scheduler.Schedule(now + 0.1, "DispatchTick", 50);
                _recorder.RecordEvent(now, "RestorePower", null, "Enerji geri geldi.", isManual: true);
                break;

            case ManualEventType.StopMaterialSupply:
                _ctx.MaterialSupplyStopped = true;
                _recorder.RecordEvent(now, "StopMaterialSupply", null, "Malzeme girişi durduruldu.", isManual: true);
                break;

            case ManualEventType.ResumeMaterialSupply:
                _ctx.MaterialSupplyStopped = false;
                _scheduler.Schedule(now + 0.1, "DispatchTick", 50);
                _recorder.RecordEvent(now, "ResumeMaterialSupply", null, "Malzeme girişi devam ediyor.", isManual: true);
                break;

            case ManualEventType.ChangeWorkOrderPriority when req.TargetId.HasValue:
                var wo = _ctx.WorkOrders.FirstOrDefault(w => w.Def.Id == req.TargetId.Value);
                if (wo is not null)
                {
                    wo.DynamicPriority = (int)(req.NumericValue ?? 1);
                    _recorder.RecordEvent(now, "ChangePriority", wo.Def.OrderNumber, $"{wo.Def.OrderNumber} önceliği {wo.DynamicPriority} yapıldı.", isManual: true);
                }
                break;

            case ManualEventType.QualityIssue:
                _ctx.ExtraScrapPenaltyPercent = req.NumericValue ?? 5.0;
                _recorder.RecordEvent(now, "QualityIssue", null, $"Kalite problemi tetiklendi (+%{_ctx.ExtraScrapPenaltyPercent} fire).", isManual: true);
                break;

            case ManualEventType.AmbientTempChange:
                double newTemp = req.NumericValue ?? 36.0;
                _ctx.AmbientTempC = newTemp;
                // Ortam sıcaklığı ideal aralığın (18-28°C) dışına çıkarsa fire riski artar
                if (newTemp > 30.0)
                {
                    _ctx.ExtraScrapPenaltyPercent = Math.Max(_ctx.ExtraScrapPenaltyPercent, Math.Round((newTemp - 28.0) * 0.4, 2));
                }
                else if (newTemp is >= 18.0 and <= 28.0)
                {
                    _ctx.ExtraScrapPenaltyPercent = 0;
                }
                _recorder.RecordEvent(now, "AmbientTempChange", null, $"Ortam sıcaklığı {newTemp}°C oldu (Ek fire riski: +%{_ctx.ExtraScrapPenaltyPercent}).", isManual: true);
                break;

            default:
                _recorder.RecordEvent(now, req.EventType.ToString(), req.TargetId?.ToString(), req.Notes ?? $"Manuel olay: {req.EventType}", isManual: true);
                break;
        }
    }

    public SimulationLiveState GetLiveState()
    {
        if (_ctx is null)
            return new SimulationLiveState(0, TargetDurationSec, _clock.SpeedMultiplier, false, false, false, 0, 0, 0, 22.0, Array.Empty<MachineLiveState>(), Array.Empty<RecordedSimEvent>());

        double now = _clock.CurrentTimeSec;
        var machineStates = _ctx.Machines.Values.OrderBy(m => m.Def.Code).Select(m =>
        {
            double active = m.RunningTimeSec + m.SetupTimeSec + (m.State is MachineState.Running or MachineState.Setup ? now - m.StateEnteredAtSec : 0);
            double denom = Math.Max(1.0, now);
            double util = Math.Clamp((active / denom) * 100.0, 0, 100);
            return new MachineLiveState(
                m.Def.Id,
                m.Def.Code,
                m.Def.Name,
                m.State,
                m.CurrentJob?.WorkOrder.Def.OrderNumber,
                m.CurrentJob?.WorkOrder.Product.Code,
                m.CompletedParts,
                m.ScrapParts,
                m.FailureCount,
                Math.Round(util, 1));
        }).ToList();

        return new SimulationLiveState(
            Math.Round(now, 2),
            TargetDurationSec,
            _clock.SpeedMultiplier,
            IsRunning,
            IsPaused,
            IsCompleted,
            _ctx.WorkOrders.Sum(w => w.CompletedParts),
            _ctx.WorkOrders.Sum(w => w.ScrapParts),
            _ctx.CurrentWip,
            _ctx.AmbientTempC,
            machineStates,
            _recorder.GetRecentEvents(35));
    }

    public KpiReport GetKpiReport()
    {
        if (_ctx is null) throw new InvalidOperationException("Simülasyon başlatılmamış.");
        _machineEngine.FlushRemainingTime(_ctx, _clock.CurrentTimeSec);
        return _kpiEngine.ComputeReport(_ctx, Math.Max(1.0, _clock.CurrentTimeSec));
    }

    private void CompleteSimulation()
    {
        if (IsCompleted) return;
        IsRunning = false;
        IsCompleted = true;
        if (_ctx is not null)
        {
            _machineEngine.FlushRemainingTime(_ctx, _clock.CurrentTimeSec);
            _recorder.RecordEvent(_clock.CurrentTimeSec, "SimulationCompleted", null, "Simülasyon tamamlandı.");
        }
    }

    private void ProcessEvent(SimulationEvent evt)
    {
        if (_ctx is null) return;
        double now = evt.TimestampSec;

        switch (evt.EventType)
        {
            case "DispatchTick":
                DispatchPendingWorkOrders(now);
                TryAssignJobsToIdleMachines(now);
                break;

            case "SetupComplete":
                if (Guid.TryParse(evt.TargetEntityId, out var setupMid) && _ctx.Machines.TryGetValue(setupMid, out var setupM))
                    OnSetupComplete(setupM, now);
                break;

            case "ProcessComplete":
                if (Guid.TryParse(evt.TargetEntityId, out var procMid) && _ctx.Machines.TryGetValue(procMid, out var procM))
                    OnProcessComplete(procM, now);
                break;

            case "PartArrival":
                if (evt.Payload is ActiveJob arrivedJob)
                {
                    EnqueueJobToWorkCenter(arrivedJob, now);
                    TryAssignJobsToIdleMachines(now);
                }
                break;

            case "MachineFailure":
                if (Guid.TryParse(evt.TargetEntityId, out var failMid) && _ctx.Machines.TryGetValue(failMid, out var failM))
                    TriggerFailure(failM, now, isManual: false);
                break;

            case "RepairComplete":
                if (Guid.TryParse(evt.TargetEntityId, out var repMid) && _ctx.Machines.TryGetValue(repMid, out var repM))
                    CompleteRepair(repM, now, isManual: false);
                break;
        }
    }

    private void DispatchPendingWorkOrders(double now)
    {
        if (_ctx is null || _ctx.PowerOutageActive) return;

        var ordered = _productionEngine.GetOrderedWorkOrders(_ctx);
        foreach (var wo in ordered)
        {
            var firstStep = wo.Product.RouteSteps[0];
            while (wo.DispatchedParts < wo.TotalQty)
            {
                if (!_logisticsEngine.CanAcceptIntoWorkCenter(_ctx, firstStep.WorkCenterId))
                    break;

                if (!_materialEngine.TryConsumeForPart(_ctx, wo.Product))
                {
                    MarkWorkCenterWaitingMaterial(firstStep.WorkCenterId, now);
                    break;
                }

                wo.StartedAtSec ??= now;
                wo.DispatchedParts++;
                _ctx.CurrentWip++;

                var job = new ActiveJob
                {
                    WorkOrder = wo,
                    Step = firstStep,
                    StepIndex = 0,
                    PartCreatedAtSec = now
                };
                EnqueueJobToWorkCenter(job, now);
            }
        }
    }

    private void EnqueueJobToWorkCenter(ActiveJob job, double now)
    {
        if (_ctx is null) return;
        if (!_ctx.WorkCenterQueues.TryGetValue(job.Step.WorkCenterId, out var queue))
        {
            queue = new Queue<ActiveJob>();
            _ctx.WorkCenterQueues[job.Step.WorkCenterId] = queue;
        }
        queue.Enqueue(job);
    }

    private void TryAssignJobsToIdleMachines(double now)
    {
        if (_ctx is null || _ctx.PowerOutageActive) return;

        foreach (var m in _ctx.Machines.Values.OrderBy(x => x.Def.Code))
        {
            if (m.PowerOff || m.State is not (MachineState.Idle or MachineState.WaitingMaterial or MachineState.WaitingOperator))
                continue;

            Guid? wcId = m.Def.WorkCenterId ?? _ctx.WorkCenters.Values.FirstOrDefault(w => w.Def.MachineIds.Contains(m.Def.Id))?.Def.Id;
            if (!wcId.HasValue || !_ctx.WorkCenterQueues.TryGetValue(wcId.Value, out var queue) || queue.Count == 0)
                continue;

            var nextJob = queue.Peek();
            int reqOps = Math.Max(m.Def.RequiredOperators, nextJob.Step.RequiredOperators);
            if (!_resourceEngine.HasQualifiedOperatorAvailable(_ctx, reqOps, m.Def.MinOperatorSkillLevel))
            {
                _machineEngine.TransitionState(m, MachineState.WaitingOperator, now);
                continue;
            }

            queue.Dequeue();
            var op = _resourceEngine.TryAcquireOperator(_ctx, m.Def.Id, reqOps, m.Def.MinOperatorSkillLevel);
            m.AssignedOperatorId = op?.Def.Id;
            m.CurrentJob = nextJob;

            bool needsSetup = m.LastProductCode != nextJob.WorkOrder.Product.Code && nextJob.Step.SetupTimeSec > 0;
            if (needsSetup)
            {
                _machineEngine.TransitionState(m, MachineState.Setup, now);
                m.LastProductCode = nextJob.WorkOrder.Product.Code;
                double setupSec = Math.Max(1.0, nextJob.Step.SetupTimeSec);
                _scheduler.Schedule(now + setupSec, "SetupComplete", 30, m.Def.Id.ToString());
            }
            else
            {
                m.LastProductCode = nextJob.WorkOrder.Product.Code;
                StartProcessingOnMachine(m, nextJob, now);
            }
        }
    }

    private void OnSetupComplete(MachineRuntime m, double now)
    {
        if (m.State != MachineState.Setup || m.CurrentJob is null) return;
        StartProcessingOnMachine(m, m.CurrentJob, now);
    }

    private void StartProcessingOnMachine(MachineRuntime m, ActiveJob job, double now)
    {
        _machineEngine.TransitionState(m, MachineState.Running, now);
        double cycleSec = Math.Max(0.5, job.Step.CycleTimeSec > 0 ? job.Step.CycleTimeSec : m.Def.DefaultCycleTimeSec);
        _scheduler.Schedule(now + cycleSec, "ProcessComplete", 25, m.Def.Id.ToString());
    }

    private void OnProcessComplete(MachineRuntime m, double now)
    {
        if (_ctx is null || m.State != MachineState.Running || m.CurrentJob is null) return;

        var job = m.CurrentJob;
        m.CurrentJob = null;
        _resourceEngine.ReleaseOperator(_ctx, m);

        bool isGood = _qualityEngine.InspectPart(_ctx, m, _rng);
        if (isGood)
        {
            m.CompletedParts++;
            int nextStepIdx = job.StepIndex + 1;
            if (nextStepIdx < job.WorkOrder.Product.RouteSteps.Count)
            {
                var nextStep = job.WorkOrder.Product.RouteSteps[nextStepIdx];
                var nextJob = new ActiveJob
                {
                    WorkOrder = job.WorkOrder,
                    Step = nextStep,
                    StepIndex = nextStepIdx,
                    PartCreatedAtSec = job.PartCreatedAtSec
                };
                double transportSec = Math.Max(0.5, job.Step.TransportTimeToNextSec);
                _scheduler.Schedule(now + transportSec, "PartArrival", 40, payload: nextJob);
            }
            else
            {
                job.WorkOrder.CompletedParts++;
                _ctx.CurrentWip = Math.Max(0, _ctx.CurrentWip - 1);
                if (job.WorkOrder.CompletedParts + job.WorkOrder.ScrapParts >= job.WorkOrder.TotalQty)
                {
                    job.WorkOrder.CompletedAtSec = now;
                    _recorder.RecordEvent(now, "WorkOrderCompleted", job.WorkOrder.Def.OrderNumber, $"{job.WorkOrder.Def.OrderNumber} tamamlandı.");
                }
            }
        }
        else
        {
            m.ScrapParts++;
            job.WorkOrder.ScrapParts++;
            _ctx.CurrentWip = Math.Max(0, _ctx.CurrentWip - 1);
        }

        _machineEngine.TransitionState(m, MachineState.Idle, now);
        _scheduler.Schedule(now + 0.01, "DispatchTick", 50);
    }

    private void TriggerFailure(MachineRuntime m, double now, bool isManual)
    {
        if (_ctx is null || m.State is MachineState.Failed or MachineState.Off) return;

        m.FailureCount++;
        _resourceEngine.ReleaseOperator(_ctx, m);

        // Return current job to its work center queue if interrupted
        if (m.CurrentJob is not null)
        {
            EnqueueJobToWorkCenter(m.CurrentJob, now);
            m.CurrentJob = null;
        }

        _machineEngine.TransitionState(m, MachineState.Failed, now);
        double repairSec = _maintenanceEngine.ComputeRepairDurationSec(m, _rng);
        _scheduler.Schedule(now + repairSec, "RepairComplete", 15, m.Def.Id.ToString());
        _recorder.RecordEvent(now, "MachineFailure", m.Def.Code, $"{m.Def.Code} arızalandı (Tahmini tamir: {Math.Round(repairSec / 60.0, 1)} dk).", isManual);
    }

    private void CompleteRepair(MachineRuntime m, double now, bool isManual)
    {
        if (_ctx is null || m.State is not (MachineState.Failed or MachineState.Maintenance)) return;

        _machineEngine.TransitionState(m, MachineState.Idle, now);
        _maintenanceEngine.ScheduleNextFailure(_ctx, _scheduler, m, now, _rng);
        _scheduler.Schedule(now + 0.01, "DispatchTick", 50);
        _recorder.RecordEvent(now, "RepairComplete", m.Def.Code, $"{m.Def.Code} tamiri tamamlandı, üretime hazır.", isManual);
    }

    private void MarkWorkCenterWaitingMaterial(Guid wcId, double now)
    {
        if (_ctx is null) return;
        foreach (var m in _ctx.Machines.Values.Where(x => x.Def.WorkCenterId == wcId && x.State == MachineState.Idle))
        {
            _machineEngine.TransitionState(m, MachineState.WaitingMaterial, now);
        }
    }
}
