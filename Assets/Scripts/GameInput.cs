using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gesture input for one hand: tap or swipe up = jump, swipe down = slide.
/// Keyboard: Space / W / Up = jump, S / Down = slide.
/// A touch that has not moved fires the jump after a short delay, so holding still gives a higher jump.
/// </summary>
public static class GameInput
{
    const float TapDelay = 0.1f;

    /// <summary>Return true for screen points covered by UI (e.g. the pause button).</summary>
    public static System.Func<Vector2, bool> IsBlocked;

    static int lastFrame = -1;
    static bool jump, slide, pointerHeld;
    static bool tracking, resolved;
    static Vector2 startPos;
    static float startTime;

    static float SwipeThreshold => Screen.dpi > 0 ? Screen.dpi * 0.2f : 40f;

    public static bool Jump() { Poll(); return jump; }
    public static bool Slide() { Poll(); return slide; }

    public static bool Held()
    {
        Poll();
        var k = Keyboard.current;
        bool keyHeld = k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed);
        return keyHeld || pointerHeld;
    }

    static void Poll()
    {
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        jump = slide = false;

        var k = Keyboard.current;
        if (k != null)
        {
            if (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) jump = true;
            if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) slide = true;
        }

        bool pressed = false, held = false;
        Vector2 pos = default;
        var ts = Touchscreen.current;
        if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame))
        {
            pressed = ts.primaryTouch.press.wasPressedThisFrame;
            held = ts.primaryTouch.press.isPressed;
            pos = ts.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null)
        {
            var m = Mouse.current;
            pressed = m.leftButton.wasPressedThisFrame;
            held = m.leftButton.isPressed;
            pos = m.position.ReadValue();
        }

        if (pressed)
        {
            tracking = IsBlocked == null || !IsBlocked(pos);
            resolved = false;
            startPos = pos;
            startTime = Time.unscaledTime;
        }

        if (tracking && !resolved)
        {
            Vector2 d = pos - startPos;
            if (d.y < -SwipeThreshold && Mathf.Abs(d.y) > Mathf.Abs(d.x)) { slide = true; resolved = true; }
            else if (d.y > SwipeThreshold) { jump = true; resolved = true; }
            else if (!held || Time.unscaledTime - startTime >= TapDelay) { jump = true; resolved = true; }
        }

        pointerHeld = held && tracking;
        if (!held) tracking = false;
    }
}
