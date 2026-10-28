using UnityEditor;

namespace Thorba.EditorTools
{
    /// <summary>
    /// Import settings for the surface textures in Assets/Thorba/Textures/Surfaces (Poly Haven, CC0).
    /// Diffuse and normal: 2K on PC, 1K ASTC 6x6 on Android/iOS. Masks (metal/AO/smoothness, made by
    /// ThorbaSurfaceMaterials): linear. Roughness and AO sources are only read from disk to build the masks,
    /// so they import tiny and never reach a build.
    /// </summary>
    public class ThorbaTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 8;   // bump when the import rules change, so Unity reimports the textures

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            bool prop = p.Contains("/Thorba/Props/");
            if (!p.Contains("/Thorba/Textures/Surfaces/") && !prop) return;
            var ti = (TextureImporter)assetImporter;
            bool source = p.Contains("_rough_") || p.Contains("_ao_");
            ti.textureType = p.Contains("_nor_gl_") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !(source || p.Contains("_mask") || p.Contains("_detail_albedo"));   // detail: 0.5 = no change, linear
            ti.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            ti.mipmapEnabled = !source;
            ti.streamingMipmaps = !source;
            ti.anisoLevel = 4;                    // floors at grazing angles
            bool door = p.Contains("/thorba_door_arch/") || p.Contains("/thorba_door_frame/") || p.Contains("/thorba_windows/")
                        || p.Contains("/thorba_blind_arch/") || p.Contains("/thorba_souk/")
                        || p.Contains("/thorba_clock_tower/") || p.Contains("/thorba_gates/") || p.Contains("/thorba_shopfronts/")
                        || p.Contains("/thorba_rooftops/") || p.Contains("/thorba_vehicles/") || p.Contains("/thorba_rubble/")
                        || p.Contains("/thorba_citadel/") || p.Contains("/thorba_bridges/") || p.Contains("/thorba_cargo/")
                        || p.Contains("/thorba_walldetail/") || p.Contains("/thorba_grounddetail/")
                        || p.Contains("/thorba_cornices/") || p.Contains("/thorba_plinths/") || p.Contains("/thorba_sitemarks/") || p.Contains("/thorba_quoins/") || p.Contains("/thorba_tileband/") || p.Contains("/thorba_infill/");   // full size
            ti.maxTextureSize = source ? 64 : prop && !door ? 1024 : 2048;   // props are small: 1K on PC, 512 on phones
            foreach (var platform in new[] { "Android", "iPhone" })
                ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = source ? 64 : prop && !door ? 512 : 1024,
                    format = TextureImporterFormat.ASTC_6x6,
                });
        }
    }
}
