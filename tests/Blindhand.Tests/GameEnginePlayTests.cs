using Blindhand.Core;

namespace Blindhand.Tests;

public class GameEnginePlayTests
{
    private static readonly RuleSet Rules = RuleSet.Default;

    [Fact]
    public void Play_NextRankInSequence_Succeeds()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 1) },
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);

        var events = engine.Apply(new PlayAction(0, 0));

        Assert.Equal(1, engine.State.Stacks[0]);
        Assert.Contains(events, e => e is CardPlayed { Success: true });
    }

    [Fact]
    public void Play_WrongRank_CausesStrikeAndGoesToDiscard()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 2) }, // stack is empty, needs rank 1 first
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);

        var events = engine.Apply(new PlayAction(0, 0));

        Assert.Equal(0, engine.State.Stacks[0]);
        Assert.Equal(1, engine.State.Strikes);
        Assert.Contains(events, e => e is CardPlayed { Success: false });
        Assert.Contains(events, e => e is StrikeGained { TotalStrikes: 1 });
        Assert.Contains(engine.State.DiscardPile, c => c.Id == 0);
    }

    [Fact]
    public void Play_RemovesCardFromHandAndDrawsReplacement()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 1) },
            new[] { new Card(1, 1, 1) },
        };
        var drawPile = new List<Card> { new(99, 2, 3) };
        var engine = TestFixtures.BuildEngine(Rules, hands, drawPile);

        engine.Apply(new PlayAction(0, 0));

        Assert.Equal(1, engine.State.Hands[0].Count);
        Assert.Equal(99, engine.State.Hands[0][0].Card.Id);
        Assert.Empty(engine.State.DrawPile);
    }

    [Fact]
    public void Play_CompletingASuit_GrantsBonusHintTokenIfBelowMax()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 5) },
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        engine.State.Stacks[0] = 4;
        engine.State.HintTokens = 7;

        var events = engine.Apply(new PlayAction(0, 0));

        Assert.Equal(5, engine.State.Stacks[0]);
        Assert.Equal(8, engine.State.HintTokens);
        Assert.Contains(events, e => e is SuitCompleted { Suit: 0 });
        Assert.Contains(events, e => e is HintTokenChanged { NewCount: 8 });
    }

    [Fact]
    public void Play_CompletingASuitAtMaxTokens_DoesNotExceedCap()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 5) },
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        engine.State.Stacks[0] = 4; // HintTokens already at max from GameState's constructor

        engine.Apply(new PlayAction(0, 0));

        Assert.Equal(Rules.MaxHintTokens, engine.State.HintTokens);
    }
}
