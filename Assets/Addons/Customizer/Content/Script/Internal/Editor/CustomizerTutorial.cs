using MFPS.Addon.Customizer;
using MFPSEditor;
using UnityEditor;
using UnityEngine;

public class CustomizerTutorial : TutorialWizard
{
    //required//////////////////////////////////////////////////////
    private const string ImagesFolder = "customizer/editor/";
    private NetworkImages[] m_ServerImages = new NetworkImages[]
    {
        new NetworkImages{Name = "img-1.png", Image = null},
        new NetworkImages{Name = "img-2.jpg", Image = null},
        new NetworkImages{Name = "img-3.jpg", Image = null},
        new NetworkImages{Name = "img-4.jpg", Image = null},
        new NetworkImages{Name = "img-5.jpg", Image = null},
        new NetworkImages{Name = "img-6.jpg", Image = null},
        new NetworkImages{Name = "img-7.jpg", Image = null},
        new NetworkImages{Name = "img-8.jpg", Image = null},
        new NetworkImages{Name = "img-9.jpg", Image = null},
        new NetworkImages{Name = "img-10.jpg", Image = null},
        new NetworkImages{Name = "img-11.jpg", Image = null},
        new NetworkImages{Name = "img-12.jpg", Image = null},
        new NetworkImages{Name = "img-13.jpg", Image = null},
        new NetworkImages{Name = "img-14.jpg", Image = null},
        new NetworkImages{Name = "img-15.jpg", Image = null},
        new NetworkImages{Name = "img-16.jpg", Image = null},
        new NetworkImages{Name = "img-17.jpg", Image = null},
        new NetworkImages{Name = "img-18.jpg", Image = null},
    };
    private readonly GifData[] AnimatedImages = new GifData[]
   {
        new GifData{ Path = "cmz-ps.gif" },
        new GifData{ Path = "ctatclip.gif" },
        new GifData{ Path = "wcs-mfpsmod.gif" },
   };
    private Steps[] AllSteps = new Steps[] {
     new Steps { Name = "Get Started", StepsLenght = 0 },
    new Steps { Name = "Add Weapon", StepsLenght = 4 },
    new Steps { Name = "Add Attachments", StepsLenght = 0 },
    new Steps { Name = "Add Camos", StepsLenght = 0 },
    new Steps { Name = "SetUp Players", StepsLenght = 0 },
    new Steps { Name = "Modifiers", StepsLenght = 0 },
    new Steps { Name = "Multi Camo Renders", StepsLenght = 0 },
    new Steps { Name = "Attachment Assets", StepsLenght = 0 },
    new Steps { Name = "Camo Creation", StepsLenght = 0 },
    };

    //final required////////////////////////////////////////////////
    AssetStoreAffiliate affAssets;

    public override void OnEnable()
    {
        base.OnEnable();
        base.Initizalized(m_ServerImages, AllSteps, ImagesFolder, AnimatedImages);
        GUISkin gs = Resources.Load<GUISkin>("content/MFPSEditorSkin") as GUISkin;
        m_GUISkin = gs;
        if (gs != null)
        {
            base.SetTextStyle(gs.customStyles[2]);
        }
    }

    public override void WindowArea(int window)
    {
        if (window == 0)
        {
            DrawGetStarted();
        }
        else if (window == 1)
        {
            DrawAddWeapon();
        }
        else if (window == 2)
        {
            DrawAddAttachments();
        }
        else if (window == 3)
        {
            DrawCamos();
        }
        else if (window == 4) { SetupPlayerDoc(); }
        else if (window == 5) { MofidiersDoc(); }
        else if (window == 6) { MultiCamoRenderDoc(); }
        else if (window == 7) { AttachmentsModelsDoc(); }
        else if (window == 8) { CamoCreationDoc(); }
    }

    void DrawGetStarted()
    {
        DrawSuperText("<?background=#FFF>GET STARTED</background>\n\n■ After import the package go to (Toolbar) MFPS ➔ Addons ➔ Customizer ➔ <b>Enable.</b>\n■ Add the '<b>Customizer</b>' scene to the Build Settings, the scene is located in: Assets➔Addons➔Customizer➔Content➔Scene➔ *\n \nUse the <?link=asset:Assets/Addons/Customizer/Resources/MPlayer [Customizer].prefab>example player prefab</link> which have the default MFPS weapons already integrated with customizer for test the system, the prefab is located in the 'Resources' folder of the addon.\n\nTo open the Customizer Menu in game, in the Lobby Menu ➔ (Click) in the top <b>Customizer</b> button.");
        DrawImage(GetServerImage(0));

    }

