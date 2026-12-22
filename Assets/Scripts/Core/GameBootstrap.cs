using UnityEngine;

namespace SmokeYourHeartOut
{
    public static class GameBootstrap
    {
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
