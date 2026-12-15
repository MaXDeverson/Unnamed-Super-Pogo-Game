/// <summary>
/// The player rides the pogo stick. A landing after too long a fall loses the game.
/// </summary>
public sealed class GameplayState : IGameState
{
    private readonly GameStateMachine _states;
    private readonly PogoController _pogo;

    public GameplayState(GameStateMachine states, PogoController pogo)
    {
        _states = states;
        _pogo = pogo;
    }

    public void Enter()
    {
        _pogo.Landed += OnLanded;
    }

    public void Exit()
    {
        _pogo.Landed -= OnLanded;
    }

    private void OnLanded(float fallSpeed)
    {
        if (fallSpeed > _pogo.Config.DeadlyFallSpeed)
            _states.Enter<LooseState>();
    }
}
