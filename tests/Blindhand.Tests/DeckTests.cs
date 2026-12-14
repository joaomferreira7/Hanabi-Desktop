using Blindhand.Core;

namespace Blindhand.Tests;

public class DeckTests
{
    [Fact]
    public void Build_ReturnsRuleSetDeckSize()
    {
        var rules = RuleSet.Default;
        var deck = Deck.Build(rules, new SeededRng(1));
        Assert.Equal(rules.DeckSize, deck.Count);
        Assert.Equal(50, deck.Count);
    }

    [Fact]
    public void Build_HasExpectedCopiesPerSuitAndRank()
    {
        var rules = RuleSet.Default;
        var deck = Deck.Build(rules, new SeededRng(42));

        for (int suit = 0; suit < rules.Suits; suit++)
            for (int rank = 1; rank <= rules.MaxRank; rank++)
                Assert.Equal(rules.CopiesPerRank[rank - 1], deck.Count(c => c.Suit == suit && c.Rank == rank));
    }

    [Fact]
    public void Build_SameSeedProducesSameOrder()
    {
        var rules = RuleSet.Default;
        var deckA = Deck.Build(rules, new SeededRng(777));
        var deckB = Deck.Build(rules, new SeededRng(777));
        Assert.Equal(deckA, deckB);
    }

    [Fact]
    public void Build_DifferentSeedsProduceDifferentOrder()
    {
        var rules = RuleSet.Default;
        var deckA = Deck.Build(rules, new SeededRng(1));
        var deckB = Deck.Build(rules, new SeededRng(2));
        Assert.NotEqual(deckA, deckB);
    }
}
