using System.Collections.Generic;
using UnityEngine;

/// <summary>Spawns patterns of obstacles, enemies and pickups, scrolls them, pools them and resolves collisions.</summary>
public class Spawner : MonoBehaviour
{
    public enum Kind { Coin, Gem, Heart, Magnet, Shield, Double, Rocket, Boots, Sky, Chase, Ice, Platform, Obstacle, Saw, Slime, Bee, Icicle, Tumble }

    [Header("Sprites")]
    public Sprite circleSprite;
    public Sprite roundedSprite;
    public Sprite triangleSprite;
    public Sprite diamondSprite;
    public Sprite heartSprite;
    public Sprite magnetSprite;
    [Tooltip("Beehive: starts the bee chase.")]
    public Sprite chaseSprite;
    public Sprite shieldSprite;
    public Sprite doubleSprite;
    public Sprite rocketSprite;
    public Sprite bootsSprite;
    public Sprite skySprite;

    [Header("Kenney art (optional, replaces the shapes)")]
    public Sprite coinSprite;
    public Sprite gemSprite;
    public Sprite heartArt;
    public Sprite crateSprite;
    public Sprite plankSprite;
    public Sprite wallSprite;
    public Sprite spikeSprite;
    public Sprite[] sawFrames;
    public Sprite[] slimeFrames;
    public Sprite[] beeFrames;
    [Tooltip("True when the bee art looks to the right; enemies fly left, so it gets mirrored.")]
    public bool beeArtFacesRight;
    [Tooltip("Soft dark ellipse under obstacles and enemies.")]
    public Sprite shadowSprite;
    [Header("Season hazards")]
    [Tooltip("Winter: hangs high, falls when the player comes near and sticks in the ground.")]
    public Sprite icicleSprite;
    [Tooltip("Summer: dry bush rolling and bouncing towards the player.")]
    public Sprite tumbleSprite;
    public Sprite cactusSprite;
    public Color iceColor = new Color(0.62f, 0.9f, 1f, 1f);
    public float crateSize = 0.8f;

    [Header("Look")]
    public WorldVisuals world;
    public Color coinColor = new Color(1f, 0.82f, 0.12f);
    public Color gemColor = new Color(0.3f, 0.9f, 1f);
    public Color heartColor = new Color(1f, 0.25f, 0.35f);
    public Color magnetColor = new Color(0.9f, 0.2f, 0.25f);
    public Color shieldColor = Color.white;

    [Header("Layout")]
    public float groundY = -3f;
    public float coinSize = 0.5f;
    [Tooltip("Gap between patterns, in seconds of travel at the current speed.")]
    public float minGapTime = 0.85f;
    public float maxGapTime = 1.45f;
    [Range(0f, 1f)] public float gemChance = 0.12f;
    [Range(0f, 1f)] public float heartChance = 0.12f;
    [Range(0f, 1f)] public float powerChance = 0.22f;
    public float heartMinSpacing = 350f;
    public float powerMinSpacing = 260f;
    public float magnetRadius = 6f;
    public float rocketHeight = 0.9f;

    class Item
    {
        public Kind kind;
        public Transform tr;
        public SpriteRenderer sr;
        public Vector2 hitOffset, hitSize;
        public float phase, size;
        // moving enemies
        public Sprite[] frames;
        public float vx, baseY, amp;
        // falling icicle
        public float vy;
        public SpriteRenderer shadow;
        public bool falling, landed;
    }

    readonly List<Item> active = new List<Item>();
    readonly Stack<Item> pool = new Stack<Item>();
    float untilNext;
    float spawnX, despawnX;
    float lastHeartDistance = -999f, lastPowerDistance = -999f;
    bool wasRocket;
    // sky run
    float skyEdge, skyTop;
    // bee chase: one beehive is guaranteed in every run, the rest are random
    float chaseAt;
    bool chaseSpawned;
    bool skyDone;

    void Awake()
    {
        if (Burst.DotSprite == null) Burst.DotSprite = circleSprite;
    }

    public void Clear()
    {
        for (int i = active.Count - 1; i >= 0; i--) Release(i);
        untilNext = 6f;
        lastHeartDistance = lastPowerDistance = -999f;
        wasRocket = false;
        skyDone = false;
        chaseAt = Random.Range(250f, 420f);
        chaseSpawned = false;
    }

