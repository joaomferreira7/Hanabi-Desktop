namespace Blindhand.Core;

/// <summary>Implemented by a human UI, a bot, or a remote client proxy.</summary>
public interface IPlayerController
{
    Task<IGameAction> ChooseActionAsync(PlayerView view, CancellationToken ct);
    void OnEvents(IReadOnlyList<GameEvent> events, PlayerView view);
}
