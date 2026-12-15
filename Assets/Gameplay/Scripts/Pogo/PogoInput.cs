using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What the player asks of the pogo stick: the lean from the joystick and the Force button. The keyboard works as well
/// (WASD or the arrows, Space for Force), handy in the editor.
/// </summary>
public class PogoInput : MonoBehaviour
{
    [SerializeField] private Joystick _joystick;
    [SerializeField] private HoldButton _forceButton;

    /// <summary>X: right, Y: forward. The length is how far the joystick is pushed, 0 to 1.</summary>
    public Vector2 Lean
    {
        get
        {
            Vector2 lean = ReadKeyboardLean();
            if (_joystick != null)
                lean += _joystick.Direction;

            return Vector2.ClampMagnitude(lean, 1f);
        }
    }

    public bool IsForceHeld
    {
        get
        {
            if (_forceButton != null && _forceButton.IsHeld)
                return true;

            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.spaceKey.isPressed;
        }
    }

    private static Vector2 ReadKeyboardLean()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        Vector2 lean = Vector2.zero;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) lean.x += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) lean.x -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) lean.y += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) lean.y -= 1f;
        return lean;
    }
}
