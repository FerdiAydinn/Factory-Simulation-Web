using System.Collections.Concurrent;
using DFS.Api.Hubs;
using DFS.Application.Common;
using DFS.Application.DTOs.Simulation;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Simulation;
using DFS.Simulation.Contracts;
using Microsoft.AspNetCore.SignalR;

namespace DFS.Api.Services;

public sealed class ActiveSimulationSession
{
    public required Guid RunId { get; init; }
    public required Guid OrganizationId { get; init; }
    public required SimulationRunner Runner { get; init; }
    public object SyncRoot { get; } = new();
    public double SpeedMultiplier { get; set; } = 10.0;
}

public sealed class SimulationBackgroundManager : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, ActiveSimulationSession> _sessions = new();
    private readonly IJsonDataStore _store;
    private readonly IHubContext<SimulationHub> _hub;
    private readonly ILogger<SimulationBackgroundManager> _logger;

    public SimulationBackgroundManager(
        IJsonDataStore store,
        IHubContext<SimulationHub> hub,
        ILogger<SimulationBackgroundManager> logger)
    {
        _store = store;
        _hub = hub;
        _logger = logger;
    }

    public async Task<SimulationRunEntity> CreateRunAsync(
        Guid orgId,
        string actorEmail,
        CreateSimulationRequest req,
        FactorySnapshot snapshot,
        CancellationToken ct)
    {
        var config = new SimulationConfig(req.Seed, req.DurationHours, req.SpeedMultiplier, req.FailureModel, 2.0, req.PriorityRuleOverride);
        var runner = new SimulationRunner();
        runner.Initialize(config, snapshot);

        var run = new SimulationRunEntity
        {
            OrganizationId = orgId,
            FactoryId = req.FactoryId,
            Name = string.IsNullOrWhiteSpace(req.Name) ? $"Simülasyon {DateTime.Now:HH:mm}" : req.Name.Trim(),
            Config = config,
            Status = "Ready",
            CreatedBy = actorEmail
        };

        if (req.RunImmediatelyToEnd)
        {
            run.FinalKpis = runner.RunToCompletion();
            run.Status = "Completed";
            run.CompletedAtUtc = DateTime.UtcNow;
        }

        await _store.UpdateCollectionAsync<SimulationRunEntity, bool>(
            CollectionPaths.SimulationRuns(orgId),
            list =>
            {
                list.Add(run);
                return (list, true);
            },
            ct);

        _sessions[run.Id] = new ActiveSimulationSession
        {
            RunId = run.Id,
            OrganizationId = orgId,
            Runner = runner,
            SpeedMultiplier = req.SpeedMultiplier
        };

        return run;
    }

    public async Task<SimulationLiveState> ControlAsync(Guid orgId, Guid runId, SimulationControlRequest req, CancellationToken ct)
    {
        var session = GetSessionOrThrow(orgId, runId);
        SimulationLiveState state;
        bool justCompleted = false;

        lock (session.SyncRoot)
        {
            switch (req.Action.ToLowerInvariant())
            {
                case "start":
                    session.Runner.Start();
                    break;
                case "pause":
                    session.Runner.Pause();
                    break;
                case "resume":
                    session.Runner.Resume();
                    break;
                case "reset":
                    session.Runner.Reset();
                    break;
                case "step":
                    session.Runner.StepNextEvent();
                    break;
                case "setspeed":
                    if (req.SpeedMultiplier is > 0)
                    {
                        session.SpeedMultiplier = req.SpeedMultiplier.Value;
                        session.Runner.SetSpeed(req.SpeedMultiplier.Value);
                    }
                    break;
            }
            state = session.Runner.GetLiveState();
            justCompleted = session.Runner.IsCompleted;
        }

        if (justCompleted)
        {
            await PersistCompletionAsync(session, ct);
        }

        await _hub.Clients.Group($"sim-{runId}").SendAsync("SimulationStateUpdated", state, ct);
        return state;
    }

    public async Task<SimulationLiveState> InjectManualEventAsync(Guid orgId, Guid runId, ManualEventRequest req, CancellationToken ct)
    {
        var session = GetSessionOrThrow(orgId, runId);
        SimulationLiveState state;
        lock (session.SyncRoot)
        {
            session.Runner.InjectManualEvent(req);
            state = session.Runner.GetLiveState();
        }
        await _hub.Clients.Group($"sim-{runId}").SendAsync("SimulationStateUpdated", state, ct);
        return state;
    }

    public SimulationLiveState GetLiveState(Guid orgId, Guid runId)
    {
        var session = GetSessionOrThrow(orgId, runId);
        lock (session.SyncRoot)
        {
            return session.Runner.GetLiveState();
        }
    }

    public KpiReport GetLiveKpis(Guid orgId, Guid runId)
    {
        var session = GetSessionOrThrow(orgId, runId);
        lock (session.SyncRoot)
        {
            return session.Runner.GetKpiReport();
        }
    }

    private ActiveSimulationSession GetSessionOrThrow(Guid orgId, Guid runId)
    {
        if (!_sessions.TryGetValue(runId, out var session) || session.OrganizationId != orgId)
            throw new DomainException("SIMULATION_NOT_ACTIVE", "Aktif simülasyon oturumu bulunamadı.", 404);
        return session;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        const double tickIntervalSec = 0.25;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(tickIntervalSec), stoppingToken);

            foreach (var session in _sessions.Values)
            {
                SimulationLiveState? broadcast = null;
                bool completedNow = false;

                lock (session.SyncRoot)
                {
                    if (session.Runner.IsRunning && !session.Runner.IsCompleted)
                    {
                        double advanceSec = tickIntervalSec * Math.Max(1.0, session.SpeedMultiplier);
                        session.Runner.RunUntil(session.Runner.CurrentTimeSec + advanceSec);
                        broadcast = session.Runner.GetLiveState();
                        completedNow = session.Runner.IsCompleted;
                    }
                }

                if (broadcast is not null)
                {
                    try
                    {
                        await _hub.Clients.Group($"sim-{session.RunId}").SendAsync("SimulationStateUpdated", broadcast, stoppingToken);
                        if (completedNow)
                        {
                            await PersistCompletionAsync(session, stoppingToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "SignalR simülasyon yayını sırasında hata.");
                    }
                }
            }
        }
    }

    private async Task PersistCompletionAsync(ActiveSimulationSession session, CancellationToken ct)
    {
        KpiReport report;
        lock (session.SyncRoot)
        {
            report = session.Runner.GetKpiReport();
        }

        await _store.UpdateCollectionAsync<SimulationRunEntity, bool>(
            CollectionPaths.SimulationRuns(session.OrganizationId),
            list =>
            {
                var run = list.FirstOrDefault(r => r.Id == session.RunId);
                if (run is not null)
                {
                    run.Status = "Completed";
                    run.FinalKpis = report;
                    run.CompletedAtUtc = DateTime.UtcNow;
                }
                return (list, true);
            },
            ct);
    }
}
