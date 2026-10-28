using MFPSEditor;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(bl_PlayerIK))]
public class bl_PlayerIKEditor : Editor
{
    bl_PlayerIK script;
    private Animator animator;
    public Transform headTransform;
    public Transform foreArmTransform;
    private Vector3 aimPos, oldAimPos;
    private Vector3 idlePos, oldIdlePos;
    public bl_PlayerReferences playerReferences;
    private bool hasTPWeapons = false;
    private bl_NetworkGun watchingWeapon;

    public bool isAiming = false;
    public bool editWeaponPose = false;
    private readonly GUIContent[] previewStates =
    {
        new("Idle", "Edit the right-hand position used while the weapon is not aiming."),
        new("Aiming", "Edit the right-hand position used while the weapon is aiming down sights.")
    };
    private readonly GUIContent[] weaponEditModes =
    {
        new("Left Hand", "Select and edit the current weapon's left-hand IK grip point."),
        new("Weapon", "Select and move or rotate the current weapon. Choose All (Weapon Root) to reposition every weapon together.")
    };
    public int currentPreviewState = 0;
    private int weaponEditMode;
    private bl_NetworkGun[] previewWeapons = System.Array.Empty<bl_NetworkGun>();
    private Renderer[][] previewWeaponRenderers = System.Array.Empty<Renderer[]>();
    private GUIContent[] previewWeaponNames = System.Array.Empty<GUIContent>();
    private bool[] previewWeaponActiveStates = System.Array.Empty<bool>();
    private int previewWeaponIndex;
    private int activePreviewWeaponArrayIndex;
    private Transform previewWeaponsRoot;
    private WeaponTransformSnapshot weaponSnapshot;
    private bool inspectorWasLocked;
    private bool editHandRotation;
    private Transform rightHandTransform;
    private Quaternion handRotationBase;
    private Quaternion handRotationHandle;
    private bool handRotationHandleInitialized;
    private PivotMode previousPivotMode;
    private bool pivotModeCaptured;

