using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>Wrist skin between glove and sleeve: material slot 2 of the FP arms.</summary>
    [CreateAssetMenu(fileName = "Skin_", menuName = "Custom Arms System/Skin")]
    public class CAS_SkinData : CAS_ArmsPart
    {
        [Tooltip("512x512 colour texture on the default skin UV. sRGB on.")]
        public Texture2D baseColor;
        [Tooltip("1024x1024, imported as Normal map.")]
        public Texture2D normal;

        public override CAS_ArmsSlot Slot => CAS_ArmsSlot.Skin;
        public override Texture2D GetBaseColor(bool team2) => baseColor;
        public override Texture2D Normal => normal;
    }
}