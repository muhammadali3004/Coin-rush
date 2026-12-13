string u = ""; for (int i = 0; i < GameData.Characters.Length; i++) if (SaveData.IsUnlocked(i)) u += i + ",";
string w = ""; for (int i = 0; i < GameData.Zones.Length; i++) if (SaveData.IsWorldUnlocked(i)) w += i + ",";
var pp = UnityEngine.PlayerPrefs.GetString("CR.board","").Replace("\n",";");
string ups = ""; foreach (Power p in System.Enum.GetValues(typeof(Power))) ups += Progress.UpgradeLevel(p) + ",";
string tot = ""; foreach (Stat s in System.Enum.GetValues(typeof(Stat))) tot += Progress.Total(s) + ",";
return $"name={SaveData.PlayerName} best={SaveData.BestScore} dist={SaveData.BestDistance} wallet={SaveData.Wallet} xp={SaveData.Xp} games={SaveData.GamesPlayed} sel={SaveData.SelectedCharacter} chars={u} worlds={w} shields={SaveData.ShieldCharges} last={SaveData.LastWorld} ups={ups} tot={tot} combo={Progress.BestCombo} daily={UnityEngine.PlayerPrefs.GetString("CR.daily.last","")}/{UnityEngine.PlayerPrefs.GetInt("CR.daily.streak",0)} board={pp}";
