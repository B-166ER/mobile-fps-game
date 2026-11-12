using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>
    /// Settings for the FP arms swapper. One asset, loaded from Resources at game start:
    /// Assets/CustomArmsSystem/SO_data/Resources/FPArmsSettings.asset
    /// No asset = the swapper is not created and the arms stay as MFPS sets them.
    /// </summary>
    [CreateAssetMenu(fileName = ResourceName, menuName = "Custom Arms System/FP Arms Settings")]
    public class CAS_FPArmsSettings : ScriptableObject
    {
        public const string ResourceName = "FPArmsSettings";

        [Tooltip("Look used until something else is picked.")]
        public CAS_ArmsCombination defaultCombination;

        [Tooltip("URP/Lit material the 3 runtime materials are copied from (CAS_ArmsTemplate).")]
        public Material templateMaterial;

        [Tooltip("The FP arms mesh (Arms.fbx > ArmsPayDay). Only renderers using it are changed.")]
        public Mesh armsMesh;

        [Header("Smoothness for parts without a smoothness map")]
        [Range(0f, 1f)] public float sleeveSmoothness = 0.25f;
        [Range(0f, 1f)] public float skinSmoothness = 0.35f;

        [Header("Testing")]
        [Tooltip("Cycled by 'Next Preset' (right-click the CAS_FPArmsSwapper component in Play mode).")]
        public CAS_ArmsCombination[] testPresets;
    }
}