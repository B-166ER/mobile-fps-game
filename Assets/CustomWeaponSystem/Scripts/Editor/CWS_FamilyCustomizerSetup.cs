using System.Collections.Generic;
using MFPS.Addon.Customizer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CustomWeaponSystem.Editor
{
    public static class CWS_FamilyCustomizerSetup
    {
        private const string MenuPath = "Tools/Custom Weapon System/Setup Family Customizers";
        private const string FamiliesAssetPath = "Assets/CustomWeaponSystem/SO_data/WeaponFamilies.asset";
        private const string FamiliesResourcesPath = "Assets/CustomWeaponSystem/SO_data/Resources/WeaponFamilies.asset";
        private const string CustomizerDataPath = "Assets/Addons/Customizer/Resources/CustomizerData.asset";
        private const string GameDataPath = "Assets/MFPS/Resources/GameData.asset";
        private const string PrefabFolder = "Assets/CustomWeaponSystem/Prefabs/Customizer";
        private const string HostObjectName = "[CWS] Custom Weapon System";
        private const string CwsNamePrefix = "Customizer "; // name given to previews this tool creates

        [MenuItem(MenuPath)]
        public static void SetupFamilyCustomizers()
        {
            Debug.Log("[CWS] Setup Family Customizers — start");

            if (!MoveFamiliesAssetToResources())
            {
                Debug.LogError("[CWS] Failed to move WeaponFamilies asset.");
                return;
            }

            CWS_Families.ResetCache();

            var familiesAsset = AssetDatabase.LoadAssetAtPath<CWS_WeaponFamilies>(FamiliesResourcesPath);
            if (familiesAsset == null)
            {
                Debug.LogError("[CWS] WeaponFamilies asset not found after move.");
                return;
            }

            var multiVariantGunIds = CollectMultiVariantGunIds(familiesAsset);
            if (multiVariantGunIds.Count == 0)
            {
                Debug.LogWarning("[CWS] No families with more than one variant.");
            }

            if (!EnsureCustomizerDataFamilyEntries(multiVariantGunIds))
            {
                Debug.LogError("[CWS] Failed to update CustomizerData.");
                return;
            }

            var manager = Object.FindAnyObjectByType<bl_CustomizerManager>();
            if (manager == null)
            {
                Debug.LogError("[CWS] bl_CustomizerManager not found in loaded scenes. Open Customizer.unity (or a scene that contains the manager) and run again.");
                return;
            }

            var scene = manager.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[CWS] Manager scene is not loaded.");
                return;
            }

            Undo.SetCurrentGroupName("CWS Setup Family Customizers");
            int undoGroup = Undo.GetCurrentGroup();

            EnsureFamilyCustomizers(manager, multiVariantGunIds);
            EnsureDefaultCamos(manager);
            SaveFamilyCustomizersAsPrefabs(manager);
            EnsureFamilySlotComponent(manager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log("[CWS] Setup Family Customizers — complete.");
        }

        private static List<int> CollectMultiVariantGunIds(CWS_WeaponFamilies familiesAsset)
        {
            var gunIds = new List<int>();
            var seen = new HashSet<int>();

            for (int i = 0; i < familiesAsset.Families.Count; i++)
            {
                var family = familiesAsset.Families[i];
                if (family == null || family.Variants == null || family.Variants.Count <= 1)
                    continue;

                for (int v = 0; v < family.Variants.Count; v++)
                {
                    int id = family.Variants[v];
                    if (seen.Add(id))
                        gunIds.Add(id);
                }
            }

            return gunIds;
        }

        private static bool MoveFamiliesAssetToResources()
        {
            if (AssetDatabase.LoadAssetAtPath<CWS_WeaponFamilies>(FamiliesResourcesPath) != null)
            {
                Debug.Log("[CWS] WeaponFamilies already at Resources path.");
                return true;
            }

            if (AssetDatabase.LoadAssetAtPath<CWS_WeaponFamilies>(FamiliesAssetPath) == null)
            {
                Debug.LogError($"[CWS] WeaponFamilies asset missing at {FamiliesAssetPath}");
                return false;
            }

            if (!AssetDatabase.IsValidFolder("Assets/CustomWeaponSystem/SO_data/Resources"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/CustomWeaponSystem/SO_data"))
                    AssetDatabase.CreateFolder("Assets/CustomWeaponSystem", "SO_data");
                AssetDatabase.CreateFolder("Assets/CustomWeaponSystem/SO_data", "Resources");
            }

            string error = AssetDatabase.MoveAsset(FamiliesAssetPath, FamiliesResourcesPath);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError($"[CWS] MoveAsset failed: {error}");
                return false;
            }

            Debug.Log($"[CWS] Moved WeaponFamilies → {FamiliesResourcesPath}");
            return true;
        }

        private static bool EnsureCustomizerDataFamilyEntries(List<int> gunIds)
        {
            var data = AssetDatabase.LoadAssetAtPath<bl_CustomizerData>(CustomizerDataPath);
            var gameData = AssetDatabase.LoadAssetAtPath<bl_GameData>(GameDataPath);
            if (data == null || gameData == null)
            {
                Debug.LogError("[CWS] CustomizerData or GameData asset not found.");
                return false;
            }

            var so = new SerializedObject(data);
            var weapons = so.FindProperty("Weapons");
            bool changed = false;

            for (int i = 0; i < gunIds.Count; i++)
            {
                int gunId = gunIds[i];
                if (CustomizerDataHasGunId(weapons, gunId))
                {
                    Debug.Log($"[CWS] CustomizerData already has GunID {gunId}.");
                    continue;
                }

                int index = weapons.arraySize;
                weapons.InsertArrayElementAtIndex(index);
                var elem = weapons.GetArrayElementAtIndex(index);
                elem.FindPropertyRelative("GunID").intValue = gunId;
                elem.FindPropertyRelative("WeaponName").stringValue = gameData.GetWeapon(gunId).Name;
                // InsertArrayElementAtIndex copies the previous entry: clear inherited camos/attachments. [CWS review fix]
                elem.FindPropertyRelative("Camos").ClearArray();
                var att = elem.FindPropertyRelative("Attachments");
                foreach (var listName in new[] { "Suppressers", "Sights", "Foregrips", "Magazines" })
                    att.FindPropertyRelative(listName)?.ClearArray();
                changed = true;
                Debug.Log($"[CWS] Added CustomizerData entry GunID {gunId} ({gameData.GetWeapon(gunId).Name}).");
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(data);
            }

            return true;
        }

        private static bool CustomizerDataHasGunId(SerializedProperty weapons, int gunId)
        {
            for (int i = 0; i < weapons.arraySize; i++)
            {
                if (weapons.GetArrayElementAtIndex(i).FindPropertyRelative("GunID").intValue == gunId)
                    return true;
            }
            return false;
        }

        private static void EnsureFamilyCustomizers(bl_CustomizerManager manager, List<int> gunIds)
        {
            bl_Customizer template = FindTemplateCustomizer(manager);
            if (template == null)
            {
                Debug.LogError("[CWS] Could not find a template bl_Customizer (e.g. Pistol) under the manager.");
                return;
            }

            var data = bl_CustomizerData.Instance;
            if (data == null)
                data = AssetDatabase.LoadAssetAtPath<bl_CustomizerData>(CustomizerDataPath);

            for (int i = 0; i < gunIds.Count; i++)
            {
                int gunId = gunIds[i];
                int weaponId = data.GetCustomizerID(gunId);
                var existing = FindCustomizerByWeaponId(manager, weaponId);
                if (existing != null)
                {
                    StripInheritedAttachmentModels(existing, data);
                    Debug.Log($"[CWS] Customizer for GunID {gunId} (WeaponID {weaponId}) already exists.");
                    continue;
                }

                var clone = Object.Instantiate(template.gameObject, template.transform.parent);
                Undo.RegisterCreatedObjectUndo(clone, "CWS Family Customizer");
                string weaponName = bl_GameData.Instance.GetWeapon(gunId).Name;
                clone.name = "Customizer " + weaponName;

                var customizer = clone.GetComponent<bl_Customizer>();
                customizer.WeaponID = weaponId;
                customizer.WeaponName = weaponName;
                customizer.BuildAttachments();
                customizer.gameObject.SetActive(false);

                var tpGun = FindTpNetworkGun(manager, gunId);
                if (tpGun != null)
                {
                    var render = ReplaceModelFromTpWeapon(customizer, tpGun);
                    if (render != null)
                    {
                        customizer.CamoRender.Render = render;
                        Debug.Log($"[CWS] Model + CamoRender set for {weaponName} from TP weapon.");
                    }
                    else
                        Debug.LogWarning($"[CWS] No renderer found on TP weapon for GunID {gunId}.");
                }
                else
                    Debug.LogWarning($"[CWS] TP weapon not found for GunID {gunId}.");

                DisableAttachmentUi(customizer);
                StripInheritedAttachmentModels(customizer, data);

                if (!manager.AllCustom.Contains(customizer))
                {
                    Undo.RecordObject(manager, "CWS AllCustom");
                    manager.AllCustom.Add(customizer);
                    EditorUtility.SetDirty(manager);
                }

                Debug.Log($"[CWS] Created family customizer: {weaponName} (WeaponID {weaponId}).");
            }
        }

        private static bl_Customizer FindTemplateCustomizer(bl_CustomizerManager manager)
        {
            var all = manager.GetComponentsInChildren<bl_Customizer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var cd = AssetDatabase.LoadAssetAtPath<bl_CustomizerData>(CustomizerDataPath); // [CWS review fix] GunID() needs runtime WeaponName
                if (cd != null && all[i].WeaponID >= 0 && all[i].WeaponID < cd.Weapons.Count && cd.Weapons[all[i].WeaponID].GunID == 1)
                    return all[i];
            }
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.activeInHierarchy)
                    return all[i];
            }
            return all.Length > 0 ? all[0] : null;
        }

        private static bl_Customizer FindCustomizerByWeaponId(bl_CustomizerManager manager, int weaponId)
        {
            for (int i = 0; i < manager.AllCustom.Count; i++)
            {
                var c = manager.AllCustom[i];
                if (c != null && c.WeaponID == weaponId)
                    return c;
            }

            var children = manager.GetComponentsInChildren<bl_Customizer>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].WeaponID == weaponId)
                    return children[i];
            }

            return null;
        }

        private static bl_NetworkGun FindTpNetworkGun(bl_CustomizerManager manager, int gunId)
        {
            var container = manager.tpWeaponContainer;
            if (container == null)
            {
                Debug.LogWarning("[CWS] tpWeaponContainer is not assigned on bl_CustomizerManager.");
                return null;
            }

            var gun = FindGunInContainer(container, gunId);
            if (gun != null)
                return gun;

            if (container.childContainers != null)
            {
                for (int i = 0; i < container.childContainers.Count; i++)
                {
                    gun = FindGunInContainer(container.childContainers[i], gunId);
                    if (gun != null)
                        return gun;
                }
            }

            return null;
        }

        private static bl_NetworkGun FindGunInContainer(bl_WorldWeaponsContainer container, int gunId)
        {
            if (container == null || container.weapons == null)
                return null;

            for (int i = 0; i < container.weapons.Count; i++)
            {
                var w = container.weapons[i];
                if (w == null || w.Weapon == null) continue;
                if (w.GetGunID() == gunId && w.Weapon is bl_NetworkGun ng)
                    return ng;
            }

            return null;
        }

        /// <summary>
        /// Builds the preview model from the in-game third-person weapon. Copies every visible part with its
        /// own position/rotation/scale (some meshes are authored at 1/100 size and rely on their parent's
        /// scale, e.g. the Butterfly blade), lays it like the guns (longest side along Z, flat side facing the
        /// camera on X) and centres it on ModelParent. Returns the largest renderer, used by the camo system.
        /// </summary>
        private static Renderer ReplaceModelFromTpWeapon(bl_Customizer customizer, bl_NetworkGun tpGun, bool useUndo = true)
        {
            var parent = customizer.Positions.ModelParent;
            if (parent == null)
            {
                Debug.LogWarning("[CWS] ModelParent is null on customizer.");
                return null;
            }

            for (int c = parent.childCount - 1; c >= 0; c--)
            {
                var child = parent.GetChild(c).gameObject;
                if (useUndo) Undo.DestroyObjectImmediate(child); else Object.DestroyImmediate(child);
            }

            var root = new GameObject(tpGun.name + " (Preview)");
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            bool anyVisible = CopyMesh(tpGun.transform, root);
            anyVisible |= CopyVisualParts(tpGun.transform, root.transform, root.layer);
            if (!anyVisible) Debug.LogWarning($"[CWS] No visible parts found on TP weapon '{tpGun.name}'.");
            if (useUndo) Undo.RegisterCreatedObjectUndo(root, "CWS Family Model");

            // Lie like the guns: longest side along Z, thinnest side facing the camera (X).
            if (TryGetBounds(root.transform, root.transform, out Bounds local))
            {
                Vector3 s = local.size;
                int longest = s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2);
                int thinnest = s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2);
                if (thinnest == longest) thinnest = (longest + 1) % 3;
                int middle = 3 - longest - thinnest;
                root.transform.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Axis(longest), Axis(middle)));
            }

            // Centre on ModelParent so the preview turns around the weapon's middle.
            if (TryGetBounds(root.transform, parent, out Bounds inParent))
                root.transform.localPosition = -inParent.center;

            return FindMainRenderer(root.transform);
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : (i == 1 ? Vector3.up : Vector3.forward);

        /// <summary>Copies src's mesh + materials onto dst (MeshRenderer; a skinned mesh is copied in its bind pose).</summary>
        private static bool CopyMesh(Transform src, GameObject dst)
        {
            Mesh mesh = null;
            Material[] mats = null;
            var mf = src.GetComponent<MeshFilter>();
            var mr = src.GetComponent<MeshRenderer>();
            var smr = src.GetComponent<SkinnedMeshRenderer>();
            if (mf != null && mr != null && mf.sharedMesh != null) { mesh = mf.sharedMesh; mats = mr.sharedMaterials; }
            else if (smr != null && smr.sharedMesh != null) { mesh = smr.sharedMesh; mats = smr.sharedMaterials; }
            if (mesh == null) return false;
            dst.AddComponent<MeshFilter>().sharedMesh = mesh;
            dst.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return true;
        }

        /// <summary>Copies the visible hierarchy of src under dst, keeping local transforms. Skips branches with nothing visible.</summary>
        private static bool CopyVisualParts(Transform src, Transform dst, int layer)
        {
            bool any = false;
            for (int i = 0; i < src.childCount; i++)
            {
                var from = src.GetChild(i);
                var go = new GameObject(from.name);
                go.layer = layer;
                go.transform.SetParent(dst, false);
                go.transform.localPosition = from.localPosition;
                go.transform.localRotation = from.localRotation;
                go.transform.localScale = from.localScale;

                bool visible = CopyMesh(from, go);
                visible |= CopyVisualParts(from, go.transform, layer);
                if (!visible)
                {
                    Object.DestroyImmediate(go); // muzzle points, IK targets, effects: not needed in a preview
                    continue;
                }
                go.SetActive(from.gameObject.activeSelf);
                any = true;
            }
            return any;
        }

        /// <summary>Bounds of the active meshes under root, expressed in 'space'.</summary>
        private static bool TryGetBounds(Transform root, Transform space, out Bounds bounds)
        {
            bounds = default;
            bool has = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !IsActiveWithin(mf.transform, root)) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = space.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!has) { bounds = new Bounds(p, Vector3.zero); has = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return has;
        }

        private static bool IsActiveWithin(Transform t, Transform root)
        {
            for (var x = t; x != null && x != root; x = x.parent)
                if (!x.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>Largest active mesh renderer under root (the part the camo is applied to).</summary>
        private static Renderer FindMainRenderer(Transform root)
        {
            Renderer best = null;
            float bestSize = -1f;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !IsActiveWithin(mf.transform, root)) continue;
                var r = mf.GetComponent<Renderer>();
                if (r == null) continue;
                float size = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale).sqrMagnitude;
                if (size > bestSize) { bestSize = size; best = r; }
            }
            return best;
        }

        private static void DisableAttachmentUi(bl_Customizer customizer)
        {
            var buttons = customizer.GetComponentInChildren<bl_AttachmentsButtons>(true);
            if (buttons == null)
                return;

            SetAttachmentButtonActive(buttons.Barrel, false);
            SetAttachmentButtonActive(buttons.Optics, false);
            SetAttachmentButtonActive(buttons.Feeder, false);
            SetAttachmentButtonActive(buttons.Cylinder, false);

            var info = bl_CustomizerData.Instance?.GetWeapon(customizer.WeaponName);
            if (info == null || info.Camos == null || info.Camos.Count <= 1) // only "Default": nothing to pick
                SetAttachmentButtonActive(buttons.CamoButton, false);
        }

        private static void SetAttachmentButtonActive(bl_AttachButton attachButton, bool active)
        {
            if (attachButton != null)
                attachButton.gameObject.SetActive(active);
        }

        private static void EnsureFamilySlotComponent(bl_CustomizerManager manager)
        {
            // [CWS review fix] CWS_CustomizerKnifeSlot was deleted, so on the scene it is now a missing script.
            int missing = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(manager.gameObject);
            if (missing > 0) Debug.Log($"[CWS] Removed {missing} missing-script component(s) from the manager (old knife slot).");
            var behaviours = manager.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                var mb = behaviours[i];
                if (mb == null) continue;
                if (mb.GetType().Name != "CWS_CustomizerKnifeSlot") continue;
                Undo.DestroyObjectImmediate(mb);
                Debug.Log("[CWS] Removed legacy CWS_CustomizerKnifeSlot.");
                break;
            }

            // Keep CWS off MFPS's own objects: the runtime component lives on its own scene object.
            var onManager = manager.GetComponent<CWS_CustomizerFamilySlots>();
            if (onManager != null)
            {
                Undo.DestroyObjectImmediate(onManager);
                Debug.Log("[CWS] Removed CWS_CustomizerFamilySlots from the MFPS manager object.");
            }

            var scene = manager.gameObject.scene;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<CWS_CustomizerFamilySlots>(true) != null)
                {
                    Debug.Log($"[CWS] CWS_CustomizerFamilySlots already on '{root.name}'.");
                    return;
                }
            }

            var host = new GameObject(HostObjectName);
            Undo.RegisterCreatedObjectUndo(host, "CWS Host");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<CWS_CustomizerFamilySlots>();
            Debug.Log($"[CWS] Added '{HostObjectName}' (CWS_CustomizerFamilySlots) to scene {scene.name}.");
        }

        /// <summary>
        /// Family previews are cloned from an MFPS weapon preview (e.g. Pistol), so they inherit that weapon's
        /// attachment models under the four attachment roots. MFPS only shows/hides models listed in
        /// bl_Customizer.Attachments (built from CustomizerData). A variant with no attachment data has empty
        /// lists, so the inherited models were never hidden. Remove them, but keep the (now empty) roots:
        /// bl_AttachmentsPositions.SetRootPosition uses them without null checks.
        /// Only touches previews this tool created (name prefix), never MFPS's own weapon previews.
        /// </summary>
        private static void StripInheritedAttachmentModels(bl_Customizer customizer, bl_CustomizerData data)
        {
            if (customizer == null || !customizer.name.StartsWith(CwsNamePrefix)) return;
            if (customizer.WeaponID < 0 || customizer.WeaponID >= data.Weapons.Count) return;

            var att = data.Weapons[customizer.WeaponID].Attachments;
            var pos = customizer.Positions;
            int removed = 0;
            removed += StripRoot(pos.BarrelRoot, att.Suppressers.Count);
            removed += StripRoot(pos.OpticsRoot, att.Sights.Count);
            removed += StripRoot(pos.FeederRoot, att.Foregrips.Count);
            removed += StripRoot(pos.CylinderRoot, att.Magazines.Count);
            if (removed > 0)
                Debug.Log($"[CWS] Removed {removed} inherited attachment model(s) from {customizer.name}.");
        }

        private static int StripRoot(GameObject root, int attachmentCount)
        {
            if (root == null || attachmentCount > 0) return 0;
            if (PrefabUtility.IsPartOfPrefabInstance(root))
            {
                Debug.LogWarning($"[CWS] {root.name} is inside a prefab instance; open the prefab to remove inherited attachments.");
                return 0;
            }

            int n = root.transform.childCount;
            for (int c = n - 1; c >= 0; c--)
                Undo.DestroyObjectImmediate(root.transform.GetChild(c).gameObject);
            return n;
        }

        /// <summary>
        /// Keep the family previews' content in Assets/CustomWeaponSystem: each preview created by this tool
        /// is saved as a prefab there, and the Customizer scene only holds the prefab instance.
        /// </summary>
        private static void SaveFamilyCustomizersAsPrefabs(bl_CustomizerManager manager)
        {
            EnsureFolder(PrefabFolder);
            for (int i = 0; i < manager.AllCustom.Count; i++)
            {
                var c = manager.AllCustom[i];
                if (c == null || !c.name.StartsWith(CwsNamePrefix)) continue;

                if (PrefabUtility.IsPartOfPrefabInstance(c.gameObject))
                {
                    Debug.Log($"[CWS] {c.name} is already a prefab instance ({PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject)}).");
                    continue;
                }

                string path = AssetDatabase.GenerateUniqueAssetPath($"{PrefabFolder}/{c.name}.prefab");
                PrefabUtility.SaveAsPrefabAssetAndConnect(c.gameObject, path, InteractionMode.AutomatedAction);
                Debug.Log($"[CWS] Saved {c.name} as prefab {path}.");
            }
        }

        /// <summary>
        /// Rebuilds the preview model of every family preview from its in-game TP weapon (overwrites manual
        /// position/rotation tweaks made inside those preview prefabs). Needs the Customizer scene loaded.
        /// </summary>
        [MenuItem("Tools/Custom Weapon System/Rebuild Family Preview Models")]
        public static void RebuildFamilyPreviewModels()
        {
            var manager = Object.FindAnyObjectByType<bl_CustomizerManager>();
            if (manager == null)
            {
                Debug.LogError("[CWS] bl_CustomizerManager not found. Open Customizer.unity and run again.");
                return;
            }

            var data = AssetDatabase.LoadAssetAtPath<bl_CustomizerData>(CustomizerDataPath);
            int rebuilt = 0;
            for (int i = 0; i < manager.AllCustom.Count; i++)
            {
                var c = manager.AllCustom[i];
                if (c == null || !c.name.StartsWith(CwsNamePrefix)) continue;
                if (c.WeaponID < 0 || c.WeaponID >= data.Weapons.Count) continue;

                int gunId = data.Weapons[c.WeaponID].GunID;
                var tpGun = FindTpNetworkGun(manager, gunId);
                if (tpGun == null)
                {
                    Debug.LogWarning($"[CWS] TP weapon not found for GunID {gunId}; {c.name} not rebuilt.");
                    continue;
                }

                if (PrefabUtility.IsPartOfPrefabInstance(c.gameObject))
                {
                    string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject);
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        var pc = contents.GetComponent<bl_Customizer>();
                        var render = ReplaceModelFromTpWeapon(pc, tpGun, false);
                        if (render != null) pc.CamoRender.Render = render;
                        PrefabUtility.SaveAsPrefabAsset(contents, path);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(contents);
                    }
                }
                else
                {
                    Undo.RecordObject(c, "CWS Rebuild Preview");
                    var render = ReplaceModelFromTpWeapon(c, tpGun, true);
                    if (render != null) c.CamoRender.Render = render;
                    EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
                }

                rebuilt++;
                Debug.Log($"[CWS] Rebuilt preview model for {c.name}.");
            }

            EnsureDefaultCamos(manager);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CWS] Rebuild Family Preview Models done ({rebuilt}).");
        }

        /// <summary>
        /// MFPS gives every weapon camo ID 0 "Default" (global camo 0) using the weapon's own material, and the
        /// Customizer applies the saved camo (0) whenever a preview is shown, warning if it is missing. Add that
        /// Default entry to family weapons that have no camos yet.
        /// </summary>
        private static void EnsureDefaultCamos(bl_CustomizerManager manager)
        {
            var data = AssetDatabase.LoadAssetAtPath<bl_CustomizerData>(CustomizerDataPath);
            if (data == null) return;

            var so = new SerializedObject(data);
            var weapons = so.FindProperty("Weapons");
            bool changed = false;
            for (int i = 0; i < manager.AllCustom.Count; i++)
            {
                var c = manager.AllCustom[i];
                if (c == null || !c.name.StartsWith(CwsNamePrefix)) continue;
                if (c.WeaponID < 0 || c.WeaponID >= weapons.arraySize) continue;

                var entry = weapons.GetArrayElementAtIndex(c.WeaponID);
                var camos = entry.FindPropertyRelative("Camos");
                if (camos.arraySize > 0) continue;

                int gunId = entry.FindPropertyRelative("GunID").intValue;
                var tpGun = FindTpNetworkGun(manager, gunId);
                var main = tpGun != null ? FindMainRenderer(tpGun.transform) : null;
                if (main == null || main.sharedMaterial == null)
                {
                    Debug.LogWarning($"[CWS] Could not find a material for the Default camo of GunID {gunId}.");
                    continue;
                }

                camos.InsertArrayElementAtIndex(0);
                var camo = camos.GetArrayElementAtIndex(0);
                camo.FindPropertyRelative("Name").stringValue = "Default";
                camo.FindPropertyRelative("GlobalID").intValue = 0;
                camo.FindPropertyRelative("ID").intValue = 0;
                camo.FindPropertyRelative("Camo").objectReferenceValue = main.sharedMaterial;
                camo.FindPropertyRelative("OverridePreview").objectReferenceValue = null;
                camo.FindPropertyRelative("ofWeaponID").intValue = c.WeaponID;
                changed = true;
                Debug.Log($"[CWS] Added Default camo ({main.sharedMaterial.name}) to {entry.FindPropertyRelative("WeaponName").stringValue}.");
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(data);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
