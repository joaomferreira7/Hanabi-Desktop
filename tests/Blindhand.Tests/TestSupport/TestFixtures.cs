using Blindhand.Core;

namespace Blindhand.Tests;

internal static class TestFixtures
{
    /// <summary>Builds an engine with exactly the hands and draw pile given, bypassing the random deal.</summary>
    public static GameEngine BuildEngine(RuleSet rules, Card[][] handCards, List<Card> drawPile)
    {
        var hands = new Hand[handCards.Length];
        for (int s = 0; s < handCards.Length; s++)
        {
            var hand = new Hand();
            foreach (var card in handCards[s])
                hand.Add(new HandSlot(card, new CardKnowledge(rules.Suits, rules.MaxRank)));
            hands[s] = hand;
        }

        var state = new GameState(rules, handCards.Length, drawPile, hands);
        return new GameEngine(rules, state);
    }
}
