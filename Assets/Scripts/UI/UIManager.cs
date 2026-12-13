using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class ShopCard
{
    public Button button;
    public Image frame;
    public Image icon;
    public TMP_Text nameText;
    public TMP_Text priceText;
}

[System.Serializable]
public class WorldCard
{
    public Button button;
    public Image frame;
    public RawImage picture;
    public TMP_Text nameText;
    public TMP_Text infoText;
}

[System.Serializable]
public class ProgressRow
{
    public Image frame;
    public TMP_Text title;
    public TMP_Text info;
    public Image fill;
    public Button claim;
}

[System.Serializable]
public class UpgradeRow
{
    public TMP_Text title;
    public TMP_Text info;
    public Image[] pips;
    public Button buy;
}

[System.Serializable]
public class LeaderRow
{
    public Image frame;
    public TMP_Text rank, name, info, score;
}

[System.Serializable]
public class DailyBox
{
    public Image frame;
    public TMP_Text day, amount;
}

[System.Serializable]
public class PowerBar
{
    public GameObject root;
    public Image fill;
}

/// <summary>All screens: name entry, main menu, settings, character shop, HUD, pause and game over.</summary>
public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public UIPanel namePanel;
    public UIPanel menuPanel;
    public UIPanel settingsPanel;
    public UIPanel shopPanel;
    public UIPanel hudPanel;
    public UIPanel pausePanel;
    public UIPanel gameOverPanel;
    public UIPanel worldPanel;
    public UIPanel tasksPanel;
    public UIPanel upgradesPanel;
    public UIPanel boardPanel;
    public UIPanel revivePanel;
    [Header("Name")]
    public TMP_InputField nameInput;
    public TMP_Text nameError;
    public Button nameOk;

    [Header("Menu")]
    public TMP_Text menuName;
    public TMP_Text menuLevel;
    public TMP_Text menuXp;
    public Image xpFill;
    public TMP_Text menuWallet;
    public TMP_Text menuBest;
    public Button playButton;
    public Button shopButton;
    public Button settingsButton;
    public Button tasksButton;
    public Button upgradesButton;
    public Button boardButton;
    public GameObject tasksDot;

    [Header("Tasks")]
    public DailyBox[] dailyBoxes;
    public Button dailyClaim;
    public ProgressRow[] missionRows;
    public ProgressRow[] achievementRows;
    public TMP_Text tasksWallet;
    public Button tasksBack;

    [Header("Upgrades")]
    public UpgradeRow[] upgradeRows;
    public TMP_Text upgradesWallet;
    public Button upgradesBack;

    [Header("Leaderboard")]
    public LeaderRow[] leaderRows;
    public TMP_Text boardEmpty;
    public Button boardBack;

    [Header("Revive")]
    public Image reviveTimer;
    public Button reviveYes;
    public Button reviveNo;
    [Header("World picker")]
    public WorldCard[] worldCards;
    public TMP_Text worldMessage;
    public TMP_Text worldWallet;
    public Button worldBack;

    [Header("Settings")]
    public Button soundButton;
    public Button musicButton;
    public Button vibrationButton;
    public Button musicStyleButton;
    [Tooltip("UZ, EN, RU in Lang order.")]
    public Button[] langButtons;
    public Button renameButton;
    public Button resetButton;
    public Button settingsBack;

    [Header("Shop")]
    public ShopCard[] cards;
    public TMP_Text shopWallet;
    public TMP_Text shopTitle;
    [Tooltip("The previewed character's ability.")]
    public TMP_Text shopPerk;
    public Button shopAction;
    public Button shopBack;
    public TMP_Text shieldCount;
    public Button shieldBuy;
    public int shieldPrice = 100;

    [Header("HUD")]
    public TMP_Text hudDistance;
    public TMP_Text hudScore;
    public TMP_Text hudCoins;
    public RectTransform hudCoinsGroup;
    public Image[] hearts;
    public Button pauseButton;
    [Tooltip("One bar per Power, in enum order.")]
    public PowerBar[] powerBars;
    public TMP_Text comboText;
    public TMP_Text powerToast;
    public UIPanel zoneBanner;
    public TMP_Text zoneTitle;
    public TMP_Text zoneName;
    public TMP_Text hintText;

    [Header("Pause")]
    public Button resumeButton;
    public Button restartButton;
    public Button pauseMenuButton;

    [Header("Game Over")]
    public TMP_Text goTitle;
    public TMP_Text goStats;
    public TMP_Text goLevelUp;
    public Button retryButton;
    public Button goMenuButton;

    [Header("Colors")]
    public Color heartFull = new Color(1f, 0.25f, 0.35f);
    public Color heartEmpty = new Color(0f, 0f, 0f, 0.35f);
    public Color cardNormal = new Color(0.16f, 0.18f, 0.27f);
    public Color cardSelected = new Color(1f, 0.78f, 0.15f);
    public Color cardPreview = new Color(0.55f, 0.75f, 1f);
    public Color onColor = new Color(0.2f, 0.7f, 0.35f);
    public Color offColor = new Color(0.45f, 0.45f, 0.5f);

    GameManager gm;
    UIPanel[] screens;
    bool renameFromSettings;
    int shopPreview;
    float resetArmedUntil;
    Coroutine bannerRoutine, hintRoutine, toastRoutine;
    bool dailyShownThisSession;

    void Awake()
    {
        gm = GetComponentInParent<GameManager>();
        if (gm == null) gm = FindAnyObjectByType<GameManager>();
        screens = new[] { namePanel, menuPanel, settingsPanel, shopPanel, hudPanel, pausePanel, gameOverPanel, worldPanel, tasksPanel, upgradesPanel, boardPanel, revivePanel };

        Wire(nameOk, ConfirmName);
        nameInput.onSubmit.AddListener(_ => ConfirmName());
        Wire(playButton, ShowWorlds);
        for (int i = 0; i < worldCards.Length; i++)
        {
            int index = i;
            Wire(worldCards[i].button, () => PickWorld(index));
        }
        Wire(worldBack, () => { gm.PreviewWorld(SaveData.LastWorld); ShowMenu(); });
        Wire(shieldBuy, BuyShield);
        Wire(shopButton, ShowShop);
        Wire(settingsButton, ShowSettings);
        Wire(tasksButton, ShowTasks);
        Wire(upgradesButton, ShowUpgrades);
        Wire(boardButton, ShowBoard);
        Wire(tasksBack, ShowMenu);
        Wire(upgradesBack, ShowMenu);
        Wire(boardBack, ShowMenu);
        Wire(dailyClaim, () => { if (Progress.ClaimDaily() > 0) Sfx.Play(Sfx.Id.Reward); RefreshTasks(); });
        for (int i = 0; i < missionRows.Length; i++)
        {
            int slot = i;
            Wire(missionRows[i].claim, () => { if (Progress.ClaimMission(slot) > 0) Sfx.Play(Sfx.Id.Reward); RefreshTasks(); });
        }
        for (int i = 0; i < achievementRows.Length; i++)
        {
            int a = i;
            Wire(achievementRows[i].claim, () => { if (Progress.ClaimAchievement(a) > 0) Sfx.Play(Sfx.Id.Reward); RefreshTasks(); });
        }
        for (int i = 0; i < upgradeRows.Length; i++)
        {
            var p = (Power)i;
            Wire(upgradeRows[i].buy, () => { if (Progress.BuyUpgrade(p)) Sfx.Play(Sfx.Id.LevelUp); RefreshUpgrades(); });
        }
        Wire(reviveYes, () => gm.AcceptRevive());
        Wire(reviveNo, () => gm.DeclineRevive());
        Wire(soundButton, () => { SaveData.SoundOn = !SaveData.SoundOn; RefreshSettings(); });
        Wire(musicButton, () => { SaveData.MusicOn = !SaveData.MusicOn; Sfx.ApplyMusicSetting(); RefreshSettings(); });
        Wire(vibrationButton, () => { SaveData.VibrationOn = !SaveData.VibrationOn; RefreshSettings(); });
        Wire(musicStyleButton, () =>
        {
            // Auto → each style in turn → Auto
            int next = Sfx.Choice + 1;
            Sfx.Choice = next >= Sfx.StyleNames.Length ? -1 : next;
            if (!SaveData.MusicOn) { SaveData.MusicOn = true; Sfx.ApplyMusicSetting(); }
            RefreshSettings();
        });
        for (int i = 0; i < langButtons.Length; i++)
        {
            var lang = (Lang)i;
            Wire(langButtons[i], () => { Loc.Current = lang; RefreshSettings(); });
        }        Wire(renameButton, () => ShowName(true));
        Wire(resetButton, ResetProgress);
        Wire(settingsBack, ShowMenu);

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            Wire(cards[i].button, () => PreviewCharacter(index));
        }
        Wire(shopAction, ShopAction);
        Wire(shopBack, () => { gm.player.ApplyCharacter(SaveData.SelectedCharacter); ShowMenu(); });

        Wire(pauseButton, () => gm.Pause());
        Wire(resumeButton, () => gm.Resume());
        Wire(restartButton, () => gm.StartRun());
        Wire(pauseMenuButton, () => gm.QuitRunToMenu());
        Wire(retryButton, () => gm.StartRun());
        Wire(goMenuButton, () => gm.GoToMenu());

        GameInput.IsBlocked = pos =>
            pauseButton.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, pos, null);
    }

    static void Wire(Button b, System.Action action)
    {
        b.onClick.AddListener(() =>
        {
            Sfx.Play(Sfx.Id.Click);
            action();
        });
    }

    void Show(UIPanel panel)
    {
        foreach (var s in screens) if (s != panel) s.Hide();
        panel.Show();
    }

    // ---------- name ----------
    public void ShowName(bool fromSettings)
    {
        renameFromSettings = fromSettings;
        nameInput.text = SaveData.PlayerName;
        nameError.text = "";
        Show(namePanel);
    }

    void ConfirmName()
    {
        string n = nameInput.text.Trim();
        if (n.Length < 2 || n.Length > 14)
        {
            nameError.text = Loc.T("Ism 2 dan 14 tagacha harf bo'lsin");
            return;
        }
        SaveData.PlayerName = n;
        if (renameFromSettings) ShowSettings(); else ShowMenu();
    }

    // ---------- menu ----------
    public void ShowMenu()
    {
        if (string.IsNullOrEmpty(SaveData.PlayerName))
        {
            ShowName(false);
            return;
        }
        RefreshMenu();
        Show(menuPanel);
        // The first time the menu opens, show the daily gift if it is waiting.
        if (!dailyShownThisSession && Progress.DailyAvailable)
        {
            dailyShownThisSession = true;
            ShowTasks();
        }
    }

    void RefreshMenu()
    {
        int xp = SaveData.Xp;
        int level = SaveData.LevelForXp(xp);
        int from = SaveData.XpForLevel(level), to = SaveData.XpForLevel(level + 1);
        menuName.text = SaveData.PlayerName;
        menuLevel.text = Loc.F("DARAJA {0}", level);
        menuXp.text = $"{xp - from} / {to - from} XP";
        xpFill.fillAmount = (xp - from) / (float)(to - from);
        menuWallet.text = SaveData.Wallet.ToString("N0");
        tasksDot.SetActive(Progress.AnythingToClaim());
        menuBest.text = SaveData.BestScore > 0 ? Loc.F("Rekord: {0}   •   Eng uzoq: {1} m", SaveData.BestScore.ToString("N0"), SaveData.BestDistance.ToString("N0")) : Loc.T("Birinchi yugurishingizga omad!");
    }

    // ---------- world picker ----------
    void ShowWorlds()
    {
        worldMessage.text = Loc.T("Fasllar bepul. Zonalar tanga bilan ochiladi va ko'proq tanga beradi.");
        RefreshWorlds();
        Show(worldPanel);
    }

    void RefreshWorlds()
    {
        worldWallet.text = SaveData.Wallet.ToString("N0");
        for (int i = 0; i < worldCards.Length && i < GameData.Zones.Length; i++)
        {
            var z = GameData.Zone(i);
            var c = worldCards[i];
            bool open = SaveData.IsWorldUnlocked(i);
            c.nameText.text = Loc.T(z.name);
            if (z.free) c.infoText.text = Loc.T(z.subtitle);
            else c.infoText.text = open ? Loc.T(z.subtitle) : "<color=#FFD23F>" + Loc.F("{0} tanga", z.price.ToString("N0")) + "</color>";
            var cardsPics = gm.world.cardPictures;
            var tint = z.tint;
            if (cardsPics != null && i < cardsPics.Length && cardsPics[i] != null)
            {
                // Baked from the world's layered scenery: tints are already in the picture.
                c.picture.texture = cardsPics[i];
                c.picture.uvRect = new Rect(0.05f, 0.145f, 0.85f, 0.7f);
                tint = Color.white;
            }
            else
            {
                var pic = gm.world.backdrops[Mathf.Clamp(z.backdrop, 0, gm.world.backdrops.Length - 1)];
                c.picture.texture = pic.texture;
                c.picture.uvRect = new Rect(0f, 0.3f, 1f, 0.42f);
            }
            c.picture.color = open ? tint : tint * new Color(0.35f, 0.35f, 0.4f, 1f);
            c.frame.color = i == SaveData.LastWorld ? cardSelected : open ? cardNormal : new Color(0.1f, 0.11f, 0.16f);
        }
    }

    void PickWorld(int index)
    {
        var z = GameData.Zone(index);
        gm.PreviewWorld(index);
        if (SaveData.IsWorldUnlocked(index))
        {
            gm.StartRun(index);
            return;
        }
        if (SaveData.Wallet >= z.price)
        {
            SaveData.Wallet -= z.price;
            SaveData.UnlockWorld(index);
            SaveData.LastWorld = index;
            Sfx.Play(Sfx.Id.LevelUp);
            worldMessage.text = "<color=#7CFC9A>" + Loc.F("{0} ochildi!", Loc.T(z.name)) + "</color> " + Loc.T("Bosib o'ynang.");
        }
        else worldMessage.text = Loc.F("{0} uchun yana <color=#FFD23F>{1} tanga</color> kerak.", Loc.T(z.name), (z.price - SaveData.Wallet).ToString("N0"));
        RefreshWorlds();
    }

    // ---------- settings ----------
    void ShowSettings()
    {
        resetArmedUntil = 0f;
        RefreshSettings();
        Show(settingsPanel);
    }

    void RefreshSettings()
    {
        SetToggle(soundButton, "Ovoz", SaveData.SoundOn);
        SetToggle(musicButton, "Musiqa", SaveData.MusicOn);
        SetToggle(vibrationButton, "Tebranish", SaveData.VibrationOn);
        resetButton.GetComponentInChildren<TMP_Text>().text =
            Loc.T(Time.unscaledTime < resetArmedUntil ? "Rostdan o'chirilsinmi? Yana bosing" : "Progressni o'chirish");
        musicStyleButton.GetComponentInChildren<TMP_Text>().text =
            Loc.T("Musiqa turi") + ": " + Loc.T(Sfx.Choice < 0 ? "Avtomatik" : Sfx.StyleNames[Sfx.Choice]);
        for (int i = 0; i < langButtons.Length; i++)
            langButtons[i].GetComponent<Image>().color = (int)Loc.Current == i ? cardSelected : offColor;
    }

    void SetToggle(Button b, string label, bool on)
    {
        b.GetComponentInChildren<TMP_Text>().text = Loc.T(label) + ": " + Loc.T(on ? "YONIQ" : "O'CHIQ");
        b.GetComponent<Image>().color = on ? onColor : offColor;
    }

    void ResetProgress()
    {
        if (Time.unscaledTime > resetArmedUntil)
        {
            resetArmedUntil = Time.unscaledTime + 3f;
            RefreshSettings();
            return;
        }
        SaveData.ResetAll();
        Progress.ResetAll();
        Sfx.ApplyMusicSetting();
        gm.player.ApplyCharacter(0);
        ShowName(false);
    }

    // ---------- shop ----------
    void ShowShop()
    {
        shopPreview = SaveData.SelectedCharacter;
        RefreshShop();
        Show(shopPanel);
    }

    void PreviewCharacter(int index)
    {
        shopPreview = index;
        gm.player.ApplyCharacter(index);
        RefreshShop();
    }

    void ShopAction()
    {
        var def = GameData.Characters[shopPreview];
        if (SaveData.IsUnlocked(shopPreview))
        {
            SaveData.SelectedCharacter = shopPreview;
        }
        else if (SaveData.Wallet >= def.price)
        {
            SaveData.Wallet -= def.price;
            SaveData.Unlock(shopPreview);
            SaveData.SelectedCharacter = shopPreview;
            Sfx.Play(Sfx.Id.LevelUp);
        }
        RefreshShop();
    }

    void BuyShield()
    {
        if (SaveData.Wallet < shieldPrice) return;
        SaveData.Wallet -= shieldPrice;
        SaveData.ShieldCharges++;
        Sfx.Play(Sfx.Id.Magnet);
        RefreshShop();
    }

    void RefreshShop()
    {
        shopWallet.text = SaveData.Wallet.ToString("N0");
        shieldCount.text = Loc.F("Qalqon: <b>{0}</b> ta", SaveData.ShieldCharges);
        shieldBuy.interactable = SaveData.Wallet >= shieldPrice;
        shieldBuy.GetComponent<Image>().color = SaveData.Wallet >= shieldPrice ? onColor : offColor;
        for (int i = 0; i < cards.Length && i < GameData.Characters.Length; i++)
        {
            var def = GameData.Characters[i];
            var c = cards[i];
            c.nameText.text = def.name;
            bool unlocked = SaveData.IsUnlocked(i);
            c.icon.color = unlocked ? Color.white : new Color(0.55f, 0.57f, 0.65f);
            c.priceText.text = i == SaveData.SelectedCharacter ? Loc.T("TANLANGAN") : unlocked ? Loc.T("Ochiq") : def.price.ToString("N0");
            c.frame.color = i == SaveData.SelectedCharacter ? cardSelected : i == shopPreview ? cardPreview : cardNormal;
        }

        var p = GameData.Characters[shopPreview];
        shopTitle.text = p.name;
        if (shopPerk) shopPerk.text = Loc.T("Qobiliyat") + ": <color=#FFD23F>" + Loc.T(p.perk) + "</color>";
        var label = shopAction.GetComponentInChildren<TMP_Text>();
        var img = shopAction.GetComponent<Image>();
        if (shopPreview == SaveData.SelectedCharacter) { label.text = Loc.T("TANLANGAN"); img.color = offColor; shopAction.interactable = false; }
        else if (SaveData.IsUnlocked(shopPreview)) { label.text = Loc.T("TANLASH"); img.color = onColor; shopAction.interactable = true; }
        else if (SaveData.Wallet >= p.price) { label.text = Loc.F("SOTIB OLISH: {0}", p.price.ToString("N0")); img.color = cardSelected; shopAction.interactable = true; }
        else { label.text = Loc.F("YETMAYDI: {0} tanga", (p.price - SaveData.Wallet).ToString("N0")); img.color = offColor; shopAction.interactable = false; }
    }

    // ---------- HUD ----------
    public void ShowHud()
    {
        Show(hudPanel);
        powerToast.transform.parent.gameObject.SetActive(false);
        zoneBanner.Hide();
        UpdateHud();
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(ShowHint());
    }

    /// <summary>Banner with the world's name at the start of a run.</summary>
    public void ShowWorldBanner(int world)
    {
        var z = GameData.Zone(world);
        zoneTitle.text = Loc.T(z.name).ToUpper();
        zoneName.text = z.free ? Loc.T(z.subtitle) : Loc.F("{0} bonus", Loc.T(z.subtitle));
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine());
    }

    IEnumerator ShowHint()
    {
        hintText.text = Loc.T("Teging — sakrash   •   Pastga suring — sirpanish   •   Ikki marta teging — qo'sh sakrash");
        hintText.gameObject.SetActive(true);
        hintText.alpha = 1f;
        yield return new WaitForSeconds(3f);
        for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 2f)
        {
            hintText.alpha = a;
            yield return null;
        }
        hintText.gameObject.SetActive(false);
    }

    public void UpdateHud()
    {
        hudDistance.text = $"{Mathf.FloorToInt(gm.Distance):N0} m";
        hudScore.text = Loc.F("Ochko: {0}", gm.Score.ToString("N0"));
        hudCoins.text = gm.Coins.ToString("N0");
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(i < gm.maxLives);
            hearts[i].color = i < gm.Lives ? heartFull : heartEmpty;
        }
        for (int i = 0; i < powerBars.Length; i++)
        {
            var p = (Power)i;
            bool on = gm.IsActive(p);
            if (powerBars[i].root.activeSelf != on) powerBars[i].root.SetActive(on);
            if (on) powerBars[i].fill.fillAmount = gm.PowerFraction(p);
        }
        bool combo = gm.Combo >= 5;
        var chip = comboText.transform.parent.gameObject;
        if (chip.activeSelf != combo) chip.SetActive(combo);
        if (combo)
        {
            comboText.text = Loc.F("KOMBO {0}", gm.Combo) + (gm.ComboMultiplier > 1 ? $"  <color=#FFD23F>x{gm.ComboMultiplier}</color>" : "");
            chip.transform.localScale = Vector3.MoveTowards(chip.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 2f);
        }        hudCoinsGroup.localScale = Vector3.MoveTowards(hudCoinsGroup.localScale, Vector3.one, Time.unscaledDeltaTime * 2f);
    }

    public void PunchCoins() => hudCoinsGroup.localScale = Vector3.one * 1.2f;

    public void PunchCombo() => comboText.transform.parent.localScale = Vector3.one * 1.4f;

    static readonly string[] PowerToasts = { "MAGNIT!", "QALQON!", "x2 TANGA!", "RAKETA!", "SUPER SAKRASH!", "OSMON YO'LI!", "QUVLOVCHI!" };

    /// <summary>Start: warn not to fall. End: the player may drop to the ground again.</summary>
    public void ShowSkyBanner(bool start)
    {
        zoneTitle.text = Loc.T(start ? "OSMON YO'LI!" : "YERGA QAYTISH");
        zoneName.text = Loc.T(start ? "Pastga tushmang!" : "Endi tushsangiz bo'ladi");
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine());
    }

    /// <summary>Bee chase banners: 0 = it starts, 1 = first hit (swarm is close), 2 = escaped.</summary>
    public void ShowChaseBanner(int stage)
    {
        string[] titles = { "QUVLOVCHI!", "ARILAR YAQIN!", "QUTULDINGIZ!" };
        string[] subs = { "Ari to'dasi ortingizda! 2 marta urilmang", "Yana urilsangiz ushlaydi", "+{0} tanga" };
        zoneTitle.text = Loc.T(titles[stage]);
        zoneName.text = stage == 2 ? Loc.F(subs[2], gm.chaseReward) : Loc.T(subs[stage]);
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine());
    }

    /// <summary>Short message in the middle of the screen (weather changes).</summary>
    public void ShowToast(string text)
    {
        if (State() != hudPanel) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(Toast(text));
    }

    UIPanel State() => hudPanel.gameObject.activeInHierarchy ? hudPanel : null;

    public void ShowPowerToast(Power p)
    {
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(Toast(Loc.T(PowerToasts[(int)p])));
    }

    IEnumerator Toast(string text)
    {
        var chip = powerToast.transform.parent;
        var group = chip.GetComponent<CanvasGroup>();
        powerToast.text = text;
        chip.gameObject.SetActive(true);
        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
        {
            group.alpha = t < 0.9f ? 1f : 1f - (t - 0.9f) / 0.3f;
            chip.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.25f - t) * 2f);
            yield return null;
        }
        chip.gameObject.SetActive(false);
    }

    // ---------- revive ----------
    public void ShowRevive(int price)
    {
        reviveYes.GetComponentInChildren<TMP_Text>().text = Loc.F("DAVOM ETISH: {0}", price == 0 ? Loc.T("BEPUL") : price.ToString("N0"));
        reviveTimer.fillAmount = 1f;
        Show(revivePanel);
    }

    public void UpdateRevive(float secondsLeft) => reviveTimer.fillAmount = secondsLeft / gm.reviveWindow;

    // ---------- tasks: daily gift, missions, achievements ----------
    void ShowTasks()
    {
        RefreshTasks();
        Show(tasksPanel);
    }

    void RefreshTasks()
    {
        tasksWallet.text = SaveData.Wallet.ToString("N0");
        int day = Progress.DailyDay;
        bool canClaim = Progress.DailyAvailable;
        for (int i = 0; i < dailyBoxes.Length; i++)
        {
            int d = i + 1;
            var b = dailyBoxes[i];
            b.day.text = Loc.F("{0}-kun", d);
            b.amount.text = Progress.DailyReward(d).ToString();
            bool past = d < day || (d == day && !canClaim);
            b.frame.color = d == day && canClaim ? new Color(0.95f, 0.45f, 0.2f) : past ? new Color(0.2f, 0.5f, 0.3f) : cardNormal;
        }
        SetClaim(dailyClaim, canClaim, canClaim ? Loc.F("OLISH +{0}", Progress.DailyReward(day)) : Loc.T("Ertaga qayting"));

        var missions = Progress.TodayMissions();
        for (int i = 0; i < missionRows.Length && i < missions.Length; i++)
        {
            var m = missions[i];
            var r = missionRows[i];
            int v = Progress.MissionProgress(i);
            bool done = v >= m.target, claimed = Progress.MissionClaimed(i);
            r.title.text = Loc.T(m.text);
            r.info.text = claimed ? "<color=#7CFC9A>" + Loc.T("Bajarildi") + "</color>" : $"{v:N0} / {m.target:N0}";
            r.fill.fillAmount = Mathf.Clamp01(v / (float)m.target);
            SetClaim(r.claim, done && !claimed, claimed ? Loc.T("OLINDI") : $"+{m.reward}");
        }

        for (int i = 0; i < achievementRows.Length && i < Progress.Achievements.Length; i++)
        {
            var a = Progress.Achievements[i];
            var r = achievementRows[i];
            int v = Mathf.Min(a.value(), a.target);
            bool done = Progress.AchDone(i), claimed = Progress.AchClaimed(i);
            r.title.text = Loc.T(a.title);
            r.info.text = $"{Loc.T(a.text)}  •  {v:N0}/{a.target:N0}";
            r.fill.fillAmount = Mathf.Clamp01(v / (float)a.target);
            r.frame.color = claimed ? new Color(0.17f, 0.32f, 0.24f) : cardNormal;
            SetClaim(r.claim, done && !claimed, claimed ? "OK" : $"+{a.reward}");
        }
        tasksDot.SetActive(Progress.AnythingToClaim());
    }

    void SetClaim(Button b, bool active, string label)
    {
        b.interactable = active;
        b.GetComponent<Image>().color = active ? onColor : offColor;
        b.GetComponentInChildren<TMP_Text>().text = label;
    }

    // ---------- upgrades ----------
    static readonly string[] PowerHelp =
    {
        "Tangalarni o'ziga tortadi", "Bitta urilishdan saqlaydi", "Har bir tanga ikki baravar",
        "Osmonda uchib, tanga teradi", "Balandroq va 3 marta sakrash",
    };

    void ShowUpgrades()
    {
        RefreshUpgrades();
        Show(upgradesPanel);
    }

    void RefreshUpgrades()
    {
        upgradesWallet.text = SaveData.Wallet.ToString("N0");
        for (int i = 0; i < upgradeRows.Length; i++)
        {
            var p = (Power)i;
            var r = upgradeRows[i];
            int lvl = Progress.UpgradeLevel(p);
            r.title.text = Loc.T(Progress.PowerNames[i]);
            r.info.text = $"{Loc.T(PowerHelp[i])}  •  <color=#FFD23F>{Loc.F("{0} soniya", Progress.Duration(p).ToString("0.#"))}</color>";
            for (int k = 0; k < r.pips.Length; k++) r.pips[k].color = k < lvl ? cardSelected : new Color(1f, 1f, 1f, 0.15f);
            if (lvl >= Progress.MaxUpgrade) SetClaim(r.buy, false, Loc.T("MAKSIMAL"));
            else
            {
                int price = Progress.UpgradePrice(p);
                bool can = SaveData.Wallet >= price;
                SetClaim(r.buy, can, Loc.F("YAXSHILASH: {0}", price.ToString("N0")));
            }
        }
    }

    // ---------- leaderboard ----------
    void ShowBoard()
    {
        var list = Progress.Leaderboard();
        boardEmpty.gameObject.SetActive(list.Count == 0);
        for (int i = 0; i < leaderRows.Length; i++)
        {
            var r = leaderRows[i];
            bool has = i < list.Count;
            r.frame.gameObject.SetActive(has);
            if (!has) continue;
            var e = list[i];
            r.rank.text = (i + 1).ToString();
            r.rank.color = i == 0 ? cardSelected : i == 1 ? new Color(0.85f, 0.88f, 0.95f) : i == 2 ? new Color(0.95f, 0.6f, 0.35f) : Color.white;
            r.name.text = e.name;
            r.info.text = $"{e.distance:N0} m  •  {Loc.T(GameData.Zone(e.world).name)}";
            r.score.text = e.score.ToString("N0");
        }
        Show(boardPanel);
    }

    public void ShowStageBanner(int stage)
    {
        zoneTitle.text = Loc.F("{0}-BOSQICH", stage + 1);
        zoneName.text = Loc.T("Tezlik oshdi!");
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine());
    }

    IEnumerator BannerRoutine()
    {
        zoneBanner.Show();
        yield return new WaitForSeconds(2.2f);
        zoneBanner.Hide();
    }

    // ---------- pause / game over ----------
    public void ShowPause() => Show(pausePanel);

    public void ShowGameOver(RunResult r)
    {
        goTitle.text = Loc.T(r.newBest ? "YANGI REKORD!" : r.fellFromSky ? "OSMONDAN YIQILDINGIZ" : r.caughtByChaser ? "ARILAR YETIB OLDI!" : "O'YIN TUGADI");
        goStats.text =
            $"{Loc.T("Masofa")}: <b>{r.distance:N0} m</b>\n" +
            $"{Loc.T("Tangalar")}: <b>{r.coins:N0}</b>" + (r.bonusCoins > 0 ? $" <color=#FFD23F>+{Loc.F("{0} bonus", r.bonusCoins.ToString("N0"))}</color>" : "") + "\n" +
            $"{Loc.T("Ochko")}: <b>{r.score:N0}</b>\n" +
            $"{Loc.T("Rekord")}: <b>{r.best:N0}</b>\n" +
            (r.maxCombo >= 5 ? $"{Loc.T("Eng katta kombo")}: <b>{r.maxCombo}</b>\n" : "") +
            (r.rank > 0 ? $"<color=#FFD23F>{Loc.F("Reytingda {0}-o'rin!", r.rank)}</color>\n" : "") +
            $"<color=#7FD4FF>+{r.xpGained:N0} XP</color>";
        bool leveled = r.levelAfter > r.levelBefore;
        goLevelUp.gameObject.SetActive(leveled);
        if (leveled) goLevelUp.text = Loc.F("YANGI DARAJA: {0}!  +{1} tanga", r.levelAfter, r.levelReward.ToString("N0"));
        Show(gameOverPanel);
    }
}
