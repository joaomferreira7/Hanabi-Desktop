using Blindhand.Core;

namespace Blindhand.Game;

/// <summary>
/// Sprint 4 grey-box placeholder only. It only reads its own PlayerView (so it respects
/// hidden information like a real player would), but the decision rule is a simple greedy
/// heuristic - not the convention-based belief model planned for Sprint 3's real Blindhand.Bots.
/// </summary>
internal static class PlaceholderBot
{
    public static IGameAction ChooseAction(GameEngine engine, int seat)
    {
        var view = engine.ViewFor(seat);
        var ownHand = view.Hands[seat];

        // 1) Play a card fully identified (via hints received) as the next needed card.
        for (int i = 0; i < ownHand.Count; i++)
        {
            var k = ownHand[i].Knowledge;
            if (!k.IsSuitKnown || !k.IsRankKnown) continue;

            int suit = IndexOfTrue(k.PossibleSuits);
            int rank = IndexOfTrue(k.PossibleRanks) + 1;
            if (view.Stacks[suit] == rank - 1)
                return new PlayAction(seat, i);
        }

        // 2) Hint a teammate's visibly-playable card, if tokens allow.
        if (view.HintTokens > 0)
        {
            for (int t = 0; t < view.PlayerCount; t++)
            {
                if (t == seat) continue;
                foreach (var slot in view.Hands[t])
                {
                    if (slot.Card is { } card && view.Stacks[card.Suit] == card.Rank - 1)
                    {
                        var hint = new HintAction(seat, t, HintType.Suit, card.Suit);
                        if (engine.Validate(hint).IsValid) return hint;
                    }
                }
            }
        }

        // 3) Discard the oldest card if allowed.
        if (view.HintTokens < engine.Rules.MaxHintTokens && ownHand.Count > 0)
            return new DiscardAction(seat, 0);

        // 4) Last resort: scan for any legal action (always finds one while the game is in progress).
        for (int i = 0; i < ownHand.Count; i++)
        {
            var discard = new DiscardAction(seat, i);
            if (engine.Validate(discard).IsValid) return discard;
        }
        for (int t = 0; t < view.PlayerCount; t++)
        {
            if (t == seat) continue;
            for (int s = 0; s < engine.Rules.Suits; s++)
            {
                var hint = new HintAction(seat, t, HintType.Suit, s);
                if (engine.Validate(hint).IsValid) return hint;
            }
        }

        throw new InvalidOperationException("No legal action found - unreachable while the game is in progress.");
    }

    private static int IndexOfTrue(IReadOnlyList<bool> values)
    {
        for (int i = 0; i < values.Count; i++)
            if (values[i]) return i;
        throw new InvalidOperationException("CardKnowledge had no remaining possibilities.");
    }
}