    void DrawAddWeapon()
    {
        if (subStep == 0)
        {
            DrawText("When you add a new weapon to your player prefabs and you want to the player be able to customize it with the Customizer menu, you have to set up the weapon:\n \n<b>1.</b> You have to set up the weapon in the Customizer scene which is what you will learn to do in this section.\n \n<b>2.</b> After you set up the weapon in the Customizer scene you have to transfer the weapon set up to the Player Prefabs weapon, which is an automated process that you can learn in the <b>Setup Player</b> section.\n \nThese are the steps required to integrate a weapon on Customizer.");
            DownArrow();
            DrawTitleText("Add Model");
            DrawText("In the <b>Customizer</b> scene <i>(Assets➔Addons➔Customizer➔Content➔Scenes➔*)</i>, go to the hierarchy window ➔ Foldout the CustomizerManager ➔ Root ➔ *, there you will see all the already set up weapons and an object called <b>'__TEMPLATE__'</b>\nwhat you have to do is duplicated that object <i>(__TEMPLATE__)</i>, enable the duplicate instance and change the gameobject name to the name of your new weapon to identify it easily in the hierarchy, we gonna call this <b>Customizer Weapon</b>, keep in mind this term.");
            DrawImage(GetServerImage(1));
            DownArrow();
            DrawText("Drag your new weapon model prefab <i>(just the weapon model without arms)</i> and place inside of <i>*Your New Customizer Weapon*</i> object <i>(the one that you just duplicate)</i> inside of the child <b>Model</b>  as shown in the image below:");
            DrawImage(GetServerImage(2));
            DownArrow();
            DrawText("Now positioned the weapon model in the center of the Game View Screen Camera, use one of the already set up weapons as reference if is needed");
            DrawImage(GetServerImage(3));
            DownArrow();
            DrawText("Then in the inspector window of CustomizerManager -> bl_CustomizerManager -> in the <b>AllCustom</b> List -> Add a new field and in it drag the new weapon <i>(the duplicated object not the model)</i> OR just click in the button bellow to do this " +
                "automatically.");
            Space(5);
            if (DrawButton("Refresh Weapon List"))
            {
                bl_CustomizerManager cm = FindAnyObjectByType<bl_CustomizerManager>();
                bl_Customizer[] all = cm.transform.GetComponentsInChildren<bl_Customizer>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!cm.AllCustom.Contains(all[i]) && all[i].name != "***TEMPLATE***")
                    {
                        cm.AllCustom.Add(all[i]);
                        EditorUtility.SetDirty(cm);
                    }
                }
                Debug.Log("List Refreshed");
            }
            DownArrow();
            DrawText("Probably the button (the circles with a dot) will not in the correct position for your new weapon, for fix it simply go under <b>Buttons</b> -> there you will have 5 buttons, one for each attachment type and one for the camo," +
                "position it as desired");
            DrawImage(GetServerImage(9));
        }
        else if (subStep == 1)
        {
            DrawTitleText("CREATE INFO");
            DrawText("Now you have to create the information of the new weapon, in this you will have to setup all the camos and attachments that this weapon will have <i>(just the info not the models yet)</i>");
            DownArrow();
            DrawText("Go to <i>Assets -> Addons -> Customizer -> Resources -> <b>CustomizerData</b></i> or click on the button bellow to located automatically");
            Space(5);
            if (DrawButton("CustomizerData"))
            {
                bl_CustomizerData cd = Resources.Load<bl_CustomizerData>("CustomizerData");
                Selection.activeObject = cd;
                EditorGUIUtility.PingObject(cd);
            }
            DownArrow();
            DrawText("Now in the Project View Window you'll see a list called <b>Weapons</b>, in this list add a new field.\n \nIn the new field change the Weapon Name with the one of your new weapon and assign the correct <b>GunID</b>" +
                 " (with the one from GameData), then you have two list more: Camos and Attachments, in these you have to list all the camos and attachments infos respectively that this weapon will have.");
            DrawImage(GetServerImage(4));
        }
        else if (subStep == 2)
        {
            DrawTitleText("SETUP CAMOS");
            DrawText("Now in the list <b>Camos</b> as the name say you have to assign the camos that this weapon will have available to customize, each field in the list is equal to one camo.\n \nSo in order to add a camo -> add a field to the list and " +
                "fill the data:");

            DrawPropertieInfo("Global ID", "int", "The camo ID from the <b>Global Camo</b> list, if you want to add a new camo, you have to first add the camo in the <b>Global Camos</b> list <i>(check the Add Camo section)</i>.");
            DrawPropertieInfo("Camo", "Material", "The material that will be applied to the model when this camo is used, if you leave empty the default material (from the Global Camo info) will be used.");
            DrawPropertieInfo("Override Preview", "Texture2D", "A small preview of the camo texture to show in the customizer menu, if you leave empty the default texture (from the Global Camo info) will be used.");

            DrawText("Note: the first camo in the list have to be the default camo of the weapon.");
            DrawServerImage("img-6.png");
            DownArrow();
            DrawTitleText("SETUP ATTACHMENTS");
            DrawText("Now in the <b>Attachments</b> fold you have 4 list for 4 different attachments items: <b>Suppressors, Sights, Foregrips and Magazines.</b>\n \n" +
                "in each list like with the camos each field represent an attachment option where the first one is the default one, so in order to add a new attachment simply add a new field in the corresponding list then just fill the three " +
                "variables: Name, ID and Description where ID like in camos has to bee an unique ID per list (can use the same ID in other lists)");
            DrawImage(GetServerImage(6));
        }
        else if (subStep == 3)
        {
            DrawText("Now back to the new weapon under CustomizerManager -> Root -> * -> Select it and in bl_Customizer attach to it change the <b>Customizer ID</b> to the one that you just create for it and click on the button <b>Refresh</b> (right next to it)");
            DrawImage(GetServerImage(7));
            DownArrow();
            DrawText("Now fold out <b>WeaponCamo Render</b>, in it you have two fields: <b>Material ID</b> and <b>Renderer</b>, first in <b>Render</b> You have to drag the <b>Mesh or Skinned Mesh Renderer</b> of the weapon model where the camo material" +
                " will be applied, <b>Material ID</b> is the index of the material in the <b>Materials</b> list of the Mesh Renderer this just in case that the mesh have multiple materials, if it have just one leave it 0");
            DrawImage(GetServerImage(8));
            DrawText("That's all for the setup, now you are ready to add more camos and attachments for this weapon, follow the other sections of this tutorial to learn how to do it and after that, you can transfer the setup to the player prefabs.");
        }
    }

    void SetupPlayerDoc()
    {
        DrawText("After you integrate a weapon in the Customizer scene, you have to transfer the attachments to the player FP and TP weapon, this process will be pretty much automatic and you only have to do a few manual steps:\n\n1. <b>With the Customizer scene open</b> <b><color=#FFFC01FF>(IMPORTANT)</color></b>, Instance the FPWeapon Container, for this go to the top editor navigation menu > <b>MFPS > Actions > Preview FP Weapon</b>, this will instance the FP Weapon container in a place holder player so you can preview the weapons in the Game View.\n\n2. In the instanced weapon container, foldout the <b>FP Weapons</b> in the hierarchy window and select the weapon that you want to transfer the attachments to, in this case following the tutorial you can see that I was integration the \"shotgun\", so I select the FP Shotgun weapon <i>(where the bl_Gun script is attached)</i>\n\n3. In FP Weapon add the script <b>bl_CustomizerWeapon</b>, then set up the variables as follows:");

        DrawPropertieInfo("CustomizerID", "enum", "The ID of the customizer information, this is not the same as the GunID, it's the index of the customizer weapon info in the CustomizerData -> Weapons.");
        DownArrow();
        DrawText("After you assign the correct <b>CustomizerID</b>, click on the '<b>Refresh</b>' button that is next to.\n\n4. Always in the <i>bl_CustomizerWeapon</i> inspector, at the bottom you will see a button called '<b>Import</b>', click on this button and a new box will appear, in this box make sure the '<b>Customizer Weapon</b>' options is the correct one <i>(should be the same as the 'CustomizerID')</i>.\n\nThen in the following fields make sure of:\n\n- <b>Customizer Mesh</b> is assigned, it should automatically be assigned, in case it's empty could be due you have not assigned it in the Customizer weapon (the weapon setup from \"Add Weapon\" section), so you have to assign it and then back here.\n\n- <b>Target Weapon:</b> It should be assigned automatically, if it's empty it means that the FPWeapon model is not the same as the weapon model that you integrate into the Customizer scene, so what you can do here is drag the mesh where you wanna apply the camos in the FPWeapon, simply drag the object <i>(with the Mesh Renderer)</i> in the field.\n\n5. Once all fields are assigned, click on the button '<b>Transfer</b>'.\n\nIf all works correctly you should see a message in the console letting you know it, otherwise you will see errors or warnings in the console as well.\n\nSo if everything is ok, apply the changes to the weapon container by selecting the FP Weapons object in the hierarchy > bl_ViewWeaponContainer (inspector) > click on 'Commit Changes', then delete the 'Player Placeholder' object from the hierarchy and that's.");

        DrawNote("The following clip was recorded in an older version of MFPS where the FPWeapons where include inside the player prefabs instead of an separate weapon container, beside dragging the player manually, the rest of the steps in the clip are still the same, so instead of dragging the player do what is mentioned above.");
        DrawAnimatedImage(1);
    }

    void DrawAddAttachments()
    {
        if (subStep == 0)
        {
            DrawTitleText("ADD ATTACHMENTS");
            DrawText("Adding attachments or accessories to your weapon is easy. Here's how to do it:\n\n1. <b>Add the Attachment to the Weapon:</b>\n\n  • In the Customizer scene, drag your attachment prefab into the target weapon’s hierarchy.\n  • Ensure it's placed inside the `<b>Attachments</b>` GameObject. Within this, there are child GameObjects categorized by attachment type (such as barrels, sights, and foregrips). Place your attachment in the correct category to keep things organized.");
            DrawNote("You can use any attachment model you prefer. If you'd like to use the attachment prefabs included with the addon, you can find them in the following folder: <i>Assets ➔ Addons ➔ Customizer ➔ Content ➔ Prefabs ➔ Attachments➔*</i>");
            DrawServerImage("img-20.png");
            DrawText("2. <b>Adjust the Attachment's Position:</b>\n\n  • Select the attachment you just added.\n  • Modify its position, rotation, and scale to fit correctly on the weapon model.");
            DrawServerImage("img-21.png");
            DrawText("3. <b>Update the Customizer’s Attachment List:</b>\n\n  • Go to `<b>bl_Customizer > Attachments</b>` in the Inspector panel.\n  • Expand the relevant attachment group.\n  • Add a new item to the list for your attachment by clicking the add button.\n  • Provide a name for the attachment and drag the attachment model into the `<b>Model</b>` field of the new list entry.");
            DrawServerImage("img-22.png");
            DrawText("4. <b>Sync the Attachments:</b>\n\n  • If you've added a new attachment, a `<b>Sync Attachment List</b>` button will appear at the top of the `<b>bl_Customizer</b>` script.\n  • Click this button to update the attachment list accordingly.\n\nNext, follow the instructions in the <b>Player Setup</b> section to transfer the weapon customizer setup to your in-game FP and TP weapons");
        }
    }

    void DrawCamos()
    {
        DrawText("<size=20><b>Overview of the Camo System</b></size>\n\n\nThe camo system is designed to efficiently manage and assign camos to your weapons. It consists of two main parts:\n1. <b>Global Camo List</b>: A master list where all available camos are defined once.\n2. <b>Weapon-Specific Camo Settings</b>: Configuration for each weapon to specify which camos are available for it.\n\n<size=20><b>Step-by-Step Guide to Adding a New Camo</b></size>\n\n\n<size=18><b>Step 1: Add the Camo to the Global Camo List</b></size>\n\n\n<b>Purpose</b>: Define the new camo's basic information and make it available for assignment to weapons.\n\n1. <b>Locate `<b>CustomizerData</b>`</b>:\n  • In the Unity <b>Inspector</b>, select  the `<b>CustomizerData</b>` scriptable object located in: <i>Assets ➔ Addons ➔ Customizer ➔ Resources ➔ CustomizerData</i>\n  • This object holds global settings for the camo system.\n\n2. <b>Access the Global Camo List</b>:\n\n  • Within `<b>CustomizerData</b>`, find the <b>Global Camo</b> list.\n  • This is where all camos are listed.\n\n3. <b>Add a New Camo</b>:\n\n  • Click the <b>\"+\"</b> button to add a new camo entry.\n  • Fill in the following details:\n • <b>Name</b>: Enter a name for the camo (e.g., \"Gold\", \"Galaxy\").\n     • <b>Icon</b>: Assign a sprite image that represents the camo in menus or selection screens.\n     • <b>Unlock Conditions</b>: Specify how the camo is unlocked by the player (e.g., it's free, unlocked after completing a level, etc.).\n\n<b>Note</b>: Each camo is added <b>only once</b> in the Global Camo list, preventing duplication and simplifying management.\n\n__________________________________________________________\n\n<size=18><b>Step 2: Assign the Camo to Specific Weapons</b></size>\n\n\n<b>Purpose</b>: Control which weapons the new camo is available for.\n\n1. <b>Access the Weapons List</b>:\n\n  • Still within `<b>CustomizerData</b>`, find the <b>Weapons</b> list.\n  • This list contains settings for each weapon in your game.\n\n2. <b>Select a Weapon</b>:\n\n  • Choose the weapon you want to assign the new camo to.\n\n3. <b>Edit the Weapon's Camo Settings</b>:\n\n  • In the selected weapon's settings, find the <b>Camos</b> list.\n  • Click the <b>\"+\"</b> button to add a new camo entry for this weapon.\n\n4. <b>Configure the Camo Entry</b>:\n\n  • <b>Select the Camo from Global List</b>:\n • In the camo entry, there will be a dropdown menu or popup that lists all camos from the Global Camo list.\n    • Select the camo you added in <b>Step 1</b>.\n\n • <b>Assign the Camo Material</b>:\n  • There is a <b>Material</b> field where you need to assign the actual camo material.\n    • This material includes the shader and textures that define how the camo looks on the weapon. <i>(see step below)</i>\n\n<b>Repeat these steps for each weapon you want the camo to be available for.</b>\n\n_____________________________________________________________________\n\n<size=18><b>Step 3: Create and Assign the Camo Material</b></size>\n\n\n<b>Purpose</b>: Create the visual appearance of the camo that will be applied to the weapon.\n\n1. <b>Create a New Material</b>:\n\n  • In the <b>Project</b> window, right-click and select <b>Create > Material</b>.\n  • Name the material appropriately (e.g., \"AK47_GoldCamo\").\n\n2. <b>Assign the Camo Texture and Shader</b>:\n\n  • Select the new material to view its properties in the <b>Inspector</b>.\n\n   • <b>Shader</b>:\n  • Assign the shader used for weapon camos (e.g., a custom shader with planar projection).\n\n   • <b>Texture</b>:\n  • Assign the camo texture image (e.g., the \"Gold\" camo texture).\n      • This texture will be wrapped around the weapon model.\n\n3. <b>Simplify the Process (Optional)</b>:\n\n  • To save time, you can duplicate an existing weapon material:\n\n • Find the weapon's default material in the <b>Project</b> window.\n • Right-click the material and select <b>Duplicate</b> or Ctrl+D.\n • Rename the duplicated material (e.g., \"AK47_GoldCamo\").\n\n  • <b>Modify the Texture</b>:\n    • Open the duplicated material in the <b>Inspector</b>.\n    • Replace the existing base texture with your new camo texture.\n\n4. <b>Assign the Material to the Weapon's Camo Entry</b>:\n\n  • Go back to the weapon's camo entry in the <b>Camos</b> list (from <b>Step 2</b>).\n  • In the <b>Material</b> field, assign the new material you just created.");
        DrawServerImage("img-24.png");
        /*DrawText("In order to add a new camo for one or more weapons you need:\n-The camo material: the Material that will replace the default weapon material, of course this material have to be setup already with the custom texture, shader, etc...\n-A sprite preview of your camo.");
        DownArrow();
        DrawText("Ok, so if this is the first time that you add this camo to a weapon, you have to set up it in the <b>\"GlobalCamos\"</b> list first. <i>if you have already added this camos in the" +
            " GlobalCamos list, skip this and continue bellow</i>,\nalright for add the camo for first time go to <b>CustomizerData</b> <i>Assets -> Addons -> Customizer -> Resources -> CustomizerData</i> add a new field in the list <b>GlobalCamos</b>, in this field fill the variables respectively:\n•Name: The name of the camo.\n•Preview: a Sprite texture that show the camo pattern.\n•Price: How much does this camo cost? 0 = Free, note that this is only used if you are using Shop addon.");
        DownArrow();
        DrawText("So now that we have the GlobalCamo we need to tell in which weapons this camo are available and set the custom material for it, so in the <b>Weapons</b> list (always in <b>CustomizerData</b>) fold out the weapon in which you wanna add the camo -> Open the <b>WeaponCamo</b> list -> add a new field -> in the new field select the popup <b>GlobalID</b> and select the name of the camo that you wanna add.\nThen in the <b>WeaponCamo</b> variable you have to set the Material that contain the camo texture for that weapon.\nIn <b>OverridePreview</b> you can leave it empty if you wanna use the default preview (the one from GlobalCamo info) or set one texture to override it for this weapon.");
        DrawServerImage(15, TextAlignment.Center);
        DrawText("That's!");*/
    }

    void MofidiersDoc()
    {
        DrawText("<b>Configuring Additional Attachment Features</b>\n\nWhen integrating attachments, you might need to tweak certain settings to ensure they work seamlessly with your weapon. For example, adding a scope to a weapon (`<b>FPWeapon</b>`) and aiming might cause misalignment because the default aim position wasn't designed to accommodate the scope. This misalignment can prevent players from aiming accurately.\n");
        DrawServerImage(16);
        DrawText("This issue isn't limited to scopes or sights. For instance, if you add a silencer to the barrel and want to use a different firing sound, if you add an extended magazine you would want to add more bullets when it is equipped, etc.., for these cases you'll need to make adjustments. Fortunately, the Customizer provides an easy solution for these cases.");

        DrawText("\n<b>How to Adjust Attachment Settings:</b>\n\n1. <b>Apply the `<b>bl_AttachmentGunModifier</b>` Script:</b>\n\n  • Add the `<b>bl_AttachmentGunModifier.cs</b>` script to the attachment object within the `<b>FPWeapon</b>`.\n  • For example, to modify the aim position or add extra zoom for a specific scope or sight, attach the script to that scope/sight object and configure its properties as needed.\n\n2. <b>Adjust Other Types of Attachments:</b>\n\n  • The same process applies to other attachments. For instance, to change the bullet count based on the magazine attachment:\n\n     • Attach the `<b>bl_AttachmentGunModifier</b>` script to the magazine object.\n     • Activate the `<b>Add Bullets</b>` option.\n     • Set the number of bullets to add or subtract by entering a positive or negative value.\n\n");
        DrawServerImage("img-23.png");
    }

    void MultiCamoRenderDoc()
    {
        DrawText("There could be the case in which your weapon model has multiple sub-meshes that make up the whole weapon model, for those weapons, you will run into the problem that you can only assign a mesh for the camo render <i>(following the <b>Add Weapon</b> guide)</i>, but what if you need to assign more render meshes of the same weapon?,\nWell, here is the solution:\n\nIn the Renderer that you assign in the <b>Camo Render ➔ Render</b>, attach the script <b>bl_MultiCamoRenders.cs</b> to it ➔ then, in the inspector of that script, in the list Renders ➔ add as many fields as renders needed, and in each field assign the different weapon sub-meshes of your weapon that you need to apply the camo.\n\nMake sure you do this for all the weapons where the camo is applied:\n\n- The weapons in the customizer scene (bl_Customizer ➔ Camo Render ➔ Render)\n- The FP Weapons in the player prefabs (bl_CustomizerWeapon ➔ Camo Render ➔ Render)\n- The TP Weapons in the player prefabs (bl_CustomizerWeapon ➔ Camo Render ➔ Render)");
        DrawServerImage("img-19.png");
    }

    void AttachmentsModelsDoc()
    {
        DrawText("Here you will find a lists of hand-pick attachments model assets available in the Asset Store that work for action-shooter games in general that you may find useful in case you are looking for some.");

        if (affAssets == null)
        {
            affAssets = new AssetStoreAffiliate();
            affAssets.randomize = true;
            affAssets.Initialize(this, "https://assetstore.unity.com/linkmaker/embed/list/4673555541691/widget-medium");
            affAssets.FixedHeight = 0;
            affAssets.selfScroll = false;
            affAssets.onSwitchPage = () => { SetContentScrollPosition(Vector2.zero); };
        }
        else
            affAssets.OnGUI();
    }

    void CamoCreationDoc()
    {
        DrawSuperText("<i>Showcase of our <?link=https://discord.com/channels/728294461389668413/1126299170253324348/threads/1149107392806662206/1149107392806662206>camo shader</link> in action, more info below.</i>");
        DrawAnimatedImage(2);

        DrawText("\nCreating captivating weapon skins and camo textures is a vital aspect of game development that enhances player engagement and personalization. Whether you're an indie developer or part of a larger team, finding the most efficient method to create these textures can save time and resources. In this post, we'll explore three approaches: manual editing with image manipulation programs, using specialized software like Substance Painter, and an innovative alternative using a custom shader asset that simplifies the entire process.\n\n<size=20><b>1. Manual Editing with Image Manipulation Programs</b></size>\n\n\n<b>Overview:</b>\n\nThe most budget-friendly method involves manually editing the weapon's UV texture using image manipulation software such as Adobe Photoshop, GIMP, or Paint.NET.\n\n<b>Process:</b>\n\n• <b>UV Unwrapping:</b> Start by unwrapping your 3D weapon model to create a 2D UV map. This map serves as the canvas for your texture.\n\n• <b>Texture Design:</b> Import the UV map into your chosen image editor. Here, you can manually paint designs, apply camo patterns, or add decals directly onto the UV layout.\n\n• <b>Applying the Texture:</b> Once satisfied with your design, apply the texture back onto the 3D model within your game engine or 3D software to see the final result.\n\n<b>Pros:</b>\n• <b>Cost-Effective:</b> Requires only basic software, many of which are free.\n• <b>Creative Control:</b> Offers complete freedom to customize every detail of the texture.\n\n<b>Cons:</b>\n• <b>Time-Consuming:</b> Manually editing textures can be labor-intensive, especially for complex designs.\n• <b>Technical Skill Required:</b> Necessitates a good understanding of UV mapping and texture painting.\n\n\n<size=20><b>2. Using Specialized Software like Substance Painter</b></size>\n\n\n<b>Overview:</b>\n\nFor those willing to invest more, specialized texturing software like Substance Painter provides advanced tools and features that streamline the texturing process.\n\n<b>Process:</b>\n\n• <b>Smart Materials:</b> Utilize a library of pre-made materials that automatically adapt to your model, adding realistic wear, scratches, and other effects.\n\n• <b>3D Painting:</b> Paint directly onto the 3D model in real-time, allowing for more intuitive placement of textures and patterns.\n\n• <b>Advanced Effects:</b> Use generators and filters to add complex details without manual painting.\n\n<b>Pros:</b>\n• <b>Efficiency:</b> Speeds up the texturing process with powerful tools and real-time feedback.\n• <b>High-Quality Results:</b> Produces professional-grade textures with realistic effects.\n\n<b>Cons:</b>\n• <b>Costly:</b> Requires purchasing software licenses, which can be expensive.\n• <b>Learning Curve:</b> Has a steeper learning curve due to its advanced features.\n\n<size=20><b>3. Using a Custom Shader Asset</b></size>\n\n\n<b>Overview:</b>\n\nUsing a shader that project the skin/camo textures on to the weapon models. This method eliminates the need for traditional texture creation software, allowing you to apply camo and pattern textures effortlessly.\n\n<b>Process:</b>\n\n• <b>Simple Texture Use:</b> Instead of creating detailed UV textures, you use seamless camo or pattern textures.\n\n• <b>Planar Projection Shader:</b> The custom shader applies these textures onto your 3D models using planar projection, ensuring seamless and accurate placement.\n\n• <b>Real-Time Customization:</b> Adjust parameters on-the-fly within your game engine to achieve the desired look without reworking textures.\n\n<b>Pros:</b>\n• <b>Time-Saving:</b> Significantly reduces the time spent on texture creation and application.\n• <b>Cost-Efficient:</b> No need to invest in expensive software or spend hours on manual editing.\n• <b>Optimized Performance:</b> Reduces game size by minimizing the number of texture files needed.\n• <b>Easy to Use:</b> User-friendly, suitable for developers with varying levels of experience.\n\n<b>Cons:</b>\n• <b>Initial Investment:</b> Requires purchasing the custom shader asset.\n\n<b>Experience the Difference:</b>\n\nWith our custom shader asset, you can focus more on gameplay and less on the intricacies of texture creation. It's an ideal solution for developers seeking efficiency without compromising on quality.\n");
    }

    [MenuItem("MFPS/Addons/Customizer/Tutorial")]
    private static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(CustomizerTutorial));
    }

    [MenuItem("MFPS/Tutorials/Customizer")]
    private static void ShowWindowMFPS()
    {
        EditorWindow.GetWindow(typeof(CustomizerTutorial));
    }
}