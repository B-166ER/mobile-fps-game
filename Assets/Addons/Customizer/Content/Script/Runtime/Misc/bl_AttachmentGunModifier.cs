using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MFPS.Addon.Customizer
{
    public class bl_AttachmentGunModifier : MonoBehaviour
    {
        #region Public members
        [Header("General")]
        public float extraWeight = 0;
        public int extraDamage = 0;
        [Header("Sight")]
        public bool OverrideAimPosition = false;
        public AimPositionMode aimPositionMode = AimPositionMode.Override;
        public bool disableScope = false;
        public Vector3 AimPosition;
        public int extraZoom = 0;
        public float extraAimSpeed = 0;
        [Header("Barrel")]
        public bool OverrideFireSound = false;
        public AudioClip FireSound;
        public float extraSpread = 0;
        public float extraBulletSpeed = 0;
        [Range(-5, 5)] public float extraRecoil = 0;
        public int extraRange = 0;
        [Header("Magazine")]
        public int ExtraBullets = 0;
        public float extraReloadTime = 0;

        [FormerlySerializedAs("m_Gun")]
        public bl_Gun targetWeapon;
        [HideInInspector] public Vector3 _defaultPosition;
        [HideInInspector] public Vector3 _defaultRotation;
        [HideInInspector] public bool _aimRecord = false;

        private bool defaultDataFetched = false;
        private Vector3 originalWeaponAimPos;
        public enum AimPositionMode
        {
            Additive,
            Override
        }
        #endregion

        /// <summary>
        /// 
        /// </summary>
        void OnEnable()
        {
            if (targetWeapon == null)
            {
                targetWeapon = GetComponentInParent<bl_Gun>();
            }

            ApplyModifiers();
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnDisable()
        {
            SetDefaults();
        }

        /// <summary>
        /// 
        /// </summary>
        public void ApplyModifiers()
        {
            if (targetWeapon == null)
            {
                targetWeapon = GetComponentInParent<bl_Gun>();
            }

            if (targetWeapon == null) return;

            if (!defaultDataFetched)
            {
                originalWeaponAimPos = targetWeapon.AimPosition;
                defaultDataFetched = true;
            }

            if (OverrideAimPosition)
            {
                if (aimPositionMode == AimPositionMode.Override)
                {
                    targetWeapon.AimPosition = AimPosition;
                }
                else
                {
                    targetWeapon.AimPosition = originalWeaponAimPos + AimPosition;
                }
                if (targetWeapon.GetComponent<bl_SniperScopeBase>() != null)
                {
                    targetWeapon.GetComponent<bl_SniperScopeBase>().enabled = !disableScope;
                }
            }

            if (OverrideFireSound && FireSound != null) targetWeapon.FireAudioClip = FireSound;
            targetWeapon.BulletsPerMagazine = ExtraBullets;
            targetWeapon.Zoom = -extraZoom;
            targetWeapon.Damage = extraDamage; // modify only the extra damage, that means if you set 0 of extra damage, only the gun base/default damage is gonna be applied.
            targetWeapon.MaxSpread = extraSpread;
            targetWeapon.WeaponWeight = extraWeight;
            targetWeapon.WeaponRecoil = extraRecoil;
            targetWeapon.AimSpeed = extraAimSpeed;
            targetWeapon.ReloadTime = extraReloadTime;
            targetWeapon.BulletSpeed = extraBulletSpeed;
            targetWeapon.Range = extraRange;
        }

        /// <summary>
        /// 
        /// </summary>
        public void SetDefaults()
        {
            if (targetWeapon == null) return;
            // in some cases only the weapon childs are disabled, do not reset the modifiers if that is the case.
            if (targetWeapon.gameObject.activeSelf) return;

#if MFPSTPV
            if (bl_CameraViewSettings.IsThirdPerson() && bl_MFPS.LocalPlayerReferences.gunManager.GetCurrentWeapon() == targetWeapon)
            {
                return;
            }
#endif

            if (OverrideFireSound)
            {
                targetWeapon.FireAudioClip = null;
            }
            targetWeapon.BulletsPerMagazine = 0;
            targetWeapon.Zoom = 0;
            targetWeapon.Damage = 0;
            targetWeapon.MaxSpread = 0;
            targetWeapon.WeaponWeight = 0;
            targetWeapon.WeaponRecoil = 0;
            targetWeapon.AimSpeed = 0;
            targetWeapon.ReloadTime = 0;
            targetWeapon.BulletSpeed = 0;
            targetWeapon.Range = 0;
        }

        public bool IsAimAdditive => aimPositionMode == AimPositionMode.Additive;
    }

#if UNITY_EDITOR
    [CanEditMultipleObjects]
    [CustomEditor(typeof(bl_AttachmentGunModifier))]
    public class bl_AttachmentGunModifierEditor : Editor
    {
        bl_AttachmentGunModifier script;
        bl_PlayerPlaceholder playerPlaceholder;

        private void OnEnable()
        {
            script = (bl_AttachmentGunModifier)target;
            if (script.targetWeapon == null)
            {
                script.targetWeapon = script.transform.GetComponentInParent<bl_Gun>();
                if (script.targetWeapon != null) EditorUtility.SetDirty(target);
            }
            playerPlaceholder = script.transform.GetComponentInParent<bl_PlayerPlaceholder>();
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            GUILayout.BeginVertical("box");
            if (script.targetWeapon == null)
            {
                EditorGUILayout.HelpBox("You can leave this field empty and it will be assigned in runtime.", MessageType.Info);
            }
            script.targetWeapon = EditorGUILayout.ObjectField("Gun", script.targetWeapon, typeof(bl_Gun), true) as bl_Gun;
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            script.OverrideAimPosition = EditorGUILayout.ToggleLeft("Override Aim Position", script.OverrideAimPosition, EditorStyles.toolbarButton);
            if (script.OverrideAimPosition)
            {
                GUILayout.Space(2);
                script.AimPosition = EditorGUILayout.Vector3Field("Aim Position", script.AimPosition);
                script.aimPositionMode = (bl_AttachmentGunModifier.AimPositionMode)EditorGUILayout.EnumPopup(new GUIContent("Aim Position Apply Mode", "Additive adds this position to the weapon default aim position, Override mode completely overrides the weapon default aim position."), script.aimPositionMode);
                if (script.targetWeapon != null && script.targetWeapon.GetComponent<bl_SniperScopeBase>() != null)
                {
                    script.disableScope = EditorGUILayout.ToggleLeft("Disable Sniper Scope", script.disableScope, EditorStyles.toolbarButton);
                }
            }
            script.extraZoom = EditorGUILayout.IntSlider("Extra Aim Zoom", script.extraZoom, -50, 50);
            script.extraAimSpeed = EditorGUILayout.Slider("Extra Aim Speed", script.extraAimSpeed, -10, 10);
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            script.OverrideFireSound = EditorGUILayout.ToggleLeft("Override Fire Sound", script.OverrideFireSound, EditorStyles.toolbarButton);
            if (script.OverrideFireSound)
            {
                GUILayout.Space(2);
                script.FireSound = EditorGUILayout.ObjectField("Fire Sound", script.FireSound, typeof(AudioClip), false) as AudioClip;
            }
            script.extraDamage = EditorGUILayout.IntField("Extra Damage", script.extraDamage);
            script.extraSpread = EditorGUILayout.Slider("Extra Spread", script.extraSpread, -5, 5);
            script.extraRecoil = EditorGUILayout.Slider("Extra Recoil", script.extraRecoil, -5, 5);
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            script.ExtraBullets = EditorGUILayout.IntSlider("Extra Bullets", script.ExtraBullets, -50, 50);
            script.extraReloadTime = EditorGUILayout.Slider("Extra Reload Time", script.extraReloadTime, -5, 5);
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            script.extraWeight = EditorGUILayout.Slider("Extra Weight", script.extraWeight, -3, 4);
            script.extraBulletSpeed = EditorGUILayout.Slider("Extra Bullet Speed", script.extraBulletSpeed, -200, 200);
            GUILayout.EndVertical();

            if (script.OverrideAimPosition && script.targetWeapon != null)
            {
                string bt = script._aimRecord ? "Save Aim Position" : "Edit Aim Position";
                if (GUILayout.Button(bt))
                {
                    var weaponTransform = script.targetWeapon.transform;
                    if (!script._aimRecord)
                    {
                        script._defaultPosition = weaponTransform.localPosition;
                        script._defaultRotation = weaponTransform.localEulerAngles;
                        if (script.AimPosition == Vector3.zero && !script.IsAimAdditive)
                        {
                            script.AimPosition = script.targetWeapon.AimPosition;
                        }
                        weaponTransform.localPosition = script.IsAimAdditive ? script.targetWeapon.AimPosition + script.AimPosition : script.AimPosition;
                        weaponTransform.localEulerAngles = script.targetWeapon.aimRotation;
                        script._aimRecord = true;
                        ActiveEditorTracker.sharedTracker.isLocked = true;
                        Selection.activeTransform = weaponTransform;
                    }
                    else
                    {
                        script.AimPosition = script.IsAimAdditive ? weaponTransform.localPosition - script.targetWeapon.AimPosition : weaponTransform.localPosition;
                        weaponTransform.localPosition = script._defaultPosition;
                        weaponTransform.localEulerAngles = script._defaultRotation;
                        script._aimRecord = false;
                        serializedObject.ApplyModifiedProperties();
                        EditorUtility.SetDirty(script);
                        Selection.activeTransform = script.transform;
                        ActiveEditorTracker.sharedTracker.isLocked = false;
                    }
                    if (playerPlaceholder != null) playerPlaceholder.CalibratingAim = script._aimRecord;
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            }
        }
    }
#endif
}