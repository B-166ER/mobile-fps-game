using MFPSEditor;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(bl_NetworkGun))]
public class bl_NetworkGunEditor : Editor
{
    private bl_NetworkGun script;
    private bl_PlayerReferences playerReferences;
    private readonly List<string> FPWeaponsAvailable = new();
    private bl_Gun[] LocalGuns;
    private int selectLG = 0;
    public bool isInEditMode = false;
    public int editMode = 0;
    private readonly GUIContent[] editModeContents =
    {
        new("Left Hand", "Select and edit the current weapon's left-hand IK grip point."),
        new("Weapon", "Select and move or rotate the current weapon. Choose All (Weapon Root) above to reposition every weapon together.")
    };
    private bl_NetworkGun[] previewWeapons = System.Array.Empty<bl_NetworkGun>();
    private GUIContent[] previewWeaponNames = System.Array.Empty<GUIContent>();
    private bool[] previewWeaponActiveStates = System.Array.Empty<bool>();
    private int previewWeaponIndex;
    private bl_NetworkGun activePreviewWeapon;
    private Transform previewWeaponsRoot;
    private bl_PlayerIKBase activeIK;
    private PreviewTransformSnapshot previewSnapshot;

    private struct PreviewTransformSnapshot
    {
        public Vector3 targetPosition;
        public Quaternion targetRotation;
        public Vector3 targetScale;
        public Vector3 leftHandPosition;
        public Quaternion leftHandRotation;
        public Vector3 leftHandScale;
        public bool hasLeftHand;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnEnable()
    {
        script = (bl_NetworkGun)target;
        playerReferences = script.transform.root.GetComponent<bl_PlayerReferences>();
        if (playerReferences != null && playerReferences.gunManager != null)
        {
            var weaponContainer = playerReferences.gunManager.weaponContainer;
            if (weaponContainer != null)
            {
                var weapons = weaponContainer.GetAllWeaponsPrefabs();
                LocalGuns = new bl_Gun[weapons.Count];
                for (int i = 0; i < weapons.Count; i++)
                {
                    LocalGuns[i] = weapons[i] as bl_Gun;
                    string weaponName = $"{weapons[i].Info.Type}/{weapons[i].name}";
                    FPWeaponsAvailable.Add(weaponName);
                }
            }
            else
            {
                LocalGuns = playerReferences.gunManager.transform.GetComponentsInChildren<bl_Gun>(true);
                for (int i = 0; i < LocalGuns.Length; i++)
                {
                    FPWeaponsAvailable.Add(LocalGuns[i].name);
                }
            }
        }

        SceneView.duringSceneGui -= this.OnSceneGUI;
        SceneView.duringSceneGui += this.OnSceneGUI;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnDisable()
    {
        SceneView.duringSceneGui -= this.OnSceneGUI;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        bool allowSceneObjects = !EditorUtility.IsPersistent(script);

        EditorGUI.BeginChangeCheck();
        if (script.LocalGun != null)
        {
            //script.gameObject.name = bl_GameData.Instance.GetWeapon(script.LocalGun.GunID).Name;
        }

        EditorGUILayout.BeginVertical("box");
        script.LocalGun = EditorGUILayout.ObjectField("Local Weapon", script.LocalGun, typeof(bl_Gun), allowSceneObjects) as bl_Gun;
        EditorGUILayout.EndVertical();

        if (script.LocalGun != null)
        {
            if (script.LocalGun.Info.Type != GunType.Melee)
            {
                EditorGUILayout.BeginVertical("box");
                if (script.LocalGun.Info.Type == GunType.Grenade)
                {
                    script.Bullet = EditorGUILayout.ObjectField("Bullet", script.Bullet, typeof(GameObject), allowSceneObjects) as GameObject;
                }
                if (script.LocalGun.Info.Type != GunType.Grenade)
                {
                    script.MuzzleFlash = EditorGUILayout.ObjectField("MuzzleFlash", script.MuzzleFlash, typeof(ParticleSystem), allowSceneObjects) as ParticleSystem;
                }
                script.tpFirePoint = EditorGUILayout.ObjectField(new GUIContent("TP Fire Point", "If null, the muzzleflash will be used as point, if muzzle is null, the transform itself will be used as reference."), script.tpFirePoint, typeof(Transform), allowSceneObjects) as Transform;
                if (script.LocalGun.Info.Type == GunType.Grenade)
                {
                    script.DesactiveOnOffAmmo = EditorGUILayout.ObjectField("Desactive On No Ammo", script.DesactiveOnOffAmmo, typeof(GameObject), allowSceneObjects) as GameObject;
                }
                EditorGUILayout.EndVertical();
            }

            GUILayout.BeginVertical("box");
            script.useCustomPlayerAnimations = EditorGUILayout.ToggleLeft("Use Custom Player Animations", script.useCustomPlayerAnimations, EditorStyles.toolbarButton);
            if (script.useCustomPlayerAnimations)
            {
                GUILayout.Space(2);
                EditorGUILayout.HelpBox("Check the Player Animations > Weapon Animation, documentation for setup this.", MessageType.Info);
                script.customUpperAnimationID = EditorGUILayout.IntField("Custom Animator State ID", script.customUpperAnimationID);
                script.customFireAnimationName = EditorGUILayout.TextField("Custom Fire Animation Name", script.customFireAnimationName);
                script.customFireAnimationsCount = EditorGUILayout.IntField("Custom Fire Animations Count", script.customFireAnimationsCount);
            }
            GUILayout.EndVertical();

            if (script.LocalGun.Info.Type != GunType.Grenade && script.LocalGun.Info.Type != GunType.Melee)
            {
                GUILayout.BeginVertical("box");
                if (script.LeftHandPosition != null)
                {
                    if (GUILayout.Button("Edit Positions"))
                    {
                        OpenIKWindow(script);
                    }
                }
                else
                {
                    if (GUILayout.Button("Set Up Hand IK"))
                    {
                        GameObject gobject = new GameObject("LeftHandPoint");
                        Undo.RegisterCreatedObjectUndo(gobject, "Create Left Hand IK Point");
                        gobject.transform.parent = script.transform;
                        gobject.transform.position = bl_UtilityHelper.CalculateCenter(script.transform);
                        gobject.transform.localEulerAngles = Vector3.zero;
                        script.LeftHandPosition = gobject.transform;
                        OpenIKWindow(script);
                    }
                }
                if (IsInContainer(out var container))
                {
                    if (!container.weapons.Exists((x) =>
                    {
                        return x.Weapon != null && x.Weapon == script;
                    }))
                    {
                        if (GUILayout.Button("Enlist TPWeapon"))
                        {
                            container.FetchChildWeapons();
                            Repaint();
                        }
                    }
                }
                GUILayout.EndVertical();
            }
            else
            {
                if (IsInContainer(out var container))
                {
                    if (!container.weapons.Exists((x) =>
                    {
                        return x.Weapon != null && x.Weapon == script;
                    }))
                    {
                        if (GUILayout.Button("Enlist TPWeapon", EditorStyles.toolbarButton))
                        {
                            container.FetchChildWeapons();
                            Repaint();
                        }
                    }
                }
            }
        }
        else
        {
            if (playerReferences != null && playerReferences.gunManager != null)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label("Select the local weapon of this TPWeapon");
                GUILayout.BeginHorizontal();
                GUILayout.Label("FPWeapon:", GUILayout.Width(100));
                selectLG = EditorGUILayout.Popup(selectLG, FPWeaponsAvailable.ToArray());
                if (GUILayout.Button("Select", EditorStyles.toolbarButton, GUILayout.Width(75)))
                {
                    script.LocalGun = LocalGuns[selectLG];
                }
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            else
            {
                if (GUILayout.Button("Open FPWeapons", EditorStyles.toolbarButton))
                {
                    bl_GunManager gm = script.transform.root.GetComponentInChildren<bl_GunManager>();
                    Selection.activeObject = gm.transform.GetChild(0).gameObject;
                    EditorGUIUtility.PingObject(gm.transform.GetChild(0).gameObject);
                }
            }
        }
        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }

    void OnSceneGUI(SceneView sceneView)
    {
        if (!isInEditMode || playerReferences == null || playerReferences.playerCamera == null) return;

        bl_WeaponPoseSceneGuide.Draw(activePreviewWeapon != null ? activePreviewWeapon : script, playerReferences);

        DrawEditSceneButtons();
    }

    void DrawEditSceneButtons()
    {
        if (!isInEditMode) return;

        Handles.BeginGUI();

        bl_NetworkGun previewWeapon = activePreviewWeapon != null ? activePreviewWeapon : script;
        Transform previewTarget = GetPreviewTarget();
        Vector3 abovePoint = (previewTarget != null ? previewTarget.position : previewWeapon.transform.position) + (Vector3.up * 0.15f);
        Vector2 guiPoint = HandleUtility.WorldToGUIPoint(abovePoint);
        Rect rect = new Rect(guiPoint.x - 70, guiPoint.y - 50, 140, 20);

        if (previewWeaponNames.Length > 1)
        {
            rect.y -= 25;
            int selectedIndex = EditorGUI.Popup(rect, previewWeaponIndex, previewWeaponNames);
            if (selectedIndex != previewWeaponIndex)
            {
                TrySwitchPreviewWeapon(selectedIndex);
                previewWeapon = activePreviewWeapon != null ? activePreviewWeapon : script;
                previewTarget = GetPreviewTarget();
            }
            rect.y += 25;
        }

        int mode = GUI.Toolbar(rect, editMode, editModeContents);

        if (mode != editMode)
        {
            editMode = mode;
            if (previewWeaponIndex == 0)
            {
                Selection.activeObject = previewWeaponsRoot != null ? previewWeaponsRoot.gameObject : null;
            }
            else if (editMode == 0)
            {
                if (previewWeapon.LeftHandPosition != null) Selection.activeObject = previewWeapon.LeftHandPosition.gameObject;
            }
            else
            {
                Selection.activeObject = previewWeapon.gameObject;
            }
        }

        Handles.EndGUI();
    }

    void OpenIKWindow(bl_NetworkGun script)
    {
        bl_PlayerReferences pa = script.transform.root.GetComponent<bl_PlayerReferences>();
        if (pa == null || pa.playerAnimations == null)
        {
            Debug.LogWarning("Couldn't find the player references or player animations required to preview the arms IK.");
            return;
        }

        Animator anim = pa.playerAnimations.Animator;

        CachePreviewWeapons(script);

        var pis = pa.playerAnimations.GetComponentsInChildren<bl_PlayerIKBase>(true);
        if (pis == null || pis.Length == 0)
        {
            Debug.LogWarning("Couldn't found the player IK script inside the player prefab!");
            return;
        }

        AnimatorRunner window = (AnimatorRunner)EditorWindow.GetWindow(typeof(AnimatorRunner));
        window.Show();

        bl_PlayerIKBase hm = pis[0];
        if (pis.Length > 1)
        {
            for (int i = 0; i < pis.Length; i++)
            {
                if (pis[i] == null || !pis[i].gameObject.activeSelf) continue;

                hm = pis[i];
                break;
            }
        }

        if (hm != null)
        {
            activeIK = hm;
            hm.enabled = true;
            hm.CustomArmsIKHandler = null;
            if (hm is bl_PlayerIK defaultIK) defaultIK.BeginEditorPreview(activePreviewWeapon, false);
            else
            {
                pa.EditorSelectedGun = activePreviewWeapon;
                hm.Init();
            }
        }

        window.SetAnim(anim, () =>
        {
            Selection.activeObject = script.gameObject;
            ActiveEditorTracker.sharedTracker.isLocked = false;
            isInEditMode = false;
            if (hm is bl_PlayerIK defaultIK) defaultIK.EndEditorPreview();
            else pa.EditorSelectedGun = null;
            RestorePreviewWeaponActiveStates();
            activeIK = null;
            activePreviewWeapon = null;
        });

        editMode = 0;
        isInEditMode = true;
        ActiveEditorTracker.sharedTracker.isLocked = true;
        CapturePreviewSnapshot();
        if (activePreviewWeapon != null && activePreviewWeapon.LeftHandPosition != null) Selection.activeObject = activePreviewWeapon.LeftHandPosition.gameObject;
    }

    private void CachePreviewWeapons(bl_NetworkGun selectedWeapon)
    {
        bl_RemoteWeapons remoteWeapons = selectedWeapon.GetComponentInParent<bl_RemoteWeapons>();
        previewWeaponsRoot = remoteWeapons != null ? remoteWeapons.transform : selectedWeapon.transform.parent;
        previewWeapons = remoteWeapons != null
            ? remoteWeapons.GetComponentsInChildren<bl_NetworkGun>(true)
            : new[] { selectedWeapon };

        previewWeaponNames = new GUIContent[previewWeapons.Length + 1];
        previewWeaponNames[0] = new GUIContent("All (Weapon Root)", "Select the shared RemoteWeapons root to move or rotate every weapon together.");
        previewWeaponActiveStates = new bool[previewWeapons.Length];
        previewWeaponIndex = 1;
        for (int i = 0; i < previewWeapons.Length; i++)
        {
            bl_NetworkGun weapon = previewWeapons[i];
            string weaponName = weapon.LocalGun != null ? weapon.LocalGun.name : weapon.name;
            previewWeaponNames[i + 1] = new GUIContent(weaponName, $"Preview and edit the {weaponName} third-person weapon pose.");
            previewWeaponActiveStates[i] = weapon.gameObject.activeSelf;
            if (weapon == selectedWeapon) previewWeaponIndex = i + 1;
        }

        int weaponIndex = Mathf.Clamp(previewWeaponIndex - 1, 0, Mathf.Max(0, previewWeapons.Length - 1));
        activePreviewWeapon = previewWeapons.Length > 0 ? previewWeapons[weaponIndex] : selectedWeapon;
        SetOnlyPreviewWeaponActive(weaponIndex);
    }

    private void TrySwitchPreviewWeapon(int selectedIndex)
    {
        if (selectedIndex < 0 || selectedIndex >= previewWeaponNames.Length || selectedIndex == previewWeaponIndex) return;

        if (HasPreviewTransformChanges())
        {
            int choice = EditorUtility.DisplayDialogComplex(
                "Switch Preview Weapon",
                $"'{GetPreviewTarget().name}' has unsaved preview changes. Keep or discard them before switching weapons?",
                "Keep Changes",
                "Cancel",
                "Discard Changes");

            if (choice == 1) return;
            if (choice == 2) RestorePreviewSnapshot();
            else RecordPreviewChanges();
        }

        previewWeaponIndex = selectedIndex;
        if (selectedIndex == 0)
        {
            editMode = 1;
            CapturePreviewSnapshot();
            Selection.activeObject = previewWeaponsRoot != null ? previewWeaponsRoot.gameObject : null;
            SceneView.RepaintAll();
            return;
        }

        int weaponIndex = selectedIndex - 1;
        activePreviewWeapon = previewWeapons[weaponIndex];
        SetOnlyPreviewWeaponActive(weaponIndex);

        if (activeIK is bl_PlayerIK defaultIK) defaultIK.BeginEditorPreview(activePreviewWeapon, false);
        else if (activeIK != null)
        {
            playerReferences.EditorSelectedGun = activePreviewWeapon;
            activeIK.Init();
        }

        editMode = 0;
        CapturePreviewSnapshot();
        Selection.activeObject = activePreviewWeapon.LeftHandPosition != null
            ? activePreviewWeapon.LeftHandPosition.gameObject
            : activePreviewWeapon.gameObject;
        SceneView.RepaintAll();
    }

    private void SetOnlyPreviewWeaponActive(int selectedIndex)
    {
        for (int i = 0; i < previewWeapons.Length; i++)
        {
            if (previewWeapons[i] != null) previewWeapons[i].gameObject.SetActive(i == selectedIndex);
        }
    }

    private void RestorePreviewWeaponActiveStates()
    {
        for (int i = 0; i < previewWeapons.Length && i < previewWeaponActiveStates.Length; i++)
        {
            if (previewWeapons[i] != null) previewWeapons[i].gameObject.SetActive(previewWeaponActiveStates[i]);
        }
    }

    private void CapturePreviewSnapshot()
    {
        if (activePreviewWeapon == null) return;

        Transform targetTransform = GetPreviewTarget();
        if (targetTransform == null) return;
        previewSnapshot.targetPosition = targetTransform.localPosition;
        previewSnapshot.targetRotation = targetTransform.localRotation;
        previewSnapshot.targetScale = targetTransform.localScale;
        previewSnapshot.hasLeftHand = previewWeaponIndex > 0 && activePreviewWeapon.LeftHandPosition != null;
        if (!previewSnapshot.hasLeftHand) return;

        Transform leftHand = activePreviewWeapon.LeftHandPosition;
        previewSnapshot.leftHandPosition = leftHand.localPosition;
        previewSnapshot.leftHandRotation = leftHand.localRotation;
        previewSnapshot.leftHandScale = leftHand.localScale;
    }

    private bool HasPreviewTransformChanges()
    {
        if (activePreviewWeapon == null) return false;

        Transform targetTransform = GetPreviewTarget();
        if (targetTransform == null) return false;
        if (targetTransform.localPosition != previewSnapshot.targetPosition ||
            targetTransform.localRotation != previewSnapshot.targetRotation ||
            targetTransform.localScale != previewSnapshot.targetScale) return true;

        if (previewWeaponIndex == 0) return false;
        Transform leftHand = activePreviewWeapon.LeftHandPosition;
        if (!previewSnapshot.hasLeftHand) return leftHand != null;
        return leftHand == null || leftHand.localPosition != previewSnapshot.leftHandPosition ||
               leftHand.localRotation != previewSnapshot.leftHandRotation ||
               leftHand.localScale != previewSnapshot.leftHandScale;
    }

    private void RestorePreviewSnapshot()
    {
        if (activePreviewWeapon == null) return;

        Transform targetTransform = GetPreviewTarget();
        if (targetTransform == null) return;
        targetTransform.SetLocalPositionAndRotation(previewSnapshot.targetPosition, previewSnapshot.targetRotation);
        targetTransform.localScale = previewSnapshot.targetScale;
        if (!previewSnapshot.hasLeftHand || activePreviewWeapon.LeftHandPosition == null) return;

        Transform leftHand = activePreviewWeapon.LeftHandPosition;
        leftHand.SetLocalPositionAndRotation(previewSnapshot.leftHandPosition, previewSnapshot.leftHandRotation);
        leftHand.localScale = previewSnapshot.leftHandScale;
    }

    private void RecordPreviewChanges()
    {
        if (activePreviewWeapon == null) return;

        Transform targetTransform = GetPreviewTarget();
        if (targetTransform == null) return;
        EditorUtility.SetDirty(targetTransform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(targetTransform);
        if (previewWeaponIndex > 0 && activePreviewWeapon.LeftHandPosition != null)
        {
            EditorUtility.SetDirty(activePreviewWeapon.LeftHandPosition);
            PrefabUtility.RecordPrefabInstancePropertyModifications(activePreviewWeapon.LeftHandPosition);
        }
    }

    private Transform GetPreviewTarget()
    {
        if (previewWeaponIndex == 0) return previewWeaponsRoot;
        return activePreviewWeapon != null ? activePreviewWeapon.transform : script.transform;
    }

    private bool IsInContainer(out bl_WorldWeaponsContainer container)
    {
        container = script.GetComponentInParent<bl_WorldWeaponsContainer>();
        return container != null;
    }
}
