using Blindhand.Core;

namespace Blindhand.Tests;

public class RuleSetTests
{
    [Fact]
    public void Default_MatchesSpecTable()
    {
        var rules = RuleSet.Default;
        Assert.Equal(5, rules.Suits);
        Assert.Equal(5, rules.MaxRank);
        Assert.Equal(50, rules.DeckSize);
        Assert.Equal(25, rules.MaxScore);
        Assert.Equal(8, rules.MaxHintTokens);
        Assert.Equal(3, rules.MaxStrikes);
        Assert.Equal(new[] { 3, 2, 2, 2, 1 }, rules.CopiesPerRank);
    }

    [Theory]
    [InlineData(2, 5)]
    [InlineData(3, 5)]
    [InlineData(4, 4)]
    [InlineData(5, 4)]
    public void HandSize_MatchesSpecTable(int playerCount, int expected)
    {
        Assert.Equal(expected, RuleSet.Default.HandSize(playerCount));
    }
}
