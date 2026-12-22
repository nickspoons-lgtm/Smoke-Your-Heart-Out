using UnityEngine;

namespace SmokeYourHeartOut
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void NativeDisplay()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(Application.isBatchMode)return;
            var display=Screen.mainWindowDisplayInfo;
            int w=display.width, h=display.height;
            if(w<=0 || h<=0)
            {
                w=Screen.currentResolution.width;
                h=Screen.currentResolution.height;
            }
            if(w>0 && h>0)
                Screen.SetResolution(w,h,FullScreenMode.FullScreenWindow);
#endif
        }

        internal static void SwitchFarm(bool guest)
        {
            if(GameManager.Instance.Started || FarmCoop.Enabled)return;
            FarmCoop.Choose(guest);
            var old=GameManager.Instance;
            Object.Destroy(old.gameObject);
            ReloadFarm();
        }

        internal static void ReloadFarm()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=OnFarmLoaded;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        static void OnFarmLoaded(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded-=OnFarmLoaded;
            BuildGame();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BuildGame()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) listener.enabled = false;
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.enabled = false;
            // The farm owns its lighting, even when launched from the default editor scene.
            foreach (Light source in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (source.type == LightType.Directional) source.enabled = false;
            new GameObject("Game Manager").AddComponent<GameManager>();
        }
    }
}
