namespace Blindhand.Core;

public abstract record GameEvent;

/// <summary>Card is null once filtered for the seat that drew it (hidden-information rule).</summary>
public sealed record CardDrawn(int Seat, int HandIndex, Card? Card) : GameEvent;

public sealed record CardPlayed(int Seat, int HandIndex, Card Card, bool Success) : GameEvent;

public sealed record StrikeGained(int TotalStrikes) : GameEvent;

public sealed record CardDiscarded(int Seat, int HandIndex, Card Card) : GameEvent;

public sealed record HintGiven(int GiverSeat, int TargetSeat, HintType Type, int Value, IReadOnlyList<int> AffectedHandIndices) : GameEvent;

public sealed record HintTokenChanged(int NewCount) : GameEvent;

public sealed record SuitCompleted(int Suit) : GameEvent;

public sealed record FinalRoundStarted(int TurnsRemaining) : GameEvent;

public sealed record TurnAdvanced(int NewActiveSeat) : GameEvent;

public sealed record GameEnded(GameEndReason Reason, int Score) : GameEvent;
