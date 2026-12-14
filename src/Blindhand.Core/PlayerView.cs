namespace Blindhand.Core;

/// <summary>Card is null for the viewing seat's own hand slots — that is the hidden-information boundary.</summary>
public sealed record PlayerViewSlot(Card? Card, CardKnowledge Knowledge);

/// <summary>Projection of GameState for one seat. Never carries that seat's own card identities.</summary>
public sealed class PlayerView
{
    public required RuleSet Rules { get; init; }
    public required int ViewingSeat { get; init; }
    public required int PlayerCount { get; init; }
    public required IReadOnlyList<IReadOnlyList<PlayerViewSlot>> Hands { get; init; }
    public required IReadOnlyList<int> Stacks { get; init; }
    public required IReadOnlyList<Card> DiscardPile { get; init; }
    public required int HintTokens { get; init; }
    public required int Strikes { get; init; }
    public required int ActiveSeat { get; init; }
    public required int DrawPileCount { get; init; }
    public required int? FinalRoundTurnsRemaining { get; init; }
    public required GameStatus Status { get; init; }
    public required GameEndReason? EndReason { get; init; }
    public required int Score { get; init; }
}
