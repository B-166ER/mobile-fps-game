using System.Collections.Generic;
using UnityEngine;

namespace CustomWeaponSystem
{
    /// <summary>
    /// A group of weapons that play the same (e.g. all knives).
    /// The player picks one variant per family; spawn/shop/map pickups give that variant.
    /// </summary>
    [System.Serializable]
    public class WeaponFamily
    {
        public string Name;

        [Tooltip("Variant used when the player has not picked one. Must also be in Variants.")]
        [GunID] public int DefaultGunID;

        [Tooltip("Every weapon in this family, default included.")]
        [GunID] public List<int> Variants = new List<int>();

        public bool Contains(int gunId) => Variants.Contains(gunId);
    }

    /// <summary>
    /// Data asset holding all weapon families. Lives in Assets/CustomWeaponSystem/SO_data.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponFamilies", menuName = "Custom Weapon System/Weapon Families")]
    public class CWS_WeaponFamilies : ScriptableObject
    {
        public List<WeaponFamily> Families = new List<WeaponFamily>();

        /// <summary>Family that contains this gun, or null if the gun is in no family.</summary>
        public WeaponFamily GetFamilyOf(int gunId)
        {
            for (int i = 0; i < Families.Count; i++)
            {
                if (Families[i].Contains(gunId)) return Families[i];
            }
            return null;
        }

        public WeaponFamily GetFamily(string familyName)
        {
            return Families.Find(x => x.Name == familyName);
        }

        /// <summary>True if this gun is the default of its family, or belongs to no family.</summary>
        public bool IsDefaultOrStandalone(int gunId)
        {
            var family = GetFamilyOf(gunId);
            return family == null || family.DefaultGunID == gunId;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var seen = new HashSet<int>();
            foreach (var family in Families)
            {
                if (family.Variants.Count > 0 && !family.Variants.Contains(family.DefaultGunID))
                {
                    Debug.LogWarning($"[CWS] Family '{family.Name}': default GunID {family.DefaultGunID} is not in its Variants list.", this);
                }
                foreach (var id in family.Variants)
                {
                    if (!seen.Add(id))
                    {
                        Debug.LogWarning($"[CWS] GunID {id} is in more than one family (seen again in '{family.Name}').", this);
                    }
                }
            }
        }
#endif
    }
}
