using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MFPS.Addon.Customizer
{
    [CustomEditor(typeof(bl_CustomizerWeapon))]
    public class bl_CustomizerWeaponEditor : Editor
    {

        bl_CustomizerWeapon script;
        SerializedProperty attac;
        SerializedProperty camor;

        //IMPORT
        public bl_Customizer _CustomizerWeapon;
        public Transform _CustomizerMesh;
        public Transform _TargetMesh;
        private bool openImportMenu = false;
        readonly Dictionary<string, bl_Customizer> allCustomizers = new Dictionary<string, bl_Customizer>();
        readonly Dictionary<string, Transform> allCustomizersMeshs = new Dictionary<string, Transform>();
        int customizerSelected = 0;
        bl_CustomizerManager customizerManager;
        public int importStatus = -1;
        public bool useMirrorPositionInTP = false;
        private readonly List<GameObject> meshesFounded = new List<GameObject>();

        private void OnEnable()
        {
            script = (bl_CustomizerWeapon)target;
            attac = serializedObject.FindProperty("Attachments");
            camor = serializedObject.FindProperty("CamoRender");
            customizerManager = FindAnyObjectByType<bl_CustomizerManager>();
        }

        public override void OnInspectorGUI()
        {
            GUILayout.BeginVertical("box");
            EditorGUI.BeginChangeCheck();
            GUILayout.BeginHorizontal("box");
            int lastId = script.WeaponID;
            script.WeaponID = EditorGUILayout.Popup("Customizer ID", script.WeaponID, bl_CustomizerData.Instance.GetWeaponStringArray(), EditorStyles.toolbarDropDown);
            GUILayout.Space(5);
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                script.RefreshAttachments();
            }
            GUILayout.EndHorizontal();
            script.ApplyOnStart = EditorGUILayout.ToggleLeft("Apply On Start", script.ApplyOnStart, EditorStyles.toolbarButton);
            if (GUI.changed)
            {
                if (lastId != script.WeaponID)
                {
                    script.BuildAttachments();
                }
            }

            serializedObject.Update();
            GUILayout.BeginHorizontal("box");
            GUILayout.Space(10);
            EditorGUILayout.PropertyField(camor, true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal("box");
            GUILayout.Space(10);
            EditorGUILayout.PropertyField(attac, true);
            GUILayout.EndHorizontal();
            serializedObject.ApplyModifiedProperties();
            GUILayout.EndVertical();

            GUILayout.BeginHorizontal("box");
            GUI.enabled = customizerManager != null && script.ISFPWeapon();
            if (GUILayout.Button("Import", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                openImportMenu = !openImportMenu;
                if (openImportMenu)
                {
                    allCustomizers.Clear();
                    bl_CustomizerManager cm = FindAnyObjectByType<bl_CustomizerManager>();
                    if (cm != null)
                    {
                        bl_Customizer[] all = cm.transform.GetComponentsInChildren<bl_Customizer>(true);
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (allCustomizers.ContainsKey(all[i].gameObject.name))
                            {
                                Debug.LogWarning($"Multiple customizer weapons in the scene have the name '{all[i].gameObject.name}', make sure that only one have that name.");
                                return;
                            }
                            allCustomizers.Add(all[i].gameObject.name, all[i]);
                            if (all[i].WeaponID == script.WeaponID)
                            {
                                _CustomizerWeapon = all[i];
                                customizerSelected = i;
                            }
                        }
                        if (script.CamoRender.Render == null)
                        {
                            SetupPlayerWeapons();
                        }
                    }
                    else
                    {
                        Debug.LogWarning("Customizer weapon can only be imported with the Customizer scene open.");
                    }
                }
            }
            GUILayout.Space(5);
            if (GUILayout.Button("Update Attachments", EditorStyles.toolbarButton, GUILayout.Width(200)))
            {
                UpdateAttachemtns();
            }
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            if (openImportMenu)
            {
                GUILayout.BeginVertical("box");
                DrawImportStatus();
                if (script.CamoRender.Render == null)
                {
                    if (allCustomizers.Count > 0)
                    {
                        if (GUILayout.Button("Setup FP and TP Weapons"))
                        {
                            SetupPlayerWeapons();
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Can't find any customizer weapon in the scene, be sure you're in the Customizer scene", MessageType.Warning);
                    }

                }
                else
                {
                    if (allCustomizers.Count > 0)
                    {
                        customizerSelected = EditorGUILayout.Popup("Customizer Weapon", customizerSelected, allCustomizers.Keys.ToArray());
                        _CustomizerWeapon = allCustomizers.Values.ElementAt(customizerSelected);
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Can't find any customizer weapon in the scene, be sure you're in the Customizer scene", MessageType.Warning);
                    }

                    if (_CustomizerWeapon != null && _CustomizerWeapon.gameObject.name != "***TEMPLATE***")
                    {
                        if (allCustomizersMeshs.Count <= 0)
                        {
                            MeshRenderer[] all = _CustomizerWeapon.Positions.ModelParent.GetComponentsInChildren<MeshRenderer>(true);
                            for (int i = 0; i < all.Length; i++)
                            {
                                allCustomizersMeshs.Add(all[i].name, all[i].transform);
                            }

                            var allsmr = _CustomizerWeapon.Positions.ModelParent.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                            for (int i = 0; i < allsmr.Length; i++)
                            {
                                allCustomizersMeshs.Add(allsmr[i].name, allsmr[i].transform);
                            }
                        }
                        else
                        {
                            _CustomizerMesh = _CustomizerWeapon.CamoRender.Render.transform;
                            _CustomizerMesh = EditorGUILayout.ObjectField("Customizer Mesh", _CustomizerMesh, typeof(Transform), true) as Transform;
                            if (_CustomizerMesh != null)
                            {
                                if (_TargetMesh == null)
                                {
                                    if (script.CamoRender.Render != null) { _TargetMesh = script.CamoRender.Render.transform; }
                                    else
                                    {
                                        if (GUILayout.Button("Search Mesh"))
                                        {
                                            MeshFilter[] all = script.transform.GetComponentsInChildren<MeshFilter>(true);
                                            Mesh m = _CustomizerMesh.GetComponent<MeshFilter>().sharedMesh;
                                            for (int i = 0; i < all.Length; i++)
                                            {
                                                if (all[i].sharedMesh == m)
                                                {
                                                    _TargetMesh = all[i].transform;
                                                }
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    _TargetMesh = EditorGUILayout.ObjectField("Target Weapon Mesh", _TargetMesh, typeof(Transform), true) as Transform;
                                }
                            }
                            script.TPWeaponMeshName = EditorGUILayout.TextField(new GUIContent("Fallback TP Mesh Name", "In case the TP Weapon use a different model (e.g when used a lowpoly model for the third person weapon, the mesh would not be found by it's shared mesh, instead you can defined the name of the MeshRenderer object here."), script.TPWeaponMeshName);
                            useMirrorPositionInTP = EditorGUILayout.Toggle(new GUIContent("Mirror Position for TP Weapon", "If enabled, the attachments placement in the TP Weapon would mirror the position of the FP Weapon, this is useful when the meshes of the TP Weapons are not the same as the FP weapon."), useMirrorPositionInTP);
                        }
                    }

                    if (_CustomizerMesh == null)
                    {
                        _CustomizerMesh = EditorGUILayout.ObjectField("Source Mesh", _CustomizerMesh, typeof(Transform), true) as Transform;
                    }
                    if (_CustomizerWeapon == null)
                    {
                        _CustomizerWeapon = EditorGUILayout.ObjectField("Customizer Weapon", _CustomizerWeapon, typeof(bl_Customizer), true) as bl_Customizer;
                    }
                    if (_TargetMesh == null)
                    {
                        _TargetMesh = EditorGUILayout.ObjectField("Target Mesh", _TargetMesh, typeof(Transform), true) as Transform;
                    }

                    GUI.enabled = (_CustomizerMesh != null && _CustomizerWeapon != null && _TargetMesh != null);
                    if (GUILayout.Button("Transfer", EditorStyles.toolbarButton, GUILayout.Width(100)))
                    {
                        Transfer();
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndVertical();
            }

            EditorGUI.EndChangeCheck();
            if (GUI.changed)
            {
                EditorUtility.SetDirty(target);
            }
        }

        Vector2 foundScroll;
        void DrawImportStatus()
        {
            if (importStatus == 1)
            {
                EditorGUILayout.HelpBox("Customizer weapon can only be imported from the FPWeapon", MessageType.Info);
            }
            else if (importStatus == 2) EditorGUILayout.HelpBox("You only can setup customizer weapon with the 'Customizer' scene opened", MessageType.Info);
            else if (importStatus == 3) EditorGUILayout.HelpBox($"Can't found the {script.WeaponName} Customizer weapon in the scene.", MessageType.Warning);
            else if (importStatus == 4)
                EditorGUILayout.HelpBox($"The Customizer weapon {script.WeaponName} doesn't have the Camo renderer assigned yet.", MessageType.Warning);
            else if (importStatus == 5)
            {
                EditorGUILayout.HelpBox($"Can't automatically find the similar Camo mesh in the FPWeapon, maybe the FPWeapon and the Customizer weapon models are not the same?\n\nSelect the mesh manually, below are the meshes founded in the FPWeapon, select the one where the camos should be applied to.", MessageType.Warning);

                foundScroll = GUILayout.BeginScrollView(foundScroll, GUILayout.Height(100));
                for (int i = 0; i < meshesFounded.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button(meshesFounded[i].name, EditorStyles.label))
                    {
                        EditorGUIUtility.PingObject(meshesFounded[i]);
                    }
                    if (GUILayout.Button("Select", GUILayout.Width(75)))
                    {
                        script.CamoRender.Render = meshesFounded[i].GetComponent<MeshRenderer>();
                        _TargetMesh = script.CamoRender.Render.transform;
                        importStatus = -1;
                    }
                    EditorGUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }
        }

        void UpdateAttachemtns()
        {
            bl_Customizer[] all = customizerManager.transform.GetComponentsInChildren<bl_Customizer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].WeaponID == script.WeaponID)
                {
                    _CustomizerWeapon = all[i];
                    customizerSelected = i;
                }
            }
            int gunID = script.GetComponent<bl_Gun>().GunID;

            var tpContainer = GetWorldWeaponContainer();

            var wd = tpContainer.weapons.Find(x =>
            {
                return x.GetGunID() == gunID;
            });

            if (wd == null || wd.Weapon == null)
            {
                Debug.LogWarning("The TP could not be found in the weapon container.");
                return;
            }

            bl_NetworkGun ngun = wd.Weapon as bl_NetworkGun;

            bl_CustomizerWeapon networkScript = ngun.GetComponent<bl_CustomizerWeapon>();

            CompareLists(_CustomizerWeapon.Attachments.Foregrips, ref script.Attachments.Foregrips, ref networkScript.Attachments.Foregrips);
            CompareLists(_CustomizerWeapon.Attachments.Magazines, ref script.Attachments.Magazines, ref networkScript.Attachments.Magazines);
            CompareLists(_CustomizerWeapon.Attachments.Sights, ref script.Attachments.Sights, ref networkScript.Attachments.Sights);
            CompareLists(_CustomizerWeapon.Attachments.Suppressers, ref script.Attachments.Suppressers, ref networkScript.Attachments.Suppressers);
            EditorUtility.SetDirty(networkScript);
            EditorUtility.SetDirty(target);

            bl_WorldWeaponsContainerEditor.CommitWeaponContainerPrefab(tpContainer.gameObject, true);
        }

        void CompareLists(List<CustomizerModelInfo> customizerList, ref List<CustomizerModelInfo> localList, ref List<CustomizerModelInfo> netList)
        {
            Transform localParent = null;
            Transform networkParent = null;

            for (int i = 0; i < customizerList.Count; i++)
            {
                if (i > localList.Count - 1) { localList.Add(new CustomizerModelInfo()); }
                if (i > netList.Count - 1) { netList.Add(new CustomizerModelInfo()); }

                localList[i].Name = customizerList[i].Name;
                localList[i].ID = customizerList[i].ID;
                netList[i].Name = customizerList[i].Name;
                netList[i].ID = customizerList[i].ID;

                if (localList[i].Model != null && localList[i].Model.name == customizerList[i].Model.name)
                {
                    localList[i].Model.transform.localPosition = customizerList[i].Model.transform.localPosition;
                    localList[i].Model.transform.localEulerAngles = customizerList[i].Model.transform.localEulerAngles;
                    localList[i].Model.transform.localScale = customizerList[i].Model.transform.localScale;
                    if (localParent == null) { localParent = localList[i].Model.transform.parent; }
                }
                else if (localList[i].Model == null && customizerList[i].Model != null)
                {
                    string parentName = customizerList[i].Model.transform.parent.name;
                    GameObject clone = Instantiate(customizerList[i].Model) as GameObject;
                    clone.name = customizerList[i].Model.name;

                    clone.transform.parent = localParent.gameObject.FindInChildren(parentName).transform;
                    clone.transform.localPosition = customizerList[i].Model.transform.localPosition;
                    clone.transform.localEulerAngles = customizerList[i].Model.transform.localEulerAngles;
                    clone.transform.localScale = customizerList[i].Model.transform.localScale;
                    localList[i].Model = clone;
                }
                //TP
                if (netList[i].Model != null && netList[i].Model.name == customizerList[i].Model.name)
                {
                    netList[i].Model.transform.localPosition = customizerList[i].Model.transform.localPosition;
                    netList[i].Model.transform.localEulerAngles = customizerList[i].Model.transform.localEulerAngles;
                    netList[i].Model.transform.localScale = customizerList[i].Model.transform.localScale;
                    if (networkParent == null) { networkParent = netList[i].Model.transform.parent; }
                }
                else if (netList[i].Model == null && customizerList[i].Model != null)
                {
                    string parentName = customizerList[i].Model.transform.parent.name;
                    GameObject clone = Instantiate(customizerList[i].Model) as GameObject;
                    clone.name = customizerList[i].Model.name;

                    clone.transform.parent = networkParent.gameObject.FindInChildren(parentName).transform;
                    clone.transform.localPosition = customizerList[i].Model.transform.localPosition;
                    clone.transform.localEulerAngles = customizerList[i].Model.transform.localEulerAngles;
                    clone.transform.localScale = customizerList[i].Model.transform.localScale;
                    netList[i].Model = clone;
                }
            }
        }

        void Transfer()
        {
            var attachmentSource = _CustomizerWeapon.GetComponentInChildren<bl_AttachmentsRoot>(true);
            if (attachmentSource == null)
            {
                Debug.LogWarning("The customizer weapon doesn't have any attachment root, make sure the customizer weapon is correctly setup.");
                return;
            }

            attachmentSource.attachments = _CustomizerWeapon.Attachments;

            Transform oldRig = attachmentSource.transform;
            // the attachments root copy instance.
            GameObject clone = Instantiate(oldRig.gameObject) as GameObject;
            clone.name = "Attachments [FP]";
            var attachmentCopy = clone.GetComponent<bl_AttachmentsRoot>();

            // copy the attachments data
            script.Attachments = attachmentCopy.attachments;

            EditorUtility.SetDirty(attachmentCopy);

            clone.transform.parent = oldRig.parent;
            clone.transform.localPosition = oldRig.localPosition;
            clone.transform.localEulerAngles = oldRig.localEulerAngles;
            clone.transform.localScale = oldRig.localScale;

            // copy the position of the attachments from the customizer setup.
            clone.transform.parent = _CustomizerMesh;
            Vector3[] data = new Vector3[3];
            data[0] = clone.transform.localPosition;
            data[1] = clone.transform.localEulerAngles;
            data[2] = clone.transform.localScale;

            // check if a previous attachments root exists and disable it
            // we could delete it but it's better to keep it in case the user wants to revert the changes
            var attachmentsRoot = _TargetMesh.GetComponentInChildren<bl_AttachmentsRoot>();
            if (attachmentsRoot != null && attachmentsRoot != attachmentCopy)
            {
                attachmentsRoot.gameObject.SetActive(false);
                attachmentsRoot.name += " (Delete this)";
            }

            // place the attachment root in the FP weapon
            clone.transform.parent = _TargetMesh;
            clone.transform.localPosition = data[0] * _CustomizerWeapon.Positions.transferSizeMultiplier;
            clone.transform.localEulerAngles = data[1];
            clone.transform.localScale = data[2] * _CustomizerWeapon.Positions.transferSizeMultiplier;

            DeactiveDefaultMeshes(script.Attachments, script.transform);

            if (script.ISFPWeapon())
            {
                foreach (Transform t in clone.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = LayerMask.NameToLayer("Weapons");
                }
            }
            EditorUtility.SetDirty(target);

            var tpContainer = GetWorldWeaponContainer();

            // Place the attachments in the TP weapon
            int gunID = script.GetComponent<bl_WeaponBase>().GunID;
            var wd = tpContainer.weapons.Find(x =>
            {
                return x != null && x.GetGunID() == gunID;
            });

            if (wd == null)
            {
                // check in the child containers
                foreach (var container in tpContainer.childContainers)
                {
                    wd = container.weapons.Find(x =>
                    {
                        return x.GetGunID() == gunID;
                    });
                    if (wd != null) break;
                }
            }

            if (wd == null || wd.Weapon == null)
            {
                Debug.LogWarning("The TP could not be found in the weapon containers.");
                return;
            }

            var networkWeapon = wd.Weapon as bl_NetworkGun;

            if (networkWeapon != null)
            {
                var networkCustomizer = networkWeapon.GetComponent<bl_CustomizerWeapon>() ?? networkWeapon.gameObject.AddComponent<bl_CustomizerWeapon>();
                networkCustomizer.WeaponID = script.WeaponID;
                networkCustomizer.BuildAttachments();
                networkCustomizer.CamoRender ??= new CustomizerCamoRender();
                networkCustomizer.CamoRender.MaterialID = script.CamoRender.MaterialID;

                // Try to find the mesh in the TP weapon
                // the same mesh used in the FP weapon to apply the attachments.
                var meshes = new Dictionary<Renderer, Mesh>();
                MeshFilter[] meshesFilters = networkWeapon.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < meshesFilters.Length; i++)
                {
                    meshes.Add(meshesFilters[i].GetComponent<MeshRenderer>(), meshesFilters[i].sharedMesh);
                }

                SkinnedMeshRenderer[] skinnedMeshes = networkWeapon.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < skinnedMeshes.Length; i++)
                {
                    meshes.Add(skinnedMeshes[i], skinnedMeshes[i].sharedMesh);
                }

                Mesh mesh = script.CamoRender.Render.TryGetComponent<MeshFilter>(out var mf)
                    ? mf.sharedMesh
                    : script.CamoRender.Render.GetComponent<SkinnedMeshRenderer>().sharedMesh;

                Transform networkMeshTarget = null;
                Renderer bestMatchRenderer = null;
                bool found = false;
                foreach (var meshRef in meshes)
                {
                    if (meshRef.Value == mesh)
                    {
                        networkCustomizer.CamoRender.Render = meshRef.Key;
                        networkMeshTarget = networkCustomizer.CamoRender.Render.transform;
                        found = true;
                    }
                    else if (!string.IsNullOrEmpty(script.TPWeaponMeshName) && meshRef.Key.name == script.TPWeaponMeshName)
                    {
                        bestMatchRenderer = meshRef.Key;
                    }
                }

                // if the mesh was not found by the sharedMesh but a mesh with the fallback name was found
                if (!found && bestMatchRenderer != null)
                {
                    networkCustomizer.CamoRender.Render = bestMatchRenderer;
                    networkMeshTarget = networkCustomizer.CamoRender.Render.transform;
                }

                var fpAttachmentRoot = clone.transform;
                clone = Instantiate(oldRig.gameObject) as GameObject;
                clone.name = "Attachments [TP]";
                attachmentCopy = clone.GetComponent<bl_AttachmentsRoot>();

                attachmentsRoot = networkMeshTarget.GetComponentInChildren<bl_AttachmentsRoot>();
                // if a previous attachments exists (from previous transferns)
                if (attachmentsRoot != null && attachmentsRoot != attachmentCopy)
                {
                    // just disable in case the user wants to revert the changes or something went wrong.
                    attachmentsRoot.gameObject.SetActive(false);
                    attachmentsRoot.name += " (Delete this)";
                }

                clone.transform.parent = networkMeshTarget;

                if (useMirrorPositionInTP)
                {
                    var fpParentTransform = _TargetMesh.transform.parent;
                    var tpParentTransform = networkMeshTarget.transform.parent;

                    Vector3[] tpDefaults = new Vector3[3]
                    {
                        tpParentTransform.localPosition, tpParentTransform.localEulerAngles, tpParentTransform.localScale
                    };

                    tpParentTransform.position = fpParentTransform.position;
                    tpParentTransform.rotation = fpParentTransform.rotation;
                    tpParentTransform.localScale = fpParentTransform.localScale;

                    clone.transform.position = fpAttachmentRoot.position;
                    clone.transform.rotation = fpAttachmentRoot.rotation;
                    clone.transform.localScale = fpAttachmentRoot.localScale;

                    tpParentTransform.localPosition = tpDefaults[0];
                    tpParentTransform.localEulerAngles = tpDefaults[1];
                    tpParentTransform.localScale = tpDefaults[2];
                }
                else
                {
                    clone.transform.localPosition = data[0] * _CustomizerWeapon.Positions.transferSizeMultiplier;
                    clone.transform.localEulerAngles = data[1];
                    clone.transform.localScale = data[2] * _CustomizerWeapon.Positions.transferSizeMultiplier;
                }

                networkCustomizer.Attachments = attachmentCopy.attachments;

                DeactiveDefaultMeshes(networkCustomizer.Attachments, networkCustomizer.transform);

                EditorUtility.SetDirty(networkCustomizer);

                bl_WorldWeaponsContainerEditor.CommitWeaponContainerPrefab(tpContainer.gameObject, true);
                Debug.Log("All done!");
            }
            else
            {
                Debug.Log("Could not find the network gun with GunID: " + gunID);
            }
            ActiveEditorTracker.sharedTracker.isLocked = false;
        }

        private void DeactiveDefaultMeshes(CustomizerAttachments attachments, Transform weaponRoot)
        {
            var allMeshes = weaponRoot.GetComponentsInChildren<MeshFilter>(true);
            var allAttachments = attachments.GetAllAttachments(true);
            foreach (var mesh in allMeshes)
            {
                if (mesh.sharedMesh == null) continue;

                foreach (var attachment in allAttachments)
                {
                    if (!attachment.Model.TryGetComponent(out MeshFilter mf)) continue;

                    if (mf.sharedMesh == mesh.sharedMesh && mf.gameObject.name == mesh.gameObject.name)
                    {
                        attachment.Model.SetActive(false);
                        attachment.Model = mesh.gameObject;
                    }
                }
            }
        }

        private bl_WorldWeaponsContainer GetWorldWeaponContainer()
        {
            var playerHolder = bl_PlayerPlaceholder.GetInstance();
            var tpContainer = playerHolder.GetTPContainerInstance();
            if (tpContainer == null)
            {
                var ins = PrefabUtility.InstantiatePrefab(bl_CustomizerManager.Instance.tpWeaponContainer.gameObject) as GameObject;
                tpContainer = ins.GetComponent<bl_WorldWeaponsContainer>();
                playerHolder.PlaceTPWeaponContainer(tpContainer.transform);
            }
            return tpContainer;
        }

        /// <summary>
        /// 
        /// </summary>
        void SetupPlayerWeapons()
        {
            if (!script.TryGetComponent<bl_Gun>(out var gun))
            {
                Debug.LogWarning("You only can setup customizer weapon from the FPWeapon");
                importStatus = 1;
                return;
            }
            bl_CustomizerManager cm = FindAnyObjectByType<bl_CustomizerManager>();
            if (cm == null)
            {
                importStatus = 2;
                return;
            }

            int gunID = gun.GunID;
            script.WeaponID = bl_CustomizerData.Instance.GetCustomizerID(gunID);
            bl_Customizer[] all = cm.transform.GetComponentsInChildren<bl_Customizer>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].WeaponID == script.WeaponID)
                {
                    _CustomizerWeapon = all[i];
                    customizerSelected = i;
                }
            }
            if (_CustomizerWeapon == null)
            {
                Debug.LogWarning("Can't find the Customizer weapon with GunID: " + gunID);
                importStatus = 3;
                return;
            }

            if (_CustomizerWeapon.CamoRender.Render == null)
            {
                importStatus = 4;
                return;
            }

            script.BuildAttachments();
            script.CamoRender.MaterialID = _CustomizerWeapon.CamoRender.MaterialID;

            Mesh mesh;
            var sourceMeshFilter = _CustomizerWeapon.CamoRender.Render.GetComponent<MeshFilter>();
            mesh = sourceMeshFilter == null
                ? _CustomizerWeapon.CamoRender.Render.GetComponent<SkinnedMeshRenderer>().sharedMesh
                : sourceMeshFilter.sharedMesh;

            MeshFilter[] allm = script.transform.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < allm.Length; i++)
            {
                meshesFounded.Add(allm[i].gameObject);
                if (allm[i].sharedMesh == mesh)
                {
                    script.CamoRender.Render = allm[i].GetComponent<MeshRenderer>();
                    _TargetMesh = script.CamoRender.Render.transform;
                }
            }

            if (_TargetMesh == null)
            {
                var allsmr = script.transform.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < allsmr.Length; i++)
                {
                    meshesFounded.Add(allsmr[i].gameObject);
                    if (allsmr[i].sharedMesh == mesh)
                    {
                        script.CamoRender.Render = allsmr[i];
                        _TargetMesh = script.CamoRender.Render.transform;
                    }
                }
            }

            if (_TargetMesh == null)
            {
                importStatus = 5;
            }
            else importStatus = -1;
        }

    }
}