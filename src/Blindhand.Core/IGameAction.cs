namespace Blindhand.Core;

public interface IGameAction
{
    int Seat { get; }
}

public enum HintType
{
    Suit,
    Rank,
}

public sealed record HintAction(int Seat, int TargetSeat, HintType Type, int Value) : IGameAction;

public sealed record PlayAction(int Seat, int HandIndex) : IGameAction;

public sealed record DiscardAction(int Seat, int HandIndex) : IGameAction;
