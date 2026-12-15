using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// The game is lost: the stick drops, the skeleton falls apart, and a little later <see cref="LooseUI"/> comes up. The
/// only way out of it is to play the scene again.
/// </summary>
public sealed class LooseState : IGameState
{
    private readonly PogoController _pogo;
    private readonly SkeletonScatter _skeleton;
    private readonly LooseUI _ui;
    private readonly SceneLoader _sceneLoader;

    private CancellationTokenSource _cancellation;

    public LooseState(PogoController pogo, SkeletonScatter skeleton, LooseUI ui, SceneLoader sceneLoader)
    {
        _pogo = pogo;
        _skeleton = skeleton;
        _ui = ui;
        _sceneLoader = sceneLoader;
    }

    public void Enter()
    {
        _cancellation = new CancellationTokenSource();
        _ui.RestartClicked += OnRestartClicked;

        // The stick first: it brings the skeleton down to the ground, where it falls apart.
        _pogo.Crash();
        _skeleton.Scatter();

        ShowUI(_cancellation.Token).Forget();
    }

    public void Exit()
    {
        _ui.RestartClicked -= OnRestartClicked;
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private async UniTaskVoid ShowUI(CancellationToken cancellation)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(_ui.ShowDelay), cancellationToken: cancellation);
        _ui.Show();
    }

    private void OnRestartClicked()
    {
        _sceneLoader.LoadScene(SceneLoader.SceneType.GameplayScene);
    }
}
