using Blindhand.Core;

namespace Blindhand.Tests;

public class GameEngineDealTests
{
    [Theory]
    [InlineData(2, 5)]
    [InlineData(3, 5)]
    [InlineData(4, 4)]
    [InlineData(5, 4)]
    public void Deal_GivesExpectedHandSize(int playerCount, int expectedHandSize)
    {
        var engine = new GameEngine(RuleSet.Default, playerCount, seed: 1);
        foreach (var hand in engine.State.Hands)
            Assert.Equal(expectedHandSize, hand.Count);
    }

    [Fact]
    public void Deal_LeavesRemainderInDrawPile()
    {
        var rules = RuleSet.Default;
        const int playerCount = 4;
        var engine = new GameEngine(rules, playerCount, seed: 2);
        int dealt = rules.HandSize(playerCount) * playerCount;
        Assert.Equal(rules.DeckSize - dealt, engine.State.DrawPile.Count);
    }

    [Fact]
    public void Constructor_RejectsOutOfRangePlayerCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameEngine(RuleSet.Default, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameEngine(RuleSet.Default, 6, 0));
    }

    [Fact]
    public void InitialState_StartsFullOnTokensWithNoStrikes()
    {
        var engine = new GameEngine(RuleSet.Default, 3, seed: 3);
        Assert.Equal(RuleSet.Default.MaxHintTokens, engine.State.HintTokens);
        Assert.Equal(0, engine.State.Strikes);
        Assert.Equal(GameStatus.InProgress, engine.State.Status);
        Assert.Equal(0, engine.State.ActiveSeat);
    }

    [Fact]
    public void Deal_SameSeedProducesSameHands()
    {
        var a = new GameEngine(RuleSet.Default, 3, seed: 999);
        var b = new GameEngine(RuleSet.Default, 3, seed: 999);

        for (int s = 0; s < 3; s++)
            Assert.Equal(a.State.Hands[s].Select(h => h.Card), b.State.Hands[s].Select(h => h.Card));
    }
}
