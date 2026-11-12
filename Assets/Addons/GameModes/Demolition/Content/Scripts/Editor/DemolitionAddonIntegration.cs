using MFPSEditor;
using MFPSEditor.Addons;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class DemolitionAddonIntegration : AddonIntegrationWizard
{
    private const string ADDON_NAME = "Demolition";
    private const string ADDON_KEY = "DM";
    private Dictionary<string, string> mapScenes = new Dictionary<string, string>();

    /// <summary>
    /// 
    /// </summary>
    public override void OnEnable()
    {
        base.OnEnable();
        addonName = ADDON_NAME;
        addonKey = ADDON_KEY;
        allSteps = 1;

        if (!MFPSAddonsData.Instance.Addons.Exists(x => x.KeyName == addonKey))
        {
            var aInfo = new MFPSAddonsInfo();
            aInfo.NiceName = ADDON_NAME;
            aInfo.KeyName = addonKey;
            aInfo.FolderName = "Demolition";
            aInfo.MinVersion = "1.9.3";
            MFPSAddonsData.Instance.Addons.Add(aInfo);
            EditorUtility.SetDirty(MFPSAddonsData.Instance);
        }

        MFPSAddonsInfo addonInfo = MFPSAddonsData.Instance.Addons.Find(x => x.KeyName == addonKey);
        Dictionary<string, string> info = new Dictionary<string, string>();
        if (addonInfo != null) { info = addonInfo.GetInfoInDictionary(); }
        Initializate(info);
        FetchMFPSMaps();
    }

    private void FetchMFPSMaps()
    {
        var all = bl_GameData.Instance.AllScenes;
        if (all != null && all.Count > 0)
        {
            foreach (var item in all)
            {
                if (!mapScenes.ContainsKey(item.Path))
                {
                    mapScenes.Add(item.Path, item.ShowName);
                }
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="stepID"></param>
    public override void DrawWindow(int stepID)
    {
        DrawText("This addon integration have to be run in each MFPS map scene where you want to support the game mode.\n\nFor it, simply open the scene map in the editor and then click in the <b>Integrate</b> button. <i>*repeat for each map scene*</i>");
        Space(10);
        if (DrawButton("Integrate"))
        {
            Integrate();
        }
        Space(10);
        if (mapScenes.Count > 0)
        {
            DrawText("Detected maps in this project:");
            Space(5);
            foreach (var item in mapScenes)
            {
                EditorGUILayout.BeginHorizontal();
                DrawText($"<b>{item.Value}</b>");
                GUI.enabled = EditorSceneManager.GetActiveScene().path != item.Key;
                if (GUILayout.Button("Open Scene", GUILayout.MaxWidth(100)))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        EditorSceneManager.OpenScene(item.Key);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        else
        {
            DrawText("No map scene detected in this project.");
        }
    }

    private void Integrate()
    {
        string path = "Assets/Addons/GameModes/Demolition/Content/Prefabs/Demolition.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath(path, typeof(GameObject)) as GameObject;
        if (prefab == null)
        {
            Debug.LogWarning($"<color=red><b>Demolition</b></color> prefab not found in the path: {path}");
            return;
        }

        GameObject g = PrefabUtility.InstantiatePrefab(prefab, EditorSceneManager.GetActiveScene()) as GameObject;
        GameObject gmo = GameObject.Find("GameModes");
        if (gmo != null)
        {
            g.transform.parent = gmo.transform;
            g.transform.localPosition = Vector3.zero;
        }

        g.transform.SetAsLastSibling();
        if (!bl_GameData.Instance.gameModes.Exists(x => x.gameMode == GameMode.DM))
        {
            GameModeSettings gmi = new GameModeSettings();
            gmi.gameMode = GameMode.DM;
            gmi.ModeName = "Demolition";
            gmi.isEnabled = true;
            gmi.RequiredPlayersToStart = 2;
            gmi.AutoTeamSelection = true;
            gmi.onRoundStartedSpawn = GameModeSettings.OnRoundStartedSpawn.WaitUntilRoundFinish;
            gmi.onPlayerDie = GameModeSettings.OnPlayerDie.SpawnAfterRoundFinish;
            bl_GameData.Instance.gameModes.Add(gmi);
            EditorUtility.SetDirty(bl_GameData.Instance);
            AssetDatabase.SaveAssets();
        }
        else
        {
            int id = bl_GameData.Instance.gameModes.FindIndex(x => x.gameMode == GameMode.DM);
            bl_GameData.Instance.gameModes[id].isEnabled = true;
            EditorUtility.SetDirty(bl_GameData.Instance);
            AssetDatabase.SaveAssets();
        }
        EditorUtility.SetDirty(g);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorGUIUtility.PingObject(g);
        var view = (SceneView)SceneView.sceneViews[0];
        view.ShowNotification(new GUIContent("Demolition integrate in this map!"));
        Debug.Log("<color=green><b>Demolition</b> integrate in this map!</color>");
    }

    [MenuItem("MFPS/Addons/Game Mode/Demolition/Integration")]
    private static void Open()
    {
        GetWindow<DemolitionAddonIntegration>();
    }
}