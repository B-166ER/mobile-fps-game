using MFPS.Addon.ClassCustomization;
using MFPSEditor;
using System;
using UnityEngine;

public class bl_ClassManager : ScriptableObject
{

    [Header("Player Class")]
    public PlayerClass playerClass = PlayerClass.Assault;
    //When if new player and not have data saved
    //take this weapons ID for default
    [ScriptableDrawer]
    public bl_PlayerClassLoadout DefaultAssaultClass;
    [ScriptableDrawer]
    public bl_PlayerClassLoadout DefaultEngineerClass;
    [ScriptableDrawer]
    public bl_PlayerClassLoadout DefaultSupportClass;
    [ScriptableDrawer]
    public bl_PlayerClassLoadout DefaultReconClass;

    [Header("Slots Rules")]
    public ClassAllowedWeaponsType PrimaryAllowedWeapons;
    public ClassAllowedWeaponsType SecondaryAllowedWeapons;
    public ClassAllowedWeaponsType KnifeAllowedWeapons;
    public ClassAllowedWeaponsType GrenadesAllowedWeapons;

    [Header("Settings")]
    public WeaponSelectedButtonAction WeaponSelectorButtonAction = WeaponSelectedButtonAction.Equip;
    [LovattoToogle] public bool returnToLobbyAfterSave = false;
    [LovattoToogle] public bool showLockedWeapons = true;
    [Tooltip("If true, the locked weapons would be set to the end of the list in the weapon selection list.")]
    [LovattoToogle] public bool sortLockedWeapons = true;

    public bl_PlayerClassLoadout AssaultClass { get; set; }
    public bl_PlayerClassLoadout EngineerClass { get; set; }
    public bl_PlayerClassLoadout SupportClass { get; set; }
    public bl_PlayerClassLoadout ReconClass { get; set; }

    private bl_PlayerClassLoadout[] storedLoadouts;

    public enum WeaponSelectedButtonAction
    {
        Equip,
        Preview
    }

    public PlayerClass CurrentPlayerClass
    {
        get => playerClass;
        set
        {
            playerClass = value;
            playerClass.SavePlayerClass();
            PlayerPrefs.SetInt(ClassKey.ClassKit, (int)value);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void DeleteKeys()
    {
        string nick = string.IsNullOrEmpty(bl_PhotonNetwork.NickName) ? "Offline Player" : bl_PhotonNetwork.NickName;
        string key = PropertiesKeys.GetUniqueKeyForPlayer("loadouts", nick);
        PlayerPrefs.DeleteKey(key);
    }

    /// <summary>
    /// 
    /// </summary>
    public void Init()
    {
        GetID();
    }

    /// <summary>
    /// 
    /// </summary>
    void GetID()
    {
        playerClass = PlayerClass.Assault.GetSavePlayerClass();

        AssaultClass = bl_MFPSDatabase.User.GetLoadout(PlayerClass.Assault, DefaultAssaultClass);
        ReconClass = bl_MFPSDatabase.User.GetLoadout(PlayerClass.Recon, DefaultReconClass);
        SupportClass = bl_MFPSDatabase.User.GetLoadout(PlayerClass.Support, DefaultSupportClass);
        EngineerClass = bl_MFPSDatabase.User.GetLoadout(PlayerClass.Engineer, DefaultEngineerClass);

        storedLoadouts = new bl_PlayerClassLoadout[4];
        storedLoadouts[0] = AssaultClass;
        storedLoadouts[1] = ReconClass;
        storedLoadouts[2] = SupportClass;
        storedLoadouts[3] = EngineerClass;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="playerClass"></param>
    public static bl_PlayerClassLoadout GetClassLoadout(PlayerClass playerClass)
    {
        Instance.Init();
        switch (playerClass)
        {
            case PlayerClass.Assault:
                return Instance.AssaultClass;
            case PlayerClass.Engineer:
                return Instance.EngineerClass;
            case PlayerClass.Recon:
                return Instance.ReconClass;
            case PlayerClass.Support:
                return Instance.SupportClass;
        }
        return null;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="gm"></param>
    public void SetUpClasses(bl_GunManager gm)
    {
        if (AssaultClass == null) { Init(); }

        bl_PlayerClassLoadout pcl = null;
        switch (playerClass)
        {
            case PlayerClass.Assault:
                pcl = AssaultClass;
                break;
            case PlayerClass.Recon:
                pcl = ReconClass;
                break;
            case PlayerClass.Engineer:
                pcl = EngineerClass;
                break;
            case PlayerClass.Support:
                pcl = SupportClass;
                break;
        }

        if (pcl == null)
        {
            Debug.LogError($"Player Class Loadout has not been assigned for the class {playerClass}");
            return;
        }

        gm.CurrentLoadout = pcl;

        gm.AddWeaponToSlot(0, gm.GetGunOnListById(CustomWeaponSystem.CWS_Resolver.Resolve(pcl.Primary)), true); // [CWS]
        gm.AddWeaponToSlot(1, gm.GetGunOnListById(CustomWeaponSystem.CWS_Resolver.Resolve(pcl.Secondary)), true); // [CWS]
        gm.AddWeaponToSlot(2, gm.GetGunOnListById(CustomWeaponSystem.CWS_Resolver.Resolve(pcl.Letal)), true); // [CWS]
        gm.AddWeaponToSlot(3, gm.GetGunOnListById(CustomWeaponSystem.CWS_Resolver.Resolve(pcl.Perks)), true); // [CWS]
    }

    /// <summary>
    /// 
    /// </summary>
    public void SaveClass(Action callBack = null)
    {
        if (storedLoadouts == null || storedLoadouts.Length == 0)
        {
            Debug.LogWarning("Loadouts have not been loaded yet.");
            return;
        }

        bl_MFPSDatabase.User.StoreLoadouts(storedLoadouts, callBack);
        playerClass.SavePlayerClass();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="gunID"></param>
    /// <param name="playerClass"></param>
    /// <returns></returns>
    public bool IsEquiped(int gunID, PlayerClass playerClass)
    {
        return playerClass switch
        {
            PlayerClass.Assault => (AssaultClass.Primary == gunID || AssaultClass.Secondary == gunID || AssaultClass.Perks == gunID || AssaultClass.Letal == gunID),
            PlayerClass.Recon => (ReconClass.Primary == gunID || ReconClass.Secondary == gunID || ReconClass.Perks == gunID || ReconClass.Letal == gunID),
            PlayerClass.Engineer => (EngineerClass.Primary == gunID || EngineerClass.Secondary == gunID || EngineerClass.Perks == gunID || EngineerClass.Letal == gunID),
            PlayerClass.Support => (SupportClass.Primary == gunID || SupportClass.Secondary == gunID || SupportClass.Perks == gunID || SupportClass.Letal == gunID),
            _ => false,
        };
    }

    private static bl_ClassManager _instance;
    public static bl_ClassManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<bl_ClassManager>("ClassManager") as bl_ClassManager;
            }
            return _instance;
        }
    }
}