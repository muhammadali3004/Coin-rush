using UnityEngine;

[System.Serializable]
public class PropSet
{
    public Sprite[] sprites;
}

[System.Serializable]
public class SceneSlot
{
    public SpriteRenderer[] tiles;
}

/// <summary>
/// Dresses the scene for a world: backdrop picture (cross-fades when changed), sky colour, ground tiles,
/// mid-ground props (trees, bushes, cacti), stars, clouds and falling particles.
/// </summary>
public class WorldVisuals : MonoBehaviour
{
    public Camera cam;
    public float blendTime = 1.2f;

    [Header("Backdrop pictures")]
    public Sprite[] backdrops;
    public SpriteRenderer[] backA; // current world
    public SpriteRenderer[] backB; // next world, fades in on top

    [Header("Layered scenery (parallax)")]
    public Sprite[] scenery;
    [Tooltip("Back to front; each slot scrolls a little faster.")]
    public SceneSlot[] slots;
    [Tooltip("Flattened scenery per world, for the world picker cards.")]
    public Texture2D[] cardPictures;

    [Header("Ground")]
    public Sprite[] groundTops;
    public Sprite[] groundFills;
    public SpriteRenderer groundTop;
    public SpriteRenderer groundFill;

    [Header("Props")]
    public PropSet[] propSets;
    public SpriteRenderer[] props;

    [Header("Sky")]
    public SpriteRenderer[] stars;
    public SpriteRenderer[] clouds;
    public Drift particles;

    [Header("Day and night")]
    [Tooltip("Full-screen dark tint in front of the scenery, behind the player and items.")]
    public SpriteRenderer nightOverlay;
    public Color nightColor = new Color(0.03f, 0.05f, 0.2f, 0.55f);
    [Tooltip("Meters for one day + night.")]
    public float dayLength = 1600f;
    float night;

    /// <summary>0 = day, 1 = deep night.</summary>
    public float Night => night;

    ZoneDef from, to;
    float t = 1f;

    public Color ObstacleColor => to != null ? to.obstacle : Color.white;
    public int Current { get; private set; } = -1;

    public void SetZone(int index, bool instant)
    {
        var next = GameData.Zone(index);
        if (index == Current && to != null) return;
        Current = index;
        bool layered = DressScenery(next);

        // The old single picture is only used by worlds without layered scenery.
        SetBack(backA, Pic(next), next.tint, layered ? 0f : 1f);
        SetBack(backB, Pic(next), next.tint, 0f);

        from = instant || to == null ? next : to;
        to = next;
        t = instant ? 1f : 0f;

        // Ground, props and particles switch at once; the sky and picture blend.
        int ti = Mathf.Clamp(next.terrain, 0, groundTops.Length - 1);
        if (groundTop) { groundTop.sprite = groundTops[ti]; groundTop.color = next.groundTint; }
        if (groundFill) { groundFill.sprite = groundFills[ti]; groundFill.color = next.groundTint; }
        DressProps(index, next);
        if (particles) particles.SetColor(next.particles);

        Apply(instant ? 1f : 0f);
    }

    void Update()
    {
        UpdateNight();
        if (t >= 1f || to == null) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / blendTime);
        Apply(Mathf.SmoothStep(0f, 1f, t));
    }

    void Apply(float k)
    {
        if (cam) cam.backgroundColor = Color.Lerp(from.sky, to.sky, k);
        Paint(stars, Color.Lerp(from.stars, to.stars, k));
        Paint(clouds, Color.Lerp(from.clouds, to.clouds, k));
    }

    // Night falls during long runs: day 0-50 %, dusk, night 60-90 %, dawn.
    void UpdateNight()
    {
        var gm = GameManager.Instance;
        float target = 0f;
        if (gm != null && gm.State != GameState.Menu && dayLength > 0f)
        {
            float ph = (gm.Distance % dayLength) / dayLength;
            target = Mathf.Clamp01(Mathf.Min((ph - 0.45f) / 0.15f, (1f - ph) / 0.1f));
        }
        float prev = night;
        night = Mathf.MoveTowards(night, target, Time.unscaledDeltaTime * (gm != null && gm.State == GameState.Menu ? 3f : 0.5f));
        if (Mathf.Approximately(prev, night) && (to == null || t >= 1f)) return;
        if (nightOverlay)
        {
            var c = nightColor;
            c.a *= night;
            nightOverlay.color = c;
            nightOverlay.enabled = night > 0.001f;
        }
        if (to != null && t >= 1f)
        {
            Paint(stars, Color.Lerp(to.stars, Color.white, night * 0.9f));
            if (cam) cam.backgroundColor = Color.Lerp(to.sky, new Color(0.08f, 0.1f, 0.25f), night * 0.8f);
        }
    }

    bool DressScenery(ZoneDef z)
    {
        if (slots == null || scenery == null) return false;
        bool layered = z.scenery != null && z.scenery.Length > 0;
        for (int i = 0; i < slots.Length; i++)
        {
            bool on = layered && i < z.scenery.Length;
            foreach (var r in slots[i].tiles)
            {
                if (!r) continue;
                r.enabled = on;
                if (!on) continue;
                r.sprite = scenery[Mathf.Clamp(z.scenery[i].sprite, 0, scenery.Length - 1)];
                r.color = z.scenery[i].tint;
            }
        }
        return layered;
    }

    void DressProps(int worldIndex, ZoneDef z)
    {
        if (props == null) return;
        bool has = propSets != null && z.props >= 0 && z.props < propSets.Length && propSets[z.props].sprites.Length > 0;
        var rng = new System.Random(worldIndex * 7919 + 13);
        for (int i = 0; i < props.Length; i++)
        {
            var r = props[i];
            if (!r) continue;
            r.enabled = has;
            if (!has) continue;
            var set = propSets[z.props].sprites;
            r.sprite = set[rng.Next(set.Length)];
            float s = 0.75f + (float)rng.NextDouble() * 0.45f;
            r.transform.localScale = new Vector3(rng.Next(2) == 0 ? s : -s, s, 1f);
            r.color = Color.Lerp(Color.white, z.tint, 0.5f);
        }
    }

    Sprite Pic(ZoneDef z) => backdrops != null && backdrops.Length > 0 ? backdrops[Mathf.Clamp(z.backdrop, 0, backdrops.Length - 1)] : null;

    static void SetBack(SpriteRenderer[] list, Sprite s, Color tint, float alpha)
    {
        if (list == null) return;
        tint.a = alpha;
        foreach (var r in list) if (r) { r.sprite = s; r.color = tint; }
    }

    static void Paint(SpriteRenderer[] list, Color c)
    {
        if (list == null) return;
        foreach (var r in list) if (r) r.color = c;
    }
}
