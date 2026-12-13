using UnityEngine;

/// <summary>Thin wind streaks across the screen once the run gets fast.</summary>
public class SpeedLines : MonoBehaviour
{
    public float fromSpeed = 10f;
    public float fullSpeed = 16f;
    public float maxAlpha = 0.35f;
    public float width = 20f;

    SpriteRenderer[] lines;

    void Awake() => lines = GetComponentsInChildren<SpriteRenderer>();

    void Update()
    {
        var gm = GameManager.Instance;
        bool on = gm != null && gm.State == GameState.Playing;
        float k = on ? Mathf.Clamp01((gm.Speed - fromSpeed) / (fullSpeed - fromSpeed)) : 0f;
        if (on && gm.RocketActive) k = 1f;
        float dt = Time.deltaTime;
        float half = width * 0.5f;
        for (int i = 0; i < lines.Length; i++)
        {
            var t = lines[i].transform;
            var p = t.localPosition;
            p.x -= (on ? gm.Speed * 2.2f : 0f) * dt * (0.8f + (i % 3) * 0.2f);
            if (p.x < -half) { p.x += width; p.y = Random.Range(-3.5f, 4.5f); }
            t.localPosition = p;
            var c = lines[i].color;
            c.a = maxAlpha * k;
            lines[i].color = c;
        }
    }
}
