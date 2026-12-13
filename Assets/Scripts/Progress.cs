using System;
using System.Collections.Generic;
using UnityEngine;

public enum Stat { Distance, Coins, Jumps, Slides, Gems, PowerUps, Runs, Combo }

/// <summary>What one run produced, fed into missions, achievements and the leaderboard.</summary>
public struct RunStats
{
    public int distance, coins, jumps, slides, gems, powerUps, maxCombo, score, world;
}

public class MissionDef
{
    public Stat stat;
    public int target, reward;
    public bool singleRun; // must be done in one run (otherwise adds up during the day)
    public string text;
}

public class AchievementDef
{
    public string id, title, text;
    public int reward;
    public Func<int> value;
    public int target;
}

public struct LeaderEntry
{
    public string name;
    public int score, distance, world;
}

public enum Power { Magnet, Shield, Double, Rocket, Boots, Sky, Chase }

/// <summary>Daily missions, daily login reward, achievements, local leaderboard and power-up upgrades.</summary>
public static class Progress
{
    const string P = "CR.";

    // =====================================================================
    // Lifetime stats
    // =====================================================================
    public static int Total(Stat s) => PlayerPrefs.GetInt(P + "tot." + s, 0);
    static void AddTotal(Stat s, int v) => PlayerPrefs.SetInt(P + "tot." + s, Total(s) + v);
    public static int BestCombo => PlayerPrefs.GetInt(P + "bestCombo", 0);

    // =====================================================================
    // Daily missions: 3 per day, chosen from the date
    // =====================================================================
    static readonly MissionDef[] MissionPool =
    {
        new MissionDef { stat = Stat.Distance, target = 1500, reward = 60,  text = "Bugun jami 1 500 m yugur" },
        new MissionDef { stat = Stat.Distance, target = 600,  reward = 80,  text = "Bitta yugurishda 600 m", singleRun = true },
        new MissionDef { stat = Stat.Coins,    target = 150,  reward = 60,  text = "Bugun 150 ta tanga ter" },
        new MissionDef { stat = Stat.Coins,    target = 60,   reward = 70,  text = "Bitta yugurishda 60 tanga", singleRun = true },
        new MissionDef { stat = Stat.Jumps,    target = 80,   reward = 50,  text = "80 marta sakra" },
        new MissionDef { stat = Stat.Slides,   target = 25,   reward = 50,  text = "25 marta sirpanib o't" },
        new MissionDef { stat = Stat.Gems,     target = 5,    reward = 70,  text = "5 ta olmos ter" },
        new MissionDef { stat = Stat.PowerUps, target = 4,    reward = 60,  text = "4 ta kuch (bonus) ol" },
        new MissionDef { stat = Stat.Runs,     target = 5,    reward = 40,  text = "5 marta o'yna" },
        new MissionDef { stat = Stat.Combo,    target = 30,   reward = 80,  text = "30 lik kombo yig'", singleRun = true },
    };

    static string Today => DateTime.Now.ToString("yyyyMMdd");

    public static MissionDef[] TodayMissions()
    {
        var rng = new System.Random(int.Parse(Today));
        var picked = new List<int>();
        while (picked.Count < 3)
        {
            int i = rng.Next(MissionPool.Length);
            if (!picked.Contains(i)) picked.Add(i);
        }
        return new[] { MissionPool[picked[0]], MissionPool[picked[1]], MissionPool[picked[2]] };
    }

    static string MKey(int slot) => P + "m." + Today + "." + slot;
    public static int MissionProgress(int slot) => PlayerPrefs.GetInt(MKey(slot), 0);
    public static bool MissionClaimed(int slot) => PlayerPrefs.GetInt(MKey(slot) + ".c", 0) == 1;
    public static bool MissionDone(int slot) => MissionProgress(slot) >= TodayMissions()[slot].target;

    public static int ClaimMission(int slot)
    {
        if (!MissionDone(slot) || MissionClaimed(slot)) return 0;
        int r = TodayMissions()[slot].reward;
        PlayerPrefs.SetInt(MKey(slot) + ".c", 1);
        SaveData.Wallet += r;
        return r;
    }

    // =====================================================================
    // Daily login reward
    // =====================================================================
    static readonly int[] DailyRewards = { 50, 75, 100, 150, 200, 300, 500 };

    public static bool DailyAvailable => PlayerPrefs.GetString(P + "daily.last", "") != Today;

