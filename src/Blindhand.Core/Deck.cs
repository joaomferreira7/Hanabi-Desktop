namespace Blindhand.Core;

public static class Deck
{
    /// <summary>Builds the full card set from the RuleSet and returns it shuffled; draw from the end of the list.</summary>
    public static List<Card> Build(RuleSet rules, SeededRng rng)
    {
        var cards = new List<Card>(rules.DeckSize);
        int id = 0;
        for (int suit = 0; suit < rules.Suits; suit++)
        {
            for (int rankIndex = 0; rankIndex < rules.MaxRank; rankIndex++)
            {
                int rank = rankIndex + 1;
                int copies = rules.CopiesPerRank[rankIndex];
                for (int c = 0; c < copies; c++)
                    cards.Add(new Card(id++, suit, rank));
            }
        }

        rng.Shuffle(cards);
        return cards;
    }
}
