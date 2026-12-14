using Blindhand.Core;

namespace Blindhand.Tests;

public class GameLogReplayTests
{
    [Fact]
    public void Replay_ProducesIdenticalFinalState()
    {
        var rules = RuleSet.Default;
        const ulong seed = 4242;
        var log = new GameLog(seed, rules, playerCount: 3);
        var engine = new GameEngine(rules, 3, seed);
        var actionRng = new Random(4242);

        while (engine.State.Status == GameStatus.InProgress && log.Actions.Count < 300)
        {
            var action = ActionPicker.PickRandomLegal(engine, actionRng);
            engine.Apply(action);
            log.Record(action);
        }

        var replayed = log.Replay();

        Assert.Equal(engine.State.Status, replayed.State.Status);
        Assert.Equal(engine.State.EndReason, replayed.State.EndReason);
        Assert.Equal(engine.State.Score, replayed.State.Score);
        Assert.Equal(engine.State.Strikes, replayed.State.Strikes);
        Assert.Equal(engine.State.HintTokens, replayed.State.HintTokens);
        Assert.Equal(engine.State.DrawPile, replayed.State.DrawPile);
        Assert.Equal(engine.State.Stacks, replayed.State.Stacks);
        for (int s = 0; s < 3; s++)
            Assert.Equal(engine.State.Hands[s].Select(h => h.Card), replayed.State.Hands[s].Select(h => h.Card));
    }
}
