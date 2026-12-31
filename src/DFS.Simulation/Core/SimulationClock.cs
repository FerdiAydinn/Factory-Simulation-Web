namespace DFS.Simulation.Core;

/// <summary>
/// Ayrık olay simülasyonu için sanal zaman saati. Frontend veya gerçek duvar saatinden bağımsızdır.
/// </summary>
public sealed class SimulationClock
{
    public double CurrentTimeSec { get; private set; }
    public double SpeedMultiplier { get; set; } = 1.0;
    public DateTime SimulationStartUtc { get; }

    public DateTime CurrentSimulatedDateTimeUtc => SimulationStartUtc.AddSeconds(CurrentTimeSec);

    public SimulationClock(DateTime? startUtc = null, double speedMultiplier = 1.0)
    {
        SimulationStartUtc = startUtc ?? DateTime.UtcNow;
        SpeedMultiplier = speedMultiplier > 0 ? speedMultiplier : 1.0;
        CurrentTimeSec = 0.0;
    }

    public void AdvanceTo(double nextTimeSec)
    {
        if (nextTimeSec < CurrentTimeSec)
        {
            throw new InvalidOperationException(
                $"Simülasyon saati geriye alınamaz: mevcut={CurrentTimeSec}, hedef={nextTimeSec}");
        }

        CurrentTimeSec = nextTimeSec;
    }

    public void Reset()
    {
        CurrentTimeSec = 0.0;
    }
}
