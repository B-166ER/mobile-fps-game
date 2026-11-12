using UnityEditor;
using UnityEngine;

namespace CustomInMatchShop.Editor
{
    /// <summary>Editor menu to open/close the in-match shop by hand while testing in Play Mode.</summary>
    public static class CIMS_ShopDebugMenu
    {
        [MenuItem("Tools/Custom In-Match Shop/Open Shop Now %#b")] // Ctrl+Shift+B
        static void OpenShop()
        {
            if (CIMS_ShopManager.Instance == null)
            {
                Debug.LogWarning("[CIMS] No shop in this scene. Enter Play Mode on a gameplay map first.");
                return;
            }
            CIMS_ShopManager.Instance.ForceOpenMenu();
        }

        [MenuItem("Tools/Custom In-Match Shop/Open Shop Now %#b", true)]
        static bool OpenShopValidate() => Application.isPlaying;

        [MenuItem("Tools/Custom In-Match Shop/Close Shop")]
        static void CloseShop() => CIMS_ShopManager.Instance?.CloseMenu(setInput: true);

        [MenuItem("Tools/Custom In-Match Shop/Close Shop", true)]
        static bool CloseShopValidate() => Application.isPlaying;
    }
}
