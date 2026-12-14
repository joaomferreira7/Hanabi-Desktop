using Blindhand.Core;
using FsCheck.Xunit;

namespace Blindhand.Tests;

public class GameEnginePropertyTests
{
    [Property(MaxTest = 150)]
    public bool Invariants_HoldAcrossRandomSeedsAndRandomLegalActions(int seed, int playerCountOffset, int stepsRaw)
    {
        var rules = RuleSet.Default;
        int playerCount = rules.MinPlayers + Math.Abs(playerCountOffset) % (rules.MaxPlayers - rules.MinPlayers + 1);
        int steps = 1 + Math.Abs(stepsRaw) % 300;

        var engine = new GameEngine(rules, playerCount, unchecked((ulong)seed));
        var actionRng = new Random(seed);
        int previousScore = 0;

        for (int i = 0; i < steps && engine.State.Status == GameStatus.InProgress; i++)
        {
            var action = ActionPicker.PickRandomLegal(engine, actionRng);
            engine.Apply(action);

            int totalCards = engine.State.DrawPile.Count
                + engine.State.Hands.Sum(h => h.Count)
                + engine.State.Stacks.Sum()
                + engine.State.DiscardPile.Count;
            if (totalCards != rules.DeckSize) return false;

            if (engine.State.HintTokens < 0 || engine.State.HintTokens > rules.MaxHintTokens) return false;

            if (engine.State.Score < previousScore) return false;
            previousScore = engine.State.Score;
        }

        return true;
    }
}
