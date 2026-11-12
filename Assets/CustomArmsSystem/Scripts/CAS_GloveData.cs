using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>Gloves (or bare hands): material slot 1 of the FP arms.</summary>
    [CreateAssetMenu(fileName = "Glove_", menuName = "Custom Arms System/Glove")]
    public class CAS_GloveData : CAS_ArmsPart
    {
        [Tooltip("669x955 colour texture on the default glove UV. sRGB on.")]
        public Texture2D baseColor;
        [Tooltip("1024x1024, imported as Normal map.")]
        public Texture2D normal;
        [Tooltip("512x512. RGB = 0 (metallic/specular), A = smoothness. sRGB off. Optional.")]
        public Texture2D smoothnessMap;
        [Tooltip("Used when there is no smoothness map, or as its multiplier.")]
        [Range(0f, 1f)] public float smoothness = 0.5f;

        public override CAS_ArmsSlot Slot => CAS_ArmsSlot.Gloves;
        public override Texture2D GetBaseColor(bool team2) => baseColor;
        public override Texture2D Normal => normal;
    }
}