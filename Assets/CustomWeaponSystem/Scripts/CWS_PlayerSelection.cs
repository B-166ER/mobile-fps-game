using UnityEngine;

namespace CustomWeaponSystem
{
    /// <summary>
    /// Per-player (not per-class) chosen variant per weapon family, stored in PlayerPrefs.
    /// </summary>
    public static class CWS_PlayerSelection
    {
        private const string KeyPrefix = "cws.family.";

        public static int Get(string familyName)
        {
            var families = CWS_Families.Asset;
            if (families == null || string.IsNullOrEmpty(familyName))
                return 0;

            var family = families.GetFamily(familyName);
            if (family == null)
                return 0;

            var key = KeyPrefix + familyName;
            if (!PlayerPrefs.HasKey(key))
                return family.DefaultGunID;

            int saved = PlayerPrefs.GetInt(key);
            return family.Contains(saved) ? saved : family.DefaultGunID;
        }

        public static void Set(string familyName, int gunId)
        {
            if (string.IsNullOrEmpty(familyName))
                return;

            var families = CWS_Families.Asset;
            if (families == null)
                return;

            var family = families.GetFamily(familyName);
            if (family == null || !family.Contains(gunId))
                return;

            PlayerPrefs.SetInt(KeyPrefix + familyName, gunId);
            PlayerPrefs.Save();
        }
    }
}
