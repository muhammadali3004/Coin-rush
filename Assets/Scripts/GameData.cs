using UnityEngine;

[System.Serializable]
public class CharacterDef
{
    public string name;
    public int price;
    /// <summary>Skin key, matches CharacterLook.skins[].key (Kenney Toon Characters).</summary>
    public string key;
    /// <summary>The character's ability, shown in the shop (Uzbek, translated by Loc).</summary>
    public string perk;
}

/// <summary>A playable world: a free season or a zone bought with coins.</summary>
[System.Serializable]
public class ZoneDef
{
    public string name;
    public string subtitle;
    public bool free;
    public int price;
    /// <summary>Coins collected in this world are multiplied by this at the end of a run.</summary>
    public float coinBonus = 1f;

    /// <summary>Index into WorldVisuals.backdrops.</summary>
    public int backdrop;
    /// <summary>Multiplies the backdrop picture (night, lava...).</summary>
    public Color tint = Color.white;
    public Color sky;
    /// <summary>Index into WorldVisuals ground terrains (grass, snow, sand, stone, dirt, purple).</summary>
    public int terrain;
    public Color groundTint = Color.white;
    /// <summary>Index into WorldVisuals.propSets, -1 for none.</summary>
    public int props = -1;
    /// <summary>Falling snow, petals, leaves or embers; alpha 0 turns them off.</summary>
    public Color particles;
    public Color stars, clouds;
    /// <summary>Tint for crates, walls and spikes.</summary>
    public Color obstacle = Color.white;
    /// <summary>Layered parallax scenery, back to front (WorldVisuals.scenery indices). Empty = use the backdrop picture.</summary>
    public SceneLayer[] scenery;
}

[System.Serializable]
public struct SceneLayer
{
    public int sprite;
    public Color tint;
    public SceneLayer(int sprite, Color tint) { this.sprite = sprite; this.tint = tint; }
}

