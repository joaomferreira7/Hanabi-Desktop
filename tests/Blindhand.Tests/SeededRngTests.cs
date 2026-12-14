using Blindhand.Core;

namespace Blindhand.Tests;

public class SeededRngTests
{
    [Fact]
    public void SameSeed_ProducesSameSequence()
    {
        var a = new SeededRng(123);
        var b = new SeededRng(123);
        for (int i = 0; i < 100; i++)
            Assert.Equal(a.NextInt(1000), b.NextInt(1000));
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentSequences()
    {
        var a = new SeededRng(1);
        var b = new SeededRng(2);
        var seqA = Enumerable.Range(0, 20).Select(_ => a.NextInt(1_000_000)).ToArray();
        var seqB = Enumerable.Range(0, 20).Select(_ => b.NextInt(1_000_000)).ToArray();
        Assert.NotEqual(seqA, seqB);
    }

    [Fact]
    public void NextInt_StaysWithinExclusiveUpperBound()
    {
        var rng = new SeededRng(99);
        for (int i = 0; i < 2000; i++)
            Assert.InRange(rng.NextInt(7), 0, 6);
    }

    [Fact]
    public void Shuffle_IsAPermutationOfTheOriginalElements()
    {
        var rng = new SeededRng(55);
        var list = Enumerable.Range(0, 50).ToList();
        var original = list.ToList();

        rng.Shuffle(list);

        Assert.Equal(original.OrderBy(x => x), list.OrderBy(x => x));
    }
}
