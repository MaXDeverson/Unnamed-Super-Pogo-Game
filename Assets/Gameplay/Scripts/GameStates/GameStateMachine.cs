using System;
using Zenject;

/// <summary>
/// Switches the states of the gameplay scene. A new state is a class with <see cref="IGameState"/> bound in
/// <see cref="GameplayInstaller"/>.
/// </summary>
public sealed class GameStateMachine : IDisposable
{
    // The states are resolved when they are entered, not injected: they need the machine themselves to leave.
    private readonly DiContainer _container;

    public GameStateMachine(DiContainer container)
    {
        _container = container;
    }

    /// <summary>The game has gone into this state.</summary>
    public event Action<IGameState> Changed;

    public IGameState Current { get; private set; }

    public void Enter<TState>() where TState : IGameState
    {
        IGameState next = _container.Resolve<TState>();

        Current?.Exit();
        Current = next;
        Current.Enter();

        // The state may have gone on to another one at once, which has been reported already.
        if (Current == next)
            Changed?.Invoke(next);
    }

    public void Dispose()
    {
        Current?.Exit();
        Current = null;
    }
}
