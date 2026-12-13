using UnityEngine;

public enum Pose { Idle, Run, Jump, Fall, Slide, Hurt, Cheer }

[System.Serializable]
public class CharacterSkin
{
    public string key;
    public Sprite idle, jump, fall, slide, hurt;
    public Sprite[] run;
    public Sprite[] cheer;
}

/// <summary>Shows a character from its sprite skin and plays simple frame animations.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterLook : MonoBehaviour
{
    public CharacterSkin[] skins;
    public float runFps = 12f;
    public float cheerFps = 3f;

    SpriteRenderer sr;
    CharacterSkin skin;
    Pose pose = Pose.Idle;
    float animTime;

    public SpriteRenderer Renderer => sr ? sr : (sr = GetComponent<SpriteRenderer>());

    public CharacterSkin Find(string key)
    {
        if (skins == null || skins.Length == 0) return null;
        foreach (var s in skins) if (s.key == key) return s;
        return skins[0];
    }

    public void Apply(CharacterDef d)
    {
        skin = Find(d.key);
        animTime = 0f;
        Refresh();
    }

    /// <summary>Sets the pose; speedScale makes the run cycle faster as the game speeds up.</summary>
    public void SetPose(Pose p, float speedScale = 1f)
    {
        if (p != pose) { pose = p; animTime = 0f; }
        animTime += Time.deltaTime * speedScale;
        Refresh();
    }

    void Refresh()
    {
        if (skin == null) return;
        Sprite s = skin.idle;
        switch (pose)
        {
            case Pose.Run: s = Frame(skin.run, runFps); break;
            case Pose.Cheer: s = Frame(skin.cheer, cheerFps); break;
            case Pose.Jump: s = skin.jump; break;
            case Pose.Fall: s = skin.fall; break;
            case Pose.Slide: s = skin.slide; break;
            case Pose.Hurt: s = skin.hurt; break;
        }
        if (s) Renderer.sprite = s;
    }

    Sprite Frame(Sprite[] frames, float fps)
    {
        if (frames == null || frames.Length == 0) return skin.idle;
        return frames[(int)(animTime * fps) % frames.Length];
    }

    public void SetAlpha(float a)
    {
        var c = Renderer.color;
        c.a = a;
        Renderer.color = c;
    }
}
