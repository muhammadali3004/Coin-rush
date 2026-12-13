using System.Collections.Generic;
using UnityEngine;

/// <summary>Procedurally generated sound effects and background music (no audio assets needed).</summary>
public static class Sfx
{
    public enum Id { Coin, Gem, Jump, Slide, Hit, Heart, Magnet, Click, GameOver, LevelUp, Power, Rocket, Combo, Reward, Buzz, Thunder }

    const int Rate = 44100;
    static AudioSource sfxSource, musicSource;
    static readonly Dictionary<Id, AudioClip> clips = new Dictionary<Id, AudioClip>();

    static AudioClip[] tracks;

    /// <param name="musicTracks">Recorded tunes (index = style); a missing one falls back to the generated tune.</param>
    public static void Init(GameObject host, AudioClip[] musicTracks = null)
    {
        tracks = musicTracks;
        if (sfxSource != null) return;
        // Play Mode without a domain reload keeps static fields: start the music state afresh.
        musicStyle = -1;
        music.Clear();
        clips.Clear();
        sfxSource = host.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        musicSource = host.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = 0.35f;

        clips[Id.Coin] = Make("coin", Seq((988, 988, 0.05f), (1319, 1319, 0.12f)), Wave.Square, 0.25f);
        clips[Id.Gem] = Make("gem", Seq((784, 784, 0.05f), (988, 988, 0.05f), (1319, 1319, 0.05f), (1568, 1568, 0.14f)), Wave.Square, 0.25f);
        clips[Id.Jump] = Make("jump", Seq((300, 700, 0.14f)), Wave.Sine, 0.45f);
        clips[Id.Slide] = MakeNoise("slide", 0.22f, 0.25f, false);
        clips[Id.Hit] = MakeNoise("hit", 0.3f, 0.6f, true);
        clips[Id.Heart] = Make("heart", Seq((523, 523, 0.08f), (784, 784, 0.08f), (1047, 1047, 0.16f)), Wave.Triangle, 0.5f);
        clips[Id.Magnet] = Make("magnet", Seq((400, 1200, 0.35f)), Wave.Square, 0.2f);
        clips[Id.Click] = Make("click", Seq((1500, 1200, 0.03f)), Wave.Square, 0.2f);
        clips[Id.GameOver] = Make("gameover", Seq((523, 523, 0.15f), (392, 392, 0.15f), (330, 330, 0.15f), (262, 262, 0.35f)), Wave.Triangle, 0.5f);
        clips[Id.LevelUp] = Make("levelup", Seq((523, 523, 0.08f), (659, 659, 0.08f), (784, 784, 0.08f), (1047, 1047, 0.25f)), Wave.Square, 0.25f);

        clips[Id.Power] = Make("power", Seq((523, 1047, 0.12f), (784, 1568, 0.18f)), Wave.Triangle, 0.35f);
        clips[Id.Rocket] = MakeNoise("rocket", 0.6f, 0.3f, false);
        clips[Id.Combo] = Make("combo", Seq((880, 880, 0.05f), (1175, 1175, 0.05f), (1760, 1760, 0.1f)), Wave.Triangle, 0.3f);
        clips[Id.Buzz] = Make("buzz", Seq((190, 230, 0.12f), (230, 190, 0.12f)), Wave.Square, 0.08f);
        clips[Id.Thunder] = MakeNoise("thunder", 1.6f, 0.55f, true);
        clips[Id.Reward] = Make("reward", Seq((659, 659, 0.07f), (784, 784, 0.07f), (988, 988, 0.07f), (1319, 1319, 0.3f)), Wave.Triangle, 0.4f);

        SetMusicStyle(1);
        ApplyMusicSetting();
    }

    public static void Play(Id id, float pitchJitter = 0f)
    {
        if (sfxSource == null || !SaveData.SoundOn) return;
        sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        sfxSource.PlayOneShot(clips[id]);
    }

    public static void ApplyMusicSetting()
    {
        if (musicSource == null) return;
        if (SaveData.MusicOn && !musicSource.isPlaying) musicSource.Play();
        else if (!SaveData.MusicOn && musicSource.isPlaying) musicSource.Stop();
    }

