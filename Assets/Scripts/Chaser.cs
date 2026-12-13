using UnityEngine;

/// <summary>
/// The bee swarm that chases the player after the beehive pickup. Hangs back at first,
/// comes right behind the player after the first hit, and swarms over the player on the second.
/// </summary>
public class Chaser : MonoBehaviour
{
    public SpriteRenderer[] bees;
    public Sprite[] frames;
    [Tooltip("Mirror the art so the swarm looks to the right, at the player.")]
    public bool flip;
    public float farDistance = 3.2f;
    public float closeDistance = 1.25f;
    public float followSpeed = 4f;

    Vector2[] offsets;
    float[] phases;
    Vector3 center;
    float alpha;
    float nextBuzz;

    void Awake()
    {
        offsets = new Vector2[bees.Length];
        phases = new float[bees.Length];
        for (int i = 0; i < bees.Length; i++)
        {
            float a = i * 2.39996f; // golden angle: an even cloud
            float r = 0.25f + 0.55f * Mathf.Sqrt((i + 0.5f) / bees.Length);
            offsets[i] = new Vector2(Mathf.Cos(a) * r * 1.3f, Mathf.Sin(a) * r);
            phases[i] = i * 1.7f;
        }
        Hide();
    }

    void Hide()
    {
        alpha = 0f;
        foreach (var b in bees) if (b) b.enabled = false;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool on = gm.IsActive(Power.Chase) && (gm.State == GameState.Playing || gm.State == GameState.Paused || gm.State == GameState.GameOver);
        var cam = Camera.main;
        float left = -cam.orthographicSize * cam.aspect - 1.5f;
        var p = gm.player.transform.position;

        float targetX = !on ? left - 2f
            : gm.State == GameState.GameOver ? p.x
            : gm.ChaseHits > 0 ? p.x - closeDistance
            : p.x - farDistance;
        if (!on && alpha <= 0.01f) { if (bees[0].enabled) Hide(); center = new Vector3(left - 2f, p.y, 0f); return; }

        float dt = Time.deltaTime;
        if (alpha <= 0.01f && on) center = new Vector3(left - 1f, p.y + 0.3f, 0f); // fly in from the left edge
        alpha = Mathf.MoveTowards(alpha, on ? 1f : 0f, dt * 1.5f);
        center.x = Mathf.Lerp(center.x, targetX, 1f - Mathf.Exp(-followSpeed * dt));
        center.y = Mathf.Lerp(center.y, p.y + 0.2f, 1f - Mathf.Exp(-3f * dt));

        float t = Time.time;
        int frame = frames != null && frames.Length > 0 ? (int)(t * 24f) % frames.Length : 0;
        for (int i = 0; i < bees.Length; i++)
        {
            var b = bees[i];
            if (!b) continue;
            b.enabled = true;
            if (frames != null && frames.Length > 0) b.sprite = frames[(frame + i) % frames.Length];
            b.flipX = flip;
            var o = offsets[i];
            float wob = Mathf.Sin(t * 5f + phases[i]);
            b.transform.position = center + new Vector3(o.x + Mathf.Cos(t * 3.3f + phases[i]) * 0.18f, o.y + wob * 0.15f, 0f);
            var c = b.color; c.a = alpha; b.color = c;
        }

        if (on && gm.State == GameState.Playing && t > nextBuzz)
        {
            Sfx.Play(Sfx.Id.Buzz);
            nextBuzz = t + (gm.ChaseHits > 0 ? 0.9f : 1.8f);
        }
    }
}
