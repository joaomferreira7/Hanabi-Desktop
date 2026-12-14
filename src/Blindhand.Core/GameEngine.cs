namespace Blindhand.Core;

public sealed class GameEngine
{
    public RuleSet Rules { get; }
    public GameState State { get; }

    public GameEngine(RuleSet rules, int playerCount, ulong seed)
    {
        if (playerCount < rules.MinPlayers || playerCount > rules.MaxPlayers)
            throw new ArgumentOutOfRangeException(nameof(playerCount), $"Player count must be between {rules.MinPlayers} and {rules.MaxPlayers}.");

        Rules = rules;

        var rng = new SeededRng(seed);
        var drawPile = Deck.Build(rules, rng);

        int handSize = rules.HandSize(playerCount);
        var hands = new Hand[playerCount];
        for (int s = 0; s < playerCount; s++) hands[s] = new Hand();

        for (int round = 0; round < handSize; round++)
            for (int s = 0; s < playerCount; s++)
                hands[s].Add(new HandSlot(DrawFromPile(drawPile)!.Value, new CardKnowledge(rules.Suits, rules.MaxRank)));

        State = new GameState(rules, playerCount, drawPile, hands);
    }

    /// <summary>Resumes from an already-built GameState (e.g. a loaded save, or a test fixture).</summary>
    public GameEngine(RuleSet rules, GameState state)
    {
        Rules = rules;
        State = state;
    }

    private static Card? DrawFromPile(List<Card> drawPile)
    {
        if (drawPile.Count == 0) return null;
        var card = drawPile[^1];
        drawPile.RemoveAt(drawPile.Count - 1);
        return card;
    }

    public ValidationResult Validate(IGameAction action)
    {
        if (State.Status != GameStatus.InProgress)
            return ValidationResult.Fail("Game has already ended.");

        if (action.Seat < 0 || action.Seat >= State.PlayerCount)
            return ValidationResult.Fail("Seat is out of range.");

        if (action.Seat != State.ActiveSeat)
            return ValidationResult.Fail("It is not this seat's turn.");

        return action switch
        {
            HintAction h => ValidateHint(h),
            PlayAction p => ValidateHandIndex(p.Seat, p.HandIndex),
            DiscardAction d => ValidateDiscard(d),
            _ => ValidationResult.Fail("Unknown action type."),
        };
    }

    private ValidationResult ValidateHint(HintAction h)
    {
        if (h.TargetSeat == h.Seat)
            return ValidationResult.Fail("Cannot hint yourself.");

        if (h.TargetSeat < 0 || h.TargetSeat >= State.PlayerCount)
            return ValidationResult.Fail("Target seat is out of range.");

        if (State.HintTokens <= 0)
            return ValidationResult.Fail("No hint tokens remaining.");

        bool valueInRange = h.Type == HintType.Suit
            ? h.Value >= 0 && h.Value < Rules.Suits
            : h.Value >= 1 && h.Value <= Rules.MaxRank;
        if (!valueInRange)
            return ValidationResult.Fail("Hint value is out of range.");

        var targetHand = State.Hands[h.TargetSeat];
        bool anyMatch = targetHand.Any(slot => h.Type == HintType.Suit ? slot.Card.Suit == h.Value : slot.Card.Rank == h.Value);
        if (!anyMatch)
            return ValidationResult.Fail("Hint matches zero cards in the target hand.");

        return ValidationResult.Ok();
    }

    private ValidationResult ValidateDiscard(DiscardAction d)
    {
        var handCheck = ValidateHandIndex(d.Seat, d.HandIndex);
        if (!handCheck.IsValid) return handCheck;

        if (State.HintTokens >= Rules.MaxHintTokens)
            return ValidationResult.Fail("Cannot discard while at max hint tokens.");

        return ValidationResult.Ok();
    }

    private ValidationResult ValidateHandIndex(int seat, int handIndex)
    {
        if (handIndex < 0 || handIndex >= State.Hands[seat].Count)
            return ValidationResult.Fail("Hand index is out of range.");

        return ValidationResult.Ok();
    }

    /// <summary>Only entry point that changes state.</summary>
    public IReadOnlyList<GameEvent> Apply(IGameAction action)
    {
        var validation = Validate(action);
        if (!validation.IsValid)
            throw new InvalidOperationException($"Invalid action: {validation.Reason}");

        var events = new List<GameEvent>();

        switch (action)
        {
            case HintAction h:
                ApplyHint(h, events);
                break;
            case PlayAction p:
                ApplyPlay(p, events);
                break;
            case DiscardAction d:
                ApplyDiscard(d, events);
                break;
        }

        CheckEndConditions(events);

        if (State.Status == GameStatus.InProgress)
        {
            State.ActiveSeat = (State.ActiveSeat + 1) % State.PlayerCount;
            events.Add(new TurnAdvanced(State.ActiveSeat));
        }

        return events;
    }