    private struct WeaponTransformSnapshot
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
        script = (bl_PlayerIK)target;
        animator = script.GetComponent<Animator>();
        playerReferences = script.GetComponentInParent<bl_PlayerReferences>();
        if (playerReferences != null)
        {
            var rw = script.GetComponentInChildren<bl_RemoteWeapons>(true);
            if (rw != null)
            {
                hasTPWeapons = rw.transform.childCount > 0;
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();

        base.OnInspectorGUI();

        PreviewButtons();

        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }

    void PreviewButtons()
    {
        if (animator == null) return;

        if (!hasTPWeapons)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.HelpBox("The TPWeapons are not instanced yet in this player or no weapon is enabled, if you want to preview the Aim Position you first have to instance the TPWeapon container in this player instance and enable a weapon, click in the Preview button to instance the TPWeapons automatically.", MessageType.Info);
            if (GUILayout.Button("Preview", GUILayout.Width(75)))
            {
                EditorUtility.DisplayDialog("Remember", "You are instanced the TPWeapon Container, make sure once you finish your operation, delete the TPWeapon container instances from your player prefab.", "Ok");

                var rw = script.GetComponentInChildren<bl_RemoteWeapons>(true);
                if (rw != null)
                {
                    rw.InstanceContainer(null, script.GetComponent<Animator>().avatar);
                    hasTPWeapons = rw.transform.childCount > 0;
                    EditorGUIUtility.PingObject(rw.gameObject);
                    Repaint();
                }
                else
                {
                    Debug.LogWarning("No TPWeapons was found active in this player, can't preview the arms IK without a weapon active!");
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        GUILayout.Space(6);
        if (script.editor_previewMode == 1)
        {
            script.editor_weight = EditorGUILayout.Slider("Preview IK Weight", script.editor_weight, 0, 1);
        }
        GUI.enabled = hasTPWeapons;
        if (GUILayout.Button("Preview Aim Position"))
        {
            AnimatorRunner window = (AnimatorRunner)EditorWindow.GetWindow(typeof(AnimatorRunner));
            window.Show();

            script.editor_preview_gun_id = -1;
            inspectorWasLocked = ActiveEditorTracker.sharedTracker.isLocked;
            ActiveEditorTracker.sharedTracker.isLocked = true;
            window.SetAnim(animator, () =>
            {
                script.EndEditorPreview();
                if (animator != null)
                {
                    animator.Update(0);
                    animator.Update(0);
                }
                editWeaponPose = false;
                editHandRotation = false;
                RestorePivotMode();
                Tools.current = Tool.View;
                currentPreviewState = 0;
                isAiming = false;
                RestoreWeaponActiveStates();
                Selection.activeObject = script.gameObject;
                ActiveEditorTracker.sharedTracker.isLocked = inspectorWasLocked;
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            });
            // change the editor handle tool to move
            Tools.current = Tool.View;
            Selection.activeObject = script.gameObject;
            watchingWeapon = script.transform.GetComponentInChildren<bl_NetworkGun>();
            CachePreviewWeapons(watchingWeapon);
            if (watchingWeapon != null)
            {
                script.GetComponentInParent<bl_PlayerReferences>().EditorSelectedGun = watchingWeapon;
                script.editor_preview_gun_id = watchingWeapon.GetGunID();
            }
            else
            {
                Debug.LogWarning("No TPWeapons was found active in this player, can't preview the arms IK without a weapon active!");
            }
            if (script.TryGetComponent<Animator>(out var anim))
            {
                script.CustomArmsIKHandler = null;
                headTransform = anim.GetBoneTransform(HumanBodyBones.Head);
                foreArmTransform = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                rightHandTransform = anim.GetBoneTransform(HumanBodyBones.RightHand);
                script.BeginEditorPreview(watchingWeapon, true, script.globalPoseSetupState == bl_PlayerIK.GlobalPoseSetupState.NeedsSetup);
                anim.Update(0f);
                RefreshPoseHandles();
            }
            else { Debug.Log("Can't preview without an animator attached"); }
        }
        GUI.enabled = true;
    }

    private void OnSceneGUI()
    {
        if (script.editor_previewMode == 1 && headTransform != null)
        {

            // draw a GUI button for the aim position
            Handles.BeginGUI();
            Vector3 aboveHeadPos = headTransform.position + (Vector3.up * 0.15f);
            Vector2 guiPoint = HandleUtility.WorldToGUIPoint(aboveHeadPos);
            Rect rect = new Rect(guiPoint.x - 70, guiPoint.y - 50, 140, 20);
            currentPreviewState = GUI.Toolbar(rect, currentPreviewState, previewStates);
            script.editor_is_aiming = currentPreviewState == 1;
            rect.y -= 25;
            EditorGUI.BeginChangeCheck();
            script.editor_preview_global = GUI.Toggle(rect, script.editor_preview_global, new GUIContent("Preview Global", "Edit the fallback idle and aim positions shared by weapons without a custom pose. Disable this to edit only the selected weapon."), EditorStyles.miniButton);
            if (EditorGUI.EndChangeCheck())
            {
                RefreshPoseHandles();
            }

            rect.y -= 25;
            bool requestedWeaponEdit = GUI.Toggle(rect, editWeaponPose, new GUIContent("Edit Weapon Pose", "Temporarily hide the idle/aim handles and show controls for positioning a weapon, its left-hand grip, or the shared weapon root."), EditorStyles.miniButton);
            if (requestedWeaponEdit != editWeaponPose)
            {
                editWeaponPose = requestedWeaponEdit;
                if (editWeaponPose)
                {
                    editHandRotation = false;
                    handRotationHandleInitialized = false;
                    EnsureValidWeaponEditMode();
                    CapturePivotMode();
                    Tools.pivotMode = PivotMode.Pivot;
                    Tools.current = Tool.Move;
                    CaptureWeaponSnapshot();
                    SelectWeaponEditTarget();
                }
                else
                {
                    RestorePivotMode();
                    Tools.current = Tool.View;
                    Selection.activeObject = script.gameObject;
                }
            }

            rect.y -= 25;
            bool requestedRotationEdit = GUI.Toggle(rect, editHandRotation, new GUIContent("Edit Hand Rotation", "Show a rotation gizmo at the right hand to adjust the global Hand Rotation Adjust offset. The idle/aim position handle is hidden while this mode is active."), EditorStyles.miniButton);
            if (requestedRotationEdit != editHandRotation)
            {
                editHandRotation = requestedRotationEdit;
                if (editHandRotation)
                {
                    RestorePivotMode();
                    editWeaponPose = false;
                    Tools.current = Tool.View;
                    Selection.activeObject = script.gameObject;
                    InitializeHandRotationHandle();
                }
                else
                {
                    handRotationHandleInitialized = false;
                }
            }

            if (editHandRotation)
            {
                rect.y -= 25;
                if (GUI.Button(rect, new GUIContent("Reset Hand Rotation", "Reset Hand Rotation Adjust to zero and restore the default right-hand orientation."), EditorStyles.miniButton))
                {
                    Undo.RecordObject(script, "Reset Right Hand Rotation Offset");
                    script.HandRotationAdjust = Vector3.zero;
                    handRotationHandle = handRotationBase;
                    EditorUtility.SetDirty(script);
                }
            }

            Handles.EndGUI();

            // Pose values are stored relative to the animated head. Rebuild their
            // world positions after every Animator evaluation so the handles cannot
            // retain a position calculated from an older head pose.
            RefreshPoseHandles();

            bl_WeaponPoseSceneGuide.Draw(watchingWeapon, playerReferences);

            Handles.DrawDottedLine(idlePos, aimPos, 2);

            if (foreArmTransform != null && playerReferences != null)
            {
                Vector3 polePos = playerReferences.transform.TransformPoint(script.rightPolePosition);
                Handles.DrawDottedLine(foreArmTransform.position, polePos, 2);
                Vector3 rhs = foreArmTransform.position - polePos;
                Handles.ConeHandleCap(0, polePos, Quaternion.LookRotation(rhs, Vector3.up), 0.1f, EventType.Repaint);
                EditorGUI.BeginChangeCheck();
                Vector3 adjustedPolePosition = Handles.PositionHandle(polePos, playerReferences.transform.rotation);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(script, "Edit Right Arm Pole Position");
                    script.rightPolePosition = playerReferences.transform.InverseTransformPoint(adjustedPolePosition);
                    EditorUtility.SetDirty(script);
                }
            }

            if (editWeaponPose)
            {
                DrawWeaponPoseMenu();
                return;
            }

            if (editHandRotation)
            {
                PreviewHandRotation();
                return;
            }

            if (script.editor_is_aiming) PreviewAiming();
            else PreviewIdle();
        }
    }

    private void CachePreviewWeapons(bl_NetworkGun selectedWeapon)
    {
        bl_RemoteWeapons remoteWeapons = script.GetComponentInChildren<bl_RemoteWeapons>(true);
        previewWeaponsRoot = remoteWeapons != null ? remoteWeapons.transform : null;
        previewWeapons = remoteWeapons != null
            ? remoteWeapons.GetComponentsInChildren<bl_NetworkGun>(true)
            : System.Array.Empty<bl_NetworkGun>();
        previewWeaponNames = new GUIContent[previewWeapons.Length + 1];
        previewWeaponRenderers = new Renderer[previewWeapons.Length][];
        previewWeaponNames[0] = new GUIContent("All (Weapon Root)", "Select the shared RemoteWeapons root to move or rotate every weapon together.");
        previewWeaponActiveStates = new bool[previewWeapons.Length];
        previewWeaponIndex = previewWeapons.Length > 0 ? 1 : 0;

        for (int i = 0; i < previewWeapons.Length; i++)
        {
            bl_NetworkGun weapon = previewWeapons[i];
            previewWeaponRenderers[i] = weapon.GetComponentsInChildren<Renderer>(true);
            string weaponName = weapon.LocalGun != null ? weapon.LocalGun.name : weapon.name;
            previewWeaponNames[i + 1] = new GUIContent(weaponName, $"Preview and edit the {weaponName} third-person weapon pose.");
            previewWeaponActiveStates[i] = weapon.gameObject.activeSelf;
            if (weapon == selectedWeapon)
            {
                previewWeaponIndex = i + 1;
                activePreviewWeaponArrayIndex = i;
            }
        }

        if (previewWeapons.Length > 0)
        {
            activePreviewWeaponArrayIndex = Mathf.Clamp(activePreviewWeaponArrayIndex, 0, previewWeapons.Length - 1);
            watchingWeapon = previewWeapons[activePreviewWeaponArrayIndex];
            SetOnlyWeaponActive(activePreviewWeaponArrayIndex);
        }
    }

    private void DrawWeaponPoseMenu()
    {
        Transform targetTransform = previewWeaponIndex == 0
            ? previewWeaponsRoot
            : watchingWeapon != null ? watchingWeapon.transform : null;
        if (targetTransform == null || previewWeaponNames.Length <= 1) return;

        Handles.BeginGUI();
        Rect rect = CalculateWeaponMenuRect(targetTransform);
        int selectedIndex = EditorGUI.Popup(rect, previewWeaponIndex, previewWeaponNames);
        if (selectedIndex != previewWeaponIndex) TrySwitchPreviewWeapon(selectedIndex);

        rect.y += 25f;
        float modeWidth = rect.width * 0.5f;
        Rect leftHandRect = new Rect(rect.x, rect.y, modeWidth, rect.height);
        Rect weaponRect = new Rect(rect.x + modeWidth, rect.y, modeWidth, rect.height);
        int requestedMode = weaponEditMode;
        using (new EditorGUI.DisabledScope(!CanEditLeftHand()))
        {
            if (GUI.Toggle(leftHandRect, weaponEditMode == 0, weaponEditModes[0], EditorStyles.miniButtonLeft)) requestedMode = 0;
        }
        if (GUI.Toggle(weaponRect, weaponEditMode == 1, weaponEditModes[1], EditorStyles.miniButtonRight)) requestedMode = 1;
        if (requestedMode != weaponEditMode)
        {
            weaponEditMode = requestedMode;
            SelectWeaponEditTarget();
        }
        Handles.EndGUI();
    }

    private Rect CalculateWeaponMenuRect(Transform fallbackTarget)
    {
        const float menuWidth = 140f;
        const float padding = 16f;

        SceneView sceneView = SceneView.currentDrawingSceneView;
        Camera sceneCamera = sceneView != null ? sceneView.camera : null;
        Renderer[] renderers = activePreviewWeaponArrayIndex >= 0 && activePreviewWeaponArrayIndex < previewWeaponRenderers.Length
            ? previewWeaponRenderers[activePreviewWeaponArrayIndex]
            : null;

        if (sceneCamera == null || !TryGetProjectedRendererRect(renderers, sceneCamera, out Rect weaponRect))
        {
            float fallbackOffset = HandleUtility.GetHandleSize(fallbackTarget.position) * 0.55f;
            Vector2 fallbackPoint = HandleUtility.WorldToGUIPoint(fallbackTarget.position + (Vector3.down * fallbackOffset));
            return new Rect(fallbackPoint.x - (menuWidth * 0.5f), fallbackPoint.y + padding, menuWidth, 20f);
        }

        Vector2 anchorPoint = HandleUtility.WorldToGUIPoint(fallbackTarget.position);
        float y = weaponRect.yMax + padding;
        return new Rect(anchorPoint.x - (menuWidth * 0.5f), y, menuWidth, 20f);
    }

    private static bool TryGetProjectedRendererRect(Renderer[] renderers, Camera sceneCamera, out Rect projectedRect)
    {
        projectedRect = default;
        if (renderers == null || renderers.Length == 0) return false;

        bool hasPoint = false;
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;

        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            Renderer renderer = renderers[rendererIndex];
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (renderer is LineRenderer || renderer is ParticleSystemRenderer) continue;

            Bounds bounds = renderer.bounds;
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldPoint = center + new Vector3(
                    (corner & 1) == 0 ? -extents.x : extents.x,
                    (corner & 2) == 0 ? -extents.y : extents.y,
                    (corner & 4) == 0 ? -extents.z : extents.z);
                if (sceneCamera.WorldToViewportPoint(worldPoint).z <= 0f) continue;

                Vector2 guiPoint = HandleUtility.WorldToGUIPoint(worldPoint);
                minX = Mathf.Min(minX, guiPoint.x);
                minY = Mathf.Min(minY, guiPoint.y);
                maxX = Mathf.Max(maxX, guiPoint.x);
                maxY = Mathf.Max(maxY, guiPoint.y);
                hasPoint = true;
            }
        }

        if (!hasPoint) return false;
        projectedRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
        return true;
    }

