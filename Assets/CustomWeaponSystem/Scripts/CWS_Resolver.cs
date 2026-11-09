using UnityEngine;

namespace CustomWeaponSystem
{
    public static class CWS_Resolver
    {
        public static int Resolve(int gunId)
        {
            try
            {
                var families = CWS_Families.Asset;
                if (families == null)
                    return gunId;

                var family = families.GetFamilyOf(gunId);
                if (family == null)
                    return gunId;

                return CWS_PlayerSelection.Get(family.Name);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[CWS] Resolve failed for gunId {gunId}: {ex.Message}");
                return gunId;
            }
        }
    }
}
