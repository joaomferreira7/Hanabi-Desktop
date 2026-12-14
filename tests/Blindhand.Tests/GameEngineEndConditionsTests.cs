using Blindhand.Core;

namespace Blindhand.Tests;

public class GameEngineEndConditionsTests
{
    private static readonly RuleSet Rules = RuleSet.Default;

    [Fact]
    public void ThirdStrike_EndsGameWithScoreAsIs()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 2) }, // stack is empty, so this always misplays
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        engine.State.Strikes = 2;
        engine.State.Stacks[1] = 3; // some score already banked before the losing strike

        var events = engine.Apply(new PlayAction(0, 0));

        Assert.Equal(GameStatus.Ended, engine.State.Status);
        Assert.Equal(GameEndReason.StrikesExhausted, engine.State.EndReason);
        Assert.Contains(events, e => e is GameEnded { Reason: GameEndReason.StrikesExhausted, Score: 3 });
    }

    [Fact]
    public void AllStacksComplete_EndsGameAsWinWithMaxScore()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 5) },
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        for (int s = 0; s < Rules.Suits; s++)
            engine.State.Stacks[s] = Rules.MaxRank;
        engine.State.Stacks[0] = Rules.MaxRank - 1; // one short, so this play completes the last suit

        var events = engine.Apply(new PlayAction(0, 0));

        Assert.Equal(GameStatus.Ended, engine.State.Status);
        Assert.Equal(GameEndReason.AllStacksComplete, engine.State.EndReason);
        Assert.Equal(Rules.MaxScore, engine.State.Score);
        Assert.Contains(events, e => e is GameEnded { Reason: GameEndReason.AllStacksComplete });
    }

    [Fact]
    public void DeckExhausted_GivesEachOtherPlayerExactlyOneFinalTurn()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 1), new Card(1, 0, 2) },
            new[] { new Card(2, 1, 1), new Card(3, 1, 2) },
            new[] { new Card(4, 2, 1), new Card(5, 2, 2) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []); // empty draw pile from the start

        // Each seat plays its rank-1 card (always succeeds, never touches hint tokens).
        var events1 = engine.Apply(new PlayAction(0, 0));
        Assert.Contains(events1, e => e is FinalRoundStarted { TurnsRemaining: 2 });
        Assert.Equal(GameStatus.InProgress, engine.State.Status);
        Assert.Equal(1, engine.State.ActiveSeat);

        engine.Apply(new PlayAction(1, 0));
        Assert.Equal(GameStatus.InProgress, engine.State.Status);
        Assert.Equal(2, engine.State.ActiveSeat);

        var events3 = engine.Apply(new PlayAction(2, 0));
        Assert.Equal(GameStatus.Ended, engine.State.Status);
        Assert.Contains(events3, e => e is GameEnded { Reason: GameEndReason.DeckExhausted });
    }

    [Fact]
    public void Apply_OnAlreadyEndedGame_Throws()
    {
        var hands = new[]
        {
            new[] { new Card(0, 0, 2) },
            new[] { new Card(1, 1, 1) },
        };
        var engine = TestFixtures.BuildEngine(Rules, hands, []);
        engine.State.Strikes = 2;
        engine.Apply(new PlayAction(0, 0)); // third strike ends the game

        Assert.Throws<InvalidOperationException>(() => engine.Apply(new DiscardAction(1, 0)));
    }
}
