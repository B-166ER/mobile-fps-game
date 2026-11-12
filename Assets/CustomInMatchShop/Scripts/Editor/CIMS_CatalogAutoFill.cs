using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CustomInMatchShop.Editor
{
    public static class CIMS_CatalogAutoFill
    {
        const string DataDir = "Assets/CustomInMatchShop/Data";
        const string ResourcesDir = "Assets/CustomInMatchShop/Resources";
        const string SettingsPath = DataDir + "/CIMS_ShopSettings.asset";
        const string CatalogPath = DataDir + "/CIMS_ShopCatalog.asset";
        const string ResourcesSettingsPath = ResourcesDir + "/CIMS_ShopSettings.asset";
        const string ResourcesCatalogPath = ResourcesDir + "/CIMS_ShopCatalog.asset";

        [MenuItem("Tools/Custom In-Match Shop/Auto-fill Catalog")]
        public static void AutoFill()
        {
            EnsureFolders();

            var settings = LoadOrCreate<CIMS_ShopSettings>(SettingsPath);
            if (settings.startingMoney <= 0) settings.startingMoney = 5000;
            if (settings.killReward <= 0) settings.killReward = 1000;
            if (settings.buyWindowSeconds <= 0) settings.buyWindowSeconds = 90f;
            if (settings.maxThrowablesTotal <= 0) settings.maxThrowablesTotal = 4;
            if (settings.freeSpawnGrenadeCount <= 0) settings.freeSpawnGrenadeCount = 1;

            var catalog = LoadOrCreate<CIMS_ShopCatalog>(CatalogPath);
            catalog.entries.Clear();

            var gameData = bl_GameData.Instance;
            if (gameData == null)
            {
                Debug.LogError("[CIMS] bl_GameData.Instance is null — open MFPS GameData first.");
                return;
            }

            for (int i = 0; i < gameData.AllWeapons.Count; i++)
            {
                var info = gameData.AllWeapons[i];
                if (info == null || !info.Active) continue;

                switch (info.Type)
                {
                    case GunType.Melee:
                    case GunType.None:
                        continue;
                }

                int maxCarry = 1;
                if (info.Type == GunType.Grenade && info.Name != null && info.Name.IndexOf("Flash", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    maxCarry = 2;

                catalog.entries.Add(new CIMS_CatalogEntry
                {
                    gunId = i,
                    price = DefaultPrice(info.Type),
                    category = MapCategory(info.Type),
                    iconOverride = null,
                    maxCarry = info.Type == GunType.Grenade ? maxCarry : 1,
                });
            }

            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            AssetDatabase.Refresh();
            Debug.Log($"[CIMS] Auto-fill complete — {catalog.entries.Count} weapons, edit them in Assets/CustomInMatchShop/Resources/.");
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { ResourcesDir })
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
            }
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static CIMS_ShopCategory MapCategory(GunType type)
        {
            return type switch
            {
                GunType.Pistol => CIMS_ShopCategory.Pistols,
                GunType.Shotgun => CIMS_ShopCategory.MidTier,
                GunType.Machinegun => CIMS_ShopCategory.Rifles,
                GunType.Sniper => CIMS_ShopCategory.Rifles,
                GunType.Grenade => CIMS_ShopCategory.Grenades,
                GunType.Launcher => CIMS_ShopCategory.MidTier,
                _ => CIMS_ShopCategory.MidTier,
            };
        }

        static int DefaultPrice(GunType type)
        {
            return type switch
            {
                GunType.Pistol => 300,
                GunType.Shotgun => 1700,
                GunType.Machinegun => 2700,
                GunType.Sniper => 4750,
                GunType.Grenade => 300,
                GunType.Launcher => 5200,
                _ => 2000,
            };
        }

        static void SyncToResources(CIMS_ShopSettings settings, CIMS_ShopCatalog catalog)
        {
            var resSettings = LoadOrCreate<CIMS_ShopSettings>(ResourcesSettingsPath);
            resSettings.startingMoney = settings.startingMoney;
            resSettings.killReward = settings.killReward;
            resSettings.buyWindowSeconds = settings.buyWindowSeconds;
            resSettings.cartFallbackAnchorMin = settings.cartFallbackAnchorMin;
            resSettings.cartFallbackAnchorMax = settings.cartFallbackAnchorMax;
            resSettings.cartFallbackAnchoredPosition = settings.cartFallbackAnchoredPosition;
            resSettings.cartFallbackSize = settings.cartFallbackSize;
            resSettings.maxThrowablesTotal = settings.maxThrowablesTotal;
            resSettings.freeSpawnGrenadeCount = settings.freeSpawnGrenadeCount;
            resSettings.selectorOffsetFromWeaponSwitcher = settings.selectorOffsetFromWeaponSwitcher;

            var resCatalog = LoadOrCreate<CIMS_ShopCatalog>(ResourcesCatalogPath);
            resCatalog.entries = new List<CIMS_CatalogEntry>(catalog.entries);

            EditorUtility.SetDirty(resSettings);
            EditorUtility.SetDirty(resCatalog);
            AssetDatabase.SaveAssets();
        }

    }
}
