using UnityEngine;
using UnityEngine.SceneManagement;

namespace CustomInMatchShop
{
    public static class CIMS_Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnGameLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TrySpawnForActiveScene();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnForActiveScene();
        }

        static void TrySpawnForActiveScene()
        {
            if (Object.FindAnyObjectByType<CIMS_ShopManager>() != null)
                return;

            if (Object.FindAnyObjectByType<bl_GameManager>() == null)
                return;

            var root = new GameObject("CIMS_ShopManager");
            root.AddComponent<CIMS_ShopManager>();
        }
    }
}
