using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds the Coin Rush scene: world, zones, player, spawner, all UI screens and mobile settings.
// Re-runnable: removes and recreates its own root objects.
public static class Build
{
    const string ScenePath = "Assets/Scenes/CoinRush.unity";
    const float GroundY = -3f;

    static Sprite square, circle, rounded, triangle, diamond, heart, magnet, ring, shield, rocket, wings, flagUz, flagUk, flagRu, hive, icicle, tumble;
    static TMP_FontAsset font;

    public static string All()
    {
        MakeSprites();
        LoadKenney();
        LoadScenery();
        font = TMP_Settings.defaultFontAsset;

        if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var n in new[] { "Background", "World", "Ground", "Player", "Spawner", "GameManager", "UI", "EventSystem", "NightOverlay", "SpeedLines", "Weather", "Chaser" })
        {
            var old = GameObject.Find(n);
            if (old) Object.DestroyImmediate(old);
        }

        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);

        var rng = new System.Random(42);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ---------- background ----------
        var bg = new GameObject("Background").transform;
        // Kenney backdrop pictures: two tile rows (current zone + next zone fading in).
        var back = Layer(bg, "Backdrop", 0.15f);
        back.GetComponent<Scroller>().wrapWidth = 4 * BackTile;
        var backA = new List<SpriteRenderer>(); var backB = new List<SpriteRenderer>();
        for (int i = 0; i < 4; i++)
        {
            float x = -1.5f * BackTile + i * BackTile;
            backA.Add(Quad("BackA", back, kBack[0], new Vector3(x, BackCenterY, 0f), Vector2.one, Color.white, -20));
            backB.Add(Quad("BackB", back, kBack[0], new Vector3(x, BackCenterY, 0f), Vector2.one, new Color(1, 1, 1, 0), -19));
        }

        // Layered parallax scenery (bevouliin CC0): 5 slots, back to front, each scrolling a little faster.
        float[] sceneFactor = { 0.02f, 0.05f, 0.09f, 0.14f, 0.2f };
        var slots = new SceneSlot[sceneFactor.Length];
        for (int s = 0; s < slots.Length; s++)
        {
            var layer = Layer(bg, "Scenery" + s, sceneFactor[s]);
            layer.GetComponent<Scroller>().wrapWidth = 4 * SceneTile;
            var tiles = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                var sr = Quad("Tile", layer, kScenery[0], new Vector3(-1.5f * SceneTile + i * SceneTile, SceneCenterY, 0f), Vector2.one, Color.white, -26 + s);
                float w = kScenery[0].bounds.size.x;
                sr.transform.localScale = new Vector3(SceneTile / w * 1.002f, SceneTile / w * 1.002f, 1f);
                tiles[i] = sr;
            }
            slots[s] = new SceneSlot { tiles = tiles };
        }

        var stars = Layer(bg, "Stars", 0.02f);
        var starList = new List<SpriteRenderer>();
        for (int i = 0; i < 32; i++)
        {
            float s = R(0.06f, 0.15f);
            starList.Add(Quad("Star", stars, circle, new Vector3(R(-21f, 21f), R(2.2f, 4.8f), 0f), new Vector2(s, s), Color.white, -12));
        }

        var clouds = Layer(bg, "Clouds", 0.08f);
        var cloudList = new List<SpriteRenderer>();
        float[] cloudY = { 3.2f, 2.0f, 3.8f, 2.6f, 3.5f, 1.8f };
        for (int i = 0; i < 6; i++)
            cloudList.Add(Quad("Cloud", clouds, kCloud[i % kCloud.Length], new Vector3(-21f + i * 7f, cloudY[i] + 0.6f, 0f), new Vector2(1.2f, 1.2f), Color.white, -10));

        // Mid-ground props (trees, bushes, cacti) standing just behind the ground edge.
        var propLayer = Layer(bg, "Props", 0.45f);
        var propList = new List<SpriteRenderer>();
        for (int i = 0; i < 12; i++)
            propList.Add(Quad("Prop", propLayer, kProps[0].sprites[0], new Vector3(-21f + i * 3.5f + R(-0.8f, 0.8f), GroundY - 0.15f, 0f), Vector2.one, Color.white, -8));

        // Falling snow / petals / leaves / embers.
        var driftGo = new GameObject("Particles");
        driftGo.transform.SetParent(bg, false);
        driftGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        for (int i = 0; i < 45; i++)
        {
            float s = R(0.07f, 0.15f);
            Quad("Flake", driftGo.transform, circle, new Vector3(R(-10f, 10f), R(-5.5f, 5.5f), 0f), new Vector2(s * 1.4f, s), Color.white, -5);
        }
        var drift = driftGo.AddComponent<Drift>();

        // ---------- ground: Kenney terrain tiles ----------
        var groundRoot = new GameObject("Ground").transform;
        var groundScroll = groundRoot.gameObject.AddComponent<Scroller>();
        groundScroll.factor = 1f;
        groundScroll.wrapWidth = 2f;
        var gTop = Quad("GroundTop", groundRoot, kTerrainTop[0], new Vector3(0f, GroundY - 0.5f, 0f), Vector2.one, Color.white, 1);
        gTop.drawMode = SpriteDrawMode.Tiled; gTop.size = new Vector2(60f, 1f);
        var gFill = Quad("GroundFill", groundRoot, kTerrainFill[0], new Vector3(0f, GroundY - 2.5f, 0f), Vector2.one, Color.white, 0);
        gFill.drawMode = SpriteDrawMode.Tiled; gFill.size = new Vector2(60f, 3f);

        // Night tint (in front of the scenery, behind items and the player) and wind streaks.
        var night = Quad("NightOverlay", null, square, new Vector3(0f, 0f, 0f), new Vector2(40f, 14f), new Color(0, 0, 0, 0), 4);
        night.enabled = false;
        var speedGo = new GameObject("SpeedLines");
        for (int i = 0; i < 14; i++)
            Quad("Line", speedGo.transform, square, new Vector3(R(-10f, 10f), R(-3.5f, 4.5f), 0f), new Vector2(R(1.5f, 3f), 0.035f), new Color(1, 1, 1, 0), 9);
        speedGo.AddComponent<SpeedLines>();

        // Weather: rain streaks, fog banks, a dark tint and a lightning flash.
        var weatherGo = new GameObject("Weather");
        var drops = new SpriteRenderer[70];
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i] = Quad("Drop", weatherGo.transform, square, new Vector3(R(-10f, 14f), R(-5f, 6f), 0f), new Vector2(0.035f, R(0.35f, 0.6f)), new Color(1, 1, 1, 0), 7);
            drops[i].transform.localRotation = Quaternion.Euler(0f, 0f, -11f);
            drops[i].enabled = false;
        }
        var fogs = new SpriteRenderer[5];
        for (int i = 0; i < fogs.Length; i++)
        {
            fogs[i] = Quad("Fog", weatherGo.transform, circle, new Vector3(-14f + i * 7f, R(-2.6f, 0.4f), 0f), new Vector2(R(8f, 11f), R(2.2f, 3.2f)), new Color(1, 1, 1, 0), 7);
            fogs[i].enabled = false;
        }
        var wTint = Quad("WeatherTint", weatherGo.transform, square, Vector3.zero, new Vector2(40f, 14f), new Color(0, 0, 0, 0), 3);
        wTint.enabled = false;
        var wFlash = Quad("Lightning", weatherGo.transform, square, Vector3.zero, new Vector2(40f, 14f), new Color(1, 1, 1, 0), 4);
        wFlash.enabled = false;
        var weather = weatherGo.AddComponent<Weather>();
        weather.drops = drops; weather.fogBlobs = fogs; weather.tint = wTint; weather.flash = wFlash;

        var worldGo = new GameObject("World");
        var world = worldGo.AddComponent<WorldVisuals>();
        world.cam = cam;
        world.stars = starList.ToArray();
        world.clouds = cloudList.ToArray();
        world.backdrops = kBack;
        world.scenery = kScenery;
        world.cardPictures = BakeWorldCards();
        world.slots = slots;
        world.backA = backA.ToArray();
        world.backB = backB.ToArray();
        world.groundTops = kTerrainTop;
        world.groundFills = kTerrainFill;
        world.groundTop = gTop;
        world.groundFill = gFill;
        world.propSets = kProps;
        world.props = propList.ToArray();
        world.particles = drift;
        world.nightOverlay = night;
        world.SetZone(1, true);

        // ---------- player ----------
        var playerGo = new GameObject("Player");
        playerGo.transform.position = new Vector3(-5.7f, GroundY + 0.5f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(playerGo.transform, false);
        var body = visual.gameObject.AddComponent<SpriteRenderer>();
        body.sortingOrder = 10;
        var look = visual.gameObject.AddComponent<CharacterLook>();
        look.skins = kSkins;
        look.Apply(GameData.Characters[0]);
        var player = playerGo.AddComponent<PlayerController>();
        player.visual = visual;
        player.look = look;
        var bubble = Quad("ShieldBubble", playerGo.transform, ring, Vector3.zero, Vector2.one * 1.9f, new Color(0.55f, 0.85f, 1f, 0.75f), 12);
        bubble.enabled = false;
        player.shieldBubble = bubble;

        // ---------- spawner ----------
        var spawner = new GameObject("Spawner").AddComponent<Spawner>();
        spawner.circleSprite = circle;
        spawner.roundedSprite = rounded;
        spawner.triangleSprite = triangle;
        spawner.diamondSprite = diamond;
        spawner.heartSprite = heart;
        spawner.magnetSprite = magnet;
        spawner.shieldSprite = shield;
        spawner.shieldColor = new Color(0.35f, 0.72f, 1f);
        spawner.coinSprite = kCoin; spawner.gemSprite = kGem; spawner.heartArt = kHeart;
        spawner.crateSprite = kCrate; spawner.plankSprite = kPlank; spawner.wallSprite = kWall; spawner.spikeSprite = kSpike;
        spawner.coinColor = spawner.gemColor = spawner.heartColor = Color.white;
        spawner.doubleSprite = kStar; spawner.bootsSprite = kSpring; spawner.rocketSprite = rocket; spawner.skySprite = wings; spawner.chaseSprite = hive;
        spawner.icicleSprite = icicle; spawner.tumbleSprite = tumble; spawner.cactusSprite = kProps[4].sprites[0];
        spawner.sawFrames = kSaw; spawner.slimeFrames = kSlime; spawner.beeFrames = kBee;
        spawner.beeArtFacesRight = beeFacesRight; spawner.shadowSprite = shadow;
        spawner.world = world;

        // ---------- UI ----------
        var ui = BuildUI();

        // ---------- game manager ----------
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.player = player;
        gm.spawner = spawner;
        gm.musicTracks = LoadMusic();

        // Bee swarm for the chase: faces right (towards the player), in front of items.
        var chaserGo = new GameObject("Chaser");
        var swarm = new SpriteRenderer[8];
        for (int i = 0; i < swarm.Length; i++)
        {
            swarm[i] = Quad("Bee", chaserGo.transform, kBee[0], new Vector3(-20f, 0f, 0f), Vector2.one * R(0.55f, 0.75f), Color.white, 9);
            swarm[i].enabled = false;
        }
        var chaser = chaserGo.AddComponent<Chaser>();
        chaser.bees = swarm;
        chaser.frames = kBee;
        chaser.flip = !beeFacesRight;
        gm.chaser = chaser;
        gm.world = world;
        gm.ui = ui;

        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();

        // ---------- mobile player settings ----------
        PlayerSettings.productName = "Coin Rush";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        AssetDatabase.SaveAssets();

        return "Built " + ScenePath;
    }

    // =====================================================================
    // UI
    // =====================================================================
    static readonly Color Dim = new Color(0.02f, 0.03f, 0.08f, 0.7f);
    static readonly Color CardColor = new Color(0.11f, 0.13f, 0.21f, 0.96f);
    static readonly Color Green = new Color(0.2f, 0.72f, 0.36f);
    static readonly Color Purple = new Color(0.52f, 0.34f, 0.86f);
    static readonly Color Gray = new Color(0.32f, 0.35f, 0.45f);
    static readonly Color Red = new Color(0.85f, 0.25f, 0.3f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.15f);
    static readonly Color Blue = new Color(0.25f, 0.55f, 0.95f);

    static UIManager BuildUI()
    {
        var canvasGo = new GameObject("UI", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var ui = canvasGo.AddComponent<UIManager>();

        var safe = Rt("SafeArea", canvasGo.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeArea>();

        // ----- HUD -----
        var hud = Panel(safe, "HUD", false);
        ui.hudPanel = hud;
        var infoBg = Img(hud.transform, "InfoBg", rounded, new Color(0.05f, 0.07f, 0.15f, 0.45f), true, false);
        Place(infoBg.rectTransform, new Vector2(0, 1), new Vector2(18, -14), new Vector2(360, 150), new Vector2(0, 1));
        ui.hudDistance = Txt(hud.transform, "Distance", "0 m", 72, Color.white, TextAlignmentOptions.TopLeft, true);
        Place(ui.hudDistance.rectTransform, new Vector2(0, 1), new Vector2(40, -24), new Vector2(600, 90));
        ui.hudScore = Txt(hud.transform, "Score", "Ochko: 0", 36, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.TopLeft, false);
        Place(ui.hudScore.rectTransform, new Vector2(0, 1), new Vector2(44, -110), new Vector2(600, 50));

        var heartsRow = Rt("Hearts", hud.transform);
        Place(heartsRow, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(330, 90));
        var hl = heartsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 18; hl.childAlignment = TextAnchor.MiddleCenter; hl.childControlWidth = hl.childControlHeight = false;
        var hearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            hearts[i] = Img(heartsRow, "Heart" + (i + 1), heart, Color.red, false, false);
            hearts[i].rectTransform.sizeDelta = new Vector2(80, 80);
        }
        ui.hearts = hearts;

        var coinsGroup = Rt("Coins", hud.transform);
        Place(coinsGroup, new Vector2(1, 1), new Vector2(-190, -30), new Vector2(330, 90));
        var coinBg = Img(coinsGroup, "Bg", rounded, new Color(0, 0, 0, 0.35f), true, false);
        Stretch(coinBg.rectTransform);
        var coinIcon = Img(coinsGroup, "Icon", circle, Gold, false, false);
        Place(coinIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(60, 60), new Vector2(0.5f, 0.5f));
        ui.hudCoins = Txt(coinsGroup, "Value", "0", 56, Color.white, TextAlignmentOptions.MidlineRight, true);
        Place(ui.hudCoins.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(220, 80), new Vector2(1, 0.5f));
        ui.hudCoinsGroup = coinsGroup;

        ui.pauseButton = MakeButton(hud.transform, "Pause", "II", Gray, new Vector2(110, 110), 56);
        Place((RectTransform)ui.pauseButton.transform, new Vector2(1, 1), new Vector2(-30, -20), new Vector2(110, 110), new Vector2(1, 1));

        // One bar per power-up (Power enum order); only the active ones show, stacked.
        var powers = Rt("Powers", hud.transform);
        Place(powers, new Vector2(1, 1), new Vector2(-30, -140), new Vector2(330, 470), new Vector2(1, 1));
        var pvl = powers.gameObject.AddComponent<VerticalLayoutGroup>();
        pvl.spacing = 6; pvl.childAlignment = TextAnchor.UpperRight; pvl.childControlWidth = pvl.childControlHeight = false;
        pvl.childForceExpandWidth = pvl.childForceExpandHeight = false;
        Sprite[] pIcons = { magnet, shield, kStar, rocket, kSpring, wings, hive };
        Color[] pColors = { new Color(0.9f, 0.2f, 0.25f), new Color(0.35f, 0.72f, 1f), Color.white, new Color(1f, 0.42f, 0.3f), Color.white, new Color(1f, 0.85f, 0.35f), Color.white };
        Color[] pFills = { new Color(0.9f, 0.3f, 0.35f), new Color(0.35f, 0.72f, 1f), Gold, new Color(1f, 0.5f, 0.2f), new Color(0.5f, 0.9f, 0.4f), new Color(1f, 0.85f, 0.35f), new Color(0.95f, 0.6f, 0.1f) };
        var bars = new PowerBar[pIcons.Length];
        for (int i = 0; i < bars.Length; i++)
        {
            var g = Rt("Power" + i, powers);
            g.sizeDelta = new Vector2(330, 70);
            var gi = Img(g, "Icon", pIcons[i], pColors[i], false, false);
            Place(gi.rectTransform, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(60, 60), new Vector2(0.5f, 0.5f));
            var gb = Img(g, "BarBg", rounded, new Color(0, 0, 0, 0.4f), true, false);
            Place(gb.rectTransform, new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(220, 26), new Vector2(0, 0.5f));
            var gf = Img(gb.transform, "Fill", square, pFills[i], false, false);
            Stretch(gf.rectTransform, 4);
            gf.type = Image.Type.Filled; gf.fillMethod = Image.FillMethod.Horizontal;
            g.gameObject.SetActive(false);
            bars[i] = new PowerBar { root = g.gameObject, fill = gf };
        }
        ui.powerBars = bars;

        // Combo counter and power-up name, each on a dark chip so they read on any sky.
        var comboChip = Img(hud.transform, "ComboChip", rounded, new Color(0.05f, 0.07f, 0.15f, 0.55f), true, false);
        Place(comboChip.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(460, 68));
        ui.comboText = Txt(comboChip.transform, "Combo", "KOMBO 10 x2", 44, Color.white, TextAlignmentOptions.Center, true);
        Stretch(ui.comboText.rectTransform);
        comboChip.gameObject.SetActive(false);
        var toastChip = Img(hud.transform, "PowerToast", rounded, new Color(0.05f, 0.07f, 0.15f, 0.6f), true, false);
        Place(toastChip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(820, 130));
        toastChip.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        ui.powerToast = Txt(toastChip.transform, "Text", "RAKETA!", 80, Gold, TextAlignmentOptions.Center, true);
        Stretch(ui.powerToast.rectTransform);
        toastChip.gameObject.SetActive(false);
        var banner = Panel(hud.transform, "ZoneBanner", false);
        var bannerCard = Card(banner.transform, new Vector2(820, 220), new Vector2(0, 170), new Color(0, 0, 0, 0.55f));
        banner.popTarget = bannerCard;
        ui.zoneTitle = Txt(bannerCard, "Title", "2-ZONA", 54, Gold, TextAlignmentOptions.Center, true);
        Place(ui.zoneTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(780, 70));
        ui.zoneName = Txt(bannerCard, "Name", "Oltin cho'l", 80, Color.white, TextAlignmentOptions.Center, true);
        Place(ui.zoneName.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(780, 100), new Vector2(0.5f, 0));
        ui.zoneBanner = banner;
        SetRaycast(banner.gameObject, false);

        ui.hintText = Txt(hud.transform, "Hint", "Teging — sakrash   •   Pastga suring — sirpanish   •   Ikki marta teging — qo'sh sakrash", 40,
            Color.white, TextAlignmentOptions.Center, true);
        Place(ui.hintText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1700, 70), new Vector2(0.5f, 0));
        ui.hintText.raycastTarget = false;

        // ----- MENU -----
        var menu = Panel(safe, "Menu", false);
        ui.menuPanel = menu;
        var titleShadow = Txt(menu.transform, "TitleShadow", "COIN RUSH", 130, new Color(0.35f, 0.15f, 0f, 0.8f), TextAlignmentOptions.Center, true);
        Place(titleShadow.rectTransform, new Vector2(0.5f, 1), new Vector2(7, -157), new Vector2(1000, 170));
        var title = Txt(menu.transform, "Title", "COIN RUSH", 130, Gold, TextAlignmentOptions.Center, true);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1000, 170));
        var sub = Txt(menu.transform, "Subtitle", "Yugur • Ter • Sakra", 44, new Color(0.12f, 0.22f, 0.42f), TextAlignmentOptions.Center, true);
        Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -312), new Vector2(1000, 60));

        var profile = Card(menu.transform, new Vector2(560, 190), Vector2.zero, new Color(0.05f, 0.07f, 0.15f, 0.7f));
        Place(profile, new Vector2(0, 1), new Vector2(30, -24), new Vector2(560, 190), new Vector2(0, 1));
        ui.menuName = Txt(profile, "Name", "Ism", 52, Color.white, TextAlignmentOptions.TopLeft, true);
        Place(ui.menuName.rectTransform, new Vector2(0, 1), new Vector2(28, -18), new Vector2(510, 66), new Vector2(0, 1));
        ui.menuLevel = Txt(profile, "Level", "DARAJA 1", 38, Gold, TextAlignmentOptions.TopLeft, true);
        Place(ui.menuLevel.rectTransform, new Vector2(0, 1), new Vector2(28, -84), new Vector2(300, 50), new Vector2(0, 1));
        ui.menuXp = Txt(profile, "Xp", "0 / 300 XP", 30, new Color(1, 1, 1, 0.8f), TextAlignmentOptions.TopRight, false);
        Place(ui.menuXp.rectTransform, new Vector2(1, 1), new Vector2(-28, -90), new Vector2(260, 44), new Vector2(1, 1));
        var xpBg = Img(profile, "XpBar", rounded, new Color(1, 1, 1, 0.15f), true, false);
        Place(xpBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(504, 28), new Vector2(0.5f, 0));
        var xpFill = Img(xpBg.transform, "Fill", square, new Color(0.45f, 0.83f, 1f), false, false);
        Stretch(xpFill.rectTransform, 4);
        xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal;
        ui.xpFill = xpFill;

        var wallet = Card(menu.transform, new Vector2(330, 100), Vector2.zero, new Color(0.05f, 0.07f, 0.15f, 0.7f));
        Place(wallet, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(330, 100), new Vector2(1, 1));
        var wIcon = Img(wallet, "Icon", circle, Gold, false, false);
        Place(wIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(64, 64), new Vector2(0.5f, 0.5f));
        ui.menuWallet = Txt(wallet, "Value", "0", 56, Color.white, TextAlignmentOptions.MidlineRight, true);
        Place(ui.menuWallet.rectTransform, new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(220, 80), new Vector2(1, 0.5f));

        ui.playButton = MakeButton(menu.transform, "Play", "BOSHLASH", Green, new Vector2(600, 150), 80);
        Place((RectTransform)ui.playButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 85), new Vector2(600, 150));
        ui.shopButton = MakeButton(menu.transform, "Characters", "PERSONAJLAR", Purple, new Vector2(350, 120), 40);
        Place((RectTransform)ui.shopButton.transform, new Vector2(0.5f, 0.5f), new Vector2(-555, -85), new Vector2(350, 110));
        ui.upgradesButton = MakeButton(menu.transform, "Upgrades", "KUCHLAR", Blue, new Vector2(350, 120), 40);
        Place((RectTransform)ui.upgradesButton.transform, new Vector2(0.5f, 0.5f), new Vector2(-185, -85), new Vector2(350, 110));
        ui.tasksButton = MakeButton(menu.transform, "Tasks", "VAZIFALAR", new Color(0.95f, 0.55f, 0.15f), new Vector2(350, 120), 40);
        Place((RectTransform)ui.tasksButton.transform, new Vector2(0.5f, 0.5f), new Vector2(185, -85), new Vector2(350, 110));
        var dot = Img(ui.tasksButton.transform, "Dot", circle, Red, false, false);
        Place(dot.rectTransform, new Vector2(1, 1), new Vector2(10, 10), new Vector2(44, 44), new Vector2(1, 1));
        var dotMark = Txt(dot.transform, "Mark", "!", 34, Color.white, TextAlignmentOptions.Center, true);
        Stretch(dotMark.rectTransform);
        ui.tasksDot = dot.gameObject;
        ui.boardButton = MakeButton(menu.transform, "Board", "REYTING", new Color(0.15f, 0.6f, 0.65f), new Vector2(350, 120), 40);
        Place((RectTransform)ui.boardButton.transform, new Vector2(0.5f, 0.5f), new Vector2(555, -85), new Vector2(350, 110));
        ui.settingsButton = MakeButton(menu.transform, "Settings", "SOZLAMALAR", Gray, new Vector2(330, 84), 36);
        Place((RectTransform)ui.settingsButton.transform, new Vector2(1, 1), new Vector2(-30, -145), new Vector2(330, 84), new Vector2(1, 1));
        ui.menuBest = Txt(menu.transform, "Best", "Rekord: 0", 40, Color.white, TextAlignmentOptions.Center, true);
        Place(ui.menuBest.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1300, 60), new Vector2(0.5f, 0));

        // ----- NAME -----
        var namePanel = Panel(safe, "NameEntry", true);
        ui.namePanel = namePanel;
        var nameCard = Card(namePanel.transform, new Vector2(1000, 600), new Vector2(0, 40), CardColor);
        namePanel.popTarget = nameCard;
        var nTitle = Txt(nameCard, "Title", "Xush kelibsiz!", 84, Gold, TextAlignmentOptions.Center, true);
        Place(nTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 110));
        var nSub = Txt(nameCard, "Subtitle", "Ismingizni kiriting", 44, Color.white, TextAlignmentOptions.Center, false);
        Place(nSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(900, 60));
        ui.nameInput = InputField(nameCard, new Vector2(0, -260), new Vector2(760, 120));
        ui.nameError = Txt(nameCard, "Error", "", 32, new Color(1f, 0.5f, 0.5f), TextAlignmentOptions.Center, false);
        Place(ui.nameError.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(900, 44));
        ui.nameOk = MakeButton(nameCard, "Ok", "DAVOM ETISH", Green, new Vector2(520, 120), 52);
        Place((RectTransform)ui.nameOk.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(520, 120), new Vector2(0.5f, 0));

        // ----- SETTINGS -----
        var settings = Panel(safe, "Settings", true);
        ui.settingsPanel = settings;
        var sCard = Card(settings.transform, new Vector2(1000, 1040), Vector2.zero, CardColor);
        settings.popTarget = sCard;
        var sTitle = Txt(sCard, "Title", "SOZLAMALAR", 66, Gold, TextAlignmentOptions.Center, true);
        Place(sTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(900, 84));
        float sy = -120;
        ui.soundButton = Row(sCard, "Sound", "Ovoz: YONIQ", ref sy, Green, 780, 86);
        ui.musicButton = Row(sCard, "Music", "Musiqa: YONIQ", ref sy, Green, 780, 86);
        ui.musicStyleButton = Row(sCard, "MusicStyle", "Musiqa turi: Avtomatik", ref sy, Purple, 780, 86);
        ui.vibrationButton = Row(sCard, "Vibration", "Tebranish: YONIQ", ref sy, Green, 780, 86);

        // Language: UZB (with the flag), ENG, RUS
        var langRow = Rt("Language", sCard);
        Place(langRow, new Vector2(0.5f, 1), new Vector2(0, sy), new Vector2(780, 86), new Vector2(0.5f, 1));
        var langLabel = Txt(langRow, "Label", "Til", 40, Color.white, TextAlignmentOptions.MidlineLeft, true);
        Place(langLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(150, 80), new Vector2(0, 0.5f));
        string[] langNames = { "UZB", "ENG", "RUS" };
        var langs = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            var b = MakeButton(langRow, "Lang" + langNames[i], langNames[i], Gray, new Vector2(200, 86), 40);
            Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(-(2 - i) * 210, 0), new Vector2(200, 86), new Vector2(1, 0.5f));
            {
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.rectTransform.offsetMin = new Vector2(78, 0);
                var flag = Img(b.transform, "Flag", i == 0 ? flagUz : i == 1 ? flagUk : flagRu, Color.white, false, false);
                Place(flag.rectTransform, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(64, 32), new Vector2(0, 0.5f));
            }
            langs[i] = b;
        }
        ui.langButtons = langs;
        sy -= 86 + 18;

        ui.renameButton = Row(sCard, "Rename", "Ismni o'zgartirish", ref sy, Blue, 780, 86);
        ui.resetButton = Row(sCard, "Reset", "Progressni o'chirish", ref sy, Red, 780, 86);
        ui.settingsBack = MakeButton(sCard, "Back", "ORQAGA", Gray, new Vector2(360, 96), 44);
        Place((RectTransform)ui.settingsBack.transform, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(360, 96), new Vector2(0.5f, 0));

        // ----- SHOP -----
        var shop = Panel(safe, "Characters", false);
        ui.shopPanel = shop;
        var shopCard = Card(shop.transform, new Vector2(1180, 1000), Vector2.zero, CardColor);
        Place(shopCard, new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(1180, 1000), new Vector2(1, 0.5f));
        shop.popTarget = shopCard;
        var shTitle = Txt(shopCard, "Header", "PERSONAJLAR", 64, Gold, TextAlignmentOptions.TopLeft, true);
        Place(shTitle.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 80), new Vector2(0, 1));
        var shWallet = Card(shopCard, new Vector2(300, 84), Vector2.zero, new Color(0, 0, 0, 0.35f));
        Place(shWallet, new Vector2(1, 1), new Vector2(-36, -30), new Vector2(300, 84), new Vector2(1, 1));
        var shIcon = Img(shWallet, "Icon", circle, Gold, false, false);
        Place(shIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(54, 54), new Vector2(0.5f, 0.5f));
        ui.shopWallet = Txt(shWallet, "Value", "0", 48, Color.white, TextAlignmentOptions.MidlineRight, true);
        Place(ui.shopWallet.rectTransform, new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(200, 70), new Vector2(1, 0.5f));

        var grid = Rt("Grid", shopCard);
        Place(grid, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1100, 600), new Vector2(0.5f, 1));
        var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(340, 272); gl.spacing = new Vector2(20, 12);
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
        gl.childAlignment = TextAnchor.UpperCenter;
        var cards = new ShopCard[GameData.Characters.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            var def = GameData.Characters[i];
            var frame = Img(grid, "Card" + i, rounded, new Color(0.16f, 0.18f, 0.27f), true, true);
            var inner = Img(frame.transform, "Inner", rounded, new Color(0.24f, 0.27f, 0.38f), true, false);
            Stretch(inner.rectTransform, 8);
            var icon = Img(frame.transform, "Icon", FindSkin(def.key).idle, Color.white, false, false);
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(170, 170), new Vector2(0.5f, 1));
            var cn = Txt(frame.transform, "Name", def.name, 42, Color.white, TextAlignmentOptions.Center, true);
            Place(cn.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(320, 56), new Vector2(0.5f, 0));
            var cp = Txt(frame.transform, "Price", def.price.ToString(), 34, Gold, TextAlignmentOptions.Center, true);
            Place(cp.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(320, 48), new Vector2(0.5f, 0));
            var btn = frame.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            frame.gameObject.AddComponent<ButtonFx>();
            cards[i] = new ShopCard { button = btn, frame = frame, icon = icon, nameText = cn, priceText = cp };
        }
        ui.cards = cards;

        var shieldRow = Card(shopCard, new Vector2(1100, 76), Vector2.zero, new Color(0, 0, 0, 0.3f));
        Place(shieldRow, new Vector2(0.5f, 1), new Vector2(0, -700), new Vector2(1100, 76), new Vector2(0.5f, 1));
        ui.shopPerk = Txt(shopCard, "Perk", "", 34, Color.white, TextAlignmentOptions.Center, false);
        Place(ui.shopPerk.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 178), new Vector2(1100, 48), new Vector2(0.5f, 0));
        var srIcon = Img(shieldRow, "Icon", shield, new Color(0.35f, 0.72f, 1f), false, false);
        Place(srIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(54, 54), new Vector2(0.5f, 0.5f));
        ui.shieldCount = Txt(shieldRow, "Count", "Qalqon: 0 ta", 38, Color.white, TextAlignmentOptions.MidlineLeft, false);
        Place(ui.shieldCount.rectTransform, new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(300, 60), new Vector2(0, 0.5f));
        var srHint = Txt(shieldRow, "Hint", "yugurish boshida yoqiladi", 28, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.MidlineLeft, false);
        Place(srHint.rectTransform, new Vector2(0, 0.5f), new Vector2(370, 0), new Vector2(380, 60), new Vector2(0, 0.5f));
        ui.shieldBuy = MakeButton(shieldRow, "Buy", "+1 QALQON: 100", Green, new Vector2(330, 62), 32);
        Place((RectTransform)ui.shieldBuy.transform, new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(330, 62), new Vector2(1, 0.5f));
        ui.shopTitle = Txt(shopCard, "Selected", "Chaqqon", 54, Color.white, TextAlignmentOptions.MidlineLeft, true);
        Place(ui.shopTitle.rectTransform, new Vector2(0, 0), new Vector2(48, 60), new Vector2(330, 110), new Vector2(0, 0));
        ui.shopAction = MakeButton(shopCard, "Action", "TANLASH", Green, new Vector2(500, 110), 42);
        Place((RectTransform)ui.shopAction.transform, new Vector2(0.5f, 0), new Vector2(40, 60), new Vector2(500, 110), new Vector2(0.5f, 0));
        ui.shopBack = MakeButton(shopCard, "Back", "ORQAGA", Gray, new Vector2(240, 110), 42);
        Place((RectTransform)ui.shopBack.transform, new Vector2(1, 0), new Vector2(-40, 60), new Vector2(240, 110), new Vector2(1, 0));

        // ----- WORLD PICKER -----
        var worlds = Panel(safe, "Worlds", true);
        ui.worldPanel = worlds;
        var wCard = Card(worlds.transform, new Vector2(1820, 1000), Vector2.zero, CardColor);
        worlds.popTarget = wCard;
        var wTitle = Txt(wCard, "Title", "DUNYONI TANLANG", 66, Gold, TextAlignmentOptions.TopLeft, true);
        Place(wTitle.rectTransform, new Vector2(0, 1), new Vector2(44, -28), new Vector2(900, 84), new Vector2(0, 1));
        var wWallet = Card(wCard, new Vector2(300, 84), Vector2.zero, new Color(0, 0, 0, 0.35f));
        Place(wWallet, new Vector2(1, 1), new Vector2(-36, -28), new Vector2(300, 84), new Vector2(1, 1));
        var wwIcon = Img(wWallet, "Icon", circle, Gold, false, false);
        Place(wwIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(54, 54), new Vector2(0.5f, 0.5f));
        ui.worldWallet = Txt(wWallet, "Value", "0", 48, Color.white, TextAlignmentOptions.MidlineRight, true);
        Place(ui.worldWallet.rectTransform, new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(200, 70), new Vector2(1, 0.5f));

        string[] sectionNames = { "FASLLAR  •  bepul", "ZONALAR  •  tanga bilan, ko'proq tanga" };
        var worldCards = new WorldCard[GameData.Zones.Length];
        for (int sct = 0; sct < 2; sct++)
        {
            float cx = sct == 0 ? -450f : 450f;
            var head = Txt(wCard, "Section" + sct, sectionNames[sct], 40, sct == 0 ? new Color(0.5f, 0.9f, 0.6f) : Gold, TextAlignmentOptions.Center, true);
            Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(cx, -130), new Vector2(860, 56), new Vector2(0.5f, 1));
            var wGrid = Rt("Grid" + sct, wCard);
            Place(wGrid, new Vector2(0.5f, 1), new Vector2(cx, -200), new Vector2(840, 640), new Vector2(0.5f, 1));
            var wgl = wGrid.gameObject.AddComponent<GridLayoutGroup>();
            wgl.cellSize = new Vector2(405, 305); wgl.spacing = new Vector2(24, 24);
            wgl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; wgl.constraintCount = 2;
            wgl.childAlignment = TextAnchor.UpperCenter;
            for (int k = 0; k < 4; k++)
            {
                int i = sct * 4 + k;
                if (i >= worldCards.Length) break;
                var z = GameData.Zones[i];
                var frame = Img(wGrid, "World" + i, rounded, new Color(0.16f, 0.18f, 0.27f), true, true);
                var inner = Img(frame.transform, "Inner", rounded, new Color(0.2f, 0.23f, 0.33f), true, false);
                Stretch(inner.rectTransform, 8);
                var picGo = Rt("Picture", frame.transform);
                Place(picGo, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(375, 175), new Vector2(0.5f, 1));
                var pic = picGo.gameObject.AddComponent<RawImage>();
                pic.raycastTarget = false;
                var wn = Txt(frame.transform, "Name", z.name, 42, Color.white, TextAlignmentOptions.Center, true);
                Place(wn.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(390, 54), new Vector2(0.5f, 0));
                var wi = Txt(frame.transform, "Info", z.subtitle, 30, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.Center, false);
                Place(wi.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(390, 44), new Vector2(0.5f, 0));
                var wb = frame.gameObject.AddComponent<Button>();
                wb.transition = Selectable.Transition.None;
                frame.gameObject.AddComponent<ButtonFx>();
                worldCards[i] = new WorldCard { button = wb, frame = frame, picture = pic, nameText = wn, infoText = wi };
            }
        }
        ui.worldCards = worldCards;
        ui.worldMessage = Txt(wCard, "Message", "", 36, Color.white, TextAlignmentOptions.Center, false);
        Place(ui.worldMessage.rectTransform, new Vector2(0.5f, 0), new Vector2(130, 56), new Vector2(1300, 100), new Vector2(0.5f, 0));
        ui.worldBack = MakeButton(wCard, "Back", "ORQAGA", Gray, new Vector2(260, 100), 42);
        Place((RectTransform)ui.worldBack.transform, new Vector2(0, 0), new Vector2(44, 40), new Vector2(260, 100), new Vector2(0, 0));

        // ----- PAUSE -----
        var pause = Panel(safe, "Pause", true);
        ui.pausePanel = pause;
        var pCard = Card(pause.transform, new Vector2(760, 720), Vector2.zero, CardColor);
        pause.popTarget = pCard;
        var pTitle = Txt(pCard, "Title", "PAUZA", 84, Gold, TextAlignmentOptions.Center, true);
        Place(pTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(700, 110));
        float py = -190;
        ui.resumeButton = Row(pCard, "Resume", "DAVOM ETISH", ref py, Green, 560, 130);
        ui.restartButton = Row(pCard, "Restart", "QAYTA BOSHLASH", ref py, Blue, 560, 130);
        ui.pauseMenuButton = Row(pCard, "Menu", "MENYU", ref py, Gray, 560, 130);

        // ----- GAME OVER -----
        var go = Panel(safe, "GameOver", true);
        ui.gameOverPanel = go;
        var gCard = Card(go.transform, new Vector2(900, 980), Vector2.zero, CardColor);
        go.popTarget = gCard;
        ui.goTitle = Txt(gCard, "Title", "O'YIN TUGADI", 84, Gold, TextAlignmentOptions.Center, true);
        ui.goTitle.enableAutoSizing = true; ui.goTitle.fontSizeMin = 40; ui.goTitle.fontSizeMax = 84;
        Place(ui.goTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(860, 110));
        ui.goStats = Txt(gCard, "Stats", "", 42, Color.white, TextAlignmentOptions.Top, false);
        Place(ui.goStats.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(800, 440));
        ui.goStats.lineSpacing = 6;
        ui.goLevelUp = Txt(gCard, "LevelUp", "YANGI DARAJA!", 44, new Color(0.5f, 1f, 0.6f), TextAlignmentOptions.Center, true);
        Place(ui.goLevelUp.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -630), new Vector2(840, 60));
        ui.retryButton = MakeButton(gCard, "Retry", "QAYTA O'YNASH", Green, new Vector2(480, 130), 50);
        Place((RectTransform)ui.retryButton.transform, new Vector2(0.5f, 0), new Vector2(-130, 50), new Vector2(480, 130), new Vector2(0.5f, 0));
        ui.goMenuButton = MakeButton(gCard, "Menu", "MENYU", Gray, new Vector2(240, 130), 50);
        Place((RectTransform)ui.goMenuButton.transform, new Vector2(0.5f, 0), new Vector2(260, 50), new Vector2(240, 130), new Vector2(0.5f, 0));

        BuildExtraPanels(safe, ui);

        foreach (var p in new[] { hud, menu, namePanel, settings, shop, pause, go, worlds, ui.tasksPanel, ui.upgradesPanel, ui.boardPanel, ui.revivePanel })
            p.gameObject.SetActive(p == menu);
        return ui;
    }

    static TMP_Text WalletChip(RectTransform card)
    {
        var w = Card(card, new Vector2(300, 84), Vector2.zero, new Color(0, 0, 0, 0.35f));
        Place(w, new Vector2(1, 1), new Vector2(-36, -28), new Vector2(300, 84), new Vector2(1, 1));
        var icon = Img(w, "Icon", circle, Gold, false, false);
        Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(54, 54), new Vector2(0.5f, 0.5f));
        var v = Txt(w, "Value", "0", 48, Color.white, TextAlignmentOptions.MidlineRight, true);
        Place(v.rectTransform, new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(200, 70), new Vector2(1, 0.5f));
        return v;
    }

    static RectTransform TitledCard(UIPanel panel, string title, Vector2 size)
    {
        var card = Card(panel.transform, size, Vector2.zero, CardColor);
        panel.popTarget = card;
        var t = Txt(card, "Title", title, 66, Gold, TextAlignmentOptions.TopLeft, true);
        Place(t.rectTransform, new Vector2(0, 1), new Vector2(44, -28), new Vector2(900, 84), new Vector2(0, 1));
        return card;
    }

    static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var bg = Img(parent, "Bar", rounded, new Color(1, 1, 1, 0.12f), true, false);
        Place(bg.rectTransform, anchor, pos, size, anchor);
        var fill = Img(bg.transform, "Fill", square, color, false, false);
        Stretch(fill.rectTransform, 4);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        return fill;
    }

    static ProgressRow ProgressLine(Transform parent, string name, Vector2 pos, Vector2 size, float titleSize, float infoSize, bool bar = true)
    {
        var frame = Img(parent, name, rounded, new Color(0.16f, 0.18f, 0.27f), true, false);
        Place(frame.rectTransform, new Vector2(0.5f, 1), pos, size, new Vector2(0.5f, 1));
        var title = Txt(frame.transform, "Title", "", titleSize, Color.white, TextAlignmentOptions.TopLeft, true);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(22, -8), new Vector2(size.x - 260, titleSize + 10), new Vector2(0, 1));
        var info = Txt(frame.transform, "Info", "", infoSize, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.TopLeft, false);
        Place(info.rectTransform, new Vector2(0, 1), new Vector2(22, -12 - titleSize), new Vector2(size.x - 260, infoSize + 8), new Vector2(0, 1));
        var fill = Bar(frame.transform, new Vector2(0, 0), new Vector2(22, 10), new Vector2(size.x - 270, 14), new Color(0.45f, 0.83f, 1f));
        if (!bar) fill.transform.parent.gameObject.SetActive(false);
        var claim = MakeButton(frame.transform, "Claim", "+50", Green, new Vector2(200, size.y - 24), 34);
        Place((RectTransform)claim.transform, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(210, size.y - 24), new Vector2(1, 0.5f));
        return new ProgressRow { frame = frame, title = title, info = info, fill = fill, claim = claim };
    }

    /// <summary>Tasks (daily gift, missions, achievements), power-up upgrades, leaderboard and revive.</summary>
    static void BuildExtraPanels(RectTransform safe, UIManager ui)
    {
        // ----- TASKS -----
        var tasks = Panel(safe, "Tasks", true);
        ui.tasksPanel = tasks;
        var tCard = TitledCard(tasks, "VAZIFALAR", new Vector2(1820, 1000));
        ui.tasksWallet = WalletChip(tCard);

        var dHead = Txt(tCard, "DailyHead", "KUNLIK SOVG'A", 40, new Color(0.5f, 0.9f, 0.6f), TextAlignmentOptions.Center, true);
        Place(dHead.rectTransform, new Vector2(0.5f, 1), new Vector2(-450, -130), new Vector2(840, 56), new Vector2(0.5f, 1));
        var boxes = new DailyBox[7];
        for (int i = 0; i < 7; i++)
        {
            var f = Img(tCard, "Day" + (i + 1), rounded, new Color(0.16f, 0.18f, 0.27f), true, false);
            Place(f.rectTransform, new Vector2(0.5f, 1), new Vector2(-450 + (i - 3) * 118, -196), new Vector2(108, 130), new Vector2(0.5f, 1));
            var dd = Txt(f.transform, "Day", "1-kun", 26, Color.white, TextAlignmentOptions.Top, true);
            Place(dd.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(108, 34));
            var di = Img(f.transform, "Coin", circle, Gold, false, false);
            Place(di.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(36, 36));
            var da = Txt(f.transform, "Amount", "50", 30, Color.white, TextAlignmentOptions.Bottom, true);
            Place(da.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(108, 36), new Vector2(0.5f, 0));
            boxes[i] = new DailyBox { frame = f, day = dd, amount = da };
        }
        ui.dailyBoxes = boxes;
        ui.dailyClaim = MakeButton(tCard, "DailyClaim", "OLISH +50", Green, new Vector2(400, 90), 40);
        Place((RectTransform)ui.dailyClaim.transform, new Vector2(0.5f, 1), new Vector2(-450, -342), new Vector2(400, 90), new Vector2(0.5f, 1));

        var mHead = Txt(tCard, "MissionsHead", "BUGUNGI VAZIFALAR", 40, Gold, TextAlignmentOptions.Center, true);
        Place(mHead.rectTransform, new Vector2(0.5f, 1), new Vector2(-450, -458), new Vector2(840, 56), new Vector2(0.5f, 1));
        var mRows = new ProgressRow[3];
        for (int i = 0; i < 3; i++) mRows[i] = ProgressLine(tCard, "Mission" + i, new Vector2(-450, -522 - i * 124), new Vector2(840, 112), 36, 30);
        ui.missionRows = mRows;

        var aHead = Txt(tCard, "AchHead", "YUTUQLAR", 40, new Color(0.75f, 0.6f, 1f), TextAlignmentOptions.Center, true);
        Place(aHead.rectTransform, new Vector2(0.5f, 1), new Vector2(450, -130), new Vector2(840, 56), new Vector2(0.5f, 1));
        var aRows = new ProgressRow[Progress.Achievements.Length];
        for (int i = 0; i < aRows.Length; i++) aRows[i] = ProgressLine(tCard, "Ach" + i, new Vector2(450, -192 - i * 78), new Vector2(840, 72), 28, 24, false);
        ui.achievementRows = aRows;

        ui.tasksBack = MakeButton(tCard, "Back", "ORQAGA", Gray, new Vector2(260, 90), 42);
        Place((RectTransform)ui.tasksBack.transform, new Vector2(0, 0), new Vector2(44, 30), new Vector2(260, 90), new Vector2(0, 0));

        // ----- UPGRADES -----
        var ups = Panel(safe, "Upgrades", true);
        ui.upgradesPanel = ups;
        var uCard = TitledCard(ups, "KUCHLARNI YAXSHILASH", new Vector2(1500, 960));
        ui.upgradesWallet = WalletChip(uCard);
        Sprite[] icons = { magnet, shield, kStar, rocket, kSpring };
        Color[] iconColors = { new Color(0.9f, 0.2f, 0.25f), new Color(0.35f, 0.72f, 1f), Color.white, new Color(1f, 0.42f, 0.3f), Color.white };
        var uRows = new UpgradeRow[5];
        for (int i = 0; i < 5; i++)
        {
            var f = Img(uCard, "Upgrade" + i, rounded, new Color(0.16f, 0.18f, 0.27f), true, false);
            Place(f.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -140 - i * 140), new Vector2(1400, 126), new Vector2(0.5f, 1));
            var ic = Img(f.transform, "Icon", icons[i], iconColors[i], false, false);
            Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(90, 90), new Vector2(0.5f, 0.5f));
            var ut = Txt(f.transform, "Title", "Magnit", 44, Color.white, TextAlignmentOptions.TopLeft, true);
            Place(ut.rectTransform, new Vector2(0, 1), new Vector2(140, -12), new Vector2(600, 56), new Vector2(0, 1));
            var ui2 = Txt(f.transform, "Info", "", 30, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.TopLeft, false);
            Place(ui2.rectTransform, new Vector2(0, 1), new Vector2(140, -70), new Vector2(700, 44), new Vector2(0, 1));
            var pips = new Image[Progress.MaxUpgrade];
            for (int k = 0; k < pips.Length; k++)
            {
                pips[k] = Img(f.transform, "Pip" + k, rounded, Gold, true, false);
                Place(pips[k].rectTransform, new Vector2(0, 0.5f), new Vector2(680 + k * 52, 0), new Vector2(42, 42), new Vector2(0, 0.5f));
            }
            var buy = MakeButton(f.transform, "Buy", "YAXSHILASH: 150", Green, new Vector2(400, 96), 30);
            Place((RectTransform)buy.transform, new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(400, 96), new Vector2(1, 0.5f));
            uRows[i] = new UpgradeRow { title = ut, info = ui2, pips = pips, buy = buy };
        }
        ui.upgradeRows = uRows;
        ui.upgradesBack = MakeButton(uCard, "Back", "ORQAGA", Gray, new Vector2(260, 90), 42);
        Place((RectTransform)ui.upgradesBack.transform, new Vector2(0, 0), new Vector2(44, 30), new Vector2(260, 90), new Vector2(0, 0));

        // ----- LEADERBOARD -----
        var board = Panel(safe, "Leaderboard", true);
        ui.boardPanel = board;
        var bCard = TitledCard(board, "REYTING", new Vector2(1200, 1000));
        var bSub = Txt(bCard, "Sub", "Shu telefondagi eng yaxshi 10 natija", 30, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.TopRight, false);
        Place(bSub.rectTransform, new Vector2(1, 1), new Vector2(-44, -52), new Vector2(700, 44), new Vector2(1, 1));
        var lRows = new LeaderRow[10];
        for (int i = 0; i < 10; i++)
        {
            var f = Img(bCard, "Row" + i, rounded, i % 2 == 0 ? new Color(0.16f, 0.18f, 0.27f) : new Color(0.14f, 0.16f, 0.24f), true, false);
            Place(f.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -130 - i * 72), new Vector2(1110, 66), new Vector2(0.5f, 1));
            var rk = Txt(f.transform, "Rank", "1", 40, Color.white, TextAlignmentOptions.Center, true);
            Place(rk.rectTransform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(80, 60), new Vector2(0.5f, 0.5f));
            var nm = Txt(f.transform, "Name", "Ali", 36, Color.white, TextAlignmentOptions.MidlineLeft, true);
            Place(nm.rectTransform, new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(330, 60), new Vector2(0, 0.5f));
            var inf = Txt(f.transform, "Info", "", 28, new Color(1, 1, 1, 0.7f), TextAlignmentOptions.MidlineLeft, false);
            Place(inf.rectTransform, new Vector2(0, 0.5f), new Vector2(450, 0), new Vector2(430, 60), new Vector2(0, 0.5f));
            var sc = Txt(f.transform, "Score", "0", 38, Gold, TextAlignmentOptions.MidlineRight, true);
            Place(sc.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(220, 60), new Vector2(1, 0.5f));
            lRows[i] = new LeaderRow { frame = f, rank = rk, name = nm, info = inf, score = sc };
        }
        ui.leaderRows = lRows;
        ui.boardEmpty = Txt(bCard, "Empty", "Hali natija yo'q. Birinchi yugurishdan keyin shu yerda chiqadi!", 36, Color.white, TextAlignmentOptions.Center, false);
        Place(ui.boardEmpty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 80));
        ui.boardBack = MakeButton(bCard, "Back", "ORQAGA", Gray, new Vector2(260, 90), 42);
        Place((RectTransform)ui.boardBack.transform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(260, 90), new Vector2(0.5f, 0));

        // ----- REVIVE -----
        var rev = Panel(safe, "Revive", true);
        ui.revivePanel = rev;
        var rCard = Card(rev.transform, new Vector2(820, 640), Vector2.zero, CardColor);
        rev.popTarget = rCard;
        var rTitle = Txt(rCard, "Title", "DAVOM ETASIZMI?", 70, Gold, TextAlignmentOptions.Center, true);
        Place(rTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(780, 90));
        var ringBg = Img(rCard, "TimerBg", circle, new Color(1, 1, 1, 0.12f), false, false);
        Place(ringBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(170, 170), new Vector2(0.5f, 1));
        ui.reviveTimer = Img(ringBg.transform, "Timer", circle, new Color(1f, 0.45f, 0.35f), false, false);
        Stretch(ui.reviveTimer.rectTransform, 10);
        ui.reviveTimer.type = Image.Type.Filled; ui.reviveTimer.fillMethod = Image.FillMethod.Radial360;
        ui.reviveTimer.fillOrigin = (int)Image.Origin360.Top; ui.reviveTimer.fillClockwise = false;
        var heartIcon = Img(ringBg.transform, "Heart", kHeart, Color.white, false, false);
        Place(heartIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
        ui.reviveYes = MakeButton(rCard, "Yes", "DAVOM ETISH: 100", Green, new Vector2(560, 120), 46);
        Place((RectTransform)ui.reviveYes.transform, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(560, 120), new Vector2(0.5f, 0));
        ui.reviveNo = MakeButton(rCard, "No", "YO'Q, RAHMAT", Gray, new Vector2(400, 90), 38);
        Place((RectTransform)ui.reviveNo.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(400, 90), new Vector2(0.5f, 0));
    }

    // ---------- UI helpers ----------
    static RectTransform Rt(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static UIPanel Panel(Transform parent, string name, bool dim)
    {
        var rt = Rt(name, parent);
        Stretch(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        if (dim)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Dim;
            img.raycastTarget = true;
        }
        return rt.gameObject.AddComponent<UIPanel>();
    }

    static RectTransform Card(Transform parent, Vector2 size, Vector2 pos, Color color)
    {
        var img = Img(parent, "Card", rounded, color, true, true);
        Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        return img.rectTransform;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced, bool raycast)
    {
        var rt = Rt(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (sliced)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.45f;
        }
        else img.preserveAspect = sprite != square; // bars (square sprite) must stretch
        return img;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, bool bold)
    {
        var rt = Rt(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        rt.gameObject.AddComponent<LocText>().key = text; // fixed labels follow the language
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, Color color, Vector2 size, float fontSize)
    {
        var img = Img(parent, name, rounded, color, true, true);
        img.rectTransform.sizeDelta = size;
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.8f);
        b.colors = colors;
        img.gameObject.AddComponent<ButtonFx>();
        var t = Txt(img.transform, "Label", label, fontSize, Color.white, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform);
        return b;
    }

    static Button Row(Transform parent, string name, string label, ref float y, Color color, float w = 700, float h = 100)
    {
        var b = MakeButton(parent, name, label, color, new Vector2(w, h), 44);
        Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(w, h), new Vector2(0.5f, 1));
        y -= h + 18;
        return b;
    }

    static TMP_InputField InputField(Transform parent, Vector2 pos, Vector2 size)
    {
        var bg = Img(parent, "NameInput", rounded, Color.white, true, true);
        Place(bg.rectTransform, new Vector2(0.5f, 1), pos, size, new Vector2(0.5f, 1));
        var area = Rt("Text Area", bg.transform);
        Stretch(area, 24);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = Txt(area, "Placeholder", "Masalan: Ali", 54, new Color(0, 0, 0, 0.35f), TextAlignmentOptions.MidlineLeft, false);
        Stretch(placeholder.rectTransform);
        var text = Txt(area, "Text", "", 54, new Color(0.1f, 0.1f, 0.15f), TextAlignmentOptions.MidlineLeft, true);
        Stretch(text.rectTransform);
        var input = bg.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.fontAsset = font;
        input.pointSize = 54;
        input.characterLimit = 14;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Name;
        return input;
    }

    static void SetRaycast(GameObject root, bool on)
    {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = on;
    }

    // =====================================================================
    // Kenney art (CC0): Assets/Art/Kenney
    // =====================================================================
    const float BackTile = 13f;                          // world units per backdrop picture
    const float BackCenterY = GroundY + BackTile * (0.5f - 0.36f); // picture's ground line sits on our ground
    static Sprite[] kBack, kCloud, kTerrainTop, kTerrainFill, kScenery;
    const float SceneTile = 20f;                                   // world units per scenery picture (2:1, so 10 high)
    const float SceneCenterY = GroundY - 0.135f * SceneTile * 0.5f + SceneTile * 0.25f; // picture's ground line on our ground

    /// <summary>CC0 music from OpenGameArt (Assets/Audio/Music/LICENSE.txt), in Sfx.StyleNames order.</summary>
    static AudioClip[] LoadMusic()
    {
        string[] names = { "winter_snowfall.ogg", "spring_stage1.ogg", "summer_stage2.ogg", "autumn_stageselect.ogg", "desert_caravan.ogg",
                           "mushroom_lullaby.mp3", "night_tiki.mp3", "volcano_bossfight.ogg", "extra_bossa.mp3", "extra_carnival.ogg" };
        var clips = new AudioClip[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string path = "Assets/Audio/Music/" + names[i];
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            if (imp == null) continue;
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming || s.compressionFormat != AudioCompressionFormat.Vorbis || !imp.forceToMono)
            {
                s.loadType = AudioClipLoadType.Streaming;          // long tunes: stream, don't hold them in memory
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
            }
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return clips;
    }

    /// <summary>One small picture per world for the world picker: its scenery layers flattened over its sky colour.</summary>
    static Texture2D[] BakeWorldCards()
    {
        const int w = 768, h = 384;
        var files = Directory.GetFiles("Assets/Art/Bevouliin", "*.png");
        Array.Sort(files, StringComparer.Ordinal);
        var src = new Texture2D[files.Length];
        var result = new Texture2D[GameData.Zones.Length];
        Directory.CreateDirectory("Assets/Art/Cards");
        for (int z = 0; z < GameData.Zones.Length; ++z)
        {
            var zone = GameData.Zones[z];
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = zone.sky;
            if (zone.scenery != null)
                foreach (var layer in zone.scenery)
                {
                    int si = Mathf.Clamp(layer.sprite, 0, files.Length - 1);
                    if (src[si] == null)
                    {
                        src[si] = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        src[si].LoadImage(File.ReadAllBytes(files[si]));
                    }
                    var tex = src[si];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            var c = tex.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h) * layer.tint;
                            int k = y * w + x;
                            px[k] = Color.Lerp(px[k], new Color(c.r, c.g, c.b, 1f), c.a);
                        }
                }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.SetPixels(px);
            outTex.Apply();
            string path = "Assets/Art/Cards/world" + z + ".png";
            File.WriteAllBytes(path, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            result[z] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        foreach (var s in src) if (s) Object.DestroyImmediate(s);
        return result;
    }

    /// <summary>bevouliin layers: 3072x1536, compressed to at most 2048 wide for phones.</summary>
    static void LoadScenery()
    {
        var files = Directory.GetFiles("Assets/Art/Bevouliin", "*.png");
        Array.Sort(files, StringComparer.Ordinal);
        kScenery = new Sprite[files.Length];
        for (int i = 0; i < files.Length; i++)
        {
            string path = files[i].Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single || imp.maxTextureSize != 2048 || imp.mipmapEnabled
                || imp.textureCompression != TextureImporterCompression.Compressed || imp.wrapMode != TextureWrapMode.Clamp)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            kScenery[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
    static Sprite kCoin, kGem, kHeart, kCrate, kPlank, kWall, kSpike, kStar, kSpring;
    static Sprite[] kSaw, kSlime, kBee;
    static bool beeFacesRight;
    static Sprite shadow;
    static PropSet[] kProps;
    static CharacterSkin[] kSkins;

    static void LoadKenney()
    {
        const string root = "Assets/Art/Kenney/";
        string[] backs = { "backgroundColorGrass", "backgroundColorDesert", "backgroundColorForest", "backgroundColorFall", "backgroundCastles", "backgroundEmpty", "background_color_mushrooms" };
        kBack = new Sprite[backs.Length];
        for (int i = 0; i < backs.Length; i++)
        {
            string bp = root + "Backgrounds/" + backs[i] + ".png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(bp);
            float px = tex ? tex.width : 1024f;
            kBack[i] = KSprite(bp, px / BackTile, new Vector2(0.5f, 0.5f));
        }

        // Tiles (128 px): terrain 1 unit; crates, walls and spikes sized to the obstacle grid.
        string[] terrains = { "grass", "snow", "sand", "stone", "dirt", "purple" };
        kTerrainTop = new Sprite[terrains.Length]; kTerrainFill = new Sprite[terrains.Length];
        for (int i = 0; i < terrains.Length; i++)
        {
            kTerrainTop[i] = KSprite(root + "Tiles/terrain_" + terrains[i] + "_block_top.png", 128f, new Vector2(0.5f, 0.5f));
            kTerrainFill[i] = KSprite(root + "Tiles/terrain_" + terrains[i] + "_block_center.png", 128f, new Vector2(0.5f, 0.5f));
        }
        kCrate = KSprite(root + "Tiles/block_planks.png", 160f, new Vector2(0.5f, 0.5f));
        kPlank = KSprite(root + "Tiles/block_plank.png", 160f, new Vector2(0.5f, 0.5f));
        kWall = KSprite(root + "Tiles/bricks_grey.png", 160f, new Vector2(0.5f, 0.5f));
        kSpike = KSprite(root + "Tiles/spikes.png", 128f / 0.6f, new Vector2(0.5f, 0.5f));
        kCoin = KSprite(root + "Tiles/coin_gold.png", 90f, new Vector2(0.5f, 0.5f));
        kGem = KSprite(root + "Tiles/gem_blue.png", 90f, new Vector2(0.5f, 0.5f));
        kHeart = KSprite(root + "Tiles/heart.png", 90f, new Vector2(0.5f, 0.5f));
        kStar = KSprite(root + "Tiles/star.png", 100f, new Vector2(0.5f, 0.5f));
        kSpring = KSprite(root + "Tiles/spring.png", 100f, new Vector2(0.5f, 0.5f));
        Sprite[] Frames(params string[] names)
        {
            var f = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++) f[i] = KSprite(root + "Enemies/" + names[i] + ".png", 128f, new Vector2(0.5f, 0.5f));
            return f;
        }
        kSaw = Frames("saw_a", "saw_b");
        kSlime = Frames("slime_normal_walk_a", "slime_normal_walk_b");
        kBee = Frames("bee_a", "bee_b");
        LoadRealArt();

        PropSet Props(params string[] names)
        {
            var set = new PropSet { sprites = new Sprite[names.Length] };
            for (int i = 0; i < names.Length; i++) set.sprites[i] = KSprite(root + "Props/" + names[i] + ".png", 85f, new Vector2(0.5f, 0f));
            return set;
        }
        kProps = new[]
        {
            Props("treePineSnow", "treeSnow", "treeFrozen", "treeLongSnow", "treePineFrozen"),
            Props("bush1", "bush2", "bush3", "bush4", "treeSmall_green1", "treeSmall_green2", "treeSmall_green3"),
            Props("tree", "treePine", "treeLong", "bushAlt1", "bushAlt2"),
            Props("treeOrange", "treePineOrange", "treeLongOrange", "bushOrange1", "bushOrange2", "treeSmall_orange1"),
            Props("cactus1", "cactus2", "cactus3", "treePalm"),
        };
        kCloud = new Sprite[8];
        for (int i = 0; i < 8; i++) kCloud[i] = KSprite(root + "Backgrounds/cloud" + (i + 1) + ".png", 100f, new Vector2(0.5f, 0.5f));

        kSkins = new CharacterSkin[GameData.Characters.Length];
        for (int i = 0; i < kSkins.Length; i++)
        {
            string k = GameData.Characters[i].key;
            Sprite P(string pose) => KSprite(root + "Characters/character_" + k + "_" + pose + ".png", 128f, new Vector2(0.5f, 0f));
            kSkins[i] = new CharacterSkin
            {
                key = k, idle = P("idle"), jump = P("jump"), fall = P("fall"), slide = P("slide"), hurt = P("hurt"),
                run = new[] { P("run0"), P("run1"), P("run2") },
                cheer = new[] { P("cheer0"), P("cheer1") },
            };
        }
    }

    static CharacterSkin FindSkin(string key)
    {
        foreach (var s in kSkins) if (s.key == key) return s;
        return kSkins[0];
    }

    /// <summary>
    /// More lifelike CC0 art (Assets/Art/Real/LICENSE.txt): cartoon bees with beating wings,
    /// a wooden crate, wooden stakes, plus a drawn HD gold coin and a soft shadow.
    /// </summary>
    static void LoadRealArt()
    {
        const string real = "Assets/Art/Real/";
        if (File.Exists(real + "Bee_0.png"))
        {
            var f = new Sprite[8];
            int[] order = { 0, 1, 2, 3, 4, 3, 2, 1 }; // wings go down and back up
            for (int i = 0; i < f.Length; i++) f[i] = KSprite(real + "Bee_" + order[i] + ".png", 150f, new Vector2(0.5f, 0.5f));
            kBee = f;
            beeFacesRight = true;
        }
        if (File.Exists(real + "Crate.png")) kCrate = kPlank = KSprite(real + "Crate.png", 512f / 0.8f, new Vector2(0.5f, 0.5f));
        if (File.Exists(real + "Spike_A.png")) kSpike = KSprite(real + "Spike_A.png", 258f / 0.62f, new Vector2(0.5f, 0.5f));

        // HD gold coin: rim, raised star, light from the top-left and a glint.
        kCoin = PicSprite("Assets/Art/CoinHD.png", 256, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f, r = Mathf.Sqrt(x * x + y * y);
            const float R0 = 0.47f;
            float edge = Mathf.Clamp01((R0 - r) * 256f);                // anti-aliased outline
            if (edge <= 0f) return Color.clear;
            float light = Mathf.Clamp01(0.5f + (-x + y) * 1.1f);         // top-left is lit
            var gold = Color.Lerp(new Color(0.78f, 0.47f, 0.05f), new Color(1f, 0.86f, 0.3f), light);
            Color c;
            if (r > R0 - 0.025f) c = new Color(0.45f, 0.25f, 0.02f);     // dark outline
            else if (r > 0.36f)                                            // bevelled rim
            {
                float rimLight = Mathf.Clamp01(0.5f + (-x + y) / r * 0.5f);
                c = Color.Lerp(new Color(0.85f, 0.5f, 0.05f), new Color(1f, 0.95f, 0.6f), rimLight);
                if (r < 0.375f) c = Color.Lerp(c, new Color(0.6f, 0.34f, 0.02f), 0.6f);
            }
            else
            {
                c = Color.Lerp(gold, new Color(1f, 0.78f, 0.2f), 0.3f);
                // raised five-point star, lit on its upper-left faces
                float a = Mathf.Atan2(y, x) + Mathf.PI / 2f;
                float k = Mathf.Cos(Mathf.PI / 5f) / Mathf.Cos(Mathf.Repeat(a, 2f * Mathf.PI / 5f) - Mathf.PI / 5f);
                float star = Mathf.Lerp(0.09f, 0.22f, (k - Mathf.Cos(Mathf.PI / 5f)) / (1f - Mathf.Cos(Mathf.PI / 5f)));
                if (r < star) c = Color.Lerp(new Color(0.95f, 0.65f, 0.1f), new Color(1f, 0.97f, 0.7f), Mathf.Clamp01(0.5f + (-x + y) * 4f));
                else if (r < star + 0.02f) c = Color.Lerp(c, new Color(0.55f, 0.3f, 0.02f), 0.55f);
            }
            float glint = Mathf.Exp(-Mathf.Pow((x + y + 0.12f) * 9f, 2f)) * Mathf.Clamp01((0.3f - r) * 6f);
            c = Color.Lerp(c, Color.white, glint * 0.55f);
            c.a = edge;
            return c;
        });
        SetPpu("Assets/Art/CoinHD.png", 240f / 0.89f);
        kCoin = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/CoinHD.png");

        // Soft shadow: a blurred dark ellipse (scaled flat at runtime).
        shadow = PicSprite("Assets/Art/Shadow.png", 64, (u, v) =>
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f, d = x * x + y * y;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
        });
    }

    static void SetPpu(string path, float ppu)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) < 0.01f) return;
        imp.spritePixelsPerUnit = ppu;
        imp.SaveAndReimport();
    }

    static Sprite KSprite(string path, float ppu, Vector2 pivot)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) throw new Exception("Missing art: " + path);
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        bool dirty = imp.textureType != TextureImporterType.Sprite || s.spriteMode != (int)SpriteImportMode.Single
            || Mathf.Abs(s.spritePixelsPerUnit - ppu) > 0.01f || s.spriteAlignment != (int)SpriteAlignment.Custom
            || s.spritePivot != pivot || imp.mipmapEnabled || imp.wrapMode != TextureWrapMode.Clamp || imp.textureCompression != TextureImporterCompression.Uncompressed;
        if (dirty)
        {
            imp.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spritePixelsPerUnit = ppu;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.mipmapEnabled = false;
            s.wrapMode = TextureWrapMode.Clamp;
            s.filterMode = FilterMode.Bilinear;
            imp.SetTextureSettings(s);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // =====================================================================
    // World helpers
    // =====================================================================
    static Transform Layer(Transform parent, string name, float factor)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        var s = t.gameObject.AddComponent<Scroller>();
        s.factor = factor;
        s.wrapWidth = 42f;
        return t;
    }

    static SpriteRenderer Quad(string name, Transform parent, Sprite sprite, Vector3 pos, Vector2 scale, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // =====================================================================
    // Sprites (generated, anti-aliased)
    // =====================================================================
    static void MakeSprites()
    {
        square = MakeSprite("Square", 64, 64, (x, y) => true, Vector4.zero);
        circle = MakeSprite("Circle", 128, 128, (x, y) => (x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f) <= 0.25f, Vector4.zero);
        rounded = MakeSprite("Rounded", 64, 128, (x, y) =>
        {
            const float r = 0.3f;
            float dx = Mathf.Max(Mathf.Abs(x - 0.5f) - (0.5f - r), 0f);
            float dy = Mathf.Max(Mathf.Abs(y - 0.5f) - (0.5f - r), 0f);
            return dx * dx + dy * dy <= r * r;
        }, new Vector4(22, 22, 22, 22));
        triangle = MakeSprite("Triangle", 64, 106.67f, (x, y) => y <= 1f - 2f * Mathf.Abs(x - 0.5f), Vector4.zero);
        diamond = MakeSprite("Diamond", 64, 64, (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) <= 0.49f, Vector4.zero);
        heart = MakeSprite("Heart", 128, 128, (x, y) =>
        {
            float hx = (x - 0.5f) * 2.5f, hy = (y - 0.45f) * 2.5f;
            float a = hx * hx + hy * hy - 1f;
            return a * a * a - hx * hx * hy * hy * hy <= 0f;
        }, Vector4.zero);
        magnet = MakeSprite("Magnet", 128, 128, (x, y) =>
        {
            float cx = x - 0.5f, cy = y - 0.55f;
            float d = Mathf.Sqrt(cx * cx + cy * cy);
            bool arc = cy >= 0f && d <= 0.42f && d >= 0.2f;
            bool legs = cy < 0f && y >= 0.08f && (Mathf.Abs(cx) <= 0.42f && Mathf.Abs(cx) >= 0.2f);
            return arc || legs;
        }, Vector4.zero);
        ring = MakeSprite("Ring", 256, 256, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
            return d <= 0.5f && d >= 0.45f;
        }, Vector4.zero);
        rocket = MakeSprite("Rocket", 128, 128, (x, y) =>
        {
            float ax = Mathf.Abs(x - 0.5f);
            bool body = y >= 0.22f && y <= 0.7f && ax <= 0.15f;
            bool nose = y > 0.7f && y <= 0.95f && ax <= 0.15f * Mathf.Sqrt(Mathf.Max(0f, 1f - (y - 0.7f) / 0.25f));
            bool fins = y >= 0.08f && y <= 0.4f && ax <= Mathf.Min(0.34f, 0.15f + (0.4f - y) * 0.75f);
            bool window = (x - 0.5f) * (x - 0.5f) + (y - 0.58f) * (y - 0.58f) <= 0.006f;
            return (body || nose || fins) && !window;
        }, Vector4.zero);
        flagUz = MakeFlag();
        // Icicle: a long pale-blue spike pointing down, brighter edge on the left.
        icicle = PicSprite("Assets/Art/Icicle.png", 128, (u, v) =>
        {
            float half = 0.2f * Mathf.Pow(v, 0.9f);            // wide at the top, sharp at the bottom
            float d = Mathf.Abs(u - 0.5f);
            if (d > half || v < 0.02f) return Color.clear;
            float k = (u - 0.5f + half) / (2f * half + 1e-4f);
            var c = Color.Lerp(new Color(0.85f, 0.97f, 1f), new Color(0.45f, 0.72f, 0.95f), k);
            if (d > half - 0.025f) c = new Color(0.3f, 0.55f, 0.85f);
            return c;
        });
        // Tumbleweed: a dry, tangled ball of twigs.
        tumble = PicSprite("Assets/Art/Tumbleweed.png", 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f, r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.47f) return Color.clear;
            float a = Mathf.Atan2(y, x);
            float twig = Mathf.Abs(Mathf.Sin(a * 7f + r * 38f)) * Mathf.Abs(Mathf.Sin(a * 5f - r * 29f + 1.3f));
            if (twig > 0.32f && r > 0.06f) return Color.clear;
            return Color.Lerp(new Color(0.42f, 0.27f, 0.12f), new Color(0.72f, 0.52f, 0.26f), r * 2f);
        });

        // Beehive pickup: golden dome with darker rings and a round dark entrance.
        hive = PicSprite("Assets/Art/Hive.png", 128, (u, v) =>
        {
            float x = (u - 0.5f) * 2f, y = v * 2f - 0.9f;           // dome centre near the bottom
            float r = x * x / 0.8f + Mathf.Max(0f, y) * Mathf.Max(0f, y) / 1.1f + Mathf.Min(0f, y) * Mathf.Min(0f, y) / 0.04f;
            if (v < 0.06f || r > 0.85f) return Color.clear;
            var c = new Color(1f, 0.76f, 0.2f);
            float band = Mathf.Repeat(v * 6.5f, 1f);
            if (band < 0.16f) c = new Color(0.82f, 0.5f, 0.08f);
            float hx = x, hy = v - 0.3f;
            if (hx * hx + hy * hy * 3f < 0.04f) c = new Color(0.3f, 0.16f, 0.05f);
            if (r > 0.72f) c = Color.Lerp(c, new Color(0.55f, 0.32f, 0.05f), 0.7f); // outline
            return c;
        });
        flagUk = FlagSprite("Assets/Art/FlagUk.png", (u, v) =>
        {
            // Union flag on a 60 x 30 grid
            float x = u * 30f, y = v * 30f;
            var navy = new Color(0f, 0.14f, 0.49f); var red = new Color(0.78f, 0.06f, 0.18f);
            float d1 = Mathf.Abs(30f * x - 60f * y) / 67.08f, d2 = Mathf.Abs(30f * x + 60f * y - 1800f) / 67.08f;
            float d = Mathf.Min(d1, d2);
            Color c = navy;
            if (d < 3f) c = Color.white;
            if (d < 1.2f) c = red;
            if (Mathf.Abs(x - 30f) < 5f || Mathf.Abs(y - 15f) < 5f) c = Color.white;
            if (Mathf.Abs(x - 30f) < 3f || Mathf.Abs(y - 15f) < 3f) c = red;
            return c;
        });
        flagRu = FlagSprite("Assets/Art/FlagRu.png", (u, v) =>
            v > 2f / 3f ? Color.white : v > 1f / 3f ? new Color(0f, 0.22f, 0.65f) : new Color(0.84f, 0.17f, 0.12f));
        // Two feathered wings around a small round body: the sky-run pickup.
        wings = MakeSprite("Wings", 128, 128, (x, y) =>
        {
            bool E(float cx, float cy, float rx, float ry) { float dx = (x - cx) / rx, dy = (y - cy) / ry; return dx * dx + dy * dy <= 1f; }
            if (E(0.5f, 0.5f, 0.11f, 0.13f)) return true;
            for (int s = -1; s <= 1; s += 2)
            {
                if (E(0.5f + s * 0.2f, 0.6f, 0.17f, 0.12f)) return true;
                if (E(0.5f + s * 0.27f, 0.48f, 0.17f, 0.09f)) return true;
                if (E(0.5f + s * 0.31f, 0.37f, 0.15f, 0.07f)) return true;
            }
            return false;
        }, Vector4.zero);
        shield = MakeSprite("Shield", 128, 128, (x, y) =>
        {
            float ax = Mathf.Abs(x - 0.5f);
            if (y > 0.92f || y < 0.04f) return false;
            if (y >= 0.45f) return ax <= 0.4f - (y > 0.82f ? (y - 0.82f) * 1.5f : 0f);
            return ax <= 0.4f * (y - 0.04f) / 0.41f;
        }, Vector4.zero);
    }

    /// <summary>Flag of Uzbekistan: blue / white / green with thin red lines, crescent and 12 stars.</summary>
    static Sprite MakeFlag()
    {
        const string path = "Assets/Art/FlagUz.png";
        const int w = 240, h = 120;
        var blue = new Color(0f, 0.6f, 0.71f); var green = new Color(0.12f, 0.71f, 0.23f); var red = new Color(0.81f, 0.07f, 0.15f);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        // star centres (in flag units, height = 1): rows of 3, 4, 5 from the top
        var stars = new List<Vector2>();
        int[] rowCount = { 3, 4, 5 };
        for (int r = 0; r < 3; r++)
            for (int k = 0; k < rowCount[r]; k++)
                stars.Add(new Vector2(0.98f - (rowCount[r] - 1 - k) * 0.1f, 0.93f - r * 0.085f));
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / h, v = (y + 0.5f) / h; // u in 0..2
            Color c = v > 2f / 3f + 0.017f ? blue : v > 2f / 3f - 0.017f ? red : v > 1f / 3f + 0.017f ? Color.white : v > 1f / 3f - 0.017f ? red : green;
            if (v > 2f / 3f + 0.017f)
            {
                float d1 = (u - 0.35f) * (u - 0.35f) + (v - 0.835f) * (v - 0.835f);
                float d2 = (u - 0.4f) * (u - 0.4f) + (v - 0.835f) * (v - 0.835f);
                if (d1 < 0.12f * 0.12f && d2 > 0.1f * 0.1f) c = Color.white;            // crescent
                foreach (var s in stars) if ((u - s.x) * (u - s.x) + (v - s.y) * (v - s.y) < 0.022f * 0.022f) c = Color.white;
            }
            tex.SetPixel(x, y, c);
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>2:1 flag from a colour function of (u 0..2, v 0..1).</summary>
    /// <summary>Square sprite from a colour function of (u, v) in 0..1, transparent where alpha is 0.</summary>
    static Sprite PicSprite(string path, int size, Func<float, float, Color> color)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, color((x + 0.5f) / size, (y + 0.5f) / size));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = size;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite FlagSprite(string path, Func<float, float, Color> color)
    {
        const int w = 240, h = 120;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, color((x + 0.5f) / h, (y + 0.5f) / h));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite MakeSprite(string name, int size, float ppu, Func<float, float, bool> inside, Vector4 border)
    {
        string path = $"Assets/Art/{name}.png";
        Directory.CreateDirectory("Assets/Art");
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        const int ss = 4;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int hits = 0;
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
                if (inside((x + (sx + 0.5f) / ss) / size, (y + (sy + 0.5f) / ss) / size)) hits++;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, hits / (float)(ss * ss)));
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.spriteBorder = border;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
