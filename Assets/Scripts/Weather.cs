using UnityEngine;

public enum WeatherKind { Clear, Rain, Storm, Fog, Wind, Heat }

/// <summary>
/// Weather that changes during a run: clear, rain, thunderstorm (rain + lightning) or fog.
/// Purely visual; each world allows only the weather that fits it (no rain in winter or the desert).
/// </summary>
public class Weather : MonoBehaviour
{
    public SpriteRenderer[] drops;
    public SpriteRenderer[] fogBlobs;
    public SpriteRenderer tint;
    public SpriteRenderer flash;
    [Tooltip("Meters between weather changes.")]
    public float segment = 380f;
    public float fadeSpeed = 0.45f;

    public WeatherKind Current { get; private set; }
    float rain, storm, fog;         // 0..1 intensities
    float nextChange, nextBolt, flashA, thunderAt = -1f;
    Vector2[] dropVel;
    GameState lastState;

    static readonly string[] Names = { "Ochiq havo", "Yomg'ir", "Momaqaldiroq", "Tuman", "Shamol", "Jazirama" };
    [Tooltip("Autumn wind: speed multiplier for a headwind / tailwind.")]
    public float headwind = 0.8f, tailwind = 1.25f;
    float wind, heat, windDir = 1f;

    void Awake()
    {
        dropVel = new Vector2[drops.Length];
        for (int i = 0; i < drops.Length; i++) dropVel[i] = new Vector2(-4f, -Random.Range(16f, 22f));
        Apply();
    }

    static WeatherKind[] Allowed(int world)
    {
        switch (world)
        {
            case 0: return new[] { WeatherKind.Clear, WeatherKind.Clear, WeatherKind.Fog };                         // winter: snow already falls
            case 2: return new[] { WeatherKind.Clear, WeatherKind.Heat, WeatherKind.Heat, WeatherKind.Rain, WeatherKind.Storm }; // summer: heat waves
            case 3: return new[] { WeatherKind.Clear, WeatherKind.Rain, WeatherKind.Rain, WeatherKind.Storm, WeatherKind.Wind, WeatherKind.Wind }; // autumn: wind and rain
            case 4: case 7: return new[] { WeatherKind.Clear, WeatherKind.Clear, WeatherKind.Fog };                 // desert, volcano: dust / ash haze
            default: return new[] { WeatherKind.Clear, WeatherKind.Clear, WeatherKind.Rain, WeatherKind.Rain, WeatherKind.Storm, WeatherKind.Fog };
        }
    }

    Color FogColor(int world) => world == 4 ? new Color(0.96f, 0.86f, 0.62f) : world == 7 ? new Color(0.45f, 0.38f, 0.38f)
        : world == 6 ? new Color(0.6f, 0.65f, 0.85f) : Color.white;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        var st = gm.State;

        // A new run always starts clear; the first change comes after one segment.
        if (st == GameState.Playing && lastState != GameState.Playing && lastState != GameState.Paused && lastState != GameState.Revive)
        {
            Current = WeatherKind.Clear;
            nextChange = segment * Random.Range(0.6f, 1.1f);
        }
        if (st == GameState.Menu) Current = WeatherKind.Clear;
        lastState = st;

        if (st == GameState.Playing && gm.Distance > nextChange)
        {
            var options = Allowed(gm.WorldIndex);
            var next = options[Random.Range(0, options.Length)];
            nextChange = gm.Distance + segment * Random.Range(0.8f, 1.3f);
            if (next != Current || next == WeatherKind.Wind)
            {
                Current = next;
                if (next == WeatherKind.Wind) windDir = Random.value < 0.5f ? -1f : 1f;
                string label = next == WeatherKind.Wind ? (windDir > 0f ? "Orqa shamol! Tezlashasiz" : "Qarshi shamol! Sekinlashasiz") : Names[(int)next];
                if (gm.ui) gm.ui.ShowToast(Loc.T(label));
                nextBolt = Time.time + 1.5f;
            }
        }

