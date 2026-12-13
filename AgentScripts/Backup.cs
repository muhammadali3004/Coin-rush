var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Unity\UnityEditor\DefaultCompany\Coin rush");
var lines = new System.Collections.Generic.List<string>();
foreach (var raw in key.GetValueNames())
{
    if (!raw.StartsWith("CR.")) continue;
    string name = raw.Substring(0, raw.LastIndexOf("_h"));
    var v = key.GetValue(raw);
    var kind = key.GetValueKind(raw);
    if (kind == Microsoft.Win32.RegistryValueKind.DWord) lines.Add("i\t" + name + "\t" + UnityEngine.PlayerPrefs.GetInt(name));
    else if (kind == Microsoft.Win32.RegistryValueKind.Binary) lines.Add("s\t" + name + "\t" + System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(UnityEngine.PlayerPrefs.GetString(name))));
    else lines.Add("f\t" + name + "\t" + UnityEngine.PlayerPrefs.GetFloat(name).ToString(System.Globalization.CultureInfo.InvariantCulture));
}
System.IO.File.WriteAllLines(@"C:\Users\user\AppData\Local\Temp\claude\s\212303695047\scratchpad\save_backup.tsv", lines);
return lines.Count + " keys saved";
