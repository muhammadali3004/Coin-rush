using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState { Menu, Playing, Paused, Revive, GameOver }

public struct RunResult
{
    public int distance, coins, bonusCoins, score, best, xpGained, levelBefore, levelAfter, levelReward, rank, maxCombo;
    public bool newBest, fellFromSky, caughtByChaser;
}

/// <summary>
/// Endless run loop: menu → world picker → run → (revive?) → game over. Every <see cref="zoneLength"/> meters
/// the stage (speed, obstacle mix) goes up. Power-ups, combo, hearts, revive for coins; coins go to the wallet,
/// score gives XP and levels; every run feeds missions, achievements and the leaderboard.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Speed")]
    public float menuSpeed = 2.5f;
    public float startSpeed = 7f;
    public float acceleration = 0.08f;
    public float zoneSpeedBoost = 0.8f;
    public float maxSpeed = 17f;

    [Header("Run")]
    public float zoneLength = 500f;
    public int startLives = 1;
    public int maxLives = 3;
    public float invincibleTime = 2f;
    public int coinScore = 5;
    public int levelRewardPerLevel = 50;
    public int reviveBasePrice = 100;
    public float reviveWindow = 5f;
    public float comboWindow = 0.9f;
    [Tooltip("Sky run: falling below this player height ends the run.")]
    public float skyFailY = -1.0f;
    public float skyLaunchVelocity = 21f;
    [Tooltip("Bee chase: coins for outrunning the swarm.")]
    public int chaseReward = 30;
    [Tooltip("Bee chase: seconds without a hit before the swarm falls back again.")]
    public float chaseCalmTime = 8f;
    public Chaser chaser;
    [Tooltip("Player distance from the left screen edge, in world units.")]
    public float playerScreenOffset = 3.2f;

    [Header("References")]
    public PlayerController player;
    public Spawner spawner;
    public WorldVisuals world;
    public UIManager ui;
    [Tooltip("Recorded music, one per style (Sfx.StyleNames order): 8 worlds, then extras.")]
    public AudioClip[] musicTracks;

    public GameState State { get; private set; }
    /// <summary>Scroll speed: the run's base speed times ice / wind effects.</summary>
    public float Speed { get => baseSpeed * speedFactor; private set => baseSpeed = value; }
    /// <summary>Autumn wind from Weather: 1 = calm, below 1 headwind, above 1 tailwind.</summary>
    public float WindFactor { get; set; } = 1f;
    /// <summary>True while the player slides over winter ice.</summary>
    public bool OnIce { get; private set; }
    [Tooltip("Speed multiplier while running on winter ice.")]
    public float iceBoost = 1.35f;
    float baseSpeed, speedFactor = 1f;
    public float Distance { get; private set; }
    public int Coins { get; private set; }
    public int Lives { get; private set; }
    /// <summary>Difficulty stage: goes up every zoneLength meters.</summary>
    public int ZoneIndex { get; private set; }
    /// <summary>The world (season or bought zone) of this run.</summary>
    public int WorldIndex { get; private set; }
    public int Combo { get; private set; }
    public int ComboMultiplier => Combo >= 50 ? 4 : Combo >= 25 ? 3 : Combo >= 10 ? 2 : 1;
    public int RevivePrice => Hero == 5 && revives == 0 ? 0 : reviveBasePrice * (1 << revives); // Zombi: first revive free
    /// <summary>Selected character: each has a small ability (GameData.Characters[].perk).</summary>
    public static int Hero => SaveData.SelectedCharacter;
    /// <summary>Bee chase: 0 = swarm hangs back, 1 = right behind (next hit is caught).</summary>
    public int ChaseHits => chaseHits;
    public int Score => Mathf.FloorToInt(Distance) + Coins * coinScore + comboPoints;

    // ----- power-ups -----
    static readonly int PowerCount = System.Enum.GetValues(typeof(Power)).Length;
    readonly float[] powerLeft = new float[PowerCount];
    readonly float[] powerTotal = new float[PowerCount];
    public float PowerLeft(Power p) => powerLeft[(int)p];
    public float PowerFraction(Power p) => powerTotal[(int)p] > 0f ? powerLeft[(int)p] / powerTotal[(int)p] : 0f;
    public bool IsActive(Power p) => powerLeft[(int)p] > 0f;
    public bool MagnetActive => IsActive(Power.Magnet);
    public bool ShieldActive => IsActive(Power.Shield);
    public float ShieldTimeLeft => PowerLeft(Power.Shield);
    public bool DoubleActive => IsActive(Power.Double);
    public bool RocketActive => IsActive(Power.Rocket);
    public bool BootsActive => IsActive(Power.Boots);
    public bool SkyActive => IsActive(Power.Sky);

    RunStats stats;
    int comboPoints, revives;
    bool fellFromSky, skyArmed, caughtByChaser;
    int chaseHits;
    float lastChaseHit;
    float lastCoinTime = -10f, speedBeforeDeath, reviveDeadline;
    Camera cam;
    Vector3 camBase;

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        cam = Camera.main;
        camBase = cam.transform.position;
        Sfx.Init(gameObject, musicTracks);
    }

    void Start() => GoToMenu();

    // Phone call, home button, notification shade: pause instead of losing the run.
    void OnApplicationPause(bool paused)
    {
        if (paused) Pause();
    }

    void Update()
    {
        var k = Keyboard.current;
        bool back = k != null && k.escapeKey.wasPressedThisFrame; // Android back button maps to Escape

        switch (State)
        {
            case GameState.Menu:
                Speed = menuSpeed;
                speedFactor = 1f;
                WindFactor = 1f;
                break;

            case GameState.Playing:
                float dt = Time.deltaTime;
                baseSpeed = Mathf.Min(maxSpeed, baseSpeed + acceleration * dt);
                // Ice and wind change the speed for a while.
                OnIce = player.OnGround && !SkyActive && spawner.IceAt(player.transform.position.x);
                float targetFactor = (OnIce ? iceBoost : 1f) * WindFactor;
                speedFactor = Mathf.MoveTowards(speedFactor, targetFactor, dt * (OnIce ? 2.5f : 0.6f));
                Distance += Speed * dt;

                int zone = Mathf.FloorToInt(Distance / zoneLength);
                if (zone != ZoneIndex)
                {
                    ZoneIndex = zone;
                    baseSpeed = Mathf.Min(maxSpeed, baseSpeed + zoneSpeedBoost);
                    ui.ShowStageBanner(zone);
                    Sfx.Play(Sfx.Id.LevelUp);
                }

                if (GameInput.Jump()) player.Jump();
                if (GameInput.Slide()) player.Slide();

                for (int i = 0; i < powerLeft.Length; i++)
                {
                    if (powerLeft[i] <= 0f) continue;
                    powerLeft[i] -= dt;
                    if (powerLeft[i] <= 0f && i == (int)Power.Rocket) player.StartInvincible(1.5f); // safe landing
                    if (powerLeft[i] <= 0f && i == (int)Power.Sky) { ui.ShowSkyBanner(false); Sfx.Play(Sfx.Id.Power); }
                    if (powerLeft[i] <= 0f && i == (int)Power.Chase) EscapeChase();
                }
                // Sky run: falling off the platforms ends the run.
                // Armed once the launch has carried the player up, so the take-off itself never counts.
                if (!SkyActive) skyArmed = false;
                else if (player.transform.position.y > skyFailY + 0.5f) skyArmed = true;
                if (SkyActive && skyArmed && player.transform.position.y < skyFailY)
                {
                    FallFromSky();
                    break;
                }
                if (chaseHits > 0 && Time.time - lastChaseHit > chaseCalmTime) chaseHits = 0; // the swarm falls back
                if (Combo > 0 && Time.time - lastCoinTime > comboWindow * 2.5f) Combo = 0;

                if (back) Pause();
                ui.UpdateHud();
                break;

            case GameState.Paused:
                if (back) Resume();
                break;

            case GameState.Revive:
                Speed = 0f;
                ui.UpdateRevive(Mathf.Max(0f, reviveDeadline - Time.unscaledTime));
                if (Time.unscaledTime > reviveDeadline || back) DeclineRevive();
                break;

            case GameState.GameOver:
                Speed = 0f;
                break;
        }
    }

    // ---------- flow ----------
    public void GoToMenu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        Sfx.SetMusicPaused(false);
        cam.transform.position = camBase;
        spawner.Clear();
        State = GameState.Menu;
        ZoneIndex = 0;
        System.Array.Clear(powerLeft, 0, powerLeft.Length);
        Combo = 0;
        WorldIndex = SaveData.LastWorld;
        world.SetZone(WorldIndex, true);
        Sfx.SetMusicStyle(WorldIndex);
        player.ResetPlayer(PlayerX);
        ui.ShowMenu();
    }

    /// <summary>Show a world behind the menu (world picker).</summary>
    public void PreviewWorld(int index)
    {
        world.SetZone(index, false);
        Sfx.SetMusicStyle(index);
    }

    public void StartRun(int worldIndex)
    {
        SaveData.LastWorld = worldIndex;
        StartRun();
    }

    public void StartRun()
    {
        WorldIndex = SaveData.LastWorld;
        StopAllCoroutines();
        Time.timeScale = 1f;
        Sfx.SetMusicPaused(false);
        Sfx.SetMusicStyle(WorldIndex);
        cam.transform.position = camBase;
        spawner.Clear();
        Distance = 0f;
        Coins = 0;
        Lives = startLives;
        ZoneIndex = 0;
        Combo = 0;
        comboPoints = 0;
        revives = 0;
        fellFromSky = false;
        caughtByChaser = false;
        chaseHits = 0;
        stats = new RunStats { world = WorldIndex };
        System.Array.Clear(powerLeft, 0, powerLeft.Length);
        if (Hero == 2) SetPower(Power.Shield); // Botir starts every run with a shield
        else if (SaveData.ShieldCharges > 0)
        {
            SaveData.ShieldCharges--;
            SetPower(Power.Shield);
        }
        Speed = startSpeed;
        speedFactor = 1f;
        WindFactor = 1f;
        world.SetZone(WorldIndex, true);
        player.ResetPlayer(PlayerX);
        State = GameState.Playing;
        ui.ShowHud();
        ui.ShowWorldBanner(WorldIndex);
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        Sfx.SetMusicPaused(true);
        ui.ShowPause();
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        Sfx.SetMusicPaused(false);
        ui.ShowHud();
    }

    /// <summary>Leave a run from the pause menu: coins collected so far are kept.</summary>
    public void QuitRunToMenu()
    {
        SaveData.Wallet += Coins + BonusCoins;
        GoToMenu();
    }

    int BonusCoins => Mathf.RoundToInt(Coins * (GameData.Zone(WorldIndex).coinBonus - 1f + (Hero == 0 ? 0.1f : 0f))); // Ali: +10 % coins

    float PlayerX => -cam.orthographicSize * cam.aspect + playerScreenOffset;

    // ---------- events from the player ----------
    public void NoteJump() => stats.jumps++;
    public void NoteSlide() => stats.slides++;

    // ---------- events from the spawner ----------
    public void CollectCoins(int amount, bool gem)
    {
        if (DoubleActive) amount *= 2;
        Coins += amount;
        if (gem) stats.gems++;

        // Combo: coins picked up close together.
        Combo = Time.time - lastCoinTime <= comboWindow ? Combo + 1 : 1;
        lastCoinTime = Time.time;
        if (Combo > stats.maxCombo) stats.maxCombo = Combo;
        comboPoints += amount * coinScore * (ComboMultiplier - 1);
        if (Combo == 10 || Combo == 25 || Combo == 50) { Sfx.Play(Sfx.Id.Combo); ui.PunchCombo(); }

        Sfx.Play(gem ? Sfx.Id.Gem : Sfx.Id.Coin, 0.04f);
        ui.PunchCoins();
    }

    /// <summary>Landed on an enemy: a few coins and a little shake.</summary>
    public void StompEnemy(Vector3 pos)
    {
        Coins += DoubleActive ? 6 : 3;
        Sfx.Play(Sfx.Id.Combo);
        StartCoroutine(Shake(0.12f, 0.1f));
        ui.PunchCoins();
    }

    public void CollectHeart()
    {
        if (Lives < maxLives) Lives++;
        else Coins += 10;
        Sfx.Play(Sfx.Id.Heart);
        ui.UpdateHud();
    }

    void SetPower(Power p)
    {
        float d = Progress.Duration(p);
        if (p != Power.Sky && p != Power.Chase)
        {
            if (Hero == 4) d *= 1.2f;                    // Robot: every power lasts longer
            if (Hero == 1 && p == Power.Magnet) d *= 1.4f; // Malika: long magnet
        }
        powerLeft[(int)p] = d;
        powerTotal[(int)p] = d;
    }

    public void ActivatePower(Power p)
    {
        SetPower(p);
        stats.powerUps++;
        Sfx.Play(p == Power.Rocket ? Sfx.Id.Rocket : Sfx.Id.Power);
        if (p == Power.Rocket) spawner.ClearObstacles();
        if (p == Power.Sky)
        {
            skyArmed = false;
            spawner.StartSky();
            player.LaunchToSky(skyLaunchVelocity);
            ui.ShowSkyBanner(true);
            return;
        }
        if (p == Power.Chase)
        {
            chaseHits = 0;
            ui.ShowChaseBanner(0);
            return;
        }
        ui.ShowPowerToast(p);
    }

    public void ActivateMagnet() => ActivatePower(Power.Magnet);
    public void ActivateShield() => ActivatePower(Power.Shield);

    public void OnObstacleHit()
    {
        if (State != GameState.Playing || player.IsInvincible || RocketActive) return;
        Vibrate();
        StartCoroutine(Shake(0.25f, 0.25f));
        Burst.Spawn(player.transform.position, new Color(0.85f, 0.8f, 0.7f), 10, 4f, 0.2f);

        if (ShieldActive)
        {
            // The shield takes the hit and breaks.
            powerLeft[(int)Power.Shield] = 0f;
            player.StartInvincible(1f);
            Sfx.Play(Sfx.Id.Slide);
            Burst.Spawn(player.transform.position, new Color(0.55f, 0.85f, 1f), 14, 5f, 0.18f);
            ui.UpdateHud();
            return;
        }
        Sfx.Play(Sfx.Id.Hit);

        // Bee chase: the first hit brings the swarm right behind you, the second one is caught.
        if (IsActive(Power.Chase))
        {
            if (chaseHits == 0)
            {
                chaseHits = 1;
                lastChaseHit = Time.time;
                player.StartInvincible(invincibleTime);
                ui.ShowChaseBanner(1);
                ui.UpdateHud();
                return;
            }
            Lives = 0;
            caughtByChaser = true;
            EndRun();
            return;
        }

        if (Lives > 1)
        {
            Lives--;
            player.StartInvincible(invincibleTime);
            ui.UpdateHud();
            return;
        }
        Lives = 0;

        // Offer to keep running for coins.
        if (SaveData.Wallet >= RevivePrice)
        {
            State = GameState.Revive;
            speedBeforeDeath = Speed;
            Speed = 0f;
            player.Die();
            reviveDeadline = Time.unscaledTime + reviveWindow;
            ui.UpdateHud();
            ui.ShowRevive(RevivePrice);
            return;
        }
        EndRun();
    }

    /// <summary>Outran the swarm: it flies off and pays a reward.</summary>
    void EscapeChase()
    {
        chaseHits = 0;
        Coins += chaseReward;
        Sfx.Play(Sfx.Id.Reward);
        ui.PunchCoins();
        ui.ShowChaseBanner(2);
    }

    void FallFromSky()
    {
        Vibrate();
        StartCoroutine(Shake(0.3f, 0.3f));
        Sfx.Play(Sfx.Id.Hit);
        Lives = 0;
        fellFromSky = true;
        EndRun();
    }

    public void AcceptRevive()
    {
        if (State != GameState.Revive || SaveData.Wallet < RevivePrice) return;
        powerLeft[(int)Power.Sky] = 0f;
        powerLeft[(int)Power.Chase] = 0f;
        chaseHits = 0;
        SaveData.Wallet -= RevivePrice;
        revives++;
        Lives = 1;
        spawner.ClearObstacles();
        player.ResetPlayer(PlayerX);
        player.StartInvincible(2.5f);
        Speed = Mathf.Max(startSpeed, speedBeforeDeath * 0.9f);
        State = GameState.Playing;
        Sfx.Play(Sfx.Id.Heart);
        ui.ShowHud();
    }

    public void DeclineRevive()
    {
        if (State != GameState.Revive) return;
        EndRun();
    }

    void EndRun()
    {
        bool fromRevive = State == GameState.Revive;
        State = GameState.GameOver;
        if (!fromRevive) player.Die();
        ui.UpdateHud();

        var r = new RunResult
        {
            distance = Mathf.FloorToInt(Distance),
            coins = Coins,
            bonusCoins = BonusCoins,
            score = Score,
            levelBefore = SaveData.Level,
            maxCombo = stats.maxCombo,
            fellFromSky = fellFromSky,
            caughtByChaser = caughtByChaser,
        };
        r.newBest = r.score > SaveData.BestScore;
        if (r.newBest) SaveData.BestScore = r.score;
        if (r.distance > SaveData.BestDistance) SaveData.BestDistance = r.distance;
        r.best = SaveData.BestScore;

        r.xpGained = r.score;
        SaveData.Xp += r.xpGained;
        r.levelAfter = SaveData.Level;
        for (int l = r.levelBefore + 1; l <= r.levelAfter; l++) r.levelReward += levelRewardPerLevel * l;

        SaveData.Wallet += Coins + r.bonusCoins + r.levelReward;
        SaveData.GamesPlayed++;

        stats.distance = r.distance;
        stats.coins = Coins;
        stats.score = r.score;
        r.rank = Progress.RecordRun(stats);

        StartCoroutine(ShowGameOverDelayed(r, fromRevive ? 0.1f : 0.9f));
    }

    IEnumerator ShowGameOverDelayed(RunResult r, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Sfx.Play(r.levelAfter > r.levelBefore ? Sfx.Id.LevelUp : Sfx.Id.GameOver);
        ui.ShowGameOver(r);
    }

    IEnumerator Shake(float duration, float magnitude)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / duration;
            cam.transform.position = camBase + (Vector3)(Random.insideUnitCircle * magnitude * k);
            yield return null;
        }
        cam.transform.position = camBase;
    }

    static void Vibrate()
    {
        if (!SaveData.VibrationOn) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
