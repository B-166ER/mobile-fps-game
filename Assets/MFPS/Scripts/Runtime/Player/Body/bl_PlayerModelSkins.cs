using System.Collections.Generic;
using UnityEngine;

public class bl_PlayerModelSkins : MonoBehaviour
{
    [SerializeField] private bl_PlayerReferences playerReferences;
    public int defaultSkin = 0;
    [LovattoToogle] public bool autoFetch = true;
    public List<PlayerModelSkinSetup> skins;

    /// <summary>
    /// 
    /// </summary>
    private void Awake()
    {
        if (autoFetch) FetchSyncSkin(true);
    }

    /// <summary>
    /// 
    /// </summary>
    public void FetchSyncSkin(bool isAutoCall = false)
    {
        if (transform.parent == null) { return; }
        if (playerReferences == null)
        {
            if (!isAutoCall) SetDefaultSkin();
            return;
        }

        if (playerReferences.photonView.InstantiationData == null || playerReferences.photonView.InstantiationData.Length < 2)
        {
            SetDefaultSkin();
            Debug.LogWarning("This player prefab does not have skin data, please check the player prefab setup.");
            return;
        }

        int skinID = (int)playerReferences.photonView.InstantiationData[1];
        SetActiveSkin(skinID);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="skinID"></param>
    public void SetActiveSkin(int skinID)
    {
        if (skinID < 0 || skinID >= skins.Count)
        {
            Debug.LogWarning($"Skin ID is out of range, the skin ID: {skinID} is either not setup yet in this player prefab or is out of range.");
            return;
        }

        for (int i = 0; i < skins.Count; i++)
        {
            skins[i].SetActive(false);
        }

        skins[skinID].SetActive(true);
    }

    [ContextMenu("Set Default Skin")]
    public void SetDefaultSkin()
    {
        SetActiveSkin(defaultSkin);
    }

    [ContextMenu("Fetch Current Skin")]
    public void FetchSyncSkinContextMenu()
    {
        // create an skin setup based on the active renderers inside this transform and their current materials
        // this can be used to quickly generate a new skin setup from the current state of the player model

        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("No renderers found in the player model.");
            return;
        }

        if (skins == null)
        {
            skins = new List<PlayerModelSkinSetup>();
        }

        var newSkinSetup = new PlayerModelSkinSetup
        {
            skinObjects = new List<PlayerModelSkinSetup.SkinData>(renderers.Length)
        };

        for (int i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer == null) continue;

            newSkinSetup.skinObjects.Add(new PlayerModelSkinSetup.SkinData
            {
                renderer = renderer,
                skinMaterials = renderer.sharedMaterials
            });
        }

        if (newSkinSetup.skinObjects.Count == 0)
        {
            Debug.LogWarning("No valid renderers were found to create a skin setup.");
            return;
        }

        skins.Add(newSkinSetup);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif

        Debug.Log($"Skin setup fetched and added. Total skins: {skins.Count}", this);
    }
}
