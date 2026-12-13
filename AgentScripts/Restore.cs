UnityEngine.PlayerPrefs.DeleteAll();
int n = 0;
foreach (var line in System.IO.File.ReadAllLines(@"C:\Users\user\AppData\Local\Temp\claude\s\212303695047\scratchpad\save_backup.tsv"))
{
    var p = line.Split('\t');
    if (p[0] == "i") UnityEngine.PlayerPrefs.SetInt(p[1], int.Parse(p[2]));
    else if (p[0] == "s") UnityEngine.PlayerPrefs.SetString(p[1], System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(p[2])));
    else UnityEngine.PlayerPrefs.SetFloat(p[1], float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
    n++;
}
UnityEngine.PlayerPrefs.Save();
return n + " keys restored";
