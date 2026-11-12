using System;
using System.Collections.Generic;
using UnityEngine;

namespace CustomArmsSystem
{
    /// <summary>
    /// Puts a <see cref="CAS_ArmsCombination"/> (glove + sleeve + skin) on the local player's FP arms and can
    /// swap it at any time. Only the local player has FP arms, so this is ONE object for the whole game:
    /// it creates itself at startup (from Resources/FPArmsSettings) and survives scene loads.
    /// Nothing has to be added to player prefabs or scenes.
    ///
    /// How it finds the arms: MFPS spawns every FP weapon (each with its own copy of the arms) under the local
    /// player's bl_GunManager. After each spawn (onLocalWeaponLoadoutReady) and each weapon change (covers
    /// pickups and bought weapons) it gives every arm renderer there the same 3 runtime materials.
    /// MFPS's own arm material assets are never edited.
    ///
    /// Use: CAS_FPArmsSwapper.Instance.Apply(combination) or .SetPart(part).
    /// Test in Play mode: select "[CAS] FP Arms" (DontDestroyOnLoad) and drag a combination into the field,
    /// or right-click the component > Next Preset.
    /// </summary>
    [DisallowMultipleComponent]
    public class CAS_FPArmsSwapper : MonoBehaviour
    {
        public static CAS_FPArmsSwapper Instance { get; private set; }

        [Tooltip("The current look. Change it in Play mode to swap live.")]
        [SerializeField] private CAS_ArmsCombination combination;
        [SerializeField] private CAS_FPArmsSettings settings;

        /// <summary>Fired after a new combination was applied.</summary>
        public event Action<CAS_ArmsCombination> Changed;

        public CAS_ArmsCombination Current => combination;

        private const int SlotCount = 3; // Sleeve, Gloves, Skin (CAS_ArmsSlot order)
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int GlossMapId = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        private readonly Material[] _materials = new Material[SlotCount];
        private readonly CAS_ArmsPart[] _parts = new CAS_ArmsPart[SlotCount];
        private readonly List<SkinnedMeshRenderer> _rendererBuffer = new List<SkinnedMeshRenderer>();
        private bool _team2;
        private int _presetIndex = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var loaded = Resources.Load<CAS_FPArmsSettings>(CAS_FPArmsSettings.ResourceName);
            if (loaded == null || loaded.templateMaterial == null) return;

            var go = new GameObject("[CAS] FP Arms");
            DontDestroyOnLoad(go);
            go.AddComponent<CAS_FPArmsSwapper>().Init(loaded);
        }

        private void Init(CAS_FPArmsSettings s)
        {
            settings = s;
            for (int i = 0; i < SlotCount; i++)
            {
                _materials[i] = new Material(s.templateMaterial) { name = $"CAS_{(CAS_ArmsSlot)i} (runtime)" };
            }
            Apply(s.defaultCombination);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            bl_EventHandler.Player.onLocalWeaponLoadoutReady += OnLocalLoadoutReady;
            bl_EventHandler.onChangeWeapon += OnLocalChangeWeapon;
        }

        private void OnDisable()
        {
            bl_EventHandler.Player.onLocalWeaponLoadoutReady -= OnLocalLoadoutReady;
            bl_EventHandler.onChangeWeapon -= OnLocalChangeWeapon;
        }

        /// <summary>Every local spawn: the team may have changed, and all FP weapons are new.</summary>
        private void OnLocalLoadoutReady()
        {
            bool team2 = bl_MFPS.LocalPlayer.Team == Team.Team2;
            if (team2 != _team2)
            {
                _team2 = team2;
                for (int i = 0; i < SlotCount; i++) SetPartInternal(_parts[i]); // re-pick the team's sleeve colour
            }
            AssignToLocalArms();
        }

        /// <summary>A weapon was switched to; it may have just been picked up or bought.</summary>
        private void OnLocalChangeWeapon(int gunId) => AssignToLocalArms();

        /// <summary>Swap all three parts at once.</summary>
        public void Apply(CAS_ArmsCombination newCombination)
        {
            if (newCombination == null) return;
            combination = newCombination;
            for (int i = 0; i < SlotCount; i++) SetPartInternal(newCombination.GetPart((CAS_ArmsSlot)i));
            AssignToLocalArms();
            Changed?.Invoke(newCombination);
        }

        /// <summary>Swap a single part (any glove / sleeve / skin), keeping the other two.</summary>
        public void SetPart(CAS_ArmsPart part) => SetPartInternal(part);

        public CAS_ArmsPart GetPart(CAS_ArmsSlot slot) => _parts[(int)slot];

        // The materials are shared by every arm renderer, so changing them updates all arms at once.
        private void SetPartInternal(CAS_ArmsPart part)
        {
            if (part == null || _materials[0] == null) return;
            int slot = (int)part.Slot;
            _parts[slot] = part;

            Material m = _materials[slot];
            m.SetTexture(BaseMapId, part.GetBaseColor(_team2));
            m.SetColor(BaseColorId, Color.white);

            Texture2D normal = part.Normal;
            m.SetTexture(BumpMapId, normal);
            SetKeyword(m, "_NORMALMAP", normal != null);

            Texture2D gloss = null;
            float smoothness = part.Slot == CAS_ArmsSlot.Sleeve ? settings.sleeveSmoothness : settings.skinSmoothness;
            if (part is CAS_GloveData glove)
            {
                gloss = glove.smoothnessMap;
                smoothness = glove.smoothness; // with a map: multiplier of the map's alpha
            }
            m.SetTexture(GlossMapId, gloss);
            SetKeyword(m, "_METALLICSPECGLOSSMAP", gloss != null);
            m.SetFloat(SmoothnessId, smoothness);
            m.SetFloat(MetallicId, 0f);
        }

        private void AssignToLocalArms()
        {
            var refs = bl_MFPS.LocalPlayerReferences;
            if (refs == null || refs.gunManager == null || _materials[0] == null) return;

            _rendererBuffer.Clear();
            refs.gunManager.GetComponentsInChildren(true, _rendererBuffer);
            foreach (var r in _rendererBuffer)
            {
                if (!IsArms(r)) continue;
                var mats = r.sharedMaterials;
                if (mats.Length < SlotCount) continue;
                bool changed = false;
                for (int i = 0; i < SlotCount; i++)
                {
                    if (mats[i] == _materials[i]) continue;
                    mats[i] = _materials[i];
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private bool IsArms(SkinnedMeshRenderer r)
        {
            Mesh mesh = r.sharedMesh;
            if (mesh == null) return false;
            return settings.armsMesh != null ? mesh == settings.armsMesh : mesh.name == "ArmsPayDay";
        }

        private static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (int i = 0; i < SlotCount; i++)
            {
                if (_materials[i] != null) Destroy(_materials[i]);
            }
        }

        [ContextMenu("Next Preset")]
        public void NextPreset()
        {
            var presets = settings != null ? settings.testPresets : null;
            if (presets == null || presets.Length == 0) return;
            _presetIndex = (_presetIndex + 1) % presets.Length;
            Apply(presets[_presetIndex]);
            Debug.Log($"{nameof(CAS_FPArmsSwapper)}: now showing '{combination?.displayName}'.", this);
        }

#if UNITY_EDITOR
        // Dragging another combination into the field in Play mode swaps it live.
        private void OnValidate()
        {
            if (Application.isPlaying && Instance == this && combination != null) Apply(combination);
        }
#endif
    }
}