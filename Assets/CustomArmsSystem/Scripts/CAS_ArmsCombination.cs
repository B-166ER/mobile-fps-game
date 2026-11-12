using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>
    /// One full FP arms look: a glove + a sleeve + a skin.
    /// Used for presets (default look, test looks, skins sold as a set). A player's own pick can
    /// later be any mix of parts; this asset is just a named, ready-made mix.
    /// </summary>
    [CreateAssetMenu(fileName = "Arms_", menuName = "Custom Arms System/Arms Combination")]
    public class CAS_ArmsCombination : ScriptableObject
    {
        [Tooltip("Stable id used for saving/syncing the choice. Never change it after release.")]
        public string id;
        public string displayName;
        public Sprite icon;

        public CAS_GloveData glove;
        public CAS_SleeveData sleeve;
        public CAS_SkinData skin;

        public bool IsComplete => glove != null && sleeve != null && skin != null;

        public CAS_ArmsPart GetPart(CAS_ArmsSlot slot)
        {
            switch (slot)
            {
                case CAS_ArmsSlot.Sleeve: return sleeve;
                case CAS_ArmsSlot.Gloves: return glove;
                case CAS_ArmsSlot.Skin: return skin;
                default: return null;
            }
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (string.IsNullOrEmpty(displayName)) displayName = id;
        }
    }
}