using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A part of the screen that is swiped. It lies under the other controls, so a finger that starts on the joystick or on
/// a button never gets here. Follows one finger at a time.
/// </summary>
public class SwipeArea : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    private int _pointerId;
    private Vector2 _lastPosition;
    private Vector2 _delta;

    /// <summary>Whether a finger is on the area, moving or not.</summary>
    public bool IsHeld { get; private set; }

    // Neither a hidden area nor a paused game gets the pointer up.
    private void OnDisable()
    {
        Release();
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            Release();
    }

    /// <summary>The way of the finger since the last call, in widths of the screen. X: right, Y: up.</summary>
    public Vector2 TakeDelta()
    {
        Vector2 delta = _delta / Screen.width;
        _delta = Vector2.zero;
        return delta;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsHeld)
            return;

        IsHeld = true;
        _pointerId = eventData.pointerId;
        _lastPosition = eventData.position;
    }

    // The camera answers at once, without the dead zone the drags of the UI start with.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsHeld || eventData.pointerId != _pointerId)
            return;

        _delta += eventData.position - _lastPosition;
        _lastPosition = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == _pointerId)
            IsHeld = false;
    }

    private void Release()
    {
        IsHeld = false;
        _delta = Vector2.zero;
    }
}
