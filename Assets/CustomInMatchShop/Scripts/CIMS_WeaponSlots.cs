using UnityEngine;

namespace CustomInMatchShop
{
    internal static class CIMS_WeaponSlots
    {
        public static int GetLoadoutSlot(GunType gunType)
        {
            if (bl_GameData.Instance?.weaponSlotRuler == null)
            {
                return gunType switch
                {
                    GunType.Pistol => 1,
                    GunType.Grenade => 2,
                    _ => 0,
                };
            }

            int preferred = gunType switch
            {
                GunType.Pistol => 1,
                GunType.Grenade => 2,
                _ => 0,
            };

            if (bl_GameData.Instance.weaponSlotRuler.CanBeOnSlot(gunType, preferred))
                return preferred;

            for (int slot = 0; slot < 4; slot++)
            {
                if (bl_GameData.Instance.weaponSlotRuler.CanBeOnSlot(gunType, slot))
                    return slot;
            }

            return 0;
        }
    }
}
