using UnityEngine;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// The button of the HUD that starts the gameplay scene over at any moment of the ride.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class RestartButton : MonoBehaviour
{
    [Inject] private SceneLoader _sceneLoader;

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
        _sceneLoader.LoadScene(SceneLoader.SceneType.GameplayScene);
    }
}
