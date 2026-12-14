using Blindhand.Core;

namespace Blindhand.Tests;

public class GameEngineHintTests
{
    [Fact]
    public void Hint_CannotTargetSelf()
    {
        var engine = new GameEngine(RuleSet.Default, 3, seed: 1);
        var result = engine.Validate(new HintAction(0, 0, HintType.Suit, 0));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Hint_RejectedWhenNotActiveSeatsTurn()
    {
        var engine = new GameEngine(RuleSet.Default, 3, seed: 1);
        var result = engine.Validate(new HintAction(1, 2, HintType.Suit, 0));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Hint_WithZeroMatchingCards_IsRejected()
    {
        // Hand size is 4 for a 4-player game, so by pigeonhole at least one of the 5 ranks
        // is guaranteed absent from any single hand - no need to depend on deal luck.
        var engine = new GameEngine(RuleSet.Default, 4, seed: 11);
        const int target = 1;
        var presentRanks = engine.State.Hands[target].Select(s => s.Card.Rank).ToHashSet();
        int missingRank = Enumerable.Range(1, engine.Rules.MaxRank).First(r => !presentRanks.Contains(r));

        var result = engine.Validate(new HintAction(0, target, HintType.Rank, missingRank));
        Assert.False(result.IsValid);
        Assert.Contains("zero", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Hint_FailsWhenNoTokensLeft()
    {
        var engine = new GameEngine(RuleSet.Default, 2, seed: 7);

        for (int i = 0; i < RuleSet.Default.MaxHintTokens; i++)
        {
            int seat = engine.State.ActiveSeat;
            int target = 1 - seat;
            int suit = engine.State.Hands[target][0].Card.Suit;
            engine.Apply(new HintAction(seat, target, HintType.Suit, suit));
        }

        Assert.Equal(0, engine.State.HintTokens);

        int activeSeat = engine.State.ActiveSeat;
        int otherSeat = 1 - activeSeat;
        int anySuit = engine.State.Hands[otherSeat][0].Card.Suit;
        var result = engine.Validate(new HintAction(activeSeat, otherSeat, HintType.Suit, anySuit));

        Assert.False(result.IsValid);
        Assert.Contains("token", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Hint_NarrowsKnowledgeForMatchingAndNonMatchingCardsAndSpendsAToken()
    {
        var engine = new GameEngine(RuleSet.Default, 2, seed: 21);
        const int target = 1;
        int suit = engine.State.Hands[target][0].Card.Suit;

        var events = engine.Apply(new HintAction(0, target, HintType.Suit, suit));

        var given = events.OfType<HintGiven>().Single();
        Assert.Equal(suit, given.Value);
        Assert.Contains(0, given.AffectedHandIndices);

        foreach (var slot in engine.State.Hands[target])
        {
            bool matches = slot.Card.Suit == suit;
            Assert.Equal(matches, slot.Knowledge.PossibleSuits[suit]);
        }

        Assert.Equal(RuleSet.Default.MaxHintTokens - 1, engine.State.HintTokens);
    }
}
