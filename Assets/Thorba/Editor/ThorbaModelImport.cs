using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Thorba.EditorTools
{
    /// <summary>Import settings for the Thorba FBX files (applied on import/reimport of Assets/Thorba/Models/*).</summary>
    public class ThorbaModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;   // bump when the import rules change, so Unity reimports the models

        /// <summary>
        /// Some kit panels (window recesses, door leaves, shutter faces, blind-arch fills, balcony backs) were modelled
        /// facing the wall. Blender draws both sides, so it never showed there; Unity culls them and the wall shows
        /// through. Flips the faces of any kit submesh that mostly points into the wall. Kit pieces face +Z (out of the wall).
        /// </summary>
        void OnPostprocessModel(GameObject g)
        {
            if (!assetPath.Replace('\\', '/').EndsWith("/Thorba/Models/Thorba_Kit.fbx")) return;
            int flipped = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("KIT_") || mf.sharedMesh == null) continue;
                var outward = Quaternion.Inverse(Quaternion.Inverse(g.transform.rotation) * mf.transform.rotation) * Vector3.forward;
                flipped += FlipInward(mf.sharedMesh, outward);
            }
            if (flipped > 0) Debug.Log($"Thorba: turned {flipped} inward-facing kit panels to face out of the wall.");
        }

        static int FlipInward(Mesh mesh, Vector3 outward)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            int count = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                float inward = 0f, outwardArea = 0f;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    var cr = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
                    float d = Vector3.Dot(cr.normalized, outward);
                    if (d < -0.9f) inward += cr.magnitude * 0.5f;
                    else if (d > 0.9f) outwardArea += cr.magnitude * 0.5f;
                }
                // closed parts (frames, slats) have as much front as back; open panels are all back
                if (inward < 0.05f || inward < 2f * outwardArea) continue;
                var verts = new HashSet<int>();
                for (int t = 0; t < tris.Length; t += 3)
                {
                    var cr = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
                    if (Vector3.Dot(cr.normalized, outward) >= -0.9f) continue;
                    (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
                    verts.Add(tris[t]); verts.Add(tris[t + 1]); verts.Add(tris[t + 2]);
                }
                foreach (var i in verts) n[i] = -n[i];   // flat panels: their vertices aren't shared with other faces
                mesh.SetTriangles(tris, s);
                count++;
            }
            if (count > 0)
            {
                mesh.normals = n;
                mesh.RecalculateTangents();
            }
            return count;
        }

        void OnPreprocessModel()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("/Thorba/Props/"))
            {
                // Poly Haven props, decimated by blender/decimate_props.py: metres, Y-up baked, own smoothing, no FBX materials
                var pi = (ModelImporter)assetImporter;
                pi.globalScale = 1f;
                pi.useFileScale = true;
                pi.bakeAxisConversion = true;
                pi.importCameras = false;
                pi.importLights = false;
                pi.importAnimation = false;
                pi.animationType = ModelImporterAnimationType.None;
                pi.addCollider = false;                        // props are visual only; the greybox boxes collide
                pi.importNormals = ModelImporterNormals.Import;
                // lit by light probes; the clock tower, the gates and the roof domes and tanks, big pieces among lightmapped
                // walls, are lightmapped like them
                pi.generateSecondaryUV = p.Contains("/thorba_clock_tower/") || p.Contains("/thorba_gates/") || p.Contains("/thorba_rooftops/")
                                         || p.Contains("/thorba_vehicles/") || p.Contains("/thorba_rubble/")
                                         || p.Contains("/thorba_citadel/");
                pi.isReadable = false;
                pi.materialImportMode = ModelImporterMaterialImportMode.None;
                return;
            }
            if (!p.Contains("/Thorba/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;              // Blender exported with "FBX All" scaling -> 1 unit = 1 m
            mi.bakeAxisConversion = true;        // Z-up -> Y-up baked into the meshes; the builder still verifies with REF_* markers
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.addCollider = false;              // the scene builder adds the right colliders
            mi.importNormals = ModelImporterNormals.Calculate;
            mi.normalSmoothingAngle = 40f;       // crisp stylized edges, smooth cylinders
            mi.generateSecondaryUV = true;       // lightmap UVs for baked lighting
            mi.isReadable = assetPath.EndsWith("Thorba_Greybox.fbx");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }
    }
}
