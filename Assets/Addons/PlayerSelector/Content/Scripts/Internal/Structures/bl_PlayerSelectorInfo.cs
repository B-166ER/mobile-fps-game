using MFPS.Core;
using UnityEngine;

namespace MFPS.Addon.PlayerSelector
{
    [System.Serializable]
    public class bl_PlayerSelectorInfo : MFPSGameItem
    {
        public GameObject Prefab;
        [Tooltip("In case this player prefab use multiple skins, this identify which skin will be active.")]
        public int SkinID;

        public int Price
        {
            get => Unlockability.Price;
        }

        [HideInInspector] public int ID;
        [HideInInspector] public Team team;

        public bool isEquipedOne()
        {
            return bl_PlayerSelectorData.GetTeamOperatorID(team) == ID;
        }

        // For compatibility with older versions
        public Sprite Preview
        {
            get => Icon;
            set => Icon = value;
        }
    }
}