    private void PreviewHandRotation()
    {
        if (rightHandTransform == null) return;
        if (!handRotationHandleInitialized) InitializeHandRotationHandle();

        EditorGUI.BeginChangeCheck();
        Quaternion adjustedHandRotation = Handles.RotationHandle(handRotationHandle, rightHandTransform.position);
        if (EditorGUI.EndChangeCheck())
        {
            Quaternion adjustedOffset = Quaternion.Inverse(handRotationBase) * adjustedHandRotation;
            Undo.RecordObject(script, "Edit Right Hand Rotation Offset");
            script.HandRotationAdjust = NormalizeEulerAngles(adjustedOffset.eulerAngles);
            handRotationHandle = adjustedHandRotation;
            EditorUtility.SetDirty(script);
        }

        Handles.Label(rightHandTransform.position + (Vector3.down * 0.08f), "Right Hand Rotation");
    }

    private void InitializeHandRotationHandle()
    {
        if (rightHandTransform == null) return;

        handRotationBase = script.editor_hand_rotation_base;
        handRotationHandle = script.editor_hand_rotation_target;
        handRotationHandleInitialized = true;
    }

    private void CapturePivotMode()
    {
        if (pivotModeCaptured) return;
        previousPivotMode = Tools.pivotMode;
        pivotModeCaptured = true;
    }

