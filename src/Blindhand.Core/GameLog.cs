namespace Blindhand.Core;

/// <summary>Seed + RuleSet + ordered actions. Replaying it rebuilds the exact same game.</summary>
public sealed class GameLog
{
    public GameLog(ulong seed, RuleSet rules, int playerCount)
    {
        Seed = seed;
        Rules = rules;
        PlayerCount = playerCount;
    }

    public ulong Seed { get; }
    public RuleSet Rules { get; }
    public int PlayerCount { get; }
    public List<IGameAction> Actions { get; } = [];

    public void Record(IGameAction action) => Actions.Add(action);

    /// <summary>Rebuilds a fresh engine and replays every recorded action against it.</summary>
    public GameEngine Replay()
    {
        var engine = new GameEngine(Rules, PlayerCount, Seed);
        foreach (var action in Actions)
            engine.Apply(action);
        return engine;
    }
}
