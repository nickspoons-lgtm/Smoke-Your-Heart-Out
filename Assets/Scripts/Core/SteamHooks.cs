using UnityEngine;

namespace SmokeYourHeartOut
{
    // Replace this implementation with Steamworks.NET after a Steam app ID is assigned.
    // Gameplay never directly depends on the Steam SDK, so non-Steam builds remain functional.
    public static class SteamHooks
    {
        public static bool Initialized { get; private set; }

        public static void Initialize()
        {
            Initialized = false;
            Debug.Log("Steam integration boundary ready (SDK not installed yet).");
        }

        public static void UnlockAchievement(string achievementId)
        {
            Debug.Log($"Achievement reached: {achievementId}");
        }

        public static void StoreStats(GameData data) { }
        public static void Shutdown() { }
    }
}
