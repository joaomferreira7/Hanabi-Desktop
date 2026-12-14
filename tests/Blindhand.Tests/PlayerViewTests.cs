using Blindhand.Core;

namespace Blindhand.Tests;

public class PlayerViewTests
{
    [Fact]
    public void ViewFor_HidesOwnCardsButShowsEveryoneElses()
    {
        var engine = new GameEngine(RuleSet.Default, 3, seed: 123);

        for (int viewer = 0; viewer < 3; viewer++)
        {
            var view = engine.ViewFor(viewer);
            for (int handOwner = 0; handOwner < 3; handOwner++)
            {
                foreach (var slot in view.Hands[handOwner])
                {
                    if (handOwner == viewer) Assert.Null(slot.Card);
                    else Assert.NotNull(slot.Card);
                }
            }
        }
    }

    [Fact]
    public void FilterEventsFor_RedactsCardDrawnOnlyForTheDrawingSeat()
    {
        var hands = new[] { new[] { new Card(0, 0, 1) }, new[] { new Card(1, 1, 1) } };
        var drawPile = new List<Card> { new(99, 2, 3) };
        var engine = TestFixtures.BuildEngine(RuleSet.Default, hands, drawPile);
        engine.State.HintTokens = 5;

        var events = engine.Apply(new DiscardAction(0, 0));

        var forDrawer = GameEngine.FilterEventsFor(0, events).OfType<CardDrawn>().Single();
        var forOther = GameEngine.FilterEventsFor(1, events).OfType<CardDrawn>().Single();

        Assert.Null(forDrawer.Card);
        Assert.NotNull(forOther.Card);
        Assert.Equal(99, forOther.Card!.Value.Id);
    }
}
