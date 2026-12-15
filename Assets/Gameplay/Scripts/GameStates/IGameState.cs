/// <summary>
/// What the game is doing right now: <see cref="GameStateMachine"/> keeps exactly one of them on.
/// </summary>
public interface IGameState
{
    void Enter();

    /// <summary>The next state comes in, or the scene goes away: some of its objects may be destroyed by then.</summary>
    void Exit();
}
