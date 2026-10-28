using MFPS.Mobile;
using System;
using UnityEngine;

public class bl_TouchHelper : MonoBehaviour
{
    [SerializeField] private GameObject PushToTalkButton;
    public bl_Joystick movementJoystick;
    [SerializeField] private bl_UIImageFillTransition reloadProgress = null;
    public bl_EventHandler.UEvent onPlayerFire;

    #region Events
    public delegate void ButtonEvent();
    public static ButtonEvent OnFireClick;
    public static ButtonEvent OnReload;
    public static ButtonEvent OnCrouch;
    public static ButtonEvent OnJump;
    public static ButtonEvent OnKit;
    public static ButtonEvent OnPause;
    public delegate void BoolEvent(bool b);
    public static BoolEvent OnTransmit;

    public static Action<FPSMobileButton> onMobileButton;
    public static Action<Vector2> OnVehicleDirection;
    #endregion

    private static bl_TouchHelper m_Instance;
    private bool _fireDown = false;

    /// <summary>
    /// Is the fire button pressed?
    /// </summary>
    public bool FireDown
    {
        get => _fireDown;
        set
        {
            if (_fireDown != value)
            {
                OnFirePressChanged(value);
            }

            _fireDown = value;
        }
    }

    /// <summary>
    /// Is the aim button pressed?
    /// </summary>
    public bool isAim
    {
        get;
        set;
    }

    /// <summary>
    /// Current vehicle direction button
    /// </summary>
    public Vector2 VehicleInput { get; set; } = new Vector2();