    /// <summary>Day of the streak the next claim would be (1..7).</summary>
    public static int DailyDay
    {
        get
        {
            string last = PlayerPrefs.GetString(P + "daily.last", "");
            int streak = PlayerPrefs.GetInt(P + "daily.streak", 0);
            if (last == Today) return Mathf.Clamp(streak, 1, 7);
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
            return last == yesterday ? Mathf.Min(streak + 1, 7) : 1;
        }
    }

    public static int DailyReward(int day) => DailyRewards[Mathf.Clamp(day, 1, 7) - 1];

    public static int ClaimDaily()
    {
        if (!DailyAvailable) return 0;
        int day = DailyDay;
        int r = DailyReward(day);
        PlayerPrefs.SetString(P + "daily.last", Today);
        PlayerPrefs.SetInt(P + "daily.streak", day);
        SaveData.Wallet += r;
        return r;
    }

    // =====================================================================
    // Achievements
    // =====================================================================
    static int Count(Func<int, bool> f, int n) { int c = 0; for (int i = 0; i < n; i++) if (f(i)) c++; return c; }

    public static readonly AchievementDef[] Achievements =
    {
        new AchievementDef { id = "run1",   title = "Birinchi qadam",  text = "1 marta o'yna",              reward = 30,   target = 1,     value = () => Total(Stat.Runs) },
        new AchievementDef { id = "d1000",  title = "Ming metr",       text = "Bitta yugurishda 1 000 m",   reward = 100,  target = 1000,  value = () => SaveData.BestDistance },
        new AchievementDef { id = "d3000",  title = "Marafonchi",      text = "Bitta yugurishda 3 000 m",   reward = 400,  target = 3000,  value = () => SaveData.BestDistance },
        new AchievementDef { id = "c1000",  title = "Tanga ovchisi",   text = "Jami 1 000 tanga ter",       reward = 150,  target = 1000,  value = () => Total(Stat.Coins) },
        new AchievementDef { id = "c10000", title = "Boy-badavlat",    text = "Jami 10 000 tanga ter",      reward = 800,  target = 10000, value = () => Total(Stat.Coins) },
        new AchievementDef { id = "j500",   title = "Sakrovchi",       text = "Jami 500 marta sakra",       reward = 120,  target = 500,   value = () => Total(Stat.Jumps) },
        new AchievementDef { id = "combo50",title = "Kombo ustasi",    text = "50 lik kombo yig'",          reward = 200,  target = 50,    value = () => BestCombo },
        new AchievementDef { id = "chars3", title = "Jamoa",           text = "3 ta personaj och",          reward = 200,  target = 3,     value = () => Count(SaveData.IsUnlocked, GameData.Characters.Length) },
        new AchievementDef { id = "zones",  title = "Sayyoh",          text = "Barcha 8 dunyoni och",       reward = 1000, target = 8,     value = () => Count(SaveData.IsWorldUnlocked, GameData.Zones.Length) },
        new AchievementDef { id = "lvl10",  title = "Tajribali",       text = "10-darajaga chiq",           reward = 500,  target = 10,    value = () => SaveData.Level },
    };

    public static bool AchClaimed(int i) => PlayerPrefs.GetInt(P + "ach." + Achievements[i].id, 0) == 1;
    public static bool AchDone(int i) => Achievements[i].value() >= Achievements[i].target;

    public static int ClaimAchievement(int i)
    {
        if (!AchDone(i) || AchClaimed(i)) return 0;
        PlayerPrefs.SetInt(P + "ach." + Achievements[i].id, 1);
        SaveData.Wallet += Achievements[i].reward;
        return Achievements[i].reward;
    }

    /// <summary>Anything waiting to be claimed (for the red dot on the menu button).</summary>
    public static bool AnythingToClaim()
    {
        if (DailyAvailable) return true;
        for (int s = 0; s < 3; s++) if (MissionDone(s) && !MissionClaimed(s)) return true;
        for (int i = 0; i < Achievements.Length; i++) if (AchDone(i) && !AchClaimed(i)) return true;
        return false;
    }

    // =====================================================================
    // Leaderboard (this device, top 10)
    // =====================================================================
    public static List<LeaderEntry> Leaderboard()
    {
        var list = new List<LeaderEntry>();
        string raw = PlayerPrefs.GetString(P + "board", "");
        foreach (var line in raw.Split('\n'))
        {
            var f = line.Split('|');
            if (f.Length < 4) continue;
            list.Add(new LeaderEntry { name = f[0], score = int.Parse(f[1]), distance = int.Parse(f[2]), world = int.Parse(f[3]) });
        }
        return list;
    }