    private void RestorePivotMode()
    {
        if (!pivotModeCaptured) return;
        Tools.pivotMode = previousPivotMode;
        pivotModeCaptured = false;
    }

    private static Vector3 NormalizeEulerAngles(Vector3 angles)
    {
        angles.x = Mathf.DeltaAngle(0f, angles.x);
        angles.y = Mathf.DeltaAngle(0f, angles.y);
        angles.z = Mathf.DeltaAngle(0f, angles.z);
        return angles;
    }

    private void TrySwitchPreviewWeapon(int selectedIndex)
    {
        if (selectedIndex < 0 || selectedIndex >= previewWeaponNames.Length || selectedIndex == previewWeaponIndex) return;

        if (HasWeaponTransformChanges())
        {
            Transform snapshotTarget = GetWeaponSnapshotTarget();
            string targetName = snapshotTarget != null ? snapshotTarget.name : "weapon";
            int choice = EditorUtility.DisplayDialogComplex(
                "Switch Preview Weapon",
                $"'{targetName}' has unsaved preview changes. Keep or discard them before switching?",
                "Keep Changes",
                "Cancel",
                "Discard Changes");
            if (choice == 1) return;
            if (choice == 2) RestoreWeaponSnapshot();
            else RecordWeaponChanges();
        }

        previewWeaponIndex = selectedIndex;
        if (selectedIndex > 0)
        {
            watchingWeapon = previewWeapons[selectedIndex - 1];
            activePreviewWeaponArrayIndex = selectedIndex - 1;
            SetOnlyWeaponActive(selectedIndex - 1);
            bool previewGlobal = script.editor_preview_global;
            bool aiming = currentPreviewState == 1;
            script.BeginEditorPreview(watchingWeapon, true, previewGlobal);
            script.editor_is_aiming = aiming;
            if (animator != null) animator.Update(0f);
            RefreshPoseHandles();
            weaponEditMode = watchingWeapon.LeftHandPosition != null ? 0 : 1;
        }
        else
        {
            weaponEditMode = 1;
        }

        CaptureWeaponSnapshot();
        SelectWeaponEditTarget();
        SceneView.RepaintAll();
    }

