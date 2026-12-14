namespace Blindhand.Core;

/// <summary>
/// Which suits/ranks a card could still be, narrowed by hints received. Public to all players.
/// </summary>
public sealed class CardKnowledge
{
    private readonly bool[] _possibleSuits;
    private readonly bool[] _possibleRanks; // index 0 == rank 1

    public CardKnowledge(int suitCount, int maxRank)
    {
        _possibleSuits = new bool[suitCount];
        _possibleRanks = new bool[maxRank];
        Array.Fill(_possibleSuits, true);
        Array.Fill(_possibleRanks, true);
    }

    private CardKnowledge(bool[] possibleSuits, bool[] possibleRanks)
    {
        _possibleSuits = possibleSuits;
        _possibleRanks = possibleRanks;
    }

    public IReadOnlyList<bool> PossibleSuits => _possibleSuits;
    public IReadOnlyList<bool> PossibleRanks => _possibleRanks;

    public bool IsSuitKnown => _possibleSuits.Count(p => p) == 1;
    public bool IsRankKnown => _possibleRanks.Count(p => p) == 1;

    public void NarrowSuit(int suit, bool matches)
    {
        if (matches)
        {
            for (int s = 0; s < _possibleSuits.Length; s++)
                _possibleSuits[s] = s == suit;
        }
        else
        {
            _possibleSuits[suit] = false;
        }
    }

    public void NarrowRank(int rank, bool matches)
    {
        int index = rank - 1;
        if (matches)
        {
            for (int r = 0; r < _possibleRanks.Length; r++)
                _possibleRanks[r] = r == index;
        }
        else
        {
            _possibleRanks[index] = false;
        }
    }

    public CardKnowledge Clone() => new((bool[])_possibleSuits.Clone(), (bool[])_possibleRanks.Clone());
}
