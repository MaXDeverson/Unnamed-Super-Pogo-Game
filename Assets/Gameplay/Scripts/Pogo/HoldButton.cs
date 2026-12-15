using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// A button that matters while it is held down, not when it is clicked. It stays held when the finger slides off it.
/// A key of the keyboard can hold it as well.
/// </summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("The key that holds the button too. None: only a finger or the mouse does.")]
    [SerializeField] private Key _key = Key.None;

    [Tooltip("Shrinks while the button is held. Empty: the button itself.")]
    [SerializeField] private Transform _visual;

    [SerializeField, Range(0.5f, 1f)] private float _heldScale = 0.88f;
    [SerializeField, Min(0f)] private float _scaleDuration = 0.08f;

    private bool _isPointerDown;
    private Tween _tween;

    public bool IsHeld { get; private set; }

    private void Awake()
    {
        if (_visual == null)
            _visual = transform;
    }

    private void Update()
    {
        Refresh();
    }

    // Neither a hidden button nor a paused game gets the pointer up.
    private void OnDisable()
    {
        _isPointerDown = false;
        IsHeld = false;
        _tween?.Kill();
        _visual.localScale = Vector3.one;
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            _isPointerDown = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPointerDown = true;
        Refresh();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isPointerDown = false;
        Refresh();
    }

    private void Refresh()
    {
        bool isHeld = _isPointerDown || IsKeyDown();
        if (IsHeld == isHeld)
            return;

        IsHeld = isHeld;
        _tween?.Kill();
        _tween = _visual.DOScale(isHeld ? _heldScale : 1f, _scaleDuration)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private bool IsKeyDown()
    {
        Keyboard keyboard = Keyboard.current;
        return _key != Key.None && keyboard != null && keyboard[_key].isPressed;
    }
}
