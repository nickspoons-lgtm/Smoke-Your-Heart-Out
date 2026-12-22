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

        public static void Save(GameData data)
        {
#if UNITY_EDITOR
            if (PreviewOnly) return;
#endif
            try
            {
                if(FarmCoop.Guest)return;
                string pending=SavePath+".tmp";
                File.WriteAllText(pending, JsonUtility.ToJson(data, true));
                if(File.Exists(SavePath))File.Replace(pending,SavePath,null);
                else File.Move(pending,SavePath);
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"Could not save game: {exception.Message}");
            }
        }

        public static GameData Load()
        {
#if UNITY_EDITOR
            if (PreviewOnly) return new GameData { tractor = 1 };
#endif
            try
            {
                if (FarmCoop.Guest)return new GameData();
                if (File.Exists(SavePath)) return JsonUtility.FromJson<GameData>(File.ReadAllText(SavePath));
                if (!FarmCoop.Enabled && !string.IsNullOrEmpty(LegacySavePath) && File.Exists(LegacySavePath))
                {
                    GameData migrated = JsonUtility.FromJson<GameData>(File.ReadAllText(LegacySavePath));
                    Save(migrated);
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

        public static void Delete()
        {
#if UNITY_EDITOR
            if (PreviewOnly) return;
#endif
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
