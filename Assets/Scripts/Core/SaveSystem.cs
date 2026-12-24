using System.IO;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public static class SaveSystem
    {
#if UNITY_EDITOR
        public static bool PreviewOnly => UnityEditor.SessionState.GetBool("SYHO.PreviewOnly", false);
#endif
        private const string FileName = "farm-save.json";
        internal const int SlotCount = 5;
        const string LastFarm="SYHO.LastSoloFarm";
        internal static int Slot { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(LastFarm,1),1,SlotCount);
        internal static string SlotPath(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new System.ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(Application.persistentDataPath, slot == 1 ? FileName : $"farm-save-{slot}.json");
        }
        internal static void SelectSlot(int slot)
        {
            SlotPath(slot);
            Slot = slot;
#if UNITY_EDITOR
            if(PreviewOnly)return;
#endif
            PlayerPrefs.SetInt(LastFarm,slot);
            PlayerPrefs.Save();
        }
        static string SavePath => FarmCoop.Enabled ? Path.Combine(Application.persistentDataPath,"coop-farm.json") : SlotPath(Slot);

        internal static string DescribeSlot(int slot)
        {
#if UNITY_EDITOR
            if (PreviewOnly) return "Preview";
#endif
            string path = SlotPath(slot);
            if (!File.Exists(path)) return "Empty";
            GameData data;
            try { data = JsonUtility.FromJson<GameData>(File.ReadAllText(path)); }
            catch (System.Exception e) when (e is IOException || e is System.ArgumentException || e is System.UnauthorizedAccessException)
            {
                return "Unavailable";
            }
            if (data == null) return "Unavailable";
            if(IsLargeFarm(data))data.smoked/=10;
            if(data.smoked>=GameData.Goal)return $"Completed    /    {GameData.Goal:N0} cleared";
            int minute=DayNightWeather.ClockMinutes(data.smoked);
            return data.playSeconds > 0 || data.smoked>0 ? $"{DayNightWeather.StartHour+minute/60}:{minute%60:00} PM    /    {data.smoked:N0} cleared" : "New farm";
        }

        private static string LegacySavePath
        {
            get
            {
                DirectoryInfo product = Directory.GetParent(Application.persistentDataPath);
                DirectoryInfo localLow = product?.Parent;
                return localLow == null ? string.Empty : Path.Combine(localLow.FullName, "DefaultCompany", "can-you-write-a-game-for", FileName);
            }
        }

        public static bool Save(GameData data)
        {
#if UNITY_EDITOR
            if (PreviewOnly) return true;
#endif
            return !FarmCoop.Guest && Write(SavePath,data);
        }

        static bool Write(string path, GameData data)
        {
            try
            {
                if(path==protectedPath)return false;
                string pending=path+".tmp";
                File.WriteAllText(pending, JsonUtility.ToJson(data, true));
                if(File.Exists(path))File.Replace(pending,path,path+".bak");
                else File.Move(pending,path);
                return true;
            }
            catch (System.Exception exception) when (exception is IOException || exception is System.UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save game: {exception.Message}");
                return false;
            }
        }

        public static GameData Load()
        {
#if UNITY_EDITOR
            if (PreviewOnly) return new GameData();
#endif
            if(FarmCoop.Guest)return new GameData();
            return ReadFarm(SavePath,FarmCoop.Enabled || Slot != 1 ? null : LegacySavePath);
        }

        const int PreviousWidth=6000, PreviousGoal=42000000;
        static bool IsLargeFarm(GameData data)=>data.harvestedField?.Length==PreviousGoal/6 ||
            (string.IsNullOrEmpty(data.harvestedField) && (data.harvested>GameData.Goal || data.smoked>GameData.Goal));

        // Keep inventory fractions across bins, including the other player's
        // inventory. Rare items remain indivisible. Equipment and cash stay owned.
        static int ScaleStock(GameData d,ref int fraction)
        {
            d.personalSmoked/=10;
            int carry=fraction;
            int Scale(int n)
            {
                carry+=n;
                int whole=carry/10;
                carry%=10;
                return whole;
            }
            d.bud=Scale(d.bud);d.joints=Scale(d.joints);
            d.concentrate=Scale(d.concentrate);
            d.hopper=Scale(d.hopper);d.tray=Scale(d.tray);
            d.siloBud=Scale(d.siloBud);
            int total=d.bud+d.joints+d.concentrate+d.hopper+d.tray+d.siloBud+
                d.goldenBud+d.goldenJoints+d.hopperGold+d.trayGold+d.siloGold;
            d.EnsureCargo();
            for(int i=0;i<d.fleet;i++)
            {
                d.loads[i]=Scale(d.loads[i]);
                total+=d.loads[i]+d.rareLoads[i];
            }
            fraction=carry;
            return total;
        }

        static GameData CompactFarm(GameData d)
        {
            int fraction=d.smoked%10;
            d.smoked=Mathf.Min(GameData.Goal,d.smoked/10);
            int stock=ScaleStock(d,ref fraction);
            var profiles=new System.Collections.Generic.List<GameData>();
            if(d.partners!=null)foreach(var entry in d.partners)
            {
                var other=JsonUtility.FromJson<GameData>(entry.profile);
                stock+=ScaleStock(other,ref fraction);
                profiles.Add(other);
            }
            // Never leave more cuts than can be accounted for by storage and
            // smoke. Otherwise the raid could become unreachable at the end.
            int target=Mathf.Min(GameData.Goal,d.harvested/10,d.smoked+stock);
            byte[] old=string.IsNullOrEmpty(d.harvestedField)?null:System.Convert.FromBase64String(d.harvestedField);
            byte[] bits=new byte[GameData.Goal/8];
            bool WasCut(int id)=>old!=null?(old[id>>3]&(1<<(id&7)))!=0:id<d.harvested;
            int count=0;
            void Cut(int id){bits[id>>3]|=(byte)(1<<(id&7));count++;}
            const int width=FarmWorld.PlantsPerRow;
            // Three old columns per new column. Distribute the extra old row
            // every third band and carry fractional coverage across cells.
            int remainder=0;
            for(int row=0;row<FarmWorld.CropRows;row++)
            {
                int low=row*10/3,high=(row+1)*10/3;
                for(int x=0;x<width;x++)
                {
                    int id=row*width+x;
                    if(MillionPlantFieldRenderer.IsGoldenIndex(id))
                    {
                        if(WasCut(row*PreviousWidth+x+(PreviousWidth-width)/2))Cut(id);
                        continue;
                    }
                    if(count>=target)continue;
                    for(int r=low;r<high;r++)
                    {
                        int start=r*PreviousWidth+3*x;
                        if(WasCut(start))remainder++;
                        if(WasCut(start+1))remainder++;
                        if(WasCut(start+2))remainder++;
                    }
                    if(remainder>=10){Cut(id);remainder-=10;}
                }
            }
            for(int i=bits.Length*8-1;count!=target && i>=0;i--)
            {
                if(MillionPlantFieldRenderer.IsGoldenIndex(i))continue;
                int mask=1<<(i&7);
                if(count<target && (bits[i>>3]&mask)==0)Cut(i);
                else if(count>target && (bits[i>>3]&mask)!=0)
                {bits[i>>3]&=(byte)~mask;count--;}
            }
            d.harvested=count;
            d.harvestedField=System.Convert.ToBase64String(bits);
            for(int i=0;i<profiles.Count;i++)
            {
                var other=profiles[i];other.smoked=d.smoked;other.harvested=count;
                d.partners[i].profile=JsonUtility.ToJson(other);
            }
            return d;
        }

        static string protectedPath;
        static GameData LoadFile(string path)
        {
            var json=File.ReadAllText(path);
            var data=JsonUtility.FromJson<GameData>(json);
            if(data==null || !json.Contains("\"smoked\""))throw new System.ArgumentException("Incomplete farm save.");
            // Older played farms predate the wardrobe flag. A reset slot is blank.
            if(data.playSeconds>0 || data.harvested>0 || data.smoked>0 || data.outfit!=0)data.outfitChosen=true;
            if(!IsLargeFarm(data))return data;
            string backup=path+".42m.bak";
            try
            {
                if(!File.Exists(backup))File.Copy(path,backup);
                protectedPath=null;
            }
            catch(System.Exception e) when(e is IOException || e is System.UnauthorizedAccessException)
            {
                protectedPath=path;
                Debug.LogWarning("Unable to back up the large farm. Saving disabled for this slot. "+e.Message);
            }
            return CompactFarm(data);
        }

        static GameData ReadFarm(string path,string legacy)
        {
            try
            {
                if (File.Exists(path)) return LoadFile(path);
                if (!string.IsNullOrEmpty(legacy) && File.Exists(legacy))
                {
                    GameData migrated = LoadFile(legacy);
                    Write(path,migrated);
                    return migrated;
                }
                return new GameData();
            }
            catch (System.ArgumentException exception)
            {
                // Preserve the failed file before any subsequent autosave.
                if(!File.Exists(path))return new GameData();
                try
                {
                    string copy=path+"."+System.Guid.NewGuid().ToString("N")+".damaged";
                    File.Copy(path,copy);
                    if(File.Exists(path+".bak"))
                    {
                        var previous=LoadFile(path+".bak");
                        File.Copy(path+".bak",path,true);
                        Debug.LogWarning("Recovered previous farm save. Damaged copy retained.");
                        return previous;
                    }
                    Debug.LogWarning($"Damaged save copied to {copy}. {exception.Message}");
                }
                catch(System.Exception e) when(e is IOException || e is System.ArgumentException || e is System.UnauthorizedAccessException)
                {
                    protectedPath=path;
                    Debug.LogWarning($"Recovery failed. Saving disabled for this slot. {e.Message}");
                }
                return new GameData();
            }
            catch (System.Exception e) when(e is IOException || e is System.UnauthorizedAccessException)
            {
                protectedPath=path;
                Debug.LogWarning($"Could not load save. Saving disabled for this slot. {e.Message}");
                return new GameData();
            }
        }

        // Keep a real starter save in place so legacy import cannot undo an explicit reset.
        internal static bool ResetSolo() => !FarmCoop.Enabled && Save(new GameData());
    }
}