    private void ApplyHint(HintAction h, List<GameEvent> events)
    {
        var targetHand = State.Hands[h.TargetSeat];
        var affected = new List<int>();

        for (int i = 0; i < targetHand.Count; i++)
        {
            var slot = targetHand[i];
            bool matches = h.Type == HintType.Suit ? slot.Card.Suit == h.Value : slot.Card.Rank == h.Value;
            if (h.Type == HintType.Suit) slot.Knowledge.NarrowSuit(h.Value, matches);
            else slot.Knowledge.NarrowRank(h.Value, matches);
            if (matches) affected.Add(i);
        }

        State.HintTokens--;
        events.Add(new HintGiven(h.Seat, h.TargetSeat, h.Type, h.Value, affected));
        events.Add(new HintTokenChanged(State.HintTokens));
    }

    private void ApplyPlay(PlayAction p, List<GameEvent> events)
    {
        var hand = State.Hands[p.Seat];
        var slot = hand[p.HandIndex];
        var card = slot.Card;

        bool success = State.Stacks[card.Suit] == card.Rank - 1;
        if (success)
        {
            State.Stacks[card.Suit] = card.Rank;
            events.Add(new CardPlayed(p.Seat, p.HandIndex, card, true));

            if (card.Rank == Rules.MaxRank)
            {
                events.Add(new SuitCompleted(card.Suit));
                if (Rules.BonusHintTokenOnSuitComplete && State.HintTokens < Rules.MaxHintTokens)
                {
                    State.HintTokens++;
                    events.Add(new HintTokenChanged(State.HintTokens));
                }
            }
        }
        else
        {
            State.Strikes++;
            State.DiscardPile.Add(card);
            events.Add(new CardPlayed(p.Seat, p.HandIndex, card, false));
            events.Add(new StrikeGained(State.Strikes));
        }

        hand.RemoveAt(p.HandIndex);
        DrawInto(p.Seat, hand, events);
    }

    private void ApplyDiscard(DiscardAction d, List<GameEvent> events)
    {
        var hand = State.Hands[d.Seat];
        var slot = hand[d.HandIndex];
        var card = slot.Card;

        State.DiscardPile.Add(card);
        State.HintTokens = Math.Min(Rules.MaxHintTokens, State.HintTokens + 1);
        events.Add(new CardDiscarded(d.Seat, d.HandIndex, card));
        events.Add(new HintTokenChanged(State.HintTokens));

        hand.RemoveAt(d.HandIndex);
        DrawInto(d.Seat, hand, events);
    }

    private void DrawInto(int seat, Hand hand, List<GameEvent> events)
    {
        var drawn = DrawFromPile(State.DrawPile);
        if (drawn is null) return;

        hand.Add(new HandSlot(drawn.Value, new CardKnowledge(Rules.Suits, Rules.MaxRank)));
        events.Add(new CardDrawn(seat, hand.Count - 1, drawn.Value));
    }

    private void CheckEndConditions(List<GameEvent> events)
    {
        if (State.Strikes >= Rules.MaxStrikes)
        {
            EndGame(GameEndReason.StrikesExhausted, events);
            return;
        }

        if (State.Stacks.All(top => top == Rules.MaxRank))
        {
            EndGame(GameEndReason.AllStacksComplete, events);
            return;
        }

        if (State.DrawPile.Count == 0)
        {
            if (State.FinalRoundTurnsRemaining is null)
            {
                State.FinalRoundTurnsRemaining = State.PlayerCount - 1;
                events.Add(new FinalRoundStarted(State.FinalRoundTurnsRemaining.Value));
            }
            else
            {
                State.FinalRoundTurnsRemaining--;
            }

            if (State.FinalRoundTurnsRemaining <= 0)
                EndGame(GameEndReason.DeckExhausted, events);
        }
    }

    private void EndGame(GameEndReason reason, List<GameEvent> events)
    {
        State.Status = GameStatus.Ended;
        State.EndReason = reason;
        events.Add(new GameEnded(reason, State.Score));
    }

    public PlayerView ViewFor(int seat)
    {
        var hands = new List<IReadOnlyList<PlayerViewSlot>>(State.PlayerCount);
        for (int s = 0; s < State.PlayerCount; s++)
        {
            var slots = new List<PlayerViewSlot>(State.Hands[s].Count);
            foreach (var slot in State.Hands[s])
                slots.Add(new PlayerViewSlot(s == seat ? null : slot.Card, slot.Knowledge));
            hands.Add(slots);
        }

        return new PlayerView
        {
            Rules = Rules,
            ViewingSeat = seat,
            PlayerCount = State.PlayerCount,
            Hands = hands,
            Stacks = (int[])State.Stacks.Clone(),
            DiscardPile = State.DiscardPile.ToList(),
            HintTokens = State.HintTokens,
            Strikes = State.Strikes,
            ActiveSeat = State.ActiveSeat,
            DrawPileCount = State.DrawPile.Count,
            FinalRoundTurnsRemaining = State.FinalRoundTurnsRemaining,
            Status = State.Status,
            EndReason = State.EndReason,
            Score = State.Score,
        };
    }

    /// <summary>Redacts CardDrawn.Card for the seat that drew it — events are filtered per seat, same as views.</summary>
    public static IReadOnlyList<GameEvent> FilterEventsFor(int seat, IReadOnlyList<GameEvent> events)
    {
        return events
            .Select(e => e is CardDrawn drawn && drawn.Seat == seat ? drawn with { Card = null } : e)
            .ToList();
    }
}
