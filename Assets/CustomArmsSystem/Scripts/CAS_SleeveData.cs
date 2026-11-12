using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>Sleeves: material slot 0 of the FP arms.</summary>
    [CreateAssetMenu(fileName = "Sleeve_", menuName = "Custom Arms System/Sleeve")]
    public class CAS_SleeveData : CAS_ArmsPart
    {
        [Tooltip("512x853 colour texture on the default sleeve UV (Team 1, or both teams). sRGB on.")]
        public Texture2D baseColor;
        [Tooltip("Optional Team 2 colour. Empty = Team 2 uses Base Color too.")]
        public Texture2D team2BaseColor;
        [Tooltip("512x853, imported as Normal map.")]
        public Texture2D normal;

        public override CAS_ArmsSlot Slot => CAS_ArmsSlot.Sleeve;
        public override Texture2D GetBaseColor(bool team2) =>
            team2 && team2BaseColor != null ? team2BaseColor : baseColor;
        public override Texture2D Normal => normal;
    }
}