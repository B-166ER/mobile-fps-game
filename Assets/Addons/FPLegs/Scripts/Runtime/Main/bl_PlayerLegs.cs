using MFPS.Internal;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class bl_PlayerLegs : bl_MonoBehaviour
{
    #region Public properties
    /// <summary>
    /// 
    /// </summary>
    [SerializeField] private Animator m_animator = null;
    public float blendSmoothness = 5;
    public Animator Animator
    {
        get => m_animator;
        set => m_animator = value;
    }

    /// <summary>
    /// 
    /// </summary>
    public PlayerState BodyState
    {
        get;
        set;
    } = PlayerState.Idle;

    /// <summary>
    /// 
    /// </summary>
    public PlayerFPState FPState
    {
        get;
        set;
    } = PlayerFPState.Idle;

    /// <summary>
    /// Is this player touching the ground?
    /// This value should be provided by bl_PhotonNetwork.cs
    /// </summary>
    public bool IsGrounded
    {
        get;
        set;
    }

    /// <summary>
    /// The velocity of this player
    /// </summary>
    public Vector3 Velocity
    {
        get;
        set;
    } = Vector3.zero;

    /// <summary>
    /// The local velocity of this player
    /// </summary>
    public Vector3 LocalVelocity
    {
        get;
        set;
    } = Vector3.zero;
    public float VelocityMagnitude
    {
        get;
        set;
    }

    public bl_NetworkGun CurrentGun
    {
        get;
        private set;
    }
    #endregion

    #region Private members
    private PlayerState lastBodyState = PlayerState.Idle;
    private float deltaTime = 0.02f;
    private Transform m_Transform;
    private float vertical, horizontal;
    private Transform PlayerRoot;
    private float lastYRotation;
    private float movementSpeed;
    private float pendingIdleTurnYaw;
    private float lastIdleTurnMotionTime;
    private bool idleTurnMotionDetected;
    private bool idleTurnTriggeredInBurst;
    private float nextTurnAllowedTime;
    private float timeSinceLastMove = 0;
    private bool hasTurnLeftTrigger;
    private bool hasTurnRightTrigger;
    private bool shadowHasTurnLeftTrigger;
    private bool shadowHasTurnRightTrigger;
    private Animator shadowAnimator;
    private Transform shadowWeaponHolder;
    private bl_RemoteWeapons remoteWeapons;
    private List<bl_NetworkGun> shadowWeapons;

    private const float IdleTurnStepAngle = 45f;
    private const float IdleTurnSpeedThreshold = 0.1f;
    private const float IdleTurnStartDelay = 0.12f;
    private const float IdleTurnCooldown = 0.6f;
    private const float IdleTurnMotionYawThreshold = 0.35f;
    private const float IdleTurnBurstResetTime = 0.08f;

    private const int HashReloadSpeed = 2036790888;

    private int hashBodyState;
    private int hashVertical;
    private int hashHorizontal;
    private int hashSpeed;
    private int hashIsGround;
    private int hashUpperState;
    private int hashMove;
    private int hashGunType;
    private int hashDoubleJump;
    private int hashTurnLeft;
    private int hashTurnRight;

    private static readonly int HashSlideState = Animator.StringToHash("Slide");
    private static readonly int HashEmptyUpperState = Animator.StringToHash("EmptyUpper");
    private static readonly int HashGlidingState = Animator.StringToHash("gliding-1");
    private static readonly int HashFireKnife = Animator.StringToHash("FireKnife");
    private static readonly int HashRifleFire = Animator.StringToHash("RifleFire");
    private static readonly int HashPistolFire = Animator.StringToHash("PistolFire");
    private static readonly int HashLauncherFire = Animator.StringToHash("LauncherFire");
    #endregion

    /// <summary>
    /// 
    /// </summary>
    protected override void Awake()
    {
        if (!PlayerReferences.photonView.IsMine)
        {
            gameObject.SetActive(false);
            return;
        }

        base.Awake();

        m_Transform = transform;
        PlayerRoot = PlayerReferences.transform;
        lastYRotation = PlayerRoot != null ? PlayerRoot.localEulerAngles.y : 0;

        CacheAnimatorHashes();

        CacheTurnTriggerAvailability(Animator, ref hasTurnLeftTrigger, ref hasTurnRightTrigger);
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        bl_EventHandler.onChangeWeapon += OnChangeWeapon;
        bl_EventHandler.onLocalPlayerFire += OnLocalFire;
        bl_AnimatorReloadEvent.OnTPReload += OnTPReload;
        PlayerReferences.playerAnimations.OnCustomCommand += OnAnimationCustomCommand;
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnDisable()
    {
        base.OnDisable();
        bl_EventHandler.onChangeWeapon -= OnChangeWeapon;
        bl_EventHandler.onLocalPlayerFire -= OnLocalFire;
        bl_AnimatorReloadEvent.OnTPReload -= OnTPReload;
        PlayerReferences.playerAnimations.OnCustomCommand -= OnAnimationCustomCommand;
    }

    /// <summary>
    /// 
    /// </summary>
    private void Start()
    {
        if (!PlayerReferences.photonView.IsMine)
        {
            return;
        }

        if (bl_FPLegsSettings.Instance.drawFPShadow)
        {
            SetupShadow();
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="active"></param>
    /// <param name="localVerification"></param>
    public void SetActive(bool active, bool localVerification = true)
    {
        if (localVerification && !PlayerReferences.photonView.IsMine)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(active);
    }

    /// <summary>
    /// 
    /// </summary>
    void CacheAnimatorHashes()
    {
        hashBodyState = Animator.StringToHash("BodyState");
        hashVertical = Animator.StringToHash("Vertical");
        hashHorizontal = Animator.StringToHash("Horizontal");
        hashSpeed = Animator.StringToHash("Speed");
        hashIsGround = Animator.StringToHash("isGround");
        hashUpperState = Animator.StringToHash("UpperState");
        hashMove = Animator.StringToHash("Move");
        hashGunType = Animator.StringToHash("GunType");
        hashDoubleJump = Animator.StringToHash("Double Jump");
        hashTurnLeft = Animator.StringToHash("TurnLeft");
        hashTurnRight = Animator.StringToHash("TurnRight");
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        if (m_animator == null) return;

        deltaTime = Time.deltaTime;
        ControllerInfo();
        Animate();
        UpperControll();
    }

    /// <summary>
    /// 
    /// </summary>
    void ControllerInfo()
    {
        var references = PlayerReferences;
        var fpController = references.firstPersonController;
        float nowTime = Time.time;

        BodyState = fpController.State;
        IsGrounded = fpController.isGrounded;
        Velocity = fpController.Velocity;

        var currentWeapon = references.gunManager.GetCurrentWeapon();
        if (currentWeapon != null)
        {
            FPState = currentWeapon.FPState;
        }

        if (PlayerRoot == null)
        {
            PlayerRoot = references.transform;
            lastYRotation = PlayerRoot.localEulerAngles.y;
        }

        LocalVelocity = PlayerRoot.InverseTransformDirection(Velocity);

        float lerp = deltaTime * blendSmoothness;
        vertical = Mathf.MoveTowards(vertical, LocalVelocity.z, lerp);
        horizontal = Mathf.MoveTowards(horizontal, LocalVelocity.x, lerp);
        VelocityMagnitude = Velocity.magnitude;
        movementSpeed = Mathf.MoveTowards(movementSpeed, VelocityMagnitude, lerp);

        if (VelocityMagnitude > 0.1f)
        {
            timeSinceLastMove = nowTime;
        }

        float currentYaw = PlayerRoot.localEulerAngles.y;
        float deltaYaw = Mathf.DeltaAngle(lastYRotation, currentYaw);
        lastYRotation = currentYaw;
        UpdateIdleTurnInPlace(deltaYaw, nowTime);
    }

    /// <summary>
    /// 
    /// </summary>
    void Animate()
    {
        Animator animator = Animator;
        if (animator == null)
            return;

        CheckPlayerStates();

        ApplyLocomotionParams(animator);

        if (shadowAnimator != null)
        {
            ApplyLocomotionParams(shadowAnimator);
        }
    }

    private void ApplyLocomotionParams(Animator targetAnimator)
    {
        targetAnimator.SetInteger(hashBodyState, (int)BodyState);
        targetAnimator.SetFloat(hashVertical, vertical);
        targetAnimator.SetFloat(hashHorizontal, horizontal);
        targetAnimator.SetFloat(hashSpeed, movementSpeed);
        targetAnimator.SetBool(hashIsGround, IsGrounded);
    }

    /// <summary>
    /// Lightweight turn-in-place trigger system for first-person legs.
    /// </summary>
    /// <param name="deltaYaw">Signed yaw change from previous frame in degrees.</param>
    /// <param name="nowTime">Cached Time.time value for this frame.</param>
    private void UpdateIdleTurnInPlace(float deltaYaw, float nowTime)
    {
        bool isIdle = BodyState == PlayerState.Idle && IsGrounded && movementSpeed <= IdleTurnSpeedThreshold;
        bool stabilizedAfterMove = (nowTime - timeSinceLastMove) >= IdleTurnStartDelay;

        if (!isIdle || !stabilizedAfterMove)
        {
            ResetIdleTurnDetectionState();
            return;
        }

        float absDeltaYaw = Mathf.Abs(deltaYaw);
        if (absDeltaYaw < IdleTurnMotionYawThreshold)
        {
            if (idleTurnMotionDetected && (nowTime - lastIdleTurnMotionTime) >= IdleTurnBurstResetTime)
            {
                // Motion burst ended: re-arm a new turn burst.
                ResetIdleTurnDetectionState();
            }
            return;
        }

        idleTurnMotionDetected = true;
        lastIdleTurnMotionTime = nowTime;
        pendingIdleTurnYaw = Mathf.Clamp(pendingIdleTurnYaw + deltaYaw, -180f, 180f);

        if (idleTurnTriggeredInBurst || nowTime < nextTurnAllowedTime)
        {
            return;
        }

        if (Mathf.Abs(pendingIdleTurnYaw) < IdleTurnStepAngle) return;

        bool turnRight = pendingIdleTurnYaw > 0;
        TriggerIdleTurn(turnRight);
        idleTurnTriggeredInBurst = true;
        pendingIdleTurnYaw = 0;
        nextTurnAllowedTime = nowTime + IdleTurnCooldown;
    }

    private void ResetIdleTurnDetectionState()
    {
        pendingIdleTurnYaw = 0;
        idleTurnMotionDetected = false;
        idleTurnTriggeredInBurst = false;
    }

    /// <summary>
    /// Triggers turn animation in main and shadow animators when available.
    /// </summary>
    /// <param name="turnRight">True to trigger right turn, false for left turn.</param>
    private void TriggerIdleTurn(bool turnRight)
    {
        if (Animator != null)
        {
            if (turnRight)
            {
                Animator.ResetTrigger(hashTurnLeft);
                if (hasTurnRightTrigger)
                {
                    Animator.SetTrigger(hashTurnRight);
                }
            }
            else
            {
                Animator.ResetTrigger(hashTurnRight);
                if (hasTurnLeftTrigger)
                {
                    Animator.SetTrigger(hashTurnLeft);
                }
            }
        }

        if (shadowAnimator != null)
        {
            if (turnRight)
            {
                shadowAnimator.ResetTrigger(hashTurnLeft);
                if (shadowHasTurnRightTrigger)
                {
                    shadowAnimator.SetTrigger(hashTurnRight);
                }
            }
            else
            {
                shadowAnimator.ResetTrigger(hashTurnRight);
                if (shadowHasTurnLeftTrigger)
                {
                    shadowAnimator.SetTrigger(hashTurnLeft);
                }
            }
        }
    }

    private void CacheTurnTriggerAvailability(Animator targetAnimator, ref bool hasLeft, ref bool hasRight)
    {
        hasLeft = false;
        hasRight = false;

        if (targetAnimator == null)
        {
            return;
        }

        var parameters = targetAnimator.parameters;
        int leftHash = hashTurnLeft;
        int rightHash = hashTurnRight;

        for (int i = 0; i < parameters.Length; i++)
        {
            var p = parameters[i];
            if (p.type != AnimatorControllerParameterType.Trigger)
            {
                continue;
            }

            if (p.nameHash == leftHash) hasLeft = true;
            else if (p.nameHash == rightHash) hasRight = true;

            if (hasLeft && hasRight)
            {
                return;
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    void CheckPlayerStates()
    {
        if (BodyState != lastBodyState)
        {
            if (lastBodyState == PlayerState.Sliding && BodyState != PlayerState.Sliding)
            {
                Animator.CrossFade(hashMove, 0.2f, 0);
                if (shadowAnimator != null)
                {
                    shadowAnimator.CrossFade(hashMove, 0.2f, 0);
                }
            }
            if (BodyState == PlayerState.Sliding)
            {
                Animator.Play(HashSlideState, 0, 0);
                if (shadowAnimator != null)
                {
                    shadowAnimator.Play(HashSlideState, 0, 0);
                }
            }
            else if (OnEnterPlayerState(PlayerState.Dropping))
            {
                Animator.Play(HashEmptyUpperState, 1, 0);
                if (shadowAnimator != null)
                {
                    shadowAnimator.Play(HashEmptyUpperState, 1, 0);
                }
            }
            else if (OnEnterPlayerState(PlayerState.Gliding))
            {
                Animator.Play(HashEmptyUpperState, 1, 0);
                Animator.CrossFade(HashGlidingState, 0.33f, 0);
                if (shadowAnimator != null)
                {
                    shadowAnimator.Play(HashEmptyUpperState, 1, 0);
                    shadowAnimator.CrossFade(HashGlidingState, 0.33f, 0);
                }
            }

            if (OnExitPlayerState(PlayerState.Dropping))
            {
                m_Transform.localRotation = Quaternion.identity;
            }

            lastBodyState = BodyState;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="command"></param>
    /// <param name="arg"></param>
    void OnAnimationCustomCommand(PlayerAnimationCommands command, string arg)
    {
        switch (command)
        {
            case PlayerAnimationCommands.PlayDoubleJump:
                Animator.CrossFade(hashDoubleJump, 0.14f, 0);
                if (shadowAnimator != null)
                {
                    shadowAnimator.CrossFade(hashDoubleJump, 0.14f, 0);
                }
                break;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public bool OnEnterPlayerState(PlayerState playerState)
    {
        if (BodyState == playerState && lastBodyState != playerState)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    public bool OnExitPlayerState(PlayerState playerState)
    {
        if (lastBodyState == playerState && BodyState != playerState)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    void OnTPReload(bool enter, Animator theAnimator, AnimatorStateInfo stateInfo)
    {
        if (shadowAnimator == null) return;
        var currentWeapon = PlayerReferences.gunManager.CurrentGun;
        if (theAnimator != shadowAnimator || currentWeapon == null) return;

        float duration = currentWeapon.GetReloadTime();
        float reloadSpeed = enter ? (stateInfo.length / duration) : 1;
        shadowAnimator.SetFloat(HashReloadSpeed, reloadSpeed);
    }

    /// <summary>
    /// 
    /// </summary>
    void UpperControll()
    {
        int _fpState = (int)FPState;
        if (_fpState == 9) { _fpState = 1; }
        if (shadowAnimator != null) shadowAnimator.SetInteger(hashUpperState, _fpState);
    }

    // [custom] cache of double-sided copies used only by the shadow body
    private static readonly Dictionary<Material, Material> doubleSidedShadowMats = new Dictionary<Material, Material>();
    private static Material GetDoubleSidedShadowMaterial(Material source)
    {
        if (source == null) return null;
        if (doubleSidedShadowMats.TryGetValue(source, out var cached) && cached != null) return cached;
        var copy = new Material(source) { name = source.name + " (ShadowBothSides)" };
        if (copy.HasProperty("_Cull")) copy.SetFloat("_Cull", (float)CullMode.Off);
        doubleSidedShadowMats[source] = copy;
        return copy;
    }

    /// <summary>
    /// 
    /// </summary>
    private void SetupShadow()
    {
        if (Animator == null) return;

        var shadowPlayer = Instantiate(Animator.gameObject).transform;
        shadowPlayer.name = shadowPlayer.name.Replace("(Clone)", "Shadow");
        shadowPlayer.SetParent(Animator.transform.parent);
        // copy the position and rotation
        shadowPlayer.localPosition = Animator.transform.localPosition;
        shadowPlayer.localRotation = Animator.transform.localRotation;

        shadowAnimator = shadowPlayer.GetComponent<Animator>();
        CacheTurnTriggerAvailability(shadowAnimator, ref shadowHasTurnLeftTrigger, ref shadowHasTurnRightTrigger);
        // get the spine bone from the shadow animator
        var spine = shadowAnimator.GetBoneTransform(HumanBodyBones.Spine);
        // get the child from that bone
        var upperBone = spine.GetChild(0);
        // check if the child name is UpperBone
        if (upperBone.name == "UpperBones")
        {
            // revert the scale from that transform to the original
            upperBone.localScale = Vector3.one;
            // set all the child transform from that transform to the parent transform
            foreach (Transform child in upperBone)
            {
                child.SetParent(upperBone.parent);
            }
            Destroy(upperBone.gameObject);
            // Not sure why but this fixes the GetBoneTransform() returning null
            shadowPlayer.gameObject.SetActive(false);
            shadowPlayer.gameObject.SetActive(true);
        }

        var renderers = shadowPlayer.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
        {
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            // [custom] double-sided shadow materials so open/cut mesh pieces don't leave holes in the shadow
            var mats = renderer.sharedMaterials;
            for (int m = 0; m < mats.Length; m++) mats[m] = GetDoubleSidedShadowMaterial(mats[m]);
            renderer.sharedMaterials = mats;
        }
        shadowAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var shadowIK = shadowAnimator.gameObject.AddComponent<bl_PlayerShadowIK>();
        shadowIK.playerLegs = this;

        remoteWeapons = shadowAnimator.transform.GetComponentInChildren<bl_RemoteWeapons>(true);
        if (remoteWeapons != null)
        {
            ChangeWeaponNew(PlayerReferences.gunManager.GetCurrentGunID);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="gunID"></param>
    void OnChangeWeapon(int gunID)
    {
        if (shadowAnimator == null) return;

        if (remoteWeapons == null)
        {
            remoteWeapons = shadowAnimator.transform.GetComponentInChildren<bl_RemoteWeapons>(true);
            if (remoteWeapons != null)
            {
                ChangeWeaponNew(gunID);
                return;
            }
        }
        else
        {
            ChangeWeaponNew(gunID);
            return;
        }

        // Compatibility with old versions

        if (shadowWeaponHolder == null)
        {
            var tpRoot = shadowAnimator.transform.GetComponentInChildren<bl_NetworkGun>(true);
            if (tpRoot == null)
            {
                // copy the network guns parent transform
                var rightHand = shadowAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                if (bl_MFPS.LocalPlayerReferences.RemoteWeapons == null) return;

                var source = bl_MFPS.LocalPlayerReferences.RemoteWeapons.transform;
                var copy = Instantiate(source.gameObject);
                shadowWeaponHolder = copy.transform;
                shadowWeaponHolder.transform.parent = rightHand;
                shadowWeaponHolder.transform.localPosition = source.localPosition;
                shadowWeaponHolder.transform.localRotation = source.localRotation;
            }
            else
            {
                shadowWeaponHolder = tpRoot.transform.parent;
            }

            // fetch all the network weapons child of the copy transform
            var allGuns = shadowWeaponHolder.GetComponentsInChildren<bl_NetworkGun>(true);
            if (shadowWeapons == null)
            {
                shadowWeapons = new List<bl_NetworkGun>(allGuns.Length);
            }
            else
            {
                shadowWeapons.Clear();
            }

            for (int i = 0; i < allGuns.Length; i++)
            {
                shadowWeapons.Add(allGuns[i]);
            }
        }

        if (shadowWeapons == null || shadowWeapons.Count == 0) return;

        foreach (var item in shadowWeapons)
        {
            item.AutoSetup = false;
            item.gameObject.SetActive(false);
        }

        // find the network gun by the GunID
        bl_NetworkGun tpWeapon = null;
        for (int i = 0; i < shadowWeapons.Count; i++)
        {
            var weapon = shadowWeapons[i];
            if (weapon.GetWeaponID == gunID)
            {
                tpWeapon = weapon;
                break;
            }
        }
        CurrentGun = tpWeapon;

        if (tpWeapon == null) return;

        tpWeapon.gameObject.SetActive(true);
        shadowAnimator.SetInteger(hashGunType, (int)tpWeapon.Info.Type);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="gunID"></param>
    void ChangeWeaponNew(int gunID)
    {
        if (remoteWeapons == null) return;

        var tpWeapon = remoteWeapons.GetWeapon(gunID, shadowAnimator.avatar);
        remoteWeapons.ActiveOnlyThisInChild(tpWeapon);

        if (tpWeapon == null) return;

        CurrentGun = tpWeapon;
        CurrentGun.AutoSetup = false;
        shadowAnimator.SetInteger(hashGunType, (int)tpWeapon.Info.Type);

        var renderers = tpWeapon.transform.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
        {
            if (renderer is LineRenderer)
            {
                renderer.gameObject.SetActive(false);
                continue;
            }
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnLocalFire(int gunID)
    {
        if (shadowAnimator == null || CurrentGun == null) return;

        var gunType = CurrentGun.Info.Type;
        switch (gunType)
        {
            case GunType.Melee:
                shadowAnimator.Play(HashFireKnife, 1, 0);
                break;
            case GunType.Machinegun:
                shadowAnimator.Play(HashRifleFire, 1, 0);
                break;
            case GunType.Pistol:
                shadowAnimator.Play(HashPistolFire, 1, 0);
                break;
            case GunType.Launcher:
                shadowAnimator.Play(HashLauncherFire, 1, 0);
                break;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [ContextMenu("Setup Legs")]
    public void SetupLegs()
    {
        if (Animator == null)
        {
            Debug.LogWarning("The animator for the player legs has not been assigned and can't be found.");
            return;
        }

        var chest = Animator.GetBoneTransform(HumanBodyBones.Spine);
        if (chest == null)
        {
            Debug.LogWarning("The upper chest bone has not been assigned and can't be found.");
            return;
        }

        // check if the chest object have a child with the name "UpperBones"
        var upperBone = chest.Find("UpperBones");
        if (upperBone == null)
        {
            upperBone = new GameObject("UpperBones").transform;
            upperBone.SetParent(chest);
            upperBone.localPosition = Vector3.zero;
            upperBone.localRotation = Quaternion.identity;
            upperBone.localScale = Vector3.one;

            // put all the childs of the chest object into the UpperBones object
            foreach (Transform child in chest)
            {
                if (child.name != "UpperBones")
                {
                    child.SetParent(upperBone);
                }
            }

            upperBone.localScale = Vector3.zero;
        }

        var modelTransform = Animator.transform;
        // position the model transform 0.3 meters behind the current position
        modelTransform.position = modelTransform.position - (modelTransform.forward * 0.3f);
        modelTransform.transform.localEulerAngles -= new Vector3(4, 0, 0);

        // Optimization 
        // get all the Renderer components of the legs object and set the cast shadows to false
        var renderers = transform.GetComponentsInChildren<Renderer>();
        foreach (var renderer in renderers)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        Animator.cullingMode = AnimatorCullingMode.CullCompletely;

        // Remove all the CharacterJoint components ins the child of this transform
        var joins = transform.GetComponentsInChildren<CharacterJoint>();
        foreach (var join in joins)
        {
            DestroyImmediate(join);
        }

        // Remove all the Rigidbodies components in the child of this transform
        var components = transform.GetComponentsInChildren<Rigidbody>();
        foreach (var component in components)
        {
            DestroyImmediate(component);
        }

        // Remove all the Collider components in the child of this transform
        var colliders = transform.GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
        {
            DestroyImmediate(col);
        }

        // remove any component in the child's of this transform
        var components2 = transform.GetComponentsInChildren<MonoBehaviour>();
        foreach (var component in components2)
        {
            if (component == this) continue;
            if (component is bl_NetworkGun || component is bl_RemoteWeapons) continue;

            DestroyImmediate(component);
        }
    }

    private bl_PlayerReferences _playerReferences = null;
    private bl_PlayerReferences PlayerReferences
    {
        get
        {
            if (_playerReferences == null) _playerReferences = transform.GetComponentInParent<bl_PlayerReferences>();
            return _playerReferences;
        }
    }
}