    #region Unity Methods
    /// <summary>
    /// 
    /// </summary>
    private void Awake()
    {
        bl_EventHandler.onLocalPlayerSpawn += OnSpawn;
        bl_EventHandler.onRoundEnd += OnRoundEnd;
        bl_EventHandler.onGamePause += OnGamePause;
        bl_EventHandler.onLocalPlayerDeath += OnLocalDeath;
        bl_EventHandler.Weapon.onLocalReload += OnLocalReload;
        bl_EventHandler.onLocalPlayerFire += OnLocalFire;

        SetMobileCanvasVisible(false);

        if (bl_GameData.isDataCached || bl_PhotonNetwork.OfflineMode)
            PushToTalkButton.SetActive(bl_GameData.CoreSettings.UseVoiceChat);
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnDestroy()
    {
        bl_EventHandler.onLocalPlayerSpawn -= OnSpawn;
        bl_EventHandler.onLocalPlayerDeath -= OnLocalDeath;
        bl_EventHandler.onRoundEnd -= OnRoundEnd;
        bl_EventHandler.onGamePause -= OnGamePause;
        bl_EventHandler.Weapon.onLocalReload -= OnLocalReload;
        bl_EventHandler.onLocalPlayerFire -= OnLocalFire;
    }
    #endregion

    /// <summary>
    /// 
    /// </summary>
    void OnSpawn()
    {
        SetMobileCanvasVisible(true);

        isAim = false;
        bl_MobileButtonLayers.Instance.SetActiveButtonGroup(0);
    }

    /// <summary>
    /// 
    /// </summary>
    void OnLocalDeath()
    {
        VehicleInput = Vector2.zero;
        FireDown = false;
        isAim = false;
        SetMobileCanvasVisible(false);
    }

    /// <summary>
    /// 
    /// </summary>
    void OnRoundEnd()
    {
        FireDown = false;
        isAim = false;
        SetMobileCanvasVisible(false);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="isPressed"></param>
    void OnFirePressChanged(bool isPressed)
    {
        if (!bl_MobileControlSettings.CanAutoAimWeaponType(GetCurrentWeaponType())) return;

#if MFPSTPV
        if (bl_CameraViewSettings.IsThirdPerson()) return;
#endif

        if (isPressed)
        {
            if (bl_MobileControlSettings.Instance.autoAimWhenFire)
            {
                isAim = true;
            }
        }
        else
        {
            if (bl_MobileControlSettings.Instance.autoAimWhenFire)
            {
                isAim = false;
            }
        }
    }

    void OnLocalReload(float duration)
    {
        if (reloadProgress != null)
        {
            reloadProgress.StartFillTransition(duration);
        }
    }

    private void OnLocalFire(int gunId)
    {
        onPlayerFire?.Invoke();
    }

    #region Button Callbacks
    /// <summary>
    /// 
    /// </summary>
    /// <param name="pause"></param>
    void OnGamePause(bool pause)
    {
        SetMobileCanvasVisible(!pause);

        VehicleInput = Vector2.zero;
        if (pause)
        {
            FireDown = false;
            isAim = false;
        }
    }

    /// <summary>
    /// Called when the fire button is clicked
    /// </summary>
    public void OnFireClicked()
    {
        if (bl_MobileControlSettings.Instance.autoAimForSniper && GetCurrentWeaponType() == GunType.Sniper)
        {
            isAim = true;
            return;
        }

        OnFireClick?.Invoke();
        OnMobileButton(FPSMobileButton.Fire);
    }

    /// <summary>
    /// Called when the fire button is click up
    /// </summary>
    public void OnFireClickUp()
    {
        if (bl_MobileControlSettings.Instance.autoAimForSniper && GetCurrentWeaponType() == GunType.Sniper)
        {
            OnFireClick?.Invoke();
            OnMobileButton(FPSMobileButton.Fire);
            isAim = false;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnReloadClicked()
    {
        OnReload?.Invoke();
        OnMobileButton(FPSMobileButton.Reload);
    }

    public void OnCrouchClicked()
    {
        OnCrouch?.Invoke();
        OnMobileButton(FPSMobileButton.Crouch);
    }

    public void OnJumpClicked()
    {
        OnJump?.Invoke();
        OnMobileButton(FPSMobileButton.Jump);
    }

    public void OnKitClicked()
    {
        OnKit?.Invoke();
        OnMobileButton(FPSMobileButton.Kit);
    }

    public void OnPauseClick()
    {
        OnPause?.Invoke();
        OnMobileButton(FPSMobileButton.Pause);
    }

    public void EnableMicro(bool yes)
    {
        OnTransmit?.Invoke(yes);
        OnMobileButton(FPSMobileButton.Voice);
    }

    public void OnPushToTalkChange(bool active)
    {
        PushToTalkButton.SetActive(active);
    }

    public void OnVehicleHorizontal(float dir)
    {
        var v = VehicleInput;
        v.x = dir;
        VehicleInput = v;
        OnVehicleDirection?.Invoke(VehicleInput);
    }

    public void OnVehicleVertical(float dir)
    {
        var v = VehicleInput;
        v.y = dir;
        VehicleInput = v;
        OnVehicleDirection?.Invoke(VehicleInput);
    }

    /// <summary>
    /// 
    /// </summary>
    public void SetAim()
    {
        isAim = !isAim;
        OnMobileButton(FPSMobileButton.Aim);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="mobileButton"></param>
    public void OnMobileButton(FPSMobileButton mobileButton)
    {
        onMobileButton?.Invoke(mobileButton);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="buttonId"></param>
    public void OnMobileButtonID(int buttonId)
    {
        OnMobileButton((FPSMobileButton)buttonId);
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChat()
    {
        bl_RoomChatBase.Instance?.OnSubmit();
        OnMobileButton(FPSMobileButton.Chat);
    }
    #endregion

    /// <summary>
    /// 
    /// </summary>
    /// <param name="visible"></param>
    public void SetMobileCanvasVisible(bool visible)
    {
        MobileCanvas.enabled = visible;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    private GunType GetCurrentWeaponType()
    {
        if (bl_MFPS.LocalPlayerReferences == null) return GunType.None;

        bl_Gun weapon = bl_MFPS.LocalPlayerReferences.gunManager.GetCurrentWeapon();
        if (weapon == null) return GunType.None;

        return weapon.OriginalWeaponType;
    }

    /// <summary>
    /// Retrieves a joystick by its name.
    /// </summary>
    /// <remarks>This method searches for the joystick in the current instance's movement joystick first, and then
    /// within all child joysticks of the mobile canvas.</remarks>
    /// <param name="name">The name of the joystick to retrieve. This value is case-sensitive.</param>
    /// <returns>The <see cref="bl_Joystick"/> instance with the specified name, or <see langword="null"/> if no joystick with the
    /// given name is found.</returns>
    public static bl_Joystick GetJoystick(string name)
    {
        if (Instance == null) return null;
        if (Instance.movementJoystick.Name == name) return Instance.movementJoystick;
        var js = Instance.MobileCanvas.GetComponentsInChildren<bl_Joystick>(true);
        for (int i = 0; i < js.Length; i++)
        {
            if (js[i].Name == name) return js[i];
        }
        return null;
    }

    /// <summary>
    /// Determines whether the fire action is currently active.
    /// </summary>
    /// <remarks>This method checks the state of the fire action based on the current instance.  If no
    /// instance is available, the method returns <see langword="false"/>.</remarks>
    /// <returns><see langword="true"/> if the fire action is active; otherwise, <see langword="false"/>.</returns>
    public static bool IsFireDown()
    {
        return Instance != null && Instance.FireDown;
    }

    private Canvas m_mobileCanvas;
    public Canvas MobileCanvas
    {
        get
        {
            if (m_mobileCanvas == null)
            {
                m_mobileCanvas = transform.GetComponentInParent<Canvas>();
            }
            return m_mobileCanvas;
        }
    }

    public static bl_TouchHelper Instance
    {
        get
        {
            if (m_Instance == null)
            {
                m_Instance = FindAnyObjectByType(typeof(bl_TouchHelper)) as bl_TouchHelper;
            }
            return m_Instance;
        }
    }
}
