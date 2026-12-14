namespace Blindhand.Core;

public enum GameStatus
{
    InProgress,
    Ended,
}

public enum GameEndReason
{
    StrikesExhausted,
    AllStacksComplete,
    DeckExhausted,
}
