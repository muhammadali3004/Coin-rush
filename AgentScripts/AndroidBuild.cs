using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Android settings and APK build for Coin Rush.
public static class AndroidBuild
{
    const string IconPath = "Assets/Art/AppIcon.png";
    const string OutPath = "Builds/Android/CoinRush.apk";

    public static string Setup()
    {
        PlayerSettings.companyName = "DefaultCompany"; // editor PlayerPrefs live under this name: do not change
        PlayerSettings.productName = "Coin Rush";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.coinrush.game");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        MakeIcon();
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
        AssetDatabase.SaveAssets();
        return "Android settings applied";
    }

    public static string Apk()
    {
        Setup();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = false;
        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/CoinRush.unity" },
            locationPathName = OutPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });
        var s = report.summary;
        string errors = "";
        if (s.result != BuildResult.Succeeded)
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) errors += m.content + "\n";
        return $"{s.result} size={s.totalSize / 1048576f:0.0} MB time={s.totalTime} errors={s.totalErrors}\n{errors}";
    }

    // A gold coin with a "C" on a blue rounded square, drawn in code.
    static void MakeIcon()
    {
        const int n = 512;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var bgTop = new Color(0.25f, 0.55f, 0.95f);
        var bgBottom = new Color(0.12f, 0.25f, 0.6f);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
            float d = Mathf.Sqrt(u * u + v * v);
            Color c = Color.Lerp(bgBottom, bgTop, (y + 0.5f) / n);
            float edge = 0.33f;
            if (d < edge + 0.025f) c = new Color(0.75f, 0.5f, 0.05f);           // coin rim
            if (d < edge) c = Color.Lerp(new Color(1f, 0.72f, 0.1f), new Color(1f, 0.88f, 0.35f), v + 0.5f);
            // the "C"
            float ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
            if (d > 0.13f && d < 0.22f && Mathf.Abs(ang) > 45f) c = new Color(0.8f, 0.5f, 0.05f);
            tex.SetPixel(x, y, c);
        }
        File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
    }
}
