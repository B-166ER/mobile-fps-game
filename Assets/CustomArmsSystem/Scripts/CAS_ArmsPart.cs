using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>
    /// Material slots of the MFPS FP arms mesh (Arms.fbx "ArmsPayDay"), in submesh order.
    /// Every arm renderer in FP Weapons uses this order, whatever material names it has.
    /// </summary>
    public enum CAS_ArmsSlot
    {
        Sleeve = 0,
        Gloves = 1,
        Skin = 2,
    }

    /// <summary>
    /// Shared base for one selectable arms part (glove, sleeve or skin).
    /// Textures must use the default arms UV layout (see Assets/CustomArmsSystem/CustomGloves).
    /// </summary>
    public abstract class CAS_ArmsPart : ScriptableObject
    {
        [Tooltip("Stable id used for saving/syncing the choice. Never change it after release.")]
        public string id;
        public string displayName;
        [Tooltip("Shown in the customization UI. Optional for now.")]
        public Sprite icon;

        public abstract CAS_ArmsSlot Slot { get; }

        /// <summary>Colour texture to show for the given team (only sleeves differ per team).</summary>
        public abstract Texture2D GetBaseColor(bool team2);
        public abstract Texture2D Normal { get; }

        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (string.IsNullOrEmpty(displayName)) displayName = id;
        }
    }
}