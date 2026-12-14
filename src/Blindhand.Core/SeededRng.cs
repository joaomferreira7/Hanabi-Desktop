namespace Blindhand.Core;

/// <summary>
/// Deterministic RNG (splitmix64) independent of System.Random so replays stay
/// reproducible across .NET versions and platforms.
/// </summary>
public sealed class SeededRng(ulong seed)
{
    private ulong _state = seed;

    private ulong NextUInt64()
    {
        _state += 0x9E3779B97F4A7C15UL;
        ulong z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));

        ulong limit = ulong.MaxValue - (ulong.MaxValue % (ulong)maxExclusive);
        ulong r;
        do { r = NextUInt64(); } while (r >= limit);
        return (int)(r % (ulong)maxExclusive);
    }

    public void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = NextInt(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
