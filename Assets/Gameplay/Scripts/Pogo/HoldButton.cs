using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A button that matters while it is held down, not when it is clicked. It stays held when the finger slides off it.
/// </summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("Shrinks while the button is held. Empty: the button itself.")]
    [SerializeField] private Transform _visual;

    [SerializeField, Range(0.5f, 1f)] private float _heldScale = 0.88f;
    [SerializeField, Min(0f)] private float _scaleDuration = 0.08f;

    private Tween _tween;

    public bool IsHeld { get; private set; }

    private void Awake()
    {
        if (_visual == null)
            _visual = transform;
    }

    // Neither a hidden button nor a paused game gets the pointer up.
    private void OnDisable()
    {
        IsHeld = false;
        _tween?.Kill();
        _visual.localScale = Vector3.one;
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            SetHeld(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetHeld(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetHeld(false);
    }

    private void SetHeld(bool isHeld)
    {
        if (IsHeld == isHeld)
            return;

        IsHeld = isHeld;
        _tween?.Kill();
        _tween = _visual.DOScale(isHeld ? _heldScale : 1f, _scaleDuration)
            .SetUpdate(true)
            .SetLink(gameObject);
    }
}