    private void RefreshPoseHandles()
    {
        if (headTransform == null) return;

        if (script.editor_resolved_idle_position != Vector3.zero || script.editor_resolved_aim_position != Vector3.zero)
        {
            idlePos = script.editor_resolved_idle_position;
            aimPos = script.editor_resolved_aim_position;
            oldAimPos = aimPos;
            oldIdlePos = idlePos;
            return;
        }

        int gunId = watchingWeapon != null ? watchingWeapon.GetGunID() : -1;
        bool useWeaponPose = !script.editor_preview_global && gunId != -1;
        Vector3 weaponAimPosition = useWeaponPose ? script.GetAimPositionFor(gunId) : script.GlobalWeaponAimPosition;
        Vector3 rightHandPosition = useWeaponPose ? script.GetIdlePositionFor(gunId) : script.globalRightHandPosition;
        aimPos = headTransform.TransformPoint(weaponAimPosition);
        idlePos = headTransform.TransformPoint(rightHandPosition);
        oldAimPos = aimPos;
        oldIdlePos = idlePos;
    }

    private void SelectWeaponEditTarget()
    {
        Transform targetTransform = GetWeaponEditTarget();
        if (targetTransform != null) Selection.activeObject = targetTransform.gameObject;
    }

    private bool CanEditLeftHand()
    {
        return previewWeaponIndex > 0 && watchingWeapon != null && watchingWeapon.LeftHandPosition != null;
    }