    /// <summary>Removes obstacles and enemies (rocket start, revive).</summary>
    public void ClearObstacles()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (IsDanger(active[i].kind)) Release(i);
    }

    static bool IsDanger(Kind k) => k >= Kind.Obstacle;

    void UpdateBounds()
    {
        var cam = Camera.main;
        float half = cam.orthographicSize * cam.aspect;
        spawnX = half + 3f;
        despawnX = -half - 4f;
    }

    void Update()
    {
        Animate();
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        UpdateBounds();
        float dt = Time.deltaTime;
        float dx = gm.Speed * dt;
        var pc = gm.player;
        Rect player = pc.Hitbox;
        Vector3 playerCenter = player.center;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            var it = active[i];
            var pos = it.tr.position;
            pos.x -= dx + it.vx * dt;
            if (it.amp > 0f) pos.y = it.baseY + Mathf.Sin(Time.time * 4f + it.phase) * it.amp;
            if (it.kind == Kind.Tumble) pos.y = it.baseY + Mathf.Abs(Mathf.Sin(Time.time * 4.2f + it.phase)) * 1.05f;
            if (it.kind == Kind.Icicle && !it.landed)
            {
                if (!it.falling && pos.x - playerCenter.x < gm.Speed * 0.62f + 0.8f) it.falling = true;
                if (it.falling)
                {
                    it.vy -= 32f * dt;
                    pos.y += it.vy * dt;
                    float stuck = groundY - 0.18f + it.size * 0.5f; // the tip goes into the snow
                    if (pos.y <= stuck)
                    {
                        pos.y = stuck;
                        it.falling = false;
                        it.landed = true;
                        Burst.Spawn(new Vector3(pos.x, groundY, 0f), iceColor, 10, 3f, 0.12f, 0.3f);
                        Sfx.Play(Sfx.Id.Slide);
                    }
                }
            }

            if (gm.MagnetActive && (it.kind == Kind.Coin || it.kind == Kind.Gem))
            {
                var to = playerCenter - pos;
                to.z = 0f;
                if (to.sqrMagnitude < magnetRadius * magnetRadius)
                    pos += to.normalized * Mathf.Min(to.magnitude, 22f * dt);
            }
            it.tr.position = pos;

            if (pos.x < despawnX) { Release(i); continue; }

            var r = new Rect((Vector2)pos + it.hitOffset - it.hitSize * 0.5f, it.hitSize);
            if (!r.Overlaps(player)) continue;

            switch (it.kind)
            {
                case Kind.Coin:
                    Collected(i, pos, coinColor);
                    gm.CollectCoins(1, false);
                    break;
                case Kind.Gem:
                    Collected(i, pos, gemColor);
                    gm.CollectCoins(5, true);
                    break;
                case Kind.Heart:
                    Collected(i, pos, heartColor);
                    gm.CollectHeart();
                    break;
                case Kind.Magnet: Collected(i, pos, magnetColor); gm.ActivatePower(Power.Magnet); break;
                case Kind.Shield: Collected(i, pos, new Color(0.55f, 0.85f, 1f)); gm.ActivatePower(Power.Shield); break;
                case Kind.Double: Collected(i, pos, coinColor); gm.ActivatePower(Power.Double); break;
                case Kind.Rocket: Collected(i, pos, new Color(1f, 0.5f, 0.2f)); gm.ActivatePower(Power.Rocket); return; // list changed
                case Kind.Boots: Collected(i, pos, new Color(0.5f, 1f, 0.5f)); gm.ActivatePower(Power.Boots); break;
                case Kind.Sky: Collected(i, pos, new Color(1f, 0.9f, 0.5f)); gm.ActivatePower(Power.Sky); return; // list changed
                case Kind.Chase: Collected(i, pos, new Color(1f, 0.75f, 0.2f)); gm.ActivatePower(Power.Chase); break;
                case Kind.Platform: break;
                case Kind.Ice: break;

                case Kind.Slime:
                    // Stomp: landing on top of a slime squashes it and bounces the player.
                    if (pc.IsFalling && player.yMin > pos.y - 0.05f)
                    {
                        Burst.Spawn(pos, new Color(0.6f, 0.9f, 0.4f), 12, 4f, 0.2f);
                        Release(i);
                        pc.Bounce();
                        gm.StompEnemy(pos);
                        break;
                    }
                    gm.OnObstacleHit();
                    if (gm.State != GameState.Playing) return;
                    break;

                default: // obstacles, saw, bee
                    gm.OnObstacleHit();
                    if (gm.State != GameState.Playing) return;
                    break;
            }
        }

        // Sky run: floating platforms with gaps; no ground obstacles.
        if (gm.SkyActive)
        {
            wasRocket = true;
            skyEdge -= dx;
            if (!skyDone && skyEdge < spawnX + 2f) SpawnSkyPlatform(gm);
            return;
        }

        // Rocket: a stream of coins in the sky, no obstacles.
        if (gm.RocketActive)
        {
            wasRocket = true;
            untilNext -= dx;
            if (untilNext <= 0f)
            {
                float y = rocketHeight + Mathf.Sin(gm.Distance * 0.15f) * 0.7f;
                if (Random.value < 0.08f) Pickup(Kind.Gem, spawnX, y);
                else Pickup(Kind.Coin, spawnX, y);
                untilNext = 0.55f;
            }
            return;
        }
        if (wasRocket)
        {
            wasRocket = false;
            untilNext = gm.Speed * 1.6f; // time to land
        }

        untilNext -= dx;
        if (untilNext <= 0f)
        {
            float width = SpawnPattern(gm);
            float tighten = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01(gm.ZoneIndex / 4f));
            untilNext = width + gm.Speed * Random.Range(minGapTime, maxGapTime) * tighten;
        }
    }

    // ---------- sky run ----------
    /// <summary>Clears the ground obstacles and lays a long first platform above the player.</summary>
    public void StartSky()
    {
        UpdateBounds();
        ClearObstacles();
        var gm = GameManager.Instance;
        float px = gm.player.transform.position.x;
        skyTop = 0.6f;
        float start = px - 2f, len = 14f;
        Platform(start, len, skyTop);
        CoinLine(start + 5f, skyTop + 0.6f, 8, 1f);
        skyEdge = start + len;
        skyDone = false;
    }

    void SpawnSkyPlatform(GameManager gm)
    {
        float gap = Mathf.Max(1.4f, gm.Speed * Random.Range(0.18f, 0.32f));
        float top = Mathf.Clamp(skyTop + Random.Range(-0.5f, 0.5f), 0.2f, 1.4f);
        float start = skyEdge + gap;
        float reach = (start - gm.player.transform.position.x) / Mathf.Max(1f, gm.Speed);
        float left = gm.PowerLeft(Power.Sky);

        float len;
        if (reach + 3f > left)
        {
            // Last platform: long enough to outlast the timer, then the player may drop to the ground.
            len = Mathf.Ceil(gm.Speed * Mathf.Max(0f, left - reach) + 5f);
            skyDone = true;
        }
        else len = Random.Range(3, 8);

        CoinArc(skyEdge + gap * 0.5f, Mathf.Max(top, skyTop) + 1.3f, 3);
        Platform(start, len, top);
        if (!skyDone && len >= 5 && gm.Distance > 100f && Random.value < 0.4f)
        {
            float bx = start + len * 0.6f;
            Block(bx, top, crateSize, crateSize);
            CoinArc(bx, top + crateSize + 0.9f, 3);
        }
        else CoinLine(start + 0.5f, top + 0.6f, Mathf.Max(1, (int)len - 1), 1f);

        skyEdge = start + len;
        skyTop = top;
    }

    /// <summary>A floating strip of the world's ground tiles; its top is walkable.</summary>
    void Platform(float startX, float length, float top)
    {
        bool art = world && world.groundTop && world.groundTop.sprite;
        var it = Get(Kind.Platform, art ? world.groundTop.sprite : roundedSprite, art ? world.groundTop.color : new Color(0.45f, 0.75f, 0.35f), 2);
        it.sr.drawMode = art ? SpriteDrawMode.Tiled : SpriteDrawMode.Sliced;
        it.sr.size = new Vector2(length, 1f);
        it.tr.localScale = Vector3.one;
        it.tr.position = new Vector3(startX + length * 0.5f, top - 0.5f, 0f);
        it.size = length;
        it.baseY = top;
        it.hitSize = Vector2.zero;
    }

    /// <summary>Winter ice on the ground under x: the player slides faster over it.</summary>
    public bool IceAt(float x)
    {
        foreach (var it in active)
            if (it.kind == Kind.Ice && Mathf.Abs(x - it.tr.position.x) < it.size * 0.5f) return true;
        return false;
    }

    /// <summary>Height the player stands on at x: the highest platform top not above the feet, else the ground.</summary>
    public float FloorTop(float x, float feet, float ground)
    {
        float best = ground;
        foreach (var it in active)
        {
            if (it.kind != Kind.Platform) continue;
            if (Mathf.Abs(x - it.tr.position.x) > it.size * 0.5f + 0.2f) continue;
            if (it.baseY <= feet + 0.06f && it.baseY > best) best = it.baseY;
        }
        return best;
    }

    void Collected(int i, Vector3 pos, Color color)
    {
        SpawnPop(pos, active[i].sr.sprite, active[i].sr.color);
        Burst.Spawn(pos, color, active[i].kind == Kind.Coin ? 4 : 10, 3f, 0.12f, 0.35f);
        Release(i);
    }

    // ---------- patterns ----------
    float SpawnPattern(GameManager gm)
    {
        float x = spawnX;
        float g = groundY;
        int zone = gm.ZoneIndex;

        var options = new List<int> { 0, 1, 2, 3, 4, 10 };
        // Season hazards: ice and icicles in winter, tumbleweed and cacti in summer.
        if (gm.WorldIndex == 0) { options.Add(20); options.Add(20); options.Add(21); if (zone >= 1) options.Add(21); }
        if (gm.WorldIndex == 2) { options.Add(22); options.Add(22); options.Add(23); options.Add(23); }
        if (zone >= 1) { options.Add(5); options.Add(6); options.Add(6); options.Add(11); options.Add(12); }
        if (zone >= 2) { options.Add(7); options.Add(9); options.Add(13); }
        if (zone >= 3) { options.Add(8); options.Add(8); options.Add(11); options.Add(12); }

        float w;
        switch (options[Random.Range(0, options.Count)])
        {
            case 0: // low block + arc
            {
                float h = crateSize;
                Block(x, g, crateSize, h);
                CoinArc(x, g + h + 0.9f, 5);
                w = crateSize;
                break;
            }
            case 1: // wide block
                Block(x, g, crateSize * 3f, crateSize);
                CoinArc(x, g + 1.9f, 5);
                w = crateSize * 3f;
                break;
            case 2: // spikes
            {
                int n = Random.Range(3, 6);
                Spikes(x, g, n);
                CoinArc(x, g + 1.7f, n + 1);
                w = n * 0.6f;
                break;
            }
            case 3: // floating bar: walk under or jump over
                Block(x, g + 1.4f, crateSize * 2f, crateSize, true);
                CoinLine(x - 0.8f, g + 0.5f, 3, 0.8f);
                w = 1.6f;
                break;
            case 4: // coin wave
                CoinWave(x, g, 8);
                w = 7f;
                break;
            case 5: // tall block
            {
                float h = crateSize * 2f;
                Block(x, g, crateSize, h);
                CoinArc(x, g + h + 0.8f, 3);
                w = 0.8f;
                break;
            }
            case 6: // ceiling: slide under
            {
                float cw = Random.Range(2f, 3.2f);
                Ceiling(x, g, cw);
                int n = Mathf.Max(2, Mathf.FloorToInt(cw / 0.6f));
                CoinLine(x - cw * 0.5f + 0.3f, g + 0.3f, n, 0.6f);
                w = cw;
                break;
            }
            case 7: // two blocks in a row
            {
                float gap = gm.Speed * 0.55f;
                Block(x, g, crateSize, crateSize);
                Block(x + gap, g, crateSize, crateSize);
                CoinArc(x, g + 1.9f, 3);
                CoinArc(x + gap, g + 1.9f, 3);
                w = gap + 0.9f;
                break;
            }
            case 8: // jump then slide
            {
                float gap = gm.Speed * 0.8f;
                Block(x, g, crateSize, crateSize);
                Ceiling(x + gap, g, 2.2f);
                CoinLine(x + gap - 0.8f, g + 0.3f, 3, 0.6f);
                w = gap + 2.2f;
                break;
            }
            case 10: // slime walking at you: jump over or stomp it
                Slime(x, g);
                CoinArc(x + 1f, g + 2.2f, 4);
                w = 2f;
                break;
            case 11: // rolling saw
                Saw(x, g);
                CoinArc(x + 1.2f, g + 2f, 3);
                w = 2.5f;
                break;
            case 12: // bee: slide under or jump over
                Bee(x, g);
                CoinLine(x - 0.6f, g + 0.3f, 3, 0.6f);
                w = 1.5f;
                break;
            case 13: // slime then bee
            {
                float gap = gm.Speed * 0.85f;
                Slime(x, g);
                Bee(x + gap, g);
                w = gap + 1f;
                break;
            }
            case 20: // ice road: faster for a moment
            {
                float len = Random.Range(5f, 8f);
                Ice(x - 0.5f, len);
                CoinLine(x, g + 0.6f, Mathf.FloorToInt(len / 0.9f), 0.9f);
                w = len;
                break;
            }
            case 21: // icicles drop in front of you: jump the ones that stick
            {
                int n = Random.Range(1, 3);
                float gap = gm.Speed * 0.5f;
                for (int i = 0; i < n; i++) Icicle(x + i * gap, g);
                CoinArc(x + 0.3f, g + 2.1f, 3);
                w = (n - 1) * gap + 1f;
                break;
            }
            case 22: // tumbleweed bouncing at you
                Tumble(x, g);
                CoinLine(x - 0.6f, g + 0.4f, 3, 0.6f);
                w = 2f;
                break;
            case 23: // cactus
            {
                Cactus(x, g);
                CoinArc(x, g + 2f, 4);
                w = 1f;
                break;
            }
            default: // spikes with a gem high up
                Spikes(x, g, 4);
                Pickup(Kind.Gem, x, g + 2.6f);
                w = 2.4f;
                break;
        }

        // Rare specials in the gap after the pattern, at jump height.
        float sx = x + w * 0.5f + gm.Speed * 0.5f;
        if (gm.Lives < gm.maxLives && gm.Distance - lastHeartDistance > heartMinSpacing && Random.value < heartChance)
        {
            Pickup(Kind.Heart, sx, g + 1.8f);
            lastHeartDistance = gm.Distance;
        }
        else if (!chaseSpawned && gm.Distance > chaseAt && !gm.RocketActive && !gm.SkyActive)
        {
            Pickup(Kind.Chase, sx, g + 1.8f);
            chaseSpawned = true;
            lastPowerDistance = gm.Distance;
        }
        else if (gm.Distance > 120f && gm.Distance - lastPowerDistance > powerMinSpacing && Random.value < powerChance)
        {
            Kind k = RandomPower(gm);
            if (k != Kind.Coin)
            {
                Pickup(k, sx, g + 1.8f);
                lastPowerDistance = gm.Distance;
            }
        }
        return w;
    }

    static Kind RandomPower(GameManager gm)
    {
        var list = new List<Kind>();
        if (!gm.MagnetActive) { list.Add(Kind.Magnet); list.Add(Kind.Magnet); }
        if (!gm.ShieldActive) { list.Add(Kind.Shield); list.Add(Kind.Shield); }
        if (!gm.DoubleActive) { list.Add(Kind.Double); list.Add(Kind.Double); }
        if (!gm.BootsActive) list.Add(Kind.Boots);
        if (gm.Distance > 300f && !gm.IsActive(Power.Chase)) list.Add(Kind.Rocket);
        bool chase = gm.IsActive(Power.Chase);
        if (gm.Distance > 200f && !gm.RocketActive && !chase) { list.Add(Kind.Sky); list.Add(Kind.Sky); }
        if (gm.Distance > 150f && !gm.RocketActive && !gm.SkyActive && !chase) { list.Add(Kind.Chase); list.Add(Kind.Chase); }
        return list.Count == 0 ? Kind.Coin : list[Random.Range(0, list.Count)];
    }

    Color ObstacleTint => world ? world.ObstacleColor : Color.white;
    /// <summary>Real wood art keeps most of its own colour, with just a hint of the world's tint.</summary>
    Color ArtTint => Color.Lerp(ObstacleTint, Color.white, 0.7f);

    /// <summary>A stack of wooden crates (sizes snap to whole crates), or a rounded block without art.</summary>
    void Block(float x, float bottomY, float width, float height, bool planks = false)
    {
        var art = planks && plankSprite ? plankSprite : crateSprite;
        Item it;
        if (art)
        {
            width = Mathf.Max(1, Mathf.RoundToInt(width / crateSize)) * crateSize;
            height = Mathf.Max(1, Mathf.FloorToInt(height / crateSize + 0.25f)) * crateSize;
            it = Get(Kind.Obstacle, art, ArtTint, 5);
            it.sr.drawMode = SpriteDrawMode.Tiled;
        }
        else
        {
            it = Get(Kind.Obstacle, roundedSprite, ObstacleTint, 5);
            it.sr.drawMode = SpriteDrawMode.Sliced;
        }
        it.sr.size = new Vector2(width, height);
        it.tr.localScale = Vector3.one;
        it.tr.position = new Vector3(x, bottomY + height * 0.5f, 0f);
        it.hitSize = new Vector2(width * 0.9f, height * 0.95f);
    }

    /// <summary>A stone wall hanging from the sky: slide under it.</summary>
    void Ceiling(float x, float g, float width)
    {
        float bottom = g + 1.0f, top = g + 9f;
        Item it;
        if (wallSprite)
        {
            width = Mathf.Max(2, Mathf.RoundToInt(width / crateSize)) * crateSize;
            top = bottom + Mathf.CeilToInt((top - bottom) / crateSize) * crateSize;
            it = Get(Kind.Obstacle, wallSprite, ObstacleTint, 5);
            it.sr.drawMode = SpriteDrawMode.Tiled;
        }
        else
        {
            it = Get(Kind.Obstacle, roundedSprite, Color.Lerp(ObstacleTint, Color.black, 0.25f), 5);
            it.sr.drawMode = SpriteDrawMode.Sliced;
        }
        float h = top - bottom;
        it.sr.size = new Vector2(width, h);
        it.tr.localScale = Vector3.one;
        it.tr.position = new Vector3(x, bottom + h * 0.5f, 0f);
        it.hitSize = new Vector2(width * 0.92f, h);
    }

    void Spikes(float x, float g, int count)
    {
        var it = Get(Kind.Obstacle, spikeSprite ? spikeSprite : triangleSprite, spikeSprite ? ArtTint : ObstacleTint, 5);
        it.sr.drawMode = SpriteDrawMode.Tiled;
        it.sr.size = new Vector2(count * 0.6f, 0.6f);
        it.tr.localScale = Vector3.one;
        it.tr.position = new Vector3(x, g + 0.3f, 0f);
        it.hitSize = new Vector2(count * 0.6f * 0.85f, 0.4f);
        it.hitOffset = new Vector2(0f, -0.08f);
    }

    // ---------- season hazards ----------
    void Ice(float startX, float length)
    {
        var it = Get(Kind.Ice, roundedSprite, iceColor, 2);
        it.sr.drawMode = SpriteDrawMode.Sliced;
        it.sr.size = new Vector2(length, 0.32f);
        it.tr.localScale = Vector3.one;
        it.tr.position = new Vector3(startX + length * 0.5f, groundY + 0.02f, 0f);
        it.size = length;
        it.hitSize = Vector2.zero;
    }

    void Icicle(float x, float g)
    {
        var it = Get(Kind.Icicle, icicleSprite ? icicleSprite : triangleSprite, icicleSprite ? Color.white : iceColor, 5);
        it.size = 1.45f;
        it.tr.localScale = Vector3.one * it.size;
        it.tr.position = new Vector3(x, g + 4.4f, 0f);
        it.hitSize = new Vector2(0.42f, 1.15f);
    }

    void Tumble(float x, float g)
    {
        var it = Get(Kind.Tumble, tumbleSprite ? tumbleSprite : circleSprite, tumbleSprite ? Color.white : new Color(0.7f, 0.55f, 0.3f), 5);
        it.size = 1.05f;
        it.tr.localScale = Vector3.one * it.size;
        it.baseY = g + 0.5f;
        it.tr.position = new Vector3(x + 2f, it.baseY, 0f);
        it.vx = 3f;
        it.phase = Random.value * 3f;
        it.hitSize = new Vector2(0.72f, 0.72f);
    }

    void Cactus(float x, float g)
    {
        var it = Get(Kind.Obstacle, cactusSprite ? cactusSprite : roundedSprite, cactusSprite ? Color.white : new Color(0.3f, 0.65f, 0.3f), 5);
        it.sr.drawMode = SpriteDrawMode.Simple;
        float h = 1.35f;
        float s = cactusSprite ? h / cactusSprite.bounds.size.y : 1f;
        it.tr.localScale = new Vector3(s, s, 1f);
        it.tr.position = new Vector3(x, g + h * 0.5f - 0.05f, 0f);
        it.hitSize = new Vector2(0.5f, h * 0.85f);
    }

    // ---------- moving enemies ----------
    Item Enemy(Kind kind, Sprite[] frames, Sprite fallback, Color fallbackColor, float size)
    {
        bool art = frames != null && frames.Length > 0 && frames[0] != null;
        var it = Get(kind, art ? frames[0] : fallback, art ? Color.white : fallbackColor, 5);
        it.frames = art ? frames : null;
        it.size = size;
        it.tr.localScale = Vector3.one * size;
        return it;
    }

    /// <summary>A green slime walking towards the player. Jump over or land on it.</summary>
    void Slime(float x, float g)
    {
        var it = Enemy(Kind.Slime, slimeFrames, roundedSprite, new Color(0.45f, 0.8f, 0.3f), 0.85f);
        it.tr.position = new Vector3(x, g + 0.32f, 0f);
        it.vx = 1.5f;
        it.hitSize = new Vector2(0.62f, 0.5f);
        it.hitOffset = new Vector2(0f, -0.05f);
    }

    /// <summary>A spinning saw blade rolling fast along the ground.</summary>
    void Saw(float x, float g)
    {
        var it = Enemy(Kind.Saw, sawFrames, circleSprite, new Color(0.7f, 0.7f, 0.75f), 1.0f);
        it.tr.position = new Vector3(x + 3f, g + 0.42f, 0f);
        it.vx = 3.5f;
        it.hitSize = new Vector2(0.7f, 0.7f);
    }

    /// <summary>A bee hovering at head height: slide under it or jump over it.</summary>
    void Bee(float x, float g)
    {
        var it = Enemy(Kind.Bee, beeFrames, circleSprite, new Color(1f, 0.85f, 0.2f), 0.8f);
        it.sr.flipX = beeArtFacesRight;
        it.baseY = g + 1.22f;
        it.amp = 0.1f;
        it.tr.position = new Vector3(x, it.baseY, 0f);
        it.vx = 0.8f;
        it.hitSize = new Vector2(0.6f, 0.46f);
    }

    // ---------- coins and pickups ----------
    void CoinArc(float centerX, float baseY, int n, float spacing = 0.45f)
    {
        for (int i = 0; i < n; i++)
        {
            float t = n == 1 ? 0f : (i / (float)(n - 1)) * 2f - 1f;
            float x = centerX + t * (n - 1) * spacing * 0.5f;
            float y = baseY + 0.6f * (1f - t * t);
            if (i == n / 2 && Random.value < gemChance) Pickup(Kind.Gem, x, y);
            else Pickup(Kind.Coin, x, y);
        }
    }

    void CoinLine(float startX, float y, int n, float spacing)
    {
        for (int i = 0; i < n; i++) Pickup(Kind.Coin, startX + i * spacing, y);
    }

    void CoinWave(float startX, float g, int n)
    {
        for (int i = 0; i < n; i++)
            Pickup(Kind.Coin, startX + i * 0.9f, g + 0.6f + Mathf.Abs(Mathf.Sin(i * 0.8f)) * 1.6f);
    }

    void Pickup(Kind kind, float x, float y)
    {
        Sprite sprite; Color color; float size;
        switch (kind)
        {
            case Kind.Gem: sprite = gemSprite ? gemSprite : diamondSprite; color = gemSprite ? Color.white : gemColor; size = 0.6f; break;
            case Kind.Heart: sprite = heartArt ? heartArt : heartSprite; color = heartArt ? Color.white : heartColor; size = 0.7f; break;
            case Kind.Magnet: sprite = magnetSprite; color = magnetColor; size = 0.7f; break;
            case Kind.Shield: sprite = shieldSprite; color = shieldColor; size = 0.75f; break;
            case Kind.Double: sprite = doubleSprite ? doubleSprite : circleSprite; color = Color.white; size = 0.8f; break;
            case Kind.Rocket: sprite = rocketSprite ? rocketSprite : triangleSprite; color = new Color(1f, 0.42f, 0.3f); size = 0.85f; break;
            case Kind.Boots: sprite = bootsSprite ? bootsSprite : roundedSprite; color = Color.white; size = 0.75f; break;
            case Kind.Sky: sprite = skySprite ? skySprite : circleSprite; color = new Color(1f, 0.85f, 0.35f); size = 1.0f; break;
            case Kind.Chase: sprite = chaseSprite ? chaseSprite : circleSprite; color = Color.white; size = 0.95f; break;
            default: sprite = coinSprite ? coinSprite : circleSprite; color = coinSprite ? Color.white : coinColor; size = coinSize; break;
        }
        var it = Get(kind, sprite, color, 6);
        it.size = size;
        it.tr.position = new Vector3(x, y, 0f);
        it.tr.localScale = Vector3.one * size;
        it.hitSize = Vector2.one * (size + 0.1f);
        it.phase = x * 0.7f;
    }

    /// <summary>Grounds obstacles and enemies with a soft shadow that shrinks as they rise.</summary>
    void UpdateShadow(Item it)
    {
        bool wants = shadowSprite && it.kind >= Kind.Obstacle && it.tr.gameObject.activeSelf;
        if (!wants) { if (it.shadow) it.shadow.enabled = false; return; }
        if (!it.shadow)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(transform, false);
            it.shadow = go.AddComponent<SpriteRenderer>();
            it.shadow.sprite = shadowSprite;
            it.shadow.sortingOrder = 4;
        }
        var b = it.sr.bounds;
        float height = Mathf.Max(0f, b.min.y - groundY);
        if (height > 3.5f) { it.shadow.enabled = false; return; }  // walls hanging from the sky, icicles high up
        float fade = Mathf.Clamp01(1f - height / 3.5f);
        float w = Mathf.Min(b.size.x, 4f) * (0.85f + 0.35f * fade) + 0.35f;
        it.shadow.enabled = true;
        it.shadow.transform.position = new Vector3(b.center.x, groundY + 0.03f, 0f);
        it.shadow.transform.localScale = new Vector3(w, 0.32f * (0.6f + 0.4f * fade), 1f);
        it.shadow.color = new Color(0.05f, 0.03f, 0.1f, 0.5f * fade);
    }

    void Animate()
    {
        float t = Time.time;
        foreach (var s in active) UpdateShadow(s);
        bool frozen = GameManager.Instance != null && GameManager.Instance.State != GameState.Playing;
        foreach (var it in active)
        {
            if (it.frames != null && it.frames.Length > 1 && !frozen)
                it.sr.sprite = it.frames[(int)(t * (it.kind == Kind.Bee ? 22f : 8f) + it.phase) % it.frames.Length];

            switch (it.kind)
            {
                case Kind.Coin:
                    float sx = Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(t * 5f + it.phase)));
                    it.tr.localScale = new Vector3(it.size * sx, it.size, 1f);
                    break;
                case Kind.Gem:
                case Kind.Heart:
                case Kind.Shield:
                case Kind.Double:
                case Kind.Boots:
                case Kind.Sky:
                case Kind.Chase:
                    it.tr.localScale = Vector3.one * it.size * (1f + Mathf.Sin(t * 6f + it.phase) * 0.08f);
                    break;
                case Kind.Rocket:
                    it.tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 10f);
                    break;
                case Kind.Magnet:
                    it.tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f) * 15f);
                    break;
                case Kind.Saw:
                    if (!frozen) it.tr.Rotate(0f, 0f, 720f * Time.deltaTime);
                    break;
                case Kind.Tumble:
                    if (!frozen) it.tr.Rotate(0f, 0f, 400f * Time.deltaTime);
                    break;
            }
        }
    }

    Item Get(Kind kind, Sprite sprite, Color color, int order)
    {
        Item it;
        if (pool.Count > 0)
        {
            it = pool.Pop();
            it.tr.gameObject.SetActive(true);
        }
        else
        {
            var go = new GameObject("Item");
            go.transform.SetParent(transform, false);
            it = new Item { tr = go.transform, sr = go.AddComponent<SpriteRenderer>() };
        }
        it.kind = kind;
        it.tr.name = kind.ToString();
        it.tr.localScale = Vector3.one;
        it.tr.localRotation = Quaternion.identity;
        it.sr.drawMode = SpriteDrawMode.Simple;
        it.sr.sprite = sprite;
        it.sr.color = color;
        it.sr.sortingOrder = order;
        it.sr.flipX = false;
        it.hitOffset = Vector2.zero;
        it.size = 1f;
        it.frames = null;
        it.vx = it.amp = it.baseY = 0f;
        active.Add(it);
        return it;
    }

    void Release(int index)
    {
        var it = active[index];
        it.vy = 0f; it.falling = it.landed = false;
        if (it.shadow) it.shadow.enabled = false;
        active.RemoveAt(index);
        it.tr.gameObject.SetActive(false);
        pool.Push(it);
    }

    void SpawnPop(Vector3 pos, Sprite sprite, Color color)
    {
        var go = new GameObject("Pop");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.5f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 7;
        go.AddComponent<Pop>();
    }
}
