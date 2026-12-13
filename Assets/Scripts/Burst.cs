using UnityEngine;

/// <summary>Small one-shot particle burst (sparkles, dust, shield shards) made of sprites; destroys itself.</summary>
public class Burst : MonoBehaviour
{
    /// <summary>Set once at start-up (a soft circle sprite).</summary>
    public static Sprite DotSprite;

    Transform[] parts;
    Vector2[] vel;
    SpriteRenderer[] srs;
    float life, age;
    Color color;

    public static void Spawn(Vector3 pos, Color color, int count, float speed, float size, float life = 0.5f, float upBias = 0.5f)
    {
        if (DotSprite == null) return;
        var go = new GameObject("Burst");
        go.transform.position = pos;
        var b = go.AddComponent<Burst>();
        b.life = life;
        b.color = color;
        b.parts = new Transform[count];
        b.vel = new Vector2[count];
        b.srs = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var p = new GameObject("p");
            p.transform.SetParent(go.transform, false);
            float s = size * Random.Range(0.6f, 1.2f);
            p.transform.localScale = new Vector3(s, s, 1f);
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = DotSprite;
            sr.color = color;
            sr.sortingOrder = 8;
            var dir = Random.insideUnitCircle.normalized;
            dir.y = Mathf.Abs(dir.y) * upBias + dir.y * (1f - upBias);
            b.parts[i] = p.transform;
            b.vel[i] = dir * speed * Random.Range(0.5f, 1f);
            b.srs[i] = sr;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        float k = age / life;
        if (k >= 1f) { Destroy(gameObject); return; }
        var gm = GameManager.Instance;
        float drift = gm != null ? gm.Speed : 0f;
        for (int i = 0; i < parts.Length; i++)
        {
            vel[i].y -= 9f * dt;
            parts[i].localPosition += (Vector3)(vel[i] * dt) + Vector3.left * drift * dt;
            var c = color;
            c.a *= 1f - k;
            srs[i].color = c;
        }
    }
}
