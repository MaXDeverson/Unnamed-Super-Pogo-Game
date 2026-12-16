using Game.Ads;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// The button of the HUD that starts the gameplay scene over at any moment of the ride, after an interstitial when the
/// ads manager has one to show.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class RestartButton : MonoBehaviour
{
    private const string AdPlacement = "restart";

    [Inject] private SceneLoader _sceneLoader;
    [Inject] private IAdsManagerService _ads;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        // The scene loads in the background: a second click would load it twice.
        _button.interactable = false;

        // Answered at once when there is no ad to show.
        _ads.ShowInterstitial(_ => Restart(), AdPlacement);
    }

    private void Restart()
    {
        _sceneLoader.LoadScene(SceneLoader.SceneType.GameplayScene);
    }
}