/// <summary>Static game content: characters and worlds.</summary>
public static class GameData
{
    static Color C(string hex, float a = 1f)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        c.a = a;
        return c;
    }

    static readonly Color Off = new Color(0f, 0f, 0f, 0f);

    // Scenery layers (bevouliin CC0, Build.cs order):
    // 0 blue sky, 1 clouds, 2 far hills, 3 near hills, 4 fence, 5 beige sky, 6 cloud streaks, 7 far beige hills,
    // 8 near beige hills, 9 misty forest, 10 desert sky, 11 dunes, 12 far mountains, 13 near mountains, 14 sakura sky, 15 sakura mountain.
    static SceneLayer L(int sprite) => new SceneLayer(sprite, Color.white);
    static SceneLayer L(int sprite, float r, float g, float b) => new SceneLayer(sprite, new Color(r, g, b));

    public static readonly CharacterDef[] Characters =
    {
        new CharacterDef { name = "Ali",    price = 0,    key = "malePerson",       perk = "Tangalar +10%" },
        new CharacterDef { name = "Malika", price = 150,  key = "femalePerson",     perk = "Magnit 40% uzoqroq" },
        new CharacterDef { name = "Botir",  price = 300,  key = "maleAdventurer",   perk = "Har o'yin qalqon bilan boshlanadi" },
        new CharacterDef { name = "Zarina", price = 600,  key = "femaleAdventurer", perk = "10% balandroq sakraydi" },
        new CharacterDef { name = "Robot",  price = 1000, key = "robot",            perk = "Barcha kuchlar 20% uzoqroq" },
        new CharacterDef { name = "Zombi",  price = 2000, key = "zombie",           perk = "Birinchi tirilish bepul" },
    };

    // Backdrops (Build.cs order): 0 grass, 1 desert, 2 forest, 3 fall, 4 castles, 5 empty (winter), 6 mushrooms.
    // Terrains: 0 grass, 1 snow, 2 sand, 3 stone, 4 dirt, 5 purple.
    // Prop sets: 0 winter, 1 spring, 2 summer, 3 autumn, 4 desert.
    public static readonly ZoneDef[] Zones =
    {
        // ----- free seasons -----
        new ZoneDef { name = "Qish", subtitle = "Qorli o'rmon", free = true, backdrop = 5, tint = new Color(0.9f, 0.96f, 1f),
                      sky = C("BAE5FC"), terrain = 1, props = 0, particles = C("FFFFFF", 0.9f), stars = Off, clouds = Off,
                      obstacle = new Color(0.86f, 0.93f, 1f), scenery = new[] { L(0, 0.9f, 0.95f, 1f), L(1), L(15, 0.9f, 0.86f, 0.98f), L(2), L(3, 0.94f, 0.97f, 1f) } },
        new ZoneDef { name = "Bahor", subtitle = "Gullagan vodiy", free = true, backdrop = 0,
                      sky = C("CFEFFC"), terrain = 0, props = 1, particles = C("FFB3D1", 0.9f), stars = Off, clouds = Off,
                      scenery = new[] { L(14), L(15), L(3, 0.62f, 0.88f, 0.55f) } },
        new ZoneDef { name = "Yoz", subtitle = "Archazor", free = true, backdrop = 2,
                      sky = C("CFEFFC"), terrain = 0, props = 2, particles = Off, stars = Off, clouds = Off,
                      scenery = new[] { L(0), L(1), L(2, 0.6f, 0.86f, 0.55f), L(3, 0.42f, 0.76f, 0.36f), L(4) } },
        new ZoneDef { name = "Kuz", subtitle = "Oltin o'rmon", free = true, backdrop = 3,
                      sky = C("F5E3CC"), terrain = 4, props = 3, particles = C("F28C28", 0.95f), stars = Off, clouds = Off,
                      scenery = new[] { L(5, 1f, 0.9f, 0.78f), L(6), L(7, 1f, 0.8f, 0.58f), L(8, 0.95f, 0.64f, 0.4f), L(4) } },

        // ----- zones bought with coins -----
        new ZoneDef { name = "Oltin cho'l", subtitle = "Tanga x1.25", price = 300, coinBonus = 1.25f, backdrop = 1,
                      sky = C("F7EFD2"), terrain = 2, props = 4, particles = Off, stars = Off, clouds = Off,
                      scenery = new[] { L(10), L(11), L(12), L(13) } },
        new ZoneDef { name = "Qo'ziqorin vodiysi", subtitle = "Tanga x1.5", price = 700, coinBonus = 1.5f, backdrop = 6,
                      tint = new Color(1f, 0.93f, 0.97f), sky = C("FFEDF7"), terrain = 5, props = -1, particles = C("FFFFFF", 0.6f),
                      stars = Off, clouds = Off, scenery = new[] { L(9, 0.95f, 0.8f, 1f), L(3, 0.72f, 0.55f, 0.86f) } },
        new ZoneDef { name = "Tungi qal'a", subtitle = "Tanga x1.75", price = 1200, coinBonus = 1.75f, backdrop = 4,
                      tint = new Color(0.22f, 0.26f, 0.5f), sky = C("2D3E7E"), terrain = 3, groundTint = new Color(0.55f, 0.6f, 0.85f),
                      props = -1, particles = Off, stars = C("FFF7CC", 0.9f), clouds = C("8C9BD9", 0.15f), obstacle = new Color(0.65f, 0.7f, 0.95f),
                      scenery = new[] { L(9, 0.3f, 0.36f, 0.6f), L(12, 0.28f, 0.3f, 0.5f), L(3, 0.18f, 0.2f, 0.36f) } },
        new ZoneDef { name = "Vulqon", subtitle = "Tanga x2", price = 2000, coinBonus = 2f, backdrop = 3,
                      tint = new Color(0.75f, 0.33f, 0.28f), sky = C("9B4E46"), terrain = 3, groundTint = new Color(0.55f, 0.35f, 0.3f),
                      props = -1, particles = C("FF7A1F", 0.9f), stars = Off, clouds = Off, obstacle = new Color(0.85f, 0.6f, 0.55f),
                      scenery = new[] { L(10, 1f, 0.55f, 0.4f), L(12, 0.58f, 0.3f, 0.26f), L(13, 0.42f, 0.19f, 0.16f) } },
    };

    public static ZoneDef Zone(int index) => Zones[Mathf.Clamp(index, 0, Zones.Length - 1)];
}
