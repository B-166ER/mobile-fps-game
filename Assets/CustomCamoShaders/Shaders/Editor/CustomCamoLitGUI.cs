using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CustomCamoShaders
{
    /// <summary>
    /// Inspector for "CustomCamo/Camo Lit (URP)": a "Camo Overlay" section on top, then URP's own Lit
    /// inspector underneath, so all Lit maps, surface options and shader keywords keep working exactly
    /// like a normal URP Lit material.
    /// When a material is switched to this shader, values stored under other shaders' property names
    /// (e.g. MFPS SimpleLit's _MainTex / _Glossiness, or MFPS Weapon Camo's pattern + projection)
    /// are copied into this shader's slots, so nothing has to be reassigned by hand.
    /// </summary>
    public class CustomCamoLitGUI : ShaderGUI
    {
        private static readonly string[] CamoProperties =
        {
            "_CamoTex", "_CamoColor", "_CamoStrength", "_BlackCutoff", "_BlackSoftness", "_CamoUseAlpha",
            "_ProjectionAxis", "_CamoScale", "_CamoRotation", "_FlipHorizontal", "_UVOffsetX", "_UVOffsetY",
            "_CutoffLocalSpace", "_CutoffLeft", "_CutoffRight", "_CutoffTop", "_CutoffBottom", "_CutoffFront", "_CutoffBack", "_CutoffSoftness",
            "_CutoffBoundsMin", "_CutoffBoundsMax"
        };

        private const string MfpsCamoShaderName = "MFPS/Weapon Camo (URP)";
        private const string FoldoutKey = "CustomCamoLitGUI.CamoFoldout";
        private ShaderGUI _urpLit;

        /// <summary>URP's LitShader inspector (internal type, created by name).</summary>
        private ShaderGUI UrpLit
        {
            get
            {
                if (_urpLit == null)
                {
                    var type = Type.GetType("UnityEditor.Rendering.Universal.ShaderGUI.LitShader, Unity.RenderPipelines.Universal.Editor");
                    if (type != null) _urpLit = Activator.CreateInstance(type) as ShaderGUI;
                }
                return _urpLit;
            }
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            bool open = EditorPrefs.GetBool(FoldoutKey, true);
            open = EditorGUILayout.BeginFoldoutHeaderGroup(open, "Camo Overlay");
            EditorPrefs.SetBool(FoldoutKey, open);
            if (open)
            {
                EditorGUILayout.HelpBox("Camo is projected on top of the Base Map. Pure black camo pixels (below Black Cutoff) and transparent pixels show the base texture.", MessageType.None);
                for (int i = 0; i < CamoProperties.Length; i++)
                {
                    var p = FindProperty(CamoProperties[i], properties, false);
                    if (p != null) materialEditor.ShaderProperty(p, p.displayName);
                }
            }
            if (open) DrawFitBoundsButton(materialEditor);
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            if (UrpLit != null) UrpLit.OnGUI(materialEditor, properties);
            else base.OnGUI(materialEditor, properties);
        }

        /// <summary>
        /// Cutoffs are measured 0..1 across the mesh's local bounds. A shader can't read a mesh's size, so
        /// this copies it from the selected object (the material inspector shown under a selected
        /// GameObject in the Hierarchy) into Cutoff Bounds Min/Max.
        /// </summary>
        private static void DrawFitBoundsButton(MaterialEditor materialEditor)
        {
            var go = Selection.activeGameObject;
            Mesh mesh = null;
            if (go != null)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null) mesh = mf.sharedMesh;
                if (mesh == null)
                {
                    var smr = go.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null) mesh = smr.sharedMesh;
                }
            }

            using (new EditorGUI.DisabledScope(mesh == null))
            {
                string label = mesh != null ? $"Fit Cutoff Bounds To '{mesh.name}'" : "Fit Cutoff Bounds (select the object with this mesh)";
                if (GUILayout.Button(label) && mesh != null)
                {
                    var b = mesh.bounds;
                    Undo.RecordObjects(materialEditor.targets, "Fit Camo Cutoff Bounds");
                    foreach (var t in materialEditor.targets)
                    {
                        if (!(t is Material m)) continue;
                        m.SetVector("_CutoffBoundsMin", new Vector4(b.min.x, b.min.y, b.min.z, 0f));
                        m.SetVector("_CutoffBoundsMax", new Vector4(b.max.x, b.max.y, b.max.z, 0f));
                        EditorUtility.SetDirty(m);
                    }
                }
            }
        }
        public override void ValidateMaterial(Material material)
        {
            if (UrpLit != null) UrpLit.ValidateMaterial(material);
            else base.ValidateMaterial(material);
        }

        public override void OnClosed(Material material)
        {
            if (UrpLit != null) UrpLit.OnClosed(material);
            else base.OnClosed(material);
        }

        #region Keep values when switching shaders

        // Target property in this shader  <-  names (or MFPS graph descriptions) it may have had before.
        private static readonly (string target, string[] sources)[] TextureMap =
        {
            ("_BaseMap",         new[] { "_BaseMap", "_MainTex", "_BaseColorMap", "_AlbedoMap", "_Albedo" }),
            ("_BumpMap",         new[] { "_BumpMap", "_NormalMap" }),
            ("_OcclusionMap",    new[] { "_OcclusionMap", "_AOMap" }),
            ("_MetallicGlossMap",new[] { "_MetallicGlossMap", "_MetallicMap" }),
            ("_EmissionMap",     new[] { "_EmissionMap" }),
        };

        private static readonly (string target, string[] sources)[] FloatMap =
        {
            ("_Metallic",          new[] { "_Metallic" }),
            ("_Smoothness",        new[] { "_Smoothness", "_Glossiness" }),
            ("_BumpScale",         new[] { "_BumpScale" }),
            ("_OcclusionStrength", new[] { "_OcclusionStrength" }),
            ("_Cutoff",            new[] { "_Cutoff" }),
        };

        private static readonly (string target, string[] sources)[] VectorMap =
        {
            ("_BaseColor",     new[] { "_BaseColor", "_Color" }),
            ("_EmissionColor", new[] { "_EmissionColor" }),
        };

        // Only when coming from MFPS "Weapon Camo (URP)": its _MainTex is the camo pattern.
        private static readonly (string target, string source)[] MfpsCamoFloats =
        {
            ("_CamoScale", "_Scale"), ("_CamoRotation", "_Rotation"), ("_FlipHorizontal", "_FlipHorizontal"),
            ("_UVOffsetX", "_UVOffsetX"), ("_UVOffsetY", "_UVOffsetY"),
        };

        private sealed class Snapshot
        {
            public readonly HashSet<string> OldNames = new HashSet<string>();
            public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
            public readonly Dictionary<string, Vector4> TextureST = new Dictionary<string, Vector4>();
            public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
            public readonly Dictionary<string, Vector4> Vectors = new Dictionary<string, Vector4>();
        }

        public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
        {
            // Read the old values while the material still uses the old shader.
            Snapshot snap = oldShader != null ? Capture(material, oldShader) : null;
            bool fromMfpsCamo = oldShader != null && oldShader.name == MfpsCamoShaderName;

            if (UrpLit != null) UrpLit.AssignNewShaderToMaterial(material, oldShader, newShader);
            else base.AssignNewShaderToMaterial(material, oldShader, newShader);

            if (snap == null || material.shader != newShader) return;
            Restore(material, snap, fromMfpsCamo);
            ValidateMaterial(material); // turn on keywords (_NORMALMAP etc.) for maps that were just filled in
        }

        private static Snapshot Capture(Material material, Shader shader)
        {
            var snap = new Snapshot();
            int count = shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                string name = shader.GetPropertyName(i);
                snap.OldNames.Add(name);

                // Shader Graph properties have generated names; their description holds the readable one.
                string desc = shader.GetPropertyDescription(i);
                var keys = new List<string> { name };
                if (!string.IsNullOrEmpty(desc) && desc.StartsWith("_") && desc != name) keys.Add(desc);

                switch (shader.GetPropertyType(i))
                {
                    case UnityEngine.Rendering.ShaderPropertyType.Texture:
                        var tex = material.GetTexture(name);
                        if (tex == null) break;
                        var s = material.GetTextureScale(name);
                        var o = material.GetTextureOffset(name);
                        foreach (var k in keys) { snap.Textures[k] = tex; snap.TextureST[k] = new Vector4(s.x, s.y, o.x, o.y); }
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Float:
                    case UnityEngine.Rendering.ShaderPropertyType.Range:
                        float f = material.GetFloat(name);
                        foreach (var k in keys) snap.Floats[k] = f;
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Int:
                        float n = material.GetInteger(name);
                        foreach (var k in keys) snap.Floats[k] = n;
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Color:
                    case UnityEngine.Rendering.ShaderPropertyType.Vector:
                        Vector4 v = material.GetVector(name);
                        foreach (var k in keys) snap.Vectors[k] = v;
                        break;
                }
            }
            return snap;
        }

        private static void Restore(Material material, Snapshot snap, bool fromMfpsCamo)
        {
            foreach (var (target, sources) in TextureMap)
            {
                // From MFPS camo, "_MainTex" is the pattern, not the base colour texture.
                if (fromMfpsCamo && target == "_BaseMap") continue;
                CopyTexture(material, snap, target, sources);
            }
            foreach (var (target, sources) in FloatMap) CopyFloat(material, snap, target, sources);
            foreach (var (target, sources) in VectorMap) CopyVector(material, snap, target, sources);

            if (fromMfpsCamo)
            {
                CopyTexture(material, snap, "_CamoTex", new[] { "_MainTex" });
                CopyVector(material, snap, "_ProjectionAxis", new[] { "_ProjectionAxis" });
                foreach (var (target, source) in MfpsCamoFloats) CopyFloat(material, snap, target, new[] { source });
            }

            // URP keeps the legacy _MainTex in sync with _BaseMap.
            if (material.HasProperty("_MainTex") && material.GetTexture("_BaseMap") != null)
            {
                material.SetTexture("_MainTex", material.GetTexture("_BaseMap"));
                material.SetTextureScale("_MainTex", material.GetTextureScale("_BaseMap"));
                material.SetTextureOffset("_MainTex", material.GetTextureOffset("_BaseMap"));
            }
        }

        // A target that existed with the same name in the old shader was already carried over by Unity.
        private static bool AlreadyCarried(Snapshot snap, string target) => snap.OldNames.Contains(target);

        private static void CopyTexture(Material m, Snapshot snap, string target, string[] sources)
        {
            if (!m.HasProperty(target) || AlreadyCarried(snap, target)) return;
            foreach (var src in sources)
            {
                if (!snap.Textures.TryGetValue(src, out var tex)) continue;
                m.SetTexture(target, tex);
                var st = snap.TextureST[src];
                m.SetTextureScale(target, new Vector2(st.x, st.y));
                m.SetTextureOffset(target, new Vector2(st.z, st.w));
                return;
            }
        }

        private static void CopyFloat(Material m, Snapshot snap, string target, string[] sources)
        {
            if (!m.HasProperty(target) || AlreadyCarried(snap, target)) return;
            foreach (var src in sources)
                if (snap.Floats.TryGetValue(src, out var f)) { m.SetFloat(target, f); return; }
        }

        private static void CopyVector(Material m, Snapshot snap, string target, string[] sources)
        {
            if (!m.HasProperty(target) || AlreadyCarried(snap, target)) return;
            foreach (var src in sources)
                if (snap.Vectors.TryGetValue(src, out var v)) { m.SetVector(target, v); return; }
        }

        #endregion
    }
}