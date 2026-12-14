namespace Blindhand.Core;

/// <summary>The single source of truth for one game. Only GameEngine mutates it.</summary>
public sealed class GameState
{
    public GameState(RuleSet rules, int playerCount, List<Card> drawPile, Hand[] hands)
    {
        Rules = rules;
        PlayerCount = playerCount;
        DrawPile = drawPile;
        Hands = hands;
        Stacks = new int[rules.Suits];
        DiscardPile = [];
        HintTokens = rules.MaxHintTokens;
        Strikes = 0;
        ActiveSeat = 0;
        FinalRoundTurnsRemaining = null;
        Status = GameStatus.InProgress;
        EndReason = null;
    }

    public RuleSet Rules { get; }
    public int PlayerCount { get; }
    public List<Card> DrawPile { get; }
    public Hand[] Hands { get; }
    public int[] Stacks { get; }
    public List<Card> DiscardPile { get; }
    public int HintTokens { get; set; }
    public int Strikes { get; set; }
    public int ActiveSeat { get; set; }
    public int? FinalRoundTurnsRemaining { get; set; }
    public GameStatus Status { get; set; }
    public GameEndReason? EndReason { get; set; }

    public int Score => Stacks.Sum();
}
