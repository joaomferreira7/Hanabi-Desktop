using Blindhand.Core;

namespace Blindhand.Tests;

internal static class ActionPicker
{
    /// <summary>Picks a uniformly random action among every currently-legal action for the active seat.
    /// At least one Play action is always legal, so the result set is never empty while the game is in progress.</summary>
    public static IGameAction PickRandomLegal(GameEngine engine, Random rng)
    {
        var state = engine.State;
        int seat = state.ActiveSeat;
        var candidates = new List<IGameAction>();

        for (int t = 0; t < state.PlayerCount; t++)
        {
            if (t == seat) continue;
            for (int s = 0; s < engine.Rules.Suits; s++)
                candidates.Add(new HintAction(seat, t, HintType.Suit, s));
            for (int r = 1; r <= engine.Rules.MaxRank; r++)
                candidates.Add(new HintAction(seat, t, HintType.Rank, r));
        }

        for (int i = 0; i < state.Hands[seat].Count; i++)
        {
            candidates.Add(new PlayAction(seat, i));
            candidates.Add(new DiscardAction(seat, i));
        }

        var legal = candidates.Where(a => engine.Validate(a).IsValid).ToList();
        return legal[rng.Next(legal.Count)];
    }
}
