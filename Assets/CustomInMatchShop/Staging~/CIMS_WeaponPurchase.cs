using CustomWeaponSystem;
using UnityEngine;

namespace CustomInMatchShop
{
    internal static class CIMS_WeaponPurchase
    {
        static bool Fail(string reason)
        {
            Debug.Log($"[CIMS] Buy refused: {reason}");
            return false;
        }

        public static bool TryPurchase(CIMS_CatalogEntry entry, int wallet, CIMS_ShopSettings settings, out int newBalance)
        {
            newBalance = wallet;
            if (entry == null) return Fail("no catalog entry");
            if (wallet < entry.price) return Fail($"not enough money ({wallet} < {entry.price})");

            var gm = bl_GameManager.Instance;
            if (gm == null || !bl_GameManager.IsLocalPlaying || gm.LocalPlayerReferences == null)
                return Fail("local player is not alive/spawned");

            var gunManager = gm.LocalPlayerReferences.gunManager;
            if (gunManager == null) return Fail("local player has no bl_GunManager");

            int resolvedId = CWS_Resolver.Resolve(entry.gunId);
            if (IsEquipped(gunManager, resolvedId, entry.gunId))
                return Fail($"weapon {resolvedId} already equipped");

            var weapon = gunManager.GetWeapon(resolvedId);
            if (weapon == null)
                return Fail($"weapon id {resolvedId} (catalog {entry.gunId}) is not in the local player's FP weapon list");

            int slot = CIMS_WeaponSlots.GetLoadoutSlot(weapon.Info.Type);
            bool slotExists = gunManager.PlayerEquip != null && gunManager.PlayerEquip.Count > slot;
            var previous = slotExists ? gunManager.PlayerEquip[slot] : null;
            bool replacingHeldSlot = slotExists && gunManager.currentWeaponIndex == slot;

            // Drop the replaced weapon in front of the player (MFPS pickup, network-synced, thrown with force).
            if (previous != null && previous != weapon && ShouldDrop(slot, settings))
                ThrowOld(gunManager, previous);

            if (previous != null && previous != weapon && !replacingHeldSlot)
                previous.gameObject.SetActive(false);

            weapon.Setup(initial: true);
            if (weapon.Info.Type == GunType.Grenade)
            {
                weapon.bulletsLeft = 1;
                weapon.RemainingClips = weapon.numberOfClips;
            }

            if (replacingHeldSlot)
            {
                // Same slot as the gun in hand: ChangeCurrentWeaponTo would no-op, so swap instantly.
                gunManager.ChangeToInstant(weapon);
                bl_EventHandler.ChangeWeaponEvent(weapon.GunID);
                bl_EventHandler.Player.onLocalEquipamentChanged?.Invoke();
            }
            else
            {
                gunManager.AddWeaponToSlot(slot, weapon, addSlotIfNotExist: true, fireEvents: false);
                bool wasChatting = bl_GameData.isChatting;
                var prevFocus = bl_GameInput.InputFocus;
                bl_GameData.isChatting = false;
                bl_GameInput.InputFocus = MFPSInputFocus.Player;
                gunManager.ChangeCurrentWeaponTo(slot);
                bl_GameData.isChatting = wasChatting;
                bl_GameInput.InputFocus = prevFocus;
            }

            newBalance = wallet - entry.price;
            Debug.Log($"[CIMS] Bought {weapon.Info.Name} (id {resolvedId}) into slot {slot} for ${entry.price}. Balance ${newBalance}.");
            return true;
        }

        static bool ShouldDrop(int slot, CIMS_ShopSettings settings)
        {
            if (settings == null) return slot == 0;
            if (slot == 0) return settings.dropReplacedPrimary;
            if (slot == 1) return settings.dropReplacedPistol;
            return false; // grenade/knife slots never drop
        }

        static void ThrowOld(bl_GunManager gunManager, bl_Gun oldGun)
        {
            if (!oldGun.canBeThrown) return;
            var pickupManager = bl_GunPickUpManagerBase.Instance;
            if (pickupManager == null)
            {
                Debug.LogWarning("[CIMS] No bl_GunPickUpManager in the scene, old weapon not dropped.");
                return;
            }

            // Same data MFPS uses in bl_GunManager.ThrowWeapon: origin in front of the view, thrown forward.
            Transform view = gunManager.transform;
            pickupManager.ThrowGun(new bl_GunPickUpManagerBase.ThrowData
            {
                GunID = oldGun.GunID,
                Origin = view.position + view.forward * 0.6f - view.up * 0.15f,
                Direction = view.forward,
                Data = new[] { oldGun.RemainingClips, oldGun.bulletsLeft },
                AutoDestroy = false,
                WeaponType = oldGun.OriginalWeaponType
            });
        }

        public static bool IsEquipped(bl_GunManager gunManager, int resolvedId, int catalogGunId)
        {
            if (gunManager?.PlayerEquip == null)
                return false;

            foreach (var gun in gunManager.PlayerEquip)
            {
                if (gun == null) continue;
                if (gun.GunID == resolvedId || gun.GunID == catalogGunId)
                    return true;
            }

            return false;
        }
    }
}
