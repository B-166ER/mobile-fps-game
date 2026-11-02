using MFPS.Addon.PlayerSelector;
using MFPSEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class PlayerSelectorInitializer : MonoBehaviour
{
    private const string DEFINE_KEY = "PSELECTOR";

#if !PSELECTOR
    [MenuItem("MFPS/Addons/PlayerSelector/Enable")]
    private static void Enable()
    {
        EditorUtils.SetEnabled(DEFINE_KEY, true);
    }
#endif

#if PSELECTOR
    [MenuItem("MFPS/Addons/PlayerSelector/Disable")]
    private static void Disable()
    {
        EditorUtils.SetEnabled(DEFINE_KEY, false);
    }
#endif


    [MenuItem("MFPS/Addons/PlayerSelector/InMatch Integrate")]
    private static void Instegrate()
    {
        bl_PlayerSelectorData.Instance.PlayerSelectorMode = bl_PlayerSelectorData.PSType.InMatch;
        EditorUtility.SetDirty(bl_PlayerSelectorData.Instance);
        Debug.Log("<color=green>Player Selector</color> integrated InMatch mode!");
    }

    [MenuItem("MFPS/Addons/PlayerSelector/InLobby Integrate")]
    private static void InstegrateInLobby()
    {
        var lobbyUI = bl_LobbyUI.Instance;
        if (lobbyUI == null)
        {
            Debug.LogWarning("This integration have to be done with the MainMenu scene open.");
            return;
        }

        var script = lobbyUI.GetComponentInChildren<bl_PlayerSelectorLobby>(true);
        if (script != null)
        {
            Debug.Log("Player Selector is already integrated.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath("Assets/Addons/PlayerSelector/Content/Prefabs/UI/OperatorsUI.prefab", typeof(GameObject)) as GameObject;
        if (prefab != null)
        {
            GameObject g = PrefabUtility.InstantiatePrefab(prefab, UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()) as GameObject;
            g.transform.SetParent(lobbyUI.AddonsButtons[11].transform, false);
            EditorUtility.SetDirty(g);
            bl_PlayerSelectorData.Instance.PlayerSelectorMode = bl_PlayerSelectorData.PSType.InLobby;
            EditorUtility.SetDirty(bl_PlayerSelectorData.Instance);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=green>Player Selector</color> integrated!");
        }
        else
        {
            Debug.Log("Can't found prefab!");
        }
    }

    [MenuItem("MFPS/Addons/PlayerSelector/InLobby Integrate", true)]
    private static bool IntegrateValidateInLobby()
    {
        bl_Lobby l = FindAnyObjectByType<bl_Lobby>();
        return (l != null);
    }
}