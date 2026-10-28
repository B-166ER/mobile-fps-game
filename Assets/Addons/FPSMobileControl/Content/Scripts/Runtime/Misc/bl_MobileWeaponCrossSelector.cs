using System;
using UnityEngine;
using UnityEngine.UI;

namespace MFPS.Mobile
{
    public class bl_MobileWeaponCrossSelector : MonoBehaviour
    {
        public GameObject selector;
        public Image activeWeaponImg;
        public SlotsUI[] slotsUI;

        private bl_PlayerReferences player;

        [Serializable]
        public class SlotsUI
        {
            public Image IconImg;
            public GameObject SelectedIndicator;
        }
        private void OnEnable()
        {
            bl_EventHandler.onChangeWeapon += OnWeaponChanged;
            bl_EventHandler.Player.onLocalEquipamentChanged += OnLoadoutChanged;
            bl_EventHandler.Player.onLocalWeaponLoadoutReady += OnLoadoutChanged;
        }

        private void OnDisable()
        {
            bl_EventHandler.onChangeWeapon -= OnWeaponChanged;
            bl_EventHandler.Player.onLocalEquipamentChanged -= OnLoadoutChanged;
            bl_EventHandler.Player.onLocalWeaponLoadoutReady -= OnLoadoutChanged;
        }

        private void OnWeaponChanged(int newGunId)
        {
            var weaponInfo = bl_MFPS.Weapon.GetWeaponInfo(newGunId);
            activeWeaponImg.sprite = weaponInfo.GunIcon;
        }

        private void OnLoadoutChanged()
        {
            player = bl_MFPS.LocalPlayerReferences;
            if (player == null) return;

            var loadout = player.gunManager.PlayerEquip;

            for (int i = 0; i < slotsUI.Length; i++)
            {
                if (i < loadout.Count)
                {
                    var weapon = loadout[i];
                    slotsUI[i].IconImg.sprite = weapon != null ? weapon.Info.GunIcon : null;
                }
                else
                {
                    slotsUI[i].IconImg.sprite = null;
                }
            }
        }

        public void ToggleSelector()
        {
            selector.SetActive(!selector.activeSelf);
        }

        public void OnSelectSlot(int slotId)
        {
            var player = bl_MFPS.LocalPlayerReferences;
            if (player == null) return;

            foreach (var slot in slotsUI)
            {
                slot.SelectedIndicator.SetActive(false);
            }

            slotsUI[slotId].SelectedIndicator.SetActive(true);

            player.gunManager.ChangeCurrentWeaponTo(slotId);
            SetActiveSelector(false);
        }

        public void SetActiveSelector(bool active)
        {
            selector.SetActive(active);
        }
    }
}
