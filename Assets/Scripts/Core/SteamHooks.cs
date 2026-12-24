using UnityEngine;
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using Steamworks;
#endif

namespace SmokeYourHeartOut
{
    // Only the Steam depot build opts in. Standalone completion lives in the farm save.
    public static class SteamHooks
    {
        public static bool Initialized { get; private set; }
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
        const string Achievement="ACH_ONE_LAST_PUFF";
        static Callback<UserStatsStored_t> stored;
        static bool pending;
        static float retryAt;
        static void OnStored(UserStatsStored_t result)
        {
            if(result.m_nGameID!=SteamUtils.GetAppID().m_AppId)return;
            if(result.m_eResult==EResult.k_EResultOK)pending=false;
            else Debug.LogWarning($"Steam achievement save failed ({result.m_eResult}). Will retry.");
        }
#endif
        public static void Initialize()
        {
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(Initialized)return;
            var config=Resources.Load<TextAsset>("SteamAppId");
            if(!config || !uint.TryParse(config.text.Trim(),out uint app) || app==0 || app==480)return;
            try
            {
                if(!SteamAPI.Init())return;
                if(SteamUtils.GetAppID().m_AppId!=app){SteamAPI.Shutdown();return;}
                stored=Callback<UserStatsStored_t>.Create(OnStored);
                Initialized=true;
            }
            catch(System.DllNotFoundException){Debug.LogWarning("Steam runtime missing. Playing offline.");}
#else
            Debug.Log("Standalone farm ready. Offline achievements use farm saves.");
#endif
        }

        public static void CompleteFarm()
        {
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!Initialized || pending)return;
            pending=true;
            retryAt=0;
            TryStore();
#endif
        }

        public static void Tick()
        {
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!Initialized)return;
            SteamAPI.RunCallbacks();
            if(pending && Time.realtimeSinceStartup>=retryAt)TryStore();
#endif
        }

#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static void TryStore()
        {
            retryAt=Time.realtimeSinceStartup+60;
            if(!SteamUserStats.SetAchievement(Achievement) || !SteamUserStats.StoreStats())
                Debug.LogWarning("Steam could not store the completion achievement. Will retry.");
        }
#endif
        public static void Shutdown()
        {
#if SYHO_STEAM && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!Initialized)return;
            stored.Dispose();
            stored=null;
            pending=false;
            SteamAPI.Shutdown();
            Initialized=false;
#endif
        }
    }
}