    public static void SetMusicPaused(bool paused)
    {
        if (musicSource == null || !SaveData.MusicOn) return;
        if (paused) musicSource.Pause(); else musicSource.UnPause();
    }

    // ---------- music per world ----------
    struct Style
    {
        public float bpm; public int[][] chords; public int[] scale; public int root; public Wave lead; public float leadVol, rest;
    }

    static readonly Dictionary<int, AudioClip> music = new Dictionary<int, AudioClip>();
    static int musicStyle = -1, requestedWorld = 1;

    /// <summary>Uzbek names of the 8 tunes (index = style), shown in Settings.</summary>
    public static readonly string[] StyleNames = { "Qorli kech", "Bahor sarguzashti", "Yozgi yugurish", "Kuzgi yo'l", "Karvon", "Ertak", "Sirli tun", "Vulqon jangi", "Bossa", "Karnaval" };

    /// <summary>Player's pick in Settings: -1 = follow the world, otherwise a fixed tune.</summary>
    public static int Choice
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("CR.musicStyle", -1), -1, StyleNames.Length - 1);
        set
        {
            PlayerPrefs.SetInt("CR.musicStyle", value);
            PlayerPrefs.Save();
            SetMusicStyle(requestedWorld);
        }
    }

    static Style StyleFor(int world)
    {
        int[] major = { 0, 2, 4, 7, 9, 12, 14, 16 }, minor = { 0, 2, 3, 7, 8, 12, 14, 15 };
        switch (world)
        {
            case 0: return new Style { bpm = 92, root = 57, scale = minor, lead = Wave.Sine, leadVol = 0.09f, rest = 0.45f,   // Qish: Am F C G
                chords = new[] { new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 48, 52, 55 }, new[] { 43, 47, 50 } } };
            case 2: return new Style { bpm = 124, root = 55, scale = major, lead = Wave.Square, leadVol = 0.06f, rest = 0.25f, // Yoz: G D Em C
                chords = new[] { new[] { 43, 47, 50 }, new[] { 50, 54, 57 }, new[] { 40, 43, 47 }, new[] { 48, 52, 55 } } };
            case 3: return new Style { bpm = 100, root = 62, scale = minor, lead = Wave.Triangle, leadVol = 0.09f, rest = 0.35f, // Kuz: Dm Bb F C
                chords = new[] { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 41, 45, 48 }, new[] { 48, 52, 55 } } };
            case 4: return new Style { bpm = 118, root = 62, scale = new[] { 0, 1, 4, 5, 7, 8, 10, 12 }, lead = Wave.Square, leadVol = 0.06f, rest = 0.3f, // Cho'l
                chords = new[] { new[] { 50, 53, 57 }, new[] { 51, 55, 58 }, new[] { 50, 53, 57 }, new[] { 48, 52, 55 } } };
            case 5: return new Style { bpm = 108, root = 65, scale = major, lead = Wave.Sine, leadVol = 0.1f, rest = 0.3f,     // Qo'ziqorin: F Dm Bb C
                chords = new[] { new[] { 41, 45, 48 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 } } };
            case 6: return new Style { bpm = 96, root = 64, scale = minor, lead = Wave.Sine, leadVol = 0.08f, rest = 0.4f,     // Tungi qal'a: Em C G D
                chords = new[] { new[] { 40, 43, 47 }, new[] { 48, 52, 55 }, new[] { 43, 47, 50 }, new[] { 50, 54, 57 } } };
            case 7: return new Style { bpm = 140, root = 57, scale = minor, lead = Wave.Square, leadVol = 0.06f, rest = 0.2f,   // Vulqon: Am G F E
                chords = new[] { new[] { 45, 48, 52 }, new[] { 43, 47, 50 }, new[] { 41, 45, 48 }, new[] { 40, 44, 47 } } };
            default: return new Style { bpm = 112, root = 60, scale = major, lead = Wave.Square, leadVol = 0.07f, rest = 0.3f, // Bahor: C Am F G
                chords = new[] { new[] { 48, 52, 55 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 43, 47, 50 } } };
        }
    }

    /// <summary>Switch the background music to the given world's tune.</summary>
    public static void SetMusicStyle(int world)
    {
        requestedWorld = world;
        if (Choice >= 0) world = Choice;
        if (musicSource == null || world == musicStyle) return;
        musicStyle = world;
        AudioClip clip = tracks != null && world < tracks.Length ? tracks[world] : null;
        if (clip == null && !music.TryGetValue(world, out clip)) music[world] = clip = MakeMusic(StyleFor(world), world);
        bool playing = musicSource.isPlaying;
        musicSource.clip = clip;
        if (playing) musicSource.Play();
    }

    // ---------- synthesis ----------
    enum Wave { Sine, Square, Triangle }

    static (float f0, float f1, float dur)[] Seq(params (float, float, float)[] notes) => notes;

    static float Osc(Wave w, float phase)
    {
        float p = phase - Mathf.Floor(phase);
        switch (w)
        {
            case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
            case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
            default: return Mathf.Sin(p * Mathf.PI * 2f);
        }
    }

    static AudioClip Make(string name, (float f0, float f1, float dur)[] notes, Wave wave, float volume)
    {
        var data = new List<float>();
        foreach (var n in notes)
        {
            int count = (int)(n.dur * Rate);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float f = Mathf.Lerp(n.f0, n.f1, t);
                phase += f / Rate;
                float env = Mathf.Min(1f, i / 200f) * (1f - t);
                data.Add(Osc(wave, (float)phase) * env * volume);
            }
        }
        return ToClip(name, data.ToArray());
    }

    static AudioClip MakeNoise(string name, float dur, float volume, bool withThump)
    {
        int count = (int)(dur * Rate);
        var data = new float[count];
        var rng = new System.Random(7);
        float lp = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float noise = (float)rng.NextDouble() * 2f - 1f;
            lp += (noise - lp) * (withThump ? 0.2f : 0.5f);
            float s = lp;
            if (withThump) s += Mathf.Sin(i * 2f * Mathf.PI * Mathf.Lerp(140f, 60f, t) / Rate) * 0.8f;
            data[i] = s * (1f - t) * (1f - t) * volume;
        }
        return ToClip(name, data);
    }

    static AudioClip MakeMusic(Style st, int seed)
    {
        float beat = 60f / st.bpm;
        int beats = 32;
        int total = (int)(beats * beat * Rate);
        var data = new float[total];
        int[][] chords = st.chords;
        int[] scale = st.scale;
        var rng = new System.Random(12 + seed);

        for (int b = 0; b < beats; b++)
        {
            int[] chord = chords[(b / 4) % 4];
            // Bass on every beat
            AddNote(data, b * beat, beat * 0.9f, Midi(chord[0] - 12), 0.22f, Wave.Triangle);
            // Soft pad on bar start
            if (b % 4 == 0)
                foreach (int n in chord) AddNote(data, b * beat, beat * 3.8f, Midi(n + 12), 0.05f, Wave.Sine);
            // Melody: two 8th notes per beat, sometimes rests
            for (int h = 0; h < 2; h++)
            {
                if (rng.NextDouble() < st.rest) continue;
                int note = st.root + scale[rng.Next(scale.Length)];
                AddNote(data, (b + h * 0.5f) * beat, beat * 0.45f, Midi(note), st.leadVol, st.lead);
            }
        }
        return ToClip("music" + seed, data);
    }

    static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

    static void AddNote(float[] data, float start, float dur, float freq, float vol, Wave wave)
    {
        int s0 = (int)(start * Rate);
        int count = (int)(dur * Rate);
        for (int i = 0; i < count && s0 + i < data.Length; i++)
        {
            float t = i / (float)count;
            float env = Mathf.Min(1f, i / 300f) * (1f - t);
            data[s0 + i] += Osc(wave, i * freq / Rate) * env * vol;
        }
    }

    static AudioClip ToClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
