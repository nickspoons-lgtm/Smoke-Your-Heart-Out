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
        private static string SavePath => Path.Combine(Application.persistentDataPath, FarmCoop.Enabled?"coop-farm.json":FileName);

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
            return ReadFarm(SavePath,FarmCoop.Enabled ? null : LegacySavePath);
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
