namespace DFS.Simulation.Core;

/// <summary>
/// Aynı simülasyon zamanındaki olayları deterministik olarak sıralayan öncelik anahtarı.
/// </summary>
public readonly record struct EventPriorityKey(
    double TimestampSec,
    int CategoryPriority,
    long SequenceNumber) : IComparable<EventPriorityKey>
{
    public int CompareTo(EventPriorityKey other)
    {
        int timeCmp = TimestampSec.CompareTo(other.TimestampSec);
        if (timeCmp != 0) return timeCmp;

        int catCmp = CategoryPriority.CompareTo(other.CategoryPriority);
        if (catCmp != 0) return catCmp;

        return SequenceNumber.CompareTo(other.SequenceNumber);
    }
}

public sealed record SimulationEvent(
    string EventId,
    double TimestampSec,
    string EventType,
    int CategoryPriority,
    long SequenceNumber,
    string? TargetEntityId = null,
    object? Payload = null);

/// <summary>
/// Olayları zaman ve kategori önceliğine göre deterministik sırayla işleyen öncelik kuyruğu.
/// </summary>
public sealed class EventScheduler
{
    private readonly PriorityQueue<SimulationEvent, EventPriorityKey> _queue = new();
    private readonly HashSet<string> _cancelledEventIds = new();
    private long _sequenceCounter;

    public int PendingCount => _queue.Count;

    public SimulationEvent Schedule(
        double timestampSec,
        string eventType,
        int categoryPriority = 100,
        string? targetEntityId = null,
        object? payload = null)
    {
        long seq = ++_sequenceCounter;
        var evt = new SimulationEvent(
            Guid.NewGuid().ToString("N"),
            timestampSec,
            eventType,
            categoryPriority,
            seq,
            targetEntityId,
            payload);

        _queue.Enqueue(evt, new EventPriorityKey(timestampSec, categoryPriority, seq));
        return evt;
    }

    public void Cancel(string eventId) => _cancelledEventIds.Add(eventId);

    public SimulationEvent? DequeueNext()
    {
        while (_queue.TryDequeue(out var evt, out _))
        {
            if (_cancelledEventIds.Remove(evt.EventId))
                continue;

            return evt;
        }

        return null;
    }

    public void Clear()
    {
        _queue.Clear();
        _cancelledEventIds.Clear();
        _sequenceCounter = 0;
    }
}
