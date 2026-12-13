using UnityEngine;

/// <summary>Falling snow / petals / leaves / embers: its child sprites drift down and left, then wrap.</summary>
public class Drift : MonoBehaviour
{
    public Vector2 area = new Vector2(20f, 11f);
    public float fallSpeed = 1.1f;
    public float windFactor = 0.35f;

    Transform[] flakes;
    SpriteRenderer[] renderers;
    float[] phase, speed;

    void Awake()
    {
        int n = transform.childCount;
        flakes = new Transform[n];
        renderers = new SpriteRenderer[n];
        phase = new float[n];
        speed = new float[n];
        for (int i = 0; i < n; i++)
        {
            flakes[i] = transform.GetChild(i);
            renderers[i] = flakes[i].GetComponent<SpriteRenderer>();
            phase[i] = Random.value * 10f;
            speed[i] = Random.Range(0.6f, 1.4f);
        }
    }

    public void SetColor(Color c)
    {
        if (renderers == null) Awake();
        bool on = c.a > 0.01f;
        gameObject.SetActive(on);
        foreach (var r in renderers) if (r) r.color = c;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        float run = gm != null ? gm.Speed : 0f;
        float dt = Time.deltaTime;
        float hx = area.x * 0.5f, hy = area.y * 0.5f;
        for (int i = 0; i < flakes.Length; i++)
        {
            var p = flakes[i].localPosition;
            p.y -= fallSpeed * speed[i] * dt;
            p.x -= (run * windFactor + Mathf.Sin(Time.time * 1.5f + phase[i]) * 0.6f) * dt;
            if (p.y < -hy) { p.y += area.y; p.x = Random.Range(-hx, hx); }
            if (p.x < -hx) p.x += area.x;
            flakes[i].localPosition = p;
            flakes[i].localRotation = Quaternion.Euler(0f, 0f, Time.time * 60f * speed[i] + phase[i] * 30f);
        }
    }
}
