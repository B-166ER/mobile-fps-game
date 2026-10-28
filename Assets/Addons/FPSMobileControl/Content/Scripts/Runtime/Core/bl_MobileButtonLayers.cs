using System;
using System.Collections.Generic;
using UnityEngine;

namespace MFPS.Mobile
{
    public class bl_MobileButtonLayers : MonoBehaviour
    {
        public GameObject movementJoystick;
        public GameObject weaponSelector;
        public GameObject kitsButton;
        public GameObject chatButton;
        public GameObject voiceButton;
        public GameObject leaningButtons;
        public List<GameObject> weaponButtons;
        public List<GameObject> movementButtons;
        public List<GameObject> buttonGroups;

        /// <summary>
        /// 
        /// </summary>
        private void Start()
        {
            if (leaningButtons != null)
            {
                // check if the leaning buttons should be active
                var scriptType = Type.GetType("bl_PlayerSideLeaning");
                leaningButtons.SetActive(scriptType != null);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public static void ShowLayers(MobileButtonsLayers layers)
        {
            if (Instance == null) return;

            Instance.SetActiveLayers(true, layers);
        }

        /// <summary>
        /// 
        /// </summary>
        public static void HideLayers(MobileButtonsLayers layers)
        {
            if (Instance == null) return;

            Instance.SetActiveLayers(false, layers);
        }

        /// <summary>
        /// 
        /// </summary>
        public void SetActiveLayers(bool active, MobileButtonsLayers layers)
        {
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.MovementJoystick)) movementJoystick.SetActive(active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.Chat) && chatButton != null) chatButton.SetActive(active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.Voice) && voiceButton != null) voiceButton.SetActive(active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.Kits) && kitsButton != null) kitsButton.SetActive(active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.WeaponSelector) && weaponSelector != null) weaponSelector.SetActive(active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.MovementButtons)) SetActiveInList(movementButtons, active);
            if (layers.IsEnumFlagPresent(MobileButtonsLayers.WeaponButtons)) SetActiveInList(weaponButtons, active);
        }

        /// <summary>
        /// 
        /// </summary>
        public static void HideAllLayers()
        {
            if (Instance == null) return;

            if (Instance.movementJoystick != null) Instance.movementJoystick.SetActive(false);
            if (Instance.weaponSelector != null) Instance.weaponSelector.SetActive(false);
            if (Instance.kitsButton != null) Instance.kitsButton.SetActive(false);
            if (Instance.chatButton != null) Instance.chatButton.SetActive(false);
            if (Instance.voiceButton != null) Instance.voiceButton.SetActive(false);
            Instance.SetActiveInList(Instance.weaponButtons, false);
            Instance.SetActiveInList(Instance.movementButtons, false);
        }

        /// <summary>
        /// 
        /// </summary>
        private void SetActiveInList(List<GameObject> objects, bool active)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] == null) continue;
                objects[i].SetActive(active);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void SetActiveButtonGroup(int groupID)
        {
            if (buttonGroups == null) return;
            foreach (var group in buttonGroups)
            {
                if (group != null) group.SetActive(false);
            }
            buttonGroups[groupID].SetActive(true);
        }

        private static bl_MobileButtonLayers _instance;
        public static bl_MobileButtonLayers Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_MobileButtonLayers>(); }
                return _instance;
            }
        }
    }
}