        float dt = Time.deltaTime;
        rain = Mathf.MoveTowards(rain, Current == WeatherKind.Rain || Current == WeatherKind.Storm ? 1f : 0f, dt * fadeSpeed);
        storm = Mathf.MoveTowards(storm, Current == WeatherKind.Storm ? 1f : 0f, dt * fadeSpeed);
        fog = Mathf.MoveTowards(fog, Current == WeatherKind.Fog ? 1f : 0f, dt * fadeSpeed);
        wind = Mathf.MoveTowards(wind, Current == WeatherKind.Wind ? 1f : 0f, dt * fadeSpeed);
        heat = Mathf.MoveTowards(heat, Current == WeatherKind.Heat ? 1f : 0f, dt * fadeSpeed);
        if (st == GameState.Playing) gm.WindFactor = Mathf.Lerp(1f, windDir > 0f ? tailwind : headwind, wind);
        if (gm.world && gm.world.particles) gm.world.particles.windFactor = Mathf.Lerp(0.35f, 2.2f, wind);

        // Lightning: a double flash, thunder a moment later.
        if (Current == WeatherKind.Storm && storm > 0.8f && st == GameState.Playing && Time.time > nextBolt)
        {
            flashA = 0.75f;
            thunderAt = Time.time + Random.Range(0.25f, 0.7f);
            nextBolt = Time.time + Random.Range(4f, 9f);
        }
        if (thunderAt > 0f && Time.time > thunderAt) { Sfx.Play(Sfx.Id.Thunder); thunderAt = -1f; }
        flashA = Mathf.Max(0f, flashA - dt * 2.2f);

        MoveDrops(gm, dt);
        MoveFog(gm, dt);
        Apply();
    }

    void MoveDrops(GameManager gm, float dt)
    {
        if (rain <= 0f && wind <= 0f) return;
        var cam = Camera.main;
        bool gust = wind > rain;
        float hx = cam.orthographicSize * cam.aspect + 1f, hy = cam.orthographicSize + 1f;
        for (int i = 0; i < drops.Length; i++)
        {
            var tr = drops[i].transform;
            var p = tr.position;
            // Rain falls; wind streaks fly flat across the screen.
            var v = gust ? new Vector2(-22f - gm.Speed, dropVel[i].y * 0.08f) : dropVel[i] - new Vector2(gm.Speed * 0.6f, 0f);
            p += (Vector3)v * dt;
            tr.localRotation = Quaternion.Euler(0f, 0f, gust ? 92f : -11f);
            if (p.y < -hy + 1.5f) { p.y = gust ? Random.Range(-hy + 2f, hy) : hy; p.x = Random.Range(-hx, hx + 4f); }
            if (p.x < -hx) p.x += 2f * hx + 4f;
            tr.position = p;
        }
    }

    void MoveFog(GameManager gm, float dt)
    {
        if (fog <= 0f) return;
        var cam = Camera.main;
        float hx = cam.orthographicSize * cam.aspect + 6f;
        foreach (var b in fogBlobs)
        {
            var p = b.transform.position;
            p.x -= (gm.Speed * 0.5f + 0.4f) * dt;
            if (p.x < -hx) p.x += 2f * hx;
            b.transform.position = p;
        }
    }

    void Apply()
    {
        var gm = GameManager.Instance;
        int world = gm != null ? gm.WorldIndex : 0;

        foreach (var d in drops)
        {
            d.enabled = rain > 0.001f || wind > 0.001f;
            d.color = new Color(0.8f, 0.88f, 1f, Mathf.Max(0.5f * rain, 0.3f * wind));
        }
        var fc = FogColor(world);
        foreach (var b in fogBlobs)
        {
            b.enabled = fog > 0.001f;
            fc.a = 0.38f * fog;
            b.color = fc;
        }
        if (tint)
        {
            float a = Mathf.Max(Mathf.Max(rain * 0.18f + storm * 0.17f, fog * 0.12f), heat * 0.16f);
            var c = heat > Mathf.Max(rain, fog) ? new Color(1f, 0.55f, 0.15f) : Color.Lerp(new Color(0.15f, 0.2f, 0.32f), FogColor(world), fog > rain ? 0.7f : 0f);
            c.a = a;
            tint.color = c;
            tint.enabled = a > 0.001f;
        }
        if (flash)
        {
            flash.color = new Color(1f, 1f, 1f, flashA);
            flash.enabled = flashA > 0.001f;
        }
    }
}
