using Blindhand.Core;

namespace Blindhand.Tests;

public class GameEngineDiscardTests
{
    private static readonly RuleSet Rules = RuleSet.Default;

    [Fact]
    public void Discard_NotAllowedAtMaxTokens()
    {
        var hands = new[] { new[] { new Card(0, 0, 1) }, new[] { new Card(1, 1, 1) } };
        var engine = TestFixtures.BuildEngine(Rules, hands, []); // tokens start at max

        var result = engine.Validate(new DiscardAction(0, 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Discard_BelowMax_GainsTokenAndDrawsReplacement()
    {
        var hands = new[] { new[] { new Card(0, 0, 1) }, new[] { new Card(1, 1, 1) } };
        var drawPile = new List<Card> { new(99, 2, 3) };
        var engine = TestFixtures.BuildEngine(Rules, hands, drawPile);
        engine.State.HintTokens = 5;

        var events = engine.Apply(new DiscardAction(0, 0));

        Assert.Equal(6, engine.State.HintTokens);
        Assert.Contains(engine.State.DiscardPile, c => c.Id == 0);
        Assert.Equal(1, engine.State.Hands[0].Count);
        Assert.Equal(99, engine.State.Hands[0][0].Card.Id);
        Assert.Contains(events, e => e is CardDrawn { Seat: 0 });
    }

    [Fact]
    public void Discard_AtZeroTokens_CapsGainAtMax()
    {
        var hands = new[] { new[] { new Card(0, 0, 1) }, new[] { new Card(1, 1, 1) } };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        engine.State.HintTokens = Rules.MaxHintTokens - 1;

        engine.Apply(new DiscardAction(0, 0));

        Assert.Equal(Rules.MaxHintTokens, engine.State.HintTokens);
    }
}