    private void EnsureValidWeaponEditMode()
    {
        if (!CanEditLeftHand()) weaponEditMode = 1;
    }

    private Transform GetWeaponEditTarget()
    {
        if (previewWeaponIndex == 0) return previewWeaponsRoot;
        if (watchingWeapon == null) return null;
        if (weaponEditMode == 0 && watchingWeapon.LeftHandPosition != null) return watchingWeapon.LeftHandPosition;
        return watchingWeapon.transform;
    }

    private void SetOnlyWeaponActive(int selectedWeaponIndex)
    {
        for (int i = 0; i < previewWeapons.Length; i++)
        {
            if (previewWeapons[i] != null) previewWeapons[i].gameObject.SetActive(i == selectedWeaponIndex);
        }
    }

    private void RestoreWeaponActiveStates()
    {
        for (int i = 0; i < previewWeapons.Length && i < previewWeaponActiveStates.Length; i++)
        {
            if (previewWeapons[i] != null) previewWeapons[i].gameObject.SetActive(previewWeaponActiveStates[i]);
        }
    }

    private void CaptureWeaponSnapshot()
    {
        Transform targetTransform = GetWeaponSnapshotTarget();
        if (targetTransform == null) return;

        weaponSnapshot.targetPosition = targetTransform.localPosition;
        weaponSnapshot.targetRotation = targetTransform.localRotation;
        weaponSnapshot.targetScale = targetTransform.localScale;
        weaponSnapshot.hasLeftHand = previewWeaponIndex > 0 && watchingWeapon != null && watchingWeapon.LeftHandPosition != null;
        if (!weaponSnapshot.hasLeftHand) return;

        Transform leftHand = watchingWeapon.LeftHandPosition;
        weaponSnapshot.leftHandPosition = leftHand.localPosition;
        weaponSnapshot.leftHandRotation = leftHand.localRotation;
        weaponSnapshot.leftHandScale = leftHand.localScale;
    }

    private bool HasWeaponTransformChanges()
    {
        Transform targetTransform = GetWeaponSnapshotTarget();
        if (targetTransform == null) return false;
        if (targetTransform.localPosition != weaponSnapshot.targetPosition || targetTransform.localRotation != weaponSnapshot.targetRotation || targetTransform.localScale != weaponSnapshot.targetScale) return true;
        if (!weaponSnapshot.hasLeftHand || previewWeaponIndex == 0) return false;

        Transform leftHand = watchingWeapon != null ? watchingWeapon.LeftHandPosition : null;
        return leftHand == null || leftHand.localPosition != weaponSnapshot.leftHandPosition || leftHand.localRotation != weaponSnapshot.leftHandRotation || leftHand.localScale != weaponSnapshot.leftHandScale;
    }

