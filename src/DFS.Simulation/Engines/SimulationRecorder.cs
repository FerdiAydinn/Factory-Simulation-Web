using DFS.Simulation.Contracts;

namespace DFS.Simulation.Engines;

public sealed class SimulationRecorder
{
    private readonly List<RecordedSimEvent> _events = new();
    private readonly List<SimulationLiveState> _snapshots = new();

    public IReadOnlyList<RecordedSimEvent> Events => _events;
    public IReadOnlyList<SimulationLiveState> Snapshots => _snapshots;

    public void RecordEvent(double timestampSec, string eventType, string? targetId, string description, bool isManual = false)
    {
        _events.Add(new RecordedSimEvent(Math.Round(timestampSec, 2), eventType, targetId, description, isManual));
    }

    public void RecordSnapshot(SimulationLiveState snapshot)
    {
        _snapshots.Add(snapshot);
    }

    public IReadOnlyList<RecordedSimEvent> GetRecentEvents(int count = 40)
    {
        if (_events.Count <= count) return _events.ToList();
        return _events.Skip(_events.Count - count).ToList();
    }

    public void Clear()
    {
        _events.Clear();
        _snapshots.Clear();
    }
}
