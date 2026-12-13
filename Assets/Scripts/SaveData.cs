using UnityEngine;

/// <summary>Persistent player profile stored in PlayerPrefs.</summary>
public static class SaveData
{
    const string P = "CR.";

    public static string PlayerName
    {
        get => PlayerPrefs.GetString(P + "name", "");
        set { PlayerPrefs.SetString(P + "name", value); PlayerPrefs.Save(); }
    }

    public static int BestScore { get => GetI("best"); set => SetI("best", value); }
    public static int BestDistance { get => GetI("bestDist"); set => SetI("bestDist", value); }
    public static int Wallet { get => GetI("wallet"); set => SetI("wallet", Mathf.Max(0, value)); }
    public static int Xp { get => GetI("xp"); set => SetI("xp", Mathf.Max(0, value)); }
    public static int GamesPlayed { get => GetI("games"); set => SetI("games", value); }

    public static int SelectedCharacter
    {
        get => Mathf.Clamp(GetI("char"), 0, GameData.Characters.Length - 1);
        set => SetI("char", value);
    }

    public static bool SoundOn { get => GetI("sfx", 1) == 1; set => SetI("sfx", value ? 1 : 0); }
    public static bool MusicOn { get => GetI("music", 1) == 1; set => SetI("music", value ? 1 : 0); }
    public static bool VibrationOn { get => GetI("vibe", 1) == 1; set => SetI("vibe", value ? 1 : 0); }

    public static bool IsUnlocked(int id) => id == 0 || GetI("unlock" + id) == 1;

    public static bool IsWorldUnlocked(int id) => GameData.Zone(id).free || GetI("world" + id) == 1;
    public static void UnlockWorld(int id) => SetI("world" + id, 1);
    public static int LastWorld { get => Mathf.Clamp(GetI("lastWorld", 1), 0, GameData.Zones.Length - 1); set => SetI("lastWorld", value); }
    public static int ShieldCharges { get => GetI("shields"); set => SetI("shields", Mathf.Max(0, value)); }
    public static void Unlock(int id) => SetI("unlock" + id, 1);

    /// <summary>Total XP needed to reach a level (level 1 = 0 XP).</summary>
    public static int XpForLevel(int level) => 300 * (level - 1) * level / 2;

    public static int LevelForXp(int xp)
    {
        int level = 1;
        while (xp >= XpForLevel(level + 1)) level++;
        return level;
    }

    public static int Level => LevelForXp(Xp);

    public static void ResetAll()
    {
        foreach (var key in new[] { "name", "best", "bestDist", "wallet", "xp", "games", "char", "sfx", "music", "vibe", "lastWorld", "shields" })
            PlayerPrefs.DeleteKey(P + key);
        for (int i = 0; i < GameData.Characters.Length; i++) PlayerPrefs.DeleteKey(P + "unlock" + i);
        for (int i = 0; i < GameData.Zones.Length; i++) PlayerPrefs.DeleteKey(P + "world" + i);
        PlayerPrefs.Save();
    }

    static int GetI(string key, int def = 0) => PlayerPrefs.GetInt(P + key, def);

    static void SetI(string key, int value)
    {
        PlayerPrefs.SetInt(P + key, value);
        PlayerPrefs.Save();
    }
}
