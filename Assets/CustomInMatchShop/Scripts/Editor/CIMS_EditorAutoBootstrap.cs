using System.IO;
using UnityEditor;

namespace CustomInMatchShop.Editor
{
    [InitializeOnLoad]
    static class CIMS_EditorAutoBootstrap
    {
        const string CatalogPath = "Assets/CustomInMatchShop/Resources/CIMS_ShopCatalog.asset";

        static CIMS_EditorAutoBootstrap()
        {
            EditorApplication.delayCall += TryAutoFillOnce;
        }

        static void TryAutoFillOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (File.Exists(CatalogPath))
                return;

            CIMS_CatalogAutoFill.AutoFill();
        }
    }
}
