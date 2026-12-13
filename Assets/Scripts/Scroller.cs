using UnityEngine;

/// <summary>Moves its children left at a fraction of the game speed and wraps them (parallax).</summary>
public class Scroller : MonoBehaviour
{
    [Range(0f, 1f)] public float factor = 1f;
    public float wrapWidth = 40f;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Speed <= 0f) return;

        float dx = gm.Speed * factor * Time.deltaTime;
        float half = wrapWidth * 0.5f;
        foreach (Transform child in transform)
        {
            var p = child.localPosition;
            p.x -= dx;
            if (p.x < -half) p.x += wrapWidth;
            child.localPosition = p;
        }
    }
}
