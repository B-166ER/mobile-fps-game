using UnityEngine;
#if ACTK_IS_HERE
using CodeStage.AntiCheat.ObscuredTypes;
#endif

public class bl_PlayerItemDrop : bl_MonoBehaviour
{
    public event System.Action<int> RemainingKitsChanged;

    /// <summary>
    /// When True, Block the throw of kits
    /// </summary>
    public bool BlockThrow { get; set; } = false;

    private int dropItemID = -1;
#if !ACTK_IS_HERE
    private int remaingKits;
#else
    private ObscuredInt remaingKits;
#endif

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        if (bl_GameData.isChatting || BlockThrow) return;

        if (bl_GameInput.ThrowKit())
        {
            DispatchThrow();
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void DispatchThrow()
    {
        if (bl_DropDispacher.Instance == null) return;

        EnsureDropItemInitialized();
        if (dropItemID == -1 || remaingKits <= 0) return;

        bl_DropDispacher.Instance.ThrowIndicator(PlayerReferences, dropItemID);
        remaingKits--;
        RemainingKitsChanged?.Invoke(remaingKits);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="amount"></param>
    public void AddKits(int amount)
    {
        EnsureDropItemInitialized();
        remaingKits += amount;
        RemainingKitsChanged?.Invoke(remaingKits);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="itemId"></param>
    public void SetDropItemID(int itemId)
    {
        dropItemID = itemId;
    }

    private void EnsureDropItemInitialized()
    {
        if (dropItemID != -1 || bl_DropDispacher.Instance == null) return;

        int configuredItemId = PlayerReferences.gunManager.CurrentLoadout.DropKit;
        var dropItemData = bl_DropDispacher.Instance.GetItemContainer().GetItem(configuredItemId);
        if (dropItemData == null)
        {
            Debug.LogWarning($"The drop item with index {configuredItemId} couldn't be found.");
            return;
        }

        dropItemID = configuredItemId;
        remaingKits = dropItemData.Count;
        RemainingKitsChanged?.Invoke(remaingKits);
    }

    public int RemainingKits
    {
        get
        {
            EnsureDropItemInitialized();
            return remaingKits;
        }
    }

#if MFPSM
    protected override void OnEnable()
    {
        base.OnEnable();
        bl_TouchHelper.OnKit += OnMobileClick;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        bl_TouchHelper.OnKit -= OnMobileClick;
    }

    /// <summary>
    /// 
    /// </summary>
    void OnMobileClick()
    {
        DispatchThrow();
    }
#endif

    private bl_PlayerReferences _playerReferences;
    public bl_PlayerReferences PlayerReferences
    {
        get
        {
            if (_playerReferences == null) _playerReferences = transform.GetComponent<bl_PlayerReferences>();
            return _playerReferences;
        }
    }
}
