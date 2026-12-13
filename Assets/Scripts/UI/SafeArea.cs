using UnityEngine;

/// <summary>Fits this RectTransform to the device safe area (notches, rounded corners).</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    Rect applied;
    Vector2Int screen;

    void Update()
    {
        var sa = Screen.safeArea;
        if (sa == applied && screen.x == Screen.width && screen.y == Screen.height) return;
        applied = sa;
        screen = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
