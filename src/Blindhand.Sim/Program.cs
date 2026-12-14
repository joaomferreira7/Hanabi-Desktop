// Scratch demo for Sprint 1: proves the engine plays a full game end to end.
// The "bot" below sees the true GameState (not a PlayerView), so it is NOT a real
// hidden-information player - it exists only to narrate a readable playthrough.
// Real, convention-following bots that only see PlayerView land in Sprint 3.

using Blindhand.Core;

var rules = RuleSet.Default;
const int playerCount = 3;
ulong seed = (ulong)Environment.TickCount64;

Console.WriteLine($"Blindhand engine demo - {playerCount} players, seed {seed}");
Console.WriteLine(new string('-', 60));

var engine = new GameEngine(rules, playerCount, seed);
string[] suitNames = ["Red", "Yellow", "Green", "Blue", "White"];

int turn = 0;
while (engine.State.Status == GameStatus.InProgress && turn < 500)
{
    turn++;
    int seat = engine.State.ActiveSeat;
    var action = ChooseAction(engine, seat);
    var events = engine.Apply(action);

    foreach (var e in events)
        Describe(e, suitNames);
}

Console.WriteLine(new string('-', 60));
Console.WriteLine($"Game over after {turn} turns. Status: {engine.State.Status}, reason: {engine.State.EndReason}");
Console.WriteLine($"Final score: {engine.State.Score} / {rules.MaxScore}");
Console.WriteLine($"Stacks: {string.Join(", ", engine.State.Stacks.Select((top, s) => $"{suitNames[s]}={top}"))}");

return;

static IGameAction ChooseAction(GameEngine engine, int seat)
{
    var state = engine.State;
    var hand = state.Hands[seat];

    // 1) Play any card that is immediately playable.
    for (int i = 0; i < hand.Count; i++)
    {
        var card = hand[i].Card;
        if (state.Stacks[card.Suit] == card.Rank - 1)
            return new PlayAction(seat, i);
    }

    // 2) If tokens are available, hint a teammate's playable card.
    if (state.HintTokens > 0)
    {
        for (int t = 0; t < state.PlayerCount; t++)
        {
            if (t == seat) continue;
            foreach (var slot in state.Hands[t])
            {
                if (state.Stacks[slot.Card.Suit] == slot.Card.Rank - 1)
                    return new HintAction(seat, t, HintType.Suit, slot.Card.Suit);
            }
        }
    }

    // 3) Discard the oldest card if allowed.
    if (state.HintTokens < engine.Rules.MaxHintTokens)
        return new DiscardAction(seat, 0);

    // 4) Forced to hint at max tokens: hint whatever matches on the next seat.
    int target = (seat + 1) % state.PlayerCount;
    int suit = state.Hands[target][0].Card.Suit;
    return new HintAction(seat, target, HintType.Suit, suit);
}

static void Describe(GameEvent e, string[] suitNames)
{
    string line = e switch
    {
        CardPlayed { Success: true } p => $"  Play   seat {p.Seat}: {suitNames[p.Card.Suit]} {p.Card.Rank} -> stack",
        CardPlayed { Success: false } p => $"  MISS   seat {p.Seat}: {suitNames[p.Card.Suit]} {p.Card.Rank} -> strike + discard",
        HintGiven h => $"  Hint   seat {h.GiverSeat} -> seat {h.TargetSeat}: {h.Type} {(h.Type == HintType.Suit ? suitNames[h.Value] : h.Value.ToString())} (touches {h.AffectedHandIndices.Count} card(s))",
        CardDiscarded d => $"  Discard seat {d.Seat}: {suitNames[d.Card.Suit]} {d.Card.Rank}",
        SuitCompleted s => $"  *** {suitNames[s.Suit]} suit completed! ***",
        FinalRoundStarted f => $"  Deck empty - final round, {f.TurnsRemaining} turn(s) left",
        GameEnded g => $"  Game ended: {g.Reason}, score {g.Score}",
        _ => null!,
    };

    if (line is not null) Console.WriteLine(line);
}
