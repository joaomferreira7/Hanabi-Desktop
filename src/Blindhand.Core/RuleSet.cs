namespace Blindhand.Core;

public sealed record RuleSet
{
    public required int Suits { get; init; }
    public required int MaxRank { get; init; }
    public required int[] CopiesPerRank { get; init; }
    public required int MinPlayers { get; init; }
    public required int MaxPlayers { get; init; }
    public required int MaxHintTokens { get; init; }
    public required int MaxStrikes { get; init; }
    public required bool BonusHintTokenOnSuitComplete { get; init; }

    public int DeckSize => Suits * CopiesPerRank.Sum();
    public int MaxScore => Suits * MaxRank;

    public int HandSize(int playerCount) => playerCount <= 3 ? 5 : 4;

    public static RuleSet Default { get; } = new()
    {
        Suits = 5,
        MaxRank = 5,
        CopiesPerRank = [3, 2, 2, 2, 1],
        MinPlayers = 2,
        MaxPlayers = 5,
        MaxHintTokens = 8,
        MaxStrikes = 3,
        BonusHintTokenOnSuitComplete = true,
    };
}
