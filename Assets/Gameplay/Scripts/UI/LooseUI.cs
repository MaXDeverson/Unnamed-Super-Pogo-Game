using System;
using Game.UIWindows;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The window of a lost game: the only thing to do in it is to play again.
/// </summary>
public class LooseUI : BaseUIWindow
{
    [Header("Loose")]
    [SerializeField] private Button _restartButton;

    [Tooltip("How long after the crash the window comes up, seconds: the time to watch the skeleton fall apart.")]
    [SerializeField, Min(0f)] private float _showDelay = 1.5f;

    /// <summary>The player wants to play again. Comes once: the button goes off with the click.</summary>
    public event Action RestartClicked;

    public float ShowDelay => _showDelay;

    private void Awake()
    {
        _restartButton.onClick.AddListener(OnRestartClicked);
        HideImmediately();
    }

    // There is no game to go back to behind this window.
    protected override void OnBackOverlayClicked()
    {
    }

    private void OnRestartClicked()
    {
        _restartButton.interactable = false;
        RestartClicked?.Invoke();
    }
}
