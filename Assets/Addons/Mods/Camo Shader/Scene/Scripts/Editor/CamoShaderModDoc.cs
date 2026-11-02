using MFPSEditor;
using UnityEditor;

public class CamoShaderModDoc : TutorialWizard
{
    //required//////////////////////////////////////////////////////
    public string FolderPath = "mfps2/mod/camo-shader/";
    public NetworkImages[] m_ServerImages = new NetworkImages[]
    {
        new NetworkImages{Name = "img-0.png", Image = null},
        new NetworkImages{Name = "img-1.png", Image = null},
        new NetworkImages{Name = "img-2.png", Image = null},
        new NetworkImages{Name = "img-3.png", Image = null},
        new NetworkImages{Name = "img-4.png", Image = null},
    };
    public Steps[] AllSteps = new Steps[] {
    new Steps { Name = "Get Started", StepsLenght = 0 , DrawFunctionName = nameof(GetStartedDoc)},
    new Steps { Name = "Create Camo Material", StepsLenght = 0, DrawFunctionName = nameof(SecondSection) },
    new Steps { Name = "Multiple Sub-Meshes", StepsLenght = 0, DrawFunctionName = nameof(MultipleSubMeshesDoc) },
    new Steps { Name = "Use with Customizer", StepsLenght = 0, DrawFunctionName = nameof(UseWCustomizerDoc) },
    };
    private readonly GifData[] AnimatedImages = new GifData[]
   {
        new GifData{ Path = "wcsm1.gif" },
   };

    public override void OnEnable()
    {
        base.OnEnable();
        base.Initizalized(m_ServerImages, AllSteps, FolderPath, AnimatedImages);
        Style.highlightColor = ("#c9f17c").ToUnityColor();
        allowTextSuggestions = true;
    }

    public override void WindowArea(int window)
    {
        AutoDrawWindows();
    }
    //final required////////////////////////////////////////////////

    void GetStartedDoc()
    {
        DrawText("The Camo Shader package provides a shader that lets you apply camo, wraps, or skins to any mesh using one texture, no need to worry about the model's UV layout.\n \nIt uses an object-space UV projection technique to override the mesh's original UVs and project the texture seamlessly across the model. Without this approach, every camo pattern would need to be manually adjusted to match each model's UV map, which increases both workload <i>(remapping textures per model)</i> and game file size <i>(separate textures for every model and every camo)</i>.\n \nWith this shader, a single camo texture can be reused across all models. You only need to tweak the projection settings once per model, and the shader handles the rest, no UV editing required.");
        DrawServerImage("img-1.png");
    }

    void SecondSection()
    {
        DrawText("<size=18><b>Apply the Camo Shader to a Model</b></size>\n \nHere's how to apply a new camo/skin/wrap to any model—such as a weapon—using the Camo Shader.\n\n___________________________________________\n\n \n<size=18><b>If this is the <b>first</b> camo for the model</b></size>\n\n1. <b>Create a Material</b>\nIn the Project window, right-click → <b>Create → Material</b>.\n\n2. <b>Assign the Shader</b>\nSelect the material, then in the Inspector open the Shader dropdown.\n \nChoose the Camo Shader that matches your render pipeline:\n<b>Weapon Camo SRP / URP / HDRP</b>.\n\n___________________________________________\n \n<size=18><b>If you're adding another camo to a model that already has one</b></size>\n\n \n1. <b>Duplicate an Existing Camo Material</b>\nRight-click the original camo material → <b>Duplicate</b>.\n\n2. <b>Add Your New Camo Texture</b>\nIn the duplicated material, assign your texture to the <b>_MainTex</b> field.\n\n___________________________________________\n \n<size=18><b>Adjusting the Projection (only needed for the first camo on this model)</b></size>\n\nApply the material to the model in a scene or prefab view (no play mode needed).\nUse the <b>_ProjectionAxis (Vector4)</b> property to fine-tune how the camo wraps around the mesh.\nAdjust mainly the X and Z values until the projection looks seamless.\nOnce the projection is aligned correctly, you can tweak the rest—scale, rotation, offset, etc.—to finish the look.");
        DrawAnimatedImage(0);
        DrawSuperText("Use the <?link=asset:Assets/Addons/Mods/Camo Shader/Art/Camos/uv-coordinates.png>uv-coordinates</link> texture included in the package to quickly dial in the projection.\nThis texture shows a numbered grid, making distortions, stretching, and direction offsets easy to spot. With this visual feedback, you can adjust the projection axis and scale much faster and ensure the camo will wrap cleanly once you swap in the final texture.");
    }

    void UseWCustomizerDoc()
    {
        DrawText("<b>Using This Shader with the MFPS Customizer Addon</b>\n\nNo extra steps are required. The Customizer only needs a camo material, and this shader provides exactly that.\nJust create your camo material following the instructions in this documentation, then continue with the regular MFPS Customizer setup as described in its guide.");
    }

    void MultipleSubMeshesDoc()
    {
        DrawText("<size=18><b>Models with Multiple Sub-Meshes</b></size>\n\nSome models—like weapons with separate barrels, stocks, scopes, and other parts that are built from multiple sub-meshes. In many cases, you can assign one camo material to the entire model and it will work fine, especially if all sub-meshes share a similar UV layout.\n\nHowever, if the UVs differ between parts, the projection may not match. You might see the camo appear larger on some pieces, smaller on others, or stretched in certain areas. This is normal when sub-meshes don't share the same UV density.\n\nFor these cases, the fix is simple:\n\n1. <b>Duplicate the material</b> you're using for the model.\n2. <b>Apply the duplicated material</b> to the sub-mesh that looks incorrect.\n3. <b>Manually adjust</b> the projection settings (scale, projection axis, etc.) until it visually matches the other parts.\n\nThis gives each problematic sub-mesh its own optimized camo settings while keeping everything consistent across the full model.");
    }

    [MenuItem("MFPS/Mods/Camo Shader/Documentation")]
    static void Open()
    {
        GetWindow<CamoShaderModDoc>();
    }
}