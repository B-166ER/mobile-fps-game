using UnityEngine;

namespace CustomWeaponSystem
{
    /// <summary>
    /// Loads <see cref="CWS_WeaponFamilies"/> from Resources once.
    /// </summary>
    public static class CWS_Families
    {
        private static CWS_WeaponFamilies _asset;
        private static bool _warnedMissing;

        public static CWS_WeaponFamilies Asset
        {
            get
            {
                if (_asset == null)
                    _asset = Resources.Load<CWS_WeaponFamilies>("WeaponFamilies");

                if (_asset == null && !_warnedMissing)
                {
                    _warnedMissing = true;
                    Debug.LogWarning("[CWS] WeaponFamilies asset not found at Resources/WeaponFamilies. Family resolution is disabled until you run Tools/Custom Weapon System/Setup Family Customizers.");
                }

                return _asset;
            }
        }

        /// <summary>Clears the cached Resources load (editor setup after moving the asset).</summary>
        public static void ResetCache()
        {
            _asset = null;
            _warnedMissing = false;
        }
    }
}
