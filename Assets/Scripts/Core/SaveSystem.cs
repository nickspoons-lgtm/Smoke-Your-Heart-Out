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
        internal static int Slot { get; private set; } = 1;
        internal static string SlotPath(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new System.ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(Application.persistentDataPath, slot == 1 ? FileName : $"farm-save-{slot}.json");
        }
        internal static void SelectSlot(int slot)
        {
            SlotPath(slot);
            Slot = slot;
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
            return data.playSeconds > 0 ? $"Day {data.day}    /    {data.smoked:N0} smoked" : "New farm";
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
                string pending=path+".tmp";
                File.WriteAllText(pending, JsonUtility.ToJson(data, true));
                if(File.Exists(path))File.Replace(pending,path,null);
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

        static GameData ReadFarm(string path,string legacy)
        {
            try
            {
                if (File.Exists(path)) return JsonUtility.FromJson<GameData>(File.ReadAllText(path));
                if (!string.IsNullOrEmpty(legacy) && File.Exists(legacy))
                {
                    GameData migrated = JsonUtility.FromJson<GameData>(File.ReadAllText(legacy));
                    Write(path,migrated);
                    return migrated;
                }
                return new GameData();
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"Could not load save: {exception.Message}");
                return new GameData();
            }
        }

        // Keep a real starter save in place so legacy import cannot undo an explicit reset.
        internal static bool ResetSolo() => !FarmCoop.Enabled && Save(new GameData());
    }
}
