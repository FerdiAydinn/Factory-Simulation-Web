namespace DFS.Simulation.Core;

/// <summary>
/// Aynı tohum (seed) ile tekrarlandığında birebir aynı rastgele sayı dizisini üreten deterministik üreteç.
/// </summary>
public sealed class SeededRng
{
    private readonly Random _random;
    public int Seed { get; }

    public SeededRng(int seed)
    {
        Seed = seed;
        _random = new Random(seed);
    }

    public double NextDouble() => _random.NextDouble();

    public double NextExponential(double mean)
    {
        if (mean <= 0) return 0;
        double u = Math.Max(1e-12, 1.0 - _random.NextDouble());
        return -mean * Math.Log(u);
    }

    public double NextWeibull(double scale, double shape)
    {
        if (scale <= 0 || shape <= 0) return 0;
        double u = Math.Max(1e-12, 1.0 - _random.NextDouble());
        return scale * Math.Pow(-Math.Log(u), 1.0 / shape);
    }
}