    /// <summary>Adds a run; returns its rank (1-based) or 0 if it did not make the top 10.</summary>
    static int AddToBoard(LeaderEntry e)
    {
        var list = Leaderboard();
        list.Add(e);
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > 10) list.RemoveRange(10, list.Count - 10);
        var parts = new List<string>();
        foreach (var x in list) parts.Add($"{x.name.Replace("|", "")}|{x.score}|{x.distance}|{x.world}");
        PlayerPrefs.SetString(P + "board", string.Join("\n", parts));
        int rank = list.IndexOf(e);
        return rank >= 0 ? rank + 1 : 0;
    }

    // =====================================================================
    // Power-up upgrades
    // =====================================================================
    public const int MaxUpgrade = 5;
    public static readonly string[] PowerNames = { "Magnit", "Qalqon", "x2 Tanga", "Raketa", "Super sakrash", "Osmon yo'li", "Quvlovchi" };
    static readonly float[] BaseDuration = { 8f, 15f, 10f, 4f, 10f, 18f, 15f };

    public static int UpgradeLevel(Power p) => PlayerPrefs.GetInt(P + "up." + p, 0);
    public static float Duration(Power p) => BaseDuration[(int)p] * (1f + 0.25f * UpgradeLevel(p));
    public static int UpgradePrice(Power p) => 150 * (UpgradeLevel(p) + 1) * (UpgradeLevel(p) + 1);

    public static bool BuyUpgrade(Power p)
    {
        int lvl = UpgradeLevel(p);
        if (lvl >= MaxUpgrade || SaveData.Wallet < UpgradePrice(p)) return false;
        SaveData.Wallet -= UpgradePrice(p);
        PlayerPrefs.SetInt(P + "up." + p, lvl + 1);
        PlayerPrefs.Save();
        return true;
    }

    // =====================================================================
    // End of run
    // =====================================================================
    /// <summary>Records a finished run. Returns the leaderboard rank (0 = not in top 10).</summary>
    public static int RecordRun(RunStats r)
    {
        AddTotal(Stat.Distance, r.distance);
        AddTotal(Stat.Coins, r.coins);
        AddTotal(Stat.Jumps, r.jumps);
        AddTotal(Stat.Slides, r.slides);
        AddTotal(Stat.Gems, r.gems);
        AddTotal(Stat.PowerUps, r.powerUps);
        AddTotal(Stat.Runs, 1);
        if (r.maxCombo > BestCombo) PlayerPrefs.SetInt(P + "bestCombo", r.maxCombo);

        var missions = TodayMissions();
        for (int s = 0; s < 3; s++)
        {
            var m = missions[s];
            int v = Value(m.stat, r);
            int cur = MissionProgress(s);
            int next = m.singleRun ? Mathf.Max(cur, v) : cur + v;
            PlayerPrefs.SetInt(MKey(s), Mathf.Min(next, m.target));
        }

        int rank = r.score > 0
            ? AddToBoard(new LeaderEntry { name = SaveData.PlayerName, score = r.score, distance = r.distance, world = r.world })
            : 0;
        PlayerPrefs.Save();
        return rank;
    }

    static int Value(Stat s, RunStats r)
    {
        switch (s)
        {
            case Stat.Distance: return r.distance;
            case Stat.Coins: return r.coins;
            case Stat.Jumps: return r.jumps;
            case Stat.Slides: return r.slides;
            case Stat.Gems: return r.gems;
            case Stat.PowerUps: return r.powerUps;
            case Stat.Runs: return 1;
            case Stat.Combo: return r.maxCombo;
        }
        return 0;
    }

    /// <summary>Clears everything this class stores (used by "reset progress").</summary>
    public static void ResetAll()
    {
        foreach (Stat s in Enum.GetValues(typeof(Stat))) PlayerPrefs.DeleteKey(P + "tot." + s);
        foreach (Power p in Enum.GetValues(typeof(Power))) PlayerPrefs.DeleteKey(P + "up." + p);
        foreach (var a in Achievements) PlayerPrefs.DeleteKey(P + "ach." + a.id);
        foreach (var k in new[] { "bestCombo", "board", "daily.last", "daily.streak" }) PlayerPrefs.DeleteKey(P + k);
        for (int s = 0; s < 3; s++) { PlayerPrefs.DeleteKey(MKey(s)); PlayerPrefs.DeleteKey(MKey(s) + ".c"); }
        PlayerPrefs.Save();
    }
}
