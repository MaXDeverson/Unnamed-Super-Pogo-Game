using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Ads;

/// <summary>
/// The game is lost: the stick drops, the skeleton falls apart, and a little later an interstitial is shown, when the
/// ads manager has one, with <see cref="LooseUI"/> coming up after it. The only way out of it is to play the scene again.
/// </summary>
public sealed class LooseState : IGameState
{
    private const string AdPlacement = "level_fail";

    private readonly PogoController _pogo;
    private readonly SkeletonScatter _skeleton;
    private readonly LooseUI _ui;
    private readonly SceneLoader _sceneLoader;
    private readonly IAdsManagerService _ads;

    private CancellationTokenSource _cancellation;

    public LooseState(
        PogoController pogo, SkeletonScatter skeleton, LooseUI ui, SceneLoader sceneLoader, IAdsManagerService ads)
    {
        _pogo = pogo;
        _skeleton = skeleton;
        _ui = ui;
        _sceneLoader = sceneLoader;
        _ads = ads;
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

        // Answered at once when there is no ad to show. The scene may be gone by the time the ad closes.
        _ads.ShowInterstitial(_ =>
        {
            if (!cancellation.IsCancellationRequested)
                _ui.Show();
        }, AdPlacement);
    }

    private void OnRestartClicked()
    {
        _sceneLoader.LoadScene(SceneLoader.SceneType.GameplayScene);
    }
}