    private void RestoreWeaponSnapshot()
    {
        Transform targetTransform = GetWeaponSnapshotTarget();
        if (targetTransform == null) return;
        targetTransform.SetLocalPositionAndRotation(weaponSnapshot.targetPosition, weaponSnapshot.targetRotation);
        targetTransform.localScale = weaponSnapshot.targetScale;
        if (!weaponSnapshot.hasLeftHand || watchingWeapon == null || watchingWeapon.LeftHandPosition == null) return;

        Transform leftHand = watchingWeapon.LeftHandPosition;
        leftHand.SetLocalPositionAndRotation(weaponSnapshot.leftHandPosition, weaponSnapshot.leftHandRotation);
        leftHand.localScale = weaponSnapshot.leftHandScale;
    }

    private void RecordWeaponChanges()
    {
        Transform targetTransform = GetWeaponSnapshotTarget();
        if (targetTransform == null) return;
        EditorUtility.SetDirty(targetTransform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(targetTransform);
        if (!weaponSnapshot.hasLeftHand || watchingWeapon == null || watchingWeapon.LeftHandPosition == null) return;

        EditorUtility.SetDirty(watchingWeapon.LeftHandPosition);
        PrefabUtility.RecordPrefabInstancePropertyModifications(watchingWeapon.LeftHandPosition);
    }

    private Transform GetWeaponSnapshotTarget()
    {
        if (previewWeaponIndex == 0) return previewWeaponsRoot;
        return watchingWeapon != null ? watchingWeapon.transform : null;
    }

    /// <summary>
    /// 
    /// </summary>
    void PreviewIdle()
    {
        EditorGUI.BeginChangeCheck();
        Vector3 adjustedPosition = Handles.PositionHandle(idlePos, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            if (watchingWeapon != null && !script.editor_preview_global)
            {
                int gunId = watchingWeapon.GetGunID();
                if (gunId != -1)
                {
                    Undo.RecordObject(script, "Edit Weapon Idle IK Position");
                    bl_PlayerIK.WeaponAimPosition positions = script.GetOrCreateCustomPositionsFor(gunId);
                    positions.IdlePosition = script.EditorPoseWorldToLocal(adjustedPosition);
                }
            }
            else
            {
                Undo.RecordObject(script, "Edit Global Idle IK Position");
                script.globalRightHandPosition = script.EditorPoseWorldToLocal(adjustedPosition);
                script.globalPoseSetupState = bl_PlayerIK.GlobalPoseSetupState.Configured;
            }
            idlePos = adjustedPosition;
            oldIdlePos = adjustedPosition;
            EditorUtility.SetDirty(script);
        }

        Handles.Label(idlePos + (Vector3.down * 0.1f), "Idle Position");
    }

    /// <summary>
    /// 
    /// </summary>
    void PreviewAiming()
    {
        EditorGUI.BeginChangeCheck();
        Vector3 adjustedPosition = Handles.PositionHandle(aimPos, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            if (watchingWeapon != null && !script.editor_preview_global)
            {
                int gunId = watchingWeapon.GetGunID();
                if (gunId != -1)
                {
                    Undo.RecordObject(script, "Edit Weapon Aim IK Position");
                    bl_PlayerIK.WeaponAimPosition positions = script.GetOrCreateCustomPositionsFor(gunId);
                    positions.AimPosition = script.EditorPoseWorldToLocal(adjustedPosition);
                }
            }
            else
            {
                Undo.RecordObject(script, "Edit Global Aim IK Position");
                script.GlobalWeaponAimPosition = script.EditorPoseWorldToLocal(adjustedPosition);
                script.globalPoseSetupState = bl_PlayerIK.GlobalPoseSetupState.Configured;
            }
            aimPos = adjustedPosition;
            oldAimPos = adjustedPosition;
            EditorUtility.SetDirty(script);
        }
        Handles.Label(aimPos + (Vector3.down * 0.1f), "Aim Position");
    }
}
