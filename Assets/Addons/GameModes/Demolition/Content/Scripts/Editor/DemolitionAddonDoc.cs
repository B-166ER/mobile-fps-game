using UnityEngine;
using UnityEditor;
using MFPSEditor;

public class DemolitionAddonDoc : TutorialWizard
{
    //required//////////////////////////////////////////////////////
    public string FolderPath = "mfps2/editor/demolition/";
    public NetworkImages[] m_ServerImages = new NetworkImages[]
    {
        new NetworkImages{Name = "img-0.png", Image = null},
        new NetworkImages{Name = "img-1.png", Image = null},
        new NetworkImages{Name = "img-2.png", Image = null},
        new NetworkImages{Name = "img-3.png", Image = null},
        new NetworkImages{Name = "img-4.png", Image = null},
    };
    public Steps[] AllSteps = new Steps[] {
    new Steps { Name = "Integration", StepsLenght = 0 , DrawFunctionName = nameof(IntegrationDoc)},
    new Steps { Name = "Bomb Zones", StepsLenght = 0, DrawFunctionName = nameof(BombZonesDoc) },
    new Steps { Name = "Replace Bomb Model", StepsLenght = 0, DrawFunctionName = nameof(ReplaceBombModelDoc) },
    new Steps { Name = "UI Customization", StepsLenght = 0, DrawFunctionName = nameof(UICustomizationDoc) },
    new Steps { Name = "Game Mode Settings", StepsLenght = 0, DrawFunctionName = nameof(GameModeSettingsDoc) },
   // new Steps { Name = "Validation & Troubleshooting", StepsLenght = 0, DrawFunctionName = nameof(ValidationAndTroubleshootingDoc) },
    };
    private readonly GifData[] AnimatedImages = new GifData[]
   {
        new GifData{ Path = "name.gif" },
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

    void IntegrationDoc()
    {
        DrawText("<b><size=16>Automated Integration (Recommended)</size></b>\n\nDemolition integration is automated. Open the integration wizard and run it for each map scene where you want to support this game mode.");
        DrawCodeText("MFPS/Addons/Game Mode/Demolition/Integration");
        Space(10);

        if (GUILayout.Button("Open Demolition Integration Wizard", GUILayout.Height(28)))
        {
            EditorApplication.ExecuteMenuItem("MFPS/Addons/Game Mode/Demolition/Integration");
        }

        DrawHorizontalSeparator();
        DrawText("<b><size=16>Manual Integration (Alternative)</size></b>\n\nIf you prefer manual setup, open each target map scene and drag this prefab into the hierarchy:");
        DrawCodeText("Assets/Addons/GameModes/Demolition/Content/Prefabs/Demolition.prefab");
        DrawText("Manual setup works, but the integration wizard is safer because it also handles required game mode registration automatically.");
    }

    void BombZonesDoc()
    {
        DrawText("After integration, configure the planting zones in each map scene.\n\nThe bomb zones are children of the integrated Demolition hierarchy at:");
        DrawCodeText("Required/GameModes/Demolition/Content/Bomb Zones/*");
        Space(8);
        DrawText("There are two zones by default, but you can remove them or add as many zones as you need.");
        DrawServerImage("img-1.png");
        DrawHorizontalSeparator();
        DrawTitleText("Placement Guidelines");
        DrawHorizontalColumn("ZoneName (per zone)", "Each zone has a ZoneName value (for example A or B). This is shown in HUD and announcements when the bomb is planted.", 210);
        DrawHorizontalColumn("Strategic Positioning", "Place zones in tactically meaningful positions with multiple attack and defense routes.", 210);
        DrawHorizontalColumn("Collider Size", "Tune each zone collider so entering/leaving feels fair. Too small makes planting frustrating, too large removes precision.", 210);
        DrawHorizontalColumn("Line of Sight", "Avoid fully exposed spots with no counterplay and avoid unreachable corners.", 210);
        DrawHorizontalColumn("Map-by-Map Validation", "Playtest each zone for attack timing, defender retake viability, and spawn-to-site travel time.", 210);
    }

    void GameModeSettingsDoc()
    {
        DrawText("These are the main adjustable inspector settings used by the Demolition game mode and what each one does.");

        DrawTitleText("bl_Demolition (Core)");
        DrawHorizontalColumn("DetonationTime", "Seconds from successful plant until explosion.", 220);
        DrawHorizontalColumn("plantDuration", "Seconds required to complete bomb planting while holding input.", 220);
        DrawHorizontalColumn("defuseDuration", "Seconds required to complete bomb defuse while holding input.", 220);
        DrawHorizontalColumn("terroristsTeam", "Defines which team is attacker/planter. Defender team is computed automatically as the opposite team.", 220);
        DrawHorizontalColumn("terroristWinRequire", "Round-end rule when a team is eliminated. DefuseBomb keeps round alive while bomb is planted, KillAllEnemysOrDefuse allows elimination-based end.", 220);
        DrawHorizontalColumn("bombAssignMethod", "AutomaticallyRandom selects a random attacker as carrier at round start. PlayerPicked uses pickup flow.", 220);
        DrawHorizontalColumn("bombFPArms", "Optional first-person arms object shown during plant interaction.", 220);
        DrawHorizontalColumn("FinishRoundWait", "Legacy field currently not driving round transition timing. Round intermission uses time manager settings.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("bl_DemolitionTimeManager (Round Flow)");
        DrawHorizontalColumn("pregameDuration", "Pregame waiting duration before first round starts.", 220);
        DrawHorizontalColumn("roundStartCountdown", "Countdown before the round goes live.", 220);
        DrawHorizontalColumn("roundEndDuration", "Delay between rounds after a winner is decided.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("bl_DemolitionBombZone (Per Zone)");
        DrawHorizontalColumn("ZoneName", "Human-readable zone identifier shown when the bomb is planted in that zone.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("Suggested Competitive Baseline");
        DrawText("For Counter-Strike-like pacing, a good starting point is:\n- DetonationTime: 35 to 45\n- plantDuration: 3 to 4\n- defuseDuration: 5 to 7\nThen iterate based on map size and average engagement distance.");
    }

    void ReplaceBombModelDoc()
    {
        DrawText("To replace the bomb with your own custom model, edit the model child in the Demolition prefab hierarchy at:");
        DrawCodeText("Demolition/Content/Bomb/Model [DM]/C4 (Replace This)");
        Space(8);
        DrawText("The object named <b>C4 (Replace This)</b> is the default reference model. Replace it with your custom mesh/model and use the default C4 transform as reference for initial alignment.");

        DrawHorizontalSeparator();
        DrawTitleText("Alignment Workflow");
        DrawHorizontalColumn("1) Replace Mesh/Model", "Swap only the visual model first. Keep parent hierarchy and gameplay scripts unchanged.", 220);
        DrawHorizontalColumn("2) Match Pivot Orientation", "Align your custom model pivot/orientation to match the original C4 as closely as possible.", 220);
        DrawHorizontalColumn("3) Test Plant/Drop Pose", "Run in Play Mode and verify plant placement and dropped bomb readability from gameplay camera angles.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("Carrier Hand Position Tuning");
        DrawText("If your new model has a different shape/size, update the carry offsets in:");
        DrawCodeText("bl_DemolitionBomb > OnCarrierPosition");
        DrawCodeText("bl_DemolitionBomb > OnCarrierRotation");
        DrawText("Tune both values until the bomb sits naturally in first/third person and does not clip through hands or weapon rigs.");
    }

    void UICustomizationDoc()
    {
        DrawText("All Demolition-specific UI is contained in the canvas inside the Demolition prefab:");
        DrawCodeText("Demolition/Content/Canvas/*");
        Space(8);
        DrawText("This includes site/plant/defuse related HUD elements and round-mode specific visual prompts.");

        DrawHorizontalSeparator();
        DrawTitleText("Safe UI Customization Rules");
        DrawHorizontalColumn("Edit Visuals, Keep Bindings", "You can freely change fonts, colors, sprites, layout groups, and anchors. Keep object names and script references that drive runtime updates.", 220);
        DrawHorizontalColumn("Do Not Remove Core Controllers", "Avoid deleting root UI controllers unless you also update the linked references in bl_DemolitionUI and Demolition prefab bindings.", 220);
        DrawHorizontalColumn("Use Prefab Overrides Carefully", "Apply overrides intentionally so future addon updates do not accidentally wipe your UI changes.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("Recommended UI Checks");
        DrawText("After changing UI, validate on multiple resolutions/aspect ratios and check the full round loop: pregame, round start countdown, plant, defuse, and round end states.");
    }

    void ValidationAndTroubleshootingDoc()
    {
        DrawText("Use this checklist after any gameplay, model, or UI customization to avoid sync regressions.");

        DrawTitleText("Critical Validation Checklist");
        DrawHorizontalColumn("Master Client Swap", "Verify round flow still completes if the current master leaves mid-round.", 220);
        DrawHorizontalColumn("Carrier Disconnect", "Confirm the bomb is dropped/recoverable if the carrier leaves.", 220);
        DrawHorizontalColumn("Plant/Defuse Hold Logic", "Ensure hold-to-plant and hold-to-defuse cannot double-trigger or get stuck when input is released.", 220);
        DrawHorizontalColumn("Team-Specific UI", "Confirm attacker/defender UI messaging is correct for both teams.", 220);

        DrawHorizontalSeparator();
        DrawTitleText("Common Issues");
        DrawHorizontalColumn("Bomb appears misaligned on carrier", "Re-tune OnCarrierPosition and OnCarrierRotation in bl_DemolitionBomb.", 220);
        DrawHorizontalColumn("Plant/defuse prompts not showing", "Check trigger collider setup for bomb zones and verify Demolition canvas object references.", 220);
        DrawHorizontalColumn("Round not ending correctly", "Review terroristsTeam, terroristWinRequire, and time manager durations to ensure expected win conditions.", 220);
    }

    [MenuItem("MFPS/Tutorials/Game Mode/Demolition/Documentation")]
    static void Open()
    {
        GetWindow<DemolitionAddonDoc>();
    }
}
