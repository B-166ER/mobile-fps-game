using MFPS.Audio;
using MFPS.PlayerController;
using MFPSEditor;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(CharacterController))]
public class bl_FirstPersonController : bl_FirstPersonControllerBase
{
    #region Public members
    [Header("Settings")]
    public float WalkSpeed = 4.5f;
    public float runSpeed = 8;
    [Tooltip("Time it takes to reach full run speed after starting to sprint (tactical-sprint style ramp-up).")]
    public float sprintRampUpTime = 0.35f;
    public float stealthSpeed = 1;
    [FormerlySerializedAs("m_CrouchSpeed")]
    public float crouchSpeed = 2;
    public float slideSpeed = 10;
    [FormerlySerializedAs("m_ClimbSpeed")]
    public float climbSpeed = 1f;
    [FormerlySerializedAs("m_JumpSpeed")]
    public float jumpSpeed;
    public float doubleJumpSpeed = 8;
    public float doubleJumpBoost = 6;
    public bool canDoubleJump = true;
    public bool doubleJumpResetFall = true;
    public float acceleration = 9;
    [Tooltip("Braking rate applied when releasing input or reversing direction on the ground. Higher values stop faster.")]
    public float groundDeceleration = 14;
    [Tooltip("How fast the desired speed blends between states, e.g. entering/exiting ADS or sprint.")]
    public float speedBlendRate = 8;
    public float maxSlopeAngle = 75;

    public float crouchTransitionSpeed = 0.25f;
    public float crouchHeight = 1.4f;

    public bool canSlide = true;
    [Range(0.2f, 1.5f)] public float slideTime = 0.75f;
    [Range(1, 12)] public float slideFriction = 10;
    [Range(0.1f, 2.5f)] public float slideCoolDown = 1.2f;
    [Range(5, 90)] public float slideSlopeLimit = 35;
    public float slideCameraTiltAngle = -22;
    [Tooltip("Multiplies the player's velocity at slide start; higher values carry more of your running speed into the slide.")]
    [Range(0.8f, 2f)] public float slideBoostMultiplier = 1.15f;
    [Tooltip("How much lateral steering input is allowed while sliding.")]
    [Range(0, 1)] public float slideSteerControl = 0.25f;

    [Range(0, 2)] public float JumpMinRate = 0.82f;
    public float jumpMomentumBooster = 2;
    [Tooltip("Allow jump briefly after leaving ground.")]
    public float coyoteTime = 0.12f;
    [Tooltip("Queue jump shortly before landing.")]
    public float jumpBuffer = 0.12f;
    public float momentunDecaySpeed = 5;
    [Range(0, 2)] public float AirControlMultiplier = 0.8f;
    public float m_StickToGroundForce;
    public float m_GravityMultiplier;

    // Stamina settings
    public bool useStamina = true;
    public float maxStamina = 100f;
    public float staminaRegenRate = 10f;
    public float staminaDrainRate = 10f;
    public float staminaJumpDrain = 10f;
    public float staminaSlideDrain = 5f;

    [LovattoToogle] public bool RunFovEffect = true;
    public float runFOVAmount = 8;
    public bool canStealthMode = true;
    [Header("Falling")]
    [LovattoToogle] public bool FallDamage = true;
    [Range(0.1f, 5f)]
    public float SafeFallDistance = 3;
    [Range(3, 25)]
    public float DeathFallDistance = 15;
    [Tooltip("Time window to prevent false falling detection on stairs/slopes.")]
    [Range(0.05f, 0.5f)]
    public float stairDetectionGracePeriod = 0.15f;
    public float minFallDistanceForLanding = 0.001f;
    [Tooltip("Downward camera dip applied on landing, scaled by fall distance (CoD-style landing impact).")]
    [Range(0, 0.5f)] public float landingCameraDipAmount = 0.15f;
    [Tooltip("Maximum weapon weight value used as reference for speed calculation.")]
    public PlayerRunToAimBehave runToAimBehave = PlayerRunToAimBehave.StopRunning;

    [Header("Dropping")]
    public float dropControlSpeed = 25;
    public Vector2 dropTiltSpeedRange = new(20, 60);
    [Header("Mouse Look"), FormerlySerializedAs("m_MouseLook")]
    public MouseLook mouseLook;
    [FormerlySerializedAs("HeatRoot")]
    public Transform headRoot;
    public Transform CameraRoot;
    [Header("HeadBob")]
    [Range(0, 1.2f)] public float headBobMagnitude = 0.9f;
    public float headVerticalBobMagnitude = 0.4f;
    [Header("FootSteps")]
    public bl_Footstep footstep;
    [ScriptableDrawer] public bl_AudioBank playerAudioBank;
    #endregion

    #region Public properties
    public CollisionFlags CollisionFlags { get; set; }
    public override Vector3 Velocity { get; set; }
    public override float VelocityMagnitude { get; set; }
    public override bool IsControlable { get; set; } = true;
    #endregion

    #region Private members
    private Vector2 m_Input = new();
    private Vector3 targetDirection, moveDirection = Vector3.zero;
    private bool m_PreviouslyGrounded = true;
    private bool m_Jumping = false;
    private bool Crounching = false;
    private AudioSource m_AudioSource;
    private bool Finish = false;
    private Vector3 defaultCameraRPosition;
    private bool isAiming = false;
    private float PostGroundVerticalPos = 0;
    private bool isFalling = false;
    private int JumpDirection = 0;
    private float coyoteUntil, jumpQueuedUntil;
    private bool groundedThisFrame;
    private float HigherPointOnJump;
    private CharacterController m_CharacterController;
    private float lastJumpTime = 0;
    private float WeaponWeight = 1;
    private bool hasTouchGround = false;
    private bool nextLandInmune = false;
    private Transform m_Transform;
    private readonly RaycastHit[] SurfaceRay = new RaycastHit[1];
    private Vector3 desiredMove, momentum = Vector3.zero;
    private float VerticalInput, HorizontalInput;
    private bool lastCrouchState = false;
    private float fallingTime = 0;
    private bool haslanding = false;
    private readonly Vector3 feetPositionOffset = new(0, 0.8f, 0);
    private float slideForce = 0;
    private float lastSlideTime, lastClimb = 0;
    private bl_PlayerReferences playerReferences;
    private PlayerState lastState = PlayerState.Idle;
    private bool forcedCrouch = false;
    private Vector3 surfaceNormal;
    private float defaultStepOffset = 0.4f;
    private float desiredSpeed = 4;
    private float defaultHeight = 2;
    private bool overrideNextLandEvent = false;
    private bool holdToCrouch = true, holdToSprint = true;
    private bool isSprintActive, isDoubleJump;
    private float runFov = 0;
    private Coroutine crouchCoroutine;
    private float currentStamina, lastStamina;
    private float sprintRampT = 0f;
    private float stopMoveTime = 0;
    private float constraintMultiplier = 1;
    private float lastGroundedTime = 0;
    private int lastGroundedFrame = 0;
    private Vector3 localVelocity;
    #endregion

    #region Unity Methods
    /// <summary>
    /// 
    /// </summary>
    protected override void Awake()
    {
        if (!photonView.IsMine)
            return;

        base.Awake();
        m_Transform = transform;
        TryGetComponent(out playerReferences);
        m_CharacterController = playerReferences.characterController;
        defaultCameraRPosition = CameraRoot.localPosition;
        m_AudioSource = gameObject.AddComponent<AudioSource>();
        mouseLook.Init(m_Transform, headRoot);
        lastJumpTime = Time.time;
        defaultStepOffset = m_CharacterController.stepOffset;
        defaultHeight = m_CharacterController.height;
        lastGroundedTime = Time.time;
        lastGroundedFrame = Time.frameCount;
        IsControlable = bl_MatchTimeManagerBase.HaveTimeStarted();
        maxStamina = bl_Hook.ApplyFilters("LocalMaxStamina", maxStamina);
        currentStamina = lastStamina = maxStamina;
        OnGameSettingsChanged();
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnEnable()
    {
        bl_EventHandler.onRoundEnd += OnRoundEnd;
        bl_EventHandler.onChangeWeapon += OnChangeWeapon;
        bl_EventHandler.onMatchStart += OnMatchStart;
        bl_EventHandler.onGameSettingsChange += OnGameSettingsChanged;
        bl_EventHandler.onLocalAimChanged += OnAimChange;
#if MFPSM
        bl_TouchHelper.OnCrouch += ToggleCrouchState;
        bl_TouchHelper.OnJump += DoJump;
#endif
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnDisable()
    {
        bl_EventHandler.onRoundEnd -= OnRoundEnd;
        bl_EventHandler.onChangeWeapon -= OnChangeWeapon;
        bl_EventHandler.onMatchStart -= OnMatchStart;
        bl_EventHandler.onGameSettingsChange -= OnGameSettingsChanged;
        bl_EventHandler.onLocalAimChanged -= OnAimChange;
#if MFPSM
        bl_TouchHelper.OnCrouch -= ToggleCrouchState;
        bl_TouchHelper.OnJump -= DoJump;
#endif
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        Velocity = m_CharacterController.velocity;
        VelocityMagnitude = Velocity.magnitude;
        localVelocity = m_Transform.InverseTransformDirection(Velocity);
        playerReferences.cameraMotion.AddCameraFOV(0, runFov);
        if (Finish || IsCustomState()) return;

        MovementInput();
        CheckStates();
        HandleStamina();
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnLateUpdate()
    {
        UpdateMouseLook();

        if (m_CharacterController == null || !m_CharacterController.enabled) return;
        if (Finish)
        {
            OnGameOverMove();
            GroundDetection();
            return;
        }

        if (IsCustomState()) return;

        float deltaTime = Time.deltaTime;
        constraintMultiplier = Mathf.Lerp(constraintMultiplier, (!CanMove() && State != PlayerState.Climbing) ? 0f : 1f, deltaTime);

        if (State != PlayerState.Climbing)
        {
            Move(deltaTime);
        }
        float horizontalBlendRate = GetHorizontalBlendRate(groundedThisFrame);
        moveDirection.x = Mathf.Lerp(moveDirection.x, targetDirection.x, horizontalBlendRate * deltaTime);
        moveDirection.z = Mathf.Lerp(moveDirection.z, targetDirection.z, horizontalBlendRate * deltaTime);
        moveDirection.y = Mathf.Lerp(moveDirection.y, targetDirection.y, acceleration * deltaTime);
        moveDirection *= constraintMultiplier;

        CollisionFlags = m_CharacterController.Move(moveDirection * deltaTime);
        GroundDetection();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        surfaceNormal = hit.normal;
    }
    #endregion

    /// <summary>
    /// Triggered when the state of this player controller has changed.
    /// </summary>
    private void OnStateChanged(PlayerState from, PlayerState to)
    {
        if (from == PlayerState.Crouching || to == PlayerState.Crouching)
        {
            DoCrouchTransition();
        }
        else if (from == PlayerState.Sliding || to == PlayerState.Sliding)
        {
            DoCrouchTransition();
        }
        if (from == PlayerState.Climbing)
        {
            lastClimb = Time.time;
        }
        else if (to == PlayerState.Climbing)
        {
            isDoubleJump = false;
            m_Jumping = false;
        }

        bl_EventHandler.DispatchLocalPlayerStateChange(from, to);
    }

    /// <summary>
    /// Handle the player input key/buttons for the player controller
    /// </summary>
    void MovementInput()
    {
        //if player focus is in game
        if (bl_GameInput.IsCursorLocked && !bl_GameData.isChatting)
        {
            //determine the player speed
            GetInput(out float s);
            desiredSpeed = Mathf.Lerp(desiredSpeed, s, Time.deltaTime * speedBlendRate);
            Speed = desiredSpeed;
        }
        else if (State != PlayerState.Sliding)//if player is not focus in game
        {
            m_Input = Vector2.zero;
        }

        if (State == PlayerState.Sliding)
        {
            slideForce -= Time.deltaTime * slideFriction;
            Speed = slideForce;
            // cancel sliding if press the jump button
            if (!bl_GameInput.Jump()) return;
        }

        if (bl_UtilityHelper.isMobile) return;

        if (bl_GameInput.Jump())
        {
            jumpQueuedUntil = Time.time + jumpBuffer;
            if (CanJump())
            {
                DoJump();
                jumpQueuedUntil = 0f;
            }
        }

        if (State != PlayerState.Jumping && State != PlayerState.Climbing)
        {
            if (forcedCrouch) return;
            if (holdToCrouch)
            {
                Crounching = bl_GameInput.Crouch();
                if (Crounching != lastCrouchState)
                {
                    OnCrouchChanged();
                    lastCrouchState = Crounching;
                }
            }
            else
            {
                if (bl_GameInput.Crouch(GameInputType.Down))
                {
                    ToggleCrouchState();
                }
            }
        }
    }

    /// <summary>
    /// Check when the player is in a surface (not jumping or falling)
    /// </summary>
    void GroundDetection()
    {
        bool rawGrounded = m_CharacterController.isGrounded
            || (CollisionFlags & UnityEngine.CollisionFlags.Below) != 0;

        // Track when we were last actually grounded
        if (rawGrounded)
        {
            lastGroundedTime = Time.time;
            lastGroundedFrame = Time.frameCount;
        }

        // Apply grace period to prevent false falling on stairs
        // A one-render-frame allowance is deliberate: an editor focus or CPU spike can make
        // elapsed time exceed the grace window even though only one controller sample was missed.
        bool recentlySampledGround = (Time.time - lastGroundedTime) < stairDetectionGracePeriod
            || (Time.frameCount - lastGroundedFrame) <= 1;
        bool isInGracePeriod = !m_Jumping &&
                               recentlySampledGround &&
                               Velocity.y <= 0.5f &&
                               Velocity.y > -5f; // Not falling fast

        groundedThisFrame = rawGrounded || isInGracePeriod;

        if (!m_PreviouslyGrounded && groundedThisFrame)
        {
            // Only trigger OnLand if we were actually in the air (not just grace period transition)
            if (rawGrounded)
            {
                OnLand();

                // Respect jump buffer on landing
                if (jumpQueuedUntil >= Time.time && CanJump())
                {
                    DoJump();
                    jumpQueuedUntil = 0f;
                }
            }
        }
        else if (m_PreviouslyGrounded && !groundedThisFrame)
        {
            PostGroundVerticalPos = m_Transform.position.y;
            // Only set falling state if we've been off ground long enough (prevents stair jitter)
            if (!isFalling && (Time.time - lastGroundedTime) > stairDetectionGracePeriod)
            {
                isFalling = true;
                fallingTime = Time.time;
            }
        }

        if (isFalling) { VerticalDirectionCheck(); }

        if (!groundedThisFrame && !m_Jumping && m_PreviouslyGrounded && !nextLandInmune)
            targetDirection.y = 0f;

        if (forcedCrouch)
        {
            if ((Time.frameCount % 10) == 0 && !IsHeadHampered())
            {
                forcedCrouch = false;
                State = PlayerState.Idle;
            }
        }

        if (groundedThisFrame) coyoteUntil = Time.time + coyoteTime;
        m_PreviouslyGrounded = groundedThisFrame;
    }

    /// <summary>
    /// Apply the movement direction to the CharacterController
    /// </summary>
    void Move(float deltaTime)
    {
        if (!CanMove()) return;

        //if the player is touching the surface
        if (m_CharacterController.isGrounded || (CollisionFlags & UnityEngine.CollisionFlags.Below) != 0)
        {
            OnSurface();
            //vertical resistance
            targetDirection.y = -m_StickToGroundForce;
            moveDirection.y = -m_StickToGroundForce;
            hasTouchGround = true;
        }
        else//if the player is not touching the ground
        {
            //if the player is dropping
            if (State == PlayerState.Dropping)
            {
                //handle the air movement in different process
                OnDropping(deltaTime);
                return;
            }
            else if (State == PlayerState.Gliding)
            {
                //handle the gliding movement in different function
                OnGliding(deltaTime);
                return;
            }

            OnAir(deltaTime);
        }
    }

    /// <summary>
    /// Snappier braking when releasing input or reversing direction on the ground; air movement keeps the acceleration rate to preserve jump/fall momentum.
    /// </summary>
    private float GetHorizontalBlendRate(bool grounded)
    {
        if (!grounded) return acceleration;

        float currentSqr = (moveDirection.x * moveDirection.x) + (moveDirection.z * moveDirection.z);
        float targetSqr = (targetDirection.x * targetDirection.x) + (targetDirection.z * targetDirection.z);
        float dot = (moveDirection.x * targetDirection.x) + (moveDirection.z * targetDirection.z);
        bool isBraking = targetSqr < currentSqr || dot < 0f;

        return isBraking ? groundDeceleration : acceleration;
    }

    /// <summary>
    /// Control the player when is in a surface
    /// </summary>
    void OnSurface()
    {
        // input in local space -> world
        desiredMove.Set(m_Input.x, 0f, m_Input.y);
        desiredMove = m_Transform.TransformDirection(desiredMove);

        if (!TryGetSurfaceNormal(out surfaceNormal))
        {
            surfaceNormal = Vector3.up;
        }

        // Project along ground
        desiredMove = Vector3.ProjectOnPlane(desiredMove, surfaceNormal);

        targetDirection.x = desiredMove.x * Speed;
        targetDirection.z = desiredMove.z * Speed;

        SlopeControl();
        // PlatformControl();
    }

    /// <summary>
    /// Control the player when is in air (not dropping nor gliding)
    /// </summary>
    void OnAir(float deltaTime)
    {
        desiredMove = (m_Transform.forward * Mathf.Clamp01(m_Input.y)) + (m_Transform.right * m_Input.x);
        desiredMove += momentum;

        // CharacterController movement is simulated once per rendered frame.
        targetDirection += Physics.gravity * (m_GravityMultiplier * deltaTime);

        // air control is weaker; scale horizontal only
        float air = AirControlMultiplier;
        targetDirection.x = desiredMove.x * Speed * air;
        targetDirection.z = desiredMove.z * Speed * air;

        momentum = Vector3.Lerp(momentum, Vector3.zero, deltaTime * momentunDecaySpeed);

        // CharacterController.isGrounded is false on slopes above its limit, so explicitly
        // probe beneath the capsule and apply the downhill velocity while touching one.
        if (TryGetSurfaceNormal(out surfaceNormal))
        {
            SlopeControl();
        }
    }

    void OnLand()
    {
        bool recentlyClimbed = State == PlayerState.Climbing || Time.time - lastClimb < 0.55f;
        if (recentlyClimbed)
        {
            constraintMultiplier = 0.9f;
        }

        else if (!overrideNextLandEvent)
        {
            float fallDistance = CalculateFall();
            if (fallDistance > minFallDistanceForLanding)
            {
                bl_EventHandler.DispatchPlayerLandEvent(fallDistance);
                float dipStrength = Mathf.Clamp01(fallDistance / SafeFallDistance) * landingCameraDipAmount;
                playerReferences.cameraMotion.AddCameraPosition(2, new Vector3(0, -dipStrength, 0), true);
            }
        }
        overrideNextLandEvent = false;

        isFalling = false;
        haslanding = true;
        JumpDirection = 0;
        targetDirection.y = 0f;
        m_Jumping = false;
        isDoubleJump = false;
        fallingTime = 0;
        HigherPointOnJump = m_Transform.position.y;
        m_CharacterController.stepOffset = defaultStepOffset;
        playerReferences.cameraMotion.AddCameraFOV(0, -10);
        if (State != PlayerState.Crouching && State != PlayerState.Climbing) State = PlayerState.Idle;
    }

    /// <summary>
    /// 
    /// </summary>
    void OnCrouchChanged()
    {
        if (Crounching)
        {
            State = PlayerState.Crouching;

            //Slide implementation
            if (canSlide && CanSlide())
            {
                DoSlide();
            }
        }
        else
        {
            if (!IsHeadHampered())
            {
                State = PlayerState.Idle;
            }
            else forcedCrouch = true;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void DoCrouchTransition()
    {
        if (crouchCoroutine != null) StopCoroutine(crouchCoroutine);
        crouchCoroutine = StartCoroutine(CrouchTransition());
        IEnumerator CrouchTransition()
        {
            bool isCrouch = Crounching || State == PlayerState.Sliding;
            float height = isCrouch ? crouchHeight : defaultHeight;
            Vector3 center = new(0, height * 0.5f, 0);
            Vector3 cameraPosition = CameraRoot.localPosition;
            Vector3 verticalCameraPos = isCrouch ? new Vector3(cameraPosition.x, defaultCameraRPosition.y - (defaultHeight - height), cameraPosition.z) : defaultCameraRPosition;

            float originHeight = m_CharacterController.height;
            Vector3 originCenter = m_CharacterController.center;
            playerReferences.cameraMotion.AddCameraPosition(-1, verticalCameraPos);
            if (State != PlayerState.Sliding) PlayPlayerAudio("crouch", 0.3f, Crounching ? 1 : 0.95f);

            float d = 0;
            while (d < 1)
            {
                d += Time.deltaTime / crouchTransitionSpeed;
                m_CharacterController.height = Mathf.Lerp(originHeight, height, d);
                m_CharacterController.center = Vector3.Lerp(originCenter, center, d);
                yield return null;
            }
        }
    }

    /// <summary>
    /// Make the player jump
    /// </summary>
    public override void DoJump()
    {
        // if the player already jump and double jump, then can't jump again until touch the ground.
        if (isDoubleJump)
        {
            return;
        }

        // if already jump, this is a double jump
        if (State == PlayerState.Jumping)
        {
            if (!canDoubleJump) return;

            currentStamina = Mathf.Max(0f, currentStamina - staminaJumpDrain);
            isDoubleJump = true;
            momentum = desiredMove * doubleJumpBoost;
            moveDirection.y = doubleJumpSpeed;
            if (doubleJumpResetFall)
            {
                JumpDirection = 1;
                fallingTime = 0;
                PostGroundVerticalPos = m_Transform.position.y;
            }
            PlayPlayerAudio("double-jump");
            playerReferences.playerAnimations.CustomCommand(PlayerAnimationCommands.PlayDoubleJump);
            bl_EventHandler.Player.onLocalDoubleJump?.Invoke();
        }
        else
        {
            // first jump
            currentStamina = Mathf.Max(0f, currentStamina - staminaJumpDrain);
            momentum = desiredMove * jumpMomentumBooster;
            moveDirection.y = bl_Hook.ApplyFilters("LocalJumpForce", jumpSpeed);
            PlayPlayerAudio("jump");
        }

        targetDirection.y = moveDirection.y;
        m_Jumping = true;
        if (State == PlayerState.Sliding) mouseLook.SetTiltAngle(0);
        Crounching = false;
        State = PlayerState.Jumping;
        lastJumpTime = Time.time;
        m_CharacterController.stepOffset = 0;
        CollisionFlags = m_CharacterController.Move(moveDirection * Time.deltaTime);
    }

    /// <summary>
    /// Make the player slide
    /// </summary>
    public override void DoSlide()
    {
        if ((Time.time - lastSlideTime) < slideTime * slideCoolDown) return;//wait the equivalent of one extra slide before be able to slide again
        if (m_Jumping) return;

        Vector3 startPosition = m_Transform.position - feetPositionOffset + (m_Transform.forward * m_CharacterController.radius);
        if (Physics.Linecast(startPosition, startPosition + m_Transform.forward)) return;//there is something in front of the feet's

        State = PlayerState.Sliding;
        // Carry over running speed into the slide instead of always using a fixed value
        slideForce = Mathf.Max(slideSpeed, VelocityMagnitude * slideBoostMultiplier);
        currentStamina -= staminaSlideDrain;
        Speed = slideForce;
        mouseLook.SetTiltAngle(slideCameraTiltAngle);
        PlayPlayerAudio("slide");
        mouseLook.UseOnlyCameraRotation();
        this.InvokeAfter(slideTime, () =>
        {
            if (Crounching && !bl_UtilityHelper.isMobile)
                State = PlayerState.Crouching;
            else if (State != PlayerState.Jumping)
            {
                State = PlayerState.Idle;
                Crounching = false;
            }

            DoCrouchTransition();
            lastSlideTime = Time.time;
            mouseLook.SetTiltAngle(0);
            mouseLook.PortBodyOrientationToCamera();
        });
    }

    /// <summary>
    /// Detect slope limit and apply slide physics.
    /// </summary>
    void SlopeControl()
    {
        if (surfaceNormal.y <= 0f)
        {
            return;
        }

        float angle = Vector3.Angle(Vector3.up, surfaceNormal);
        bool manualSlopeSlide = State == PlayerState.Sliding && angle >= slideSlopeLimit;
        bool unwalkableSlope = angle > m_CharacterController.slopeLimit;

        if ((!manualSlopeSlide && !unwalkableSlope) || angle >= maxSlopeAngle)
        {
            return;
        }

        // Slide direction is the downhill component on the plane
        Vector3 slideDir = Vector3.ProjectOnPlane(Vector3.down, surfaceNormal).normalized;
        float startAngle = manualSlopeSlide ? slideSlopeLimit : m_CharacterController.slopeLimit;
        float slopeStrength = Mathf.InverseLerp(startAngle, maxSlopeAngle, angle);
        float slopeVelocity = Mathf.Lerp(m_StickToGroundForce, slideSpeed, slopeStrength);

        // Preserve manual slide momentum while travelling downhill instead of cancelling the slide.
        if (manualSlopeSlide)
        {
            float downhillAlignment = Mathf.Max(0f, Vector3.Dot(m_Transform.forward, slideDir));
            slopeVelocity += slideForce * downhillAlignment;
        }

        targetDirection.x += slideDir.x * slopeVelocity;
        targetDirection.z += slideDir.z * slopeVelocity;
        targetDirection.y = Mathf.Min(targetDirection.y, slideDir.y * slopeVelocity);
    }

    /// <summary>
    /// 
    /// </summary>
    private void HandleStamina()
    {
        if (!useStamina) return;

        if (IsSprinting())
        {
            // Drain stamina while running
            currentStamina -= staminaDrainRate * Time.deltaTime;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }
        else if (State != PlayerState.Sliding)
        {
            // Regenerate stamina when not running
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }

        if (lastStamina != currentStamina)
        {
            bl_EventHandler.Player.onStaminaChange?.Invoke(currentStamina, maxStamina);
            lastStamina = currentStamina;
        }
    }

    /// <summary>
    /// Make the player dropping
    /// </summary>
    public override void DoDrop()
    {
        if (isGrounded)
        {
            Debug.Log("Can't drop when player is in a surface");
            return;
        }
        State = PlayerState.Dropping;
    }

    /// <summary>
    /// Called each frame when the player is dropping (fall control is On)
    /// </summary>
    void OnDropping(float deltaTime)
    {
        //get the camera upside down angle
        float tilt = Mathf.InverseLerp(0, 90, mouseLook.VerticalAngle);
        //normalize it
        tilt = Mathf.Clamp01(tilt);
        if (mouseLook.VerticalAngle <= 0 || mouseLook.VerticalAngle >= 180) tilt = 0;
        //get the forward direction of the player camera
        desiredMove = headRoot.forward * Mathf.Clamp01(m_Input.y);
        if (desiredMove.y > 0) desiredMove.y = 0;

        //calculate the drop speed based in the upside down camera angle
        float dropSpeed = Mathf.Lerp(m_GravityMultiplier * dropTiltSpeedRange.x, m_GravityMultiplier * dropTiltSpeedRange.y, tilt);
        targetDirection = dropSpeed * deltaTime * Physics.gravity;
        //if the player press the vertical input -> add velocity in the direction where the camera is looking at
        targetDirection += desiredMove * dropControlSpeed;
    }

    /// <summary>
    /// Make the player glide
    /// </summary>
    public override void DoGliding()
    {
        if (isGrounded)
        {
            Debug.Log("Can't gliding when player is in a surface");
            return;
        }
        State = PlayerState.Gliding;
    }

    /// <summary>
    /// Called each frame when the player is gliding
    /// </summary>
    void OnGliding(float deltaTime)
    {
        desiredMove = (m_Transform.forward * m_Input.y) + (m_Transform.right * m_Input.x);
        //how much can the player control the player when is in air.
        float airControlMult = AirControlMultiplier * 5;
        //fall gravity amount
        float gravity = m_GravityMultiplier * 15;

        targetDirection = gravity * deltaTime * Physics.gravity;
        targetDirection.x = desiredMove.x * Speed * airControlMult;
        targetDirection.z = desiredMove.z * Speed * airControlMult;
    }

    /// <summary>
    /// The restricted movement when the match is ended
    /// </summary>
    private void OnGameOverMove()
    {
        moveDirection.y += Physics.gravity.y * m_GravityMultiplier * Time.deltaTime;
        CollisionFlags = m_CharacterController.Move(moveDirection * Time.deltaTime);
    }

    /// <summary>
    /// Math behind the fall damage calculation
    /// </summary>
    private float CalculateFall()
    {
        float fallDistance = HigherPointOnJump - m_Transform.position.y;
        if (JumpDirection == -1)
        {
            float normalized = PostGroundVerticalPos - m_Transform.position.y;
            fallDistance = Mathf.Abs(normalized);
        }

        if (FallDamage && hasTouchGround && haslanding)
        {
            if (nextLandInmune)
            {
                nextLandInmune = false;
                return fallDistance;
            }
            if ((Time.time - fallingTime) <= 0.4f)
            {
                if (fallDistance > 0.05f) bl_EventHandler.DispatchPlayerLandEvent(0.2f);
                return fallDistance;
            }

            float ave = fallDistance / DeathFallDistance;
            if (fallDistance > SafeFallDistance && bl_GameData.CoreSettings.allowFallDamage && State != PlayerState.InVehicle)
            {
                int damage = Mathf.FloorToInt(ave * 100);
                var damageData = new DamageData()
                {
                    Damage = damage,
                    From = bl_PhotonNetwork.NickName,
                    Cause = DamageCause.FallDamage,
                    OriginPosition = m_Transform.position - m_Transform.TransformVector(new Vector3(0, 5, 1)),
                };
                playerReferences.playerHealthManager.DoDamage(damageData);
            }

            PlayLandingSound(ave);
            fallingTime = Time.time;
        }
        else PlayLandingSound(1);
        return fallDistance;
    }

    /// <summary>
    /// Check in which vertical direction is the player translating to
    /// </summary>
    void VerticalDirectionCheck()
    {
        if (m_Transform.position.y == PostGroundVerticalPos) return;

        //if the direction has not been decided yet
        if (JumpDirection == 0)
        {
            //is the player below or above from the surface he was?
            // 1 = above (jump), -1 = below (falling)
            JumpDirection = (m_Transform.position.y > PostGroundVerticalPos) ? 1 : -1;
        }
        else if (JumpDirection == 1)//if the player jump
        {
            //but not start falling
            if (m_Transform.position.y < PostGroundVerticalPos)
            {
                //get the higher point he reached jumping
                HigherPointOnJump = PostGroundVerticalPos;
            }
            else//if still going up
            {
                PostGroundVerticalPos = m_Transform.position.y;
            }
        }
        else//if the player was falling without jumping
        {

        }
    }

    /// <summary>
    /// 
    /// </summary>
    private void GetInput(out float outputSpeed)
    {
        if (!IsControlable)
        {
            m_Input = Vector2.zero;
            outputSpeed = 0;
            return;
        }

        // Read input
        HorizontalInput = bl_GameInput.Horizontal;
        VerticalInput = bl_GameInput.Vertical;

#if MFPSM
        if (bl_UtilityHelper.isMobile)
        {
            var joystickAxis = bl_MFPSMobileControl.GetMovementAxis();
            HorizontalInput = joystickAxis.x;
            VerticalInput = joystickAxis.y;
            VerticalInput *= 1.25f;
        }
#endif
        PlayerState currentState = State;

        if (currentState == PlayerState.Sliding)
        {
            VerticalInput = 1;
            HorizontalInput *= slideSteerControl; // allow limited steering instead of locking straight ahead
        }

        m_Input.Set(HorizontalInput, VerticalInput);

        float inputMagnitude = m_Input.sqrMagnitude;
        bool wasJump = currentState == PlayerState.Jumping;
        //if the player is dropping, the speed is calculated in the dropping function
        if (currentState == PlayerState.Dropping || currentState == PlayerState.Gliding)
        {
            outputSpeed = 0;
            return;
        }

        if (currentState != PlayerState.Climbing && currentState != PlayerState.Sliding)
        {
            if (inputMagnitude > 0 && currentState != PlayerState.Crouching)
            {
                if (VelocityMagnitude > 0)
                {
                    if (!bl_UtilityHelper.isMobile)
                    {
                        if (holdToSprint) isSprintActive = bl_GameInput.Run();
                        else
                        {
                            if (bl_GameInput.Run(GameInputType.Down))
                            {
                                isSprintActive = !isSprintActive;
                            }
                        }

                        // On standalone builds, walk/run speed is modified by a key press.
                        // keep track of whether or not the character is walking or running
                        if (isSprintActive && CanRun())
                        {
                            if (runToAimBehave == PlayerRunToAimBehave.AimWhileRunning)
                                State = PlayerState.Running;
                            else if (runToAimBehave == PlayerRunToAimBehave.StopRunning)
                                State = isAiming ? PlayerState.Walking : PlayerState.Running;
                        }
                        else if (canStealthMode && bl_GameInput.Stealth() && VelocityMagnitude > 0.1f)
                        {
                            State = PlayerState.Stealth;
                        }
                        else
                        {
                            State = PlayerState.Walking;
                        }
                    }
                    else
                    {
                        if (VerticalInput > 1 && CanRun())
                        {
                            State = PlayerState.Running;
                        }
                        else if (canStealthMode && VerticalInput > 0.05f && VerticalInput <= 0.15f)
                        {
                            State = PlayerState.Stealth;
                        }
                        else
                        {
                            State = PlayerState.Walking;
                        }
                    }
                }
                else
                {
                    if (currentState != PlayerState.Jumping)
                    {
                        State = PlayerState.Idle;
                    }
                }

            }
            else if (m_CharacterController.isGrounded)
            {
                if (currentState != PlayerState.Jumping && currentState != PlayerState.Crouching)
                {
                    State = PlayerState.Idle;
                }
            }
        }

        // Tactical-sprint style ramp: top speed builds up the longer sprint is held, instead of snapping instantly.
        bool sprintingNow = IsSprinting() && m_CharacterController.isGrounded;
        sprintRampT = sprintingNow ? Mathf.Min(1f, sprintRampT + (Time.deltaTime / Mathf.Max(0.01f, sprintRampUpTime))) : 0f;

        if (Crounching)
        {
            outputSpeed = (State == PlayerState.Crouching) ? crouchSpeed : runSpeed;
            if (State == PlayerState.Sliding)
            {
                outputSpeed += 1;
            }
        }
        else
        {
            // set the desired speed to be walking or running
            outputSpeed = sprintingNow ? Mathf.Lerp(WalkSpeed, runSpeed, sprintRampT) : WalkSpeed;
            if (State == PlayerState.Stealth)
            {
                outputSpeed = stealthSpeed;
            }
        }
        // normalize input if it exceeds 1 in combined length:
        if (inputMagnitude > 1f) m_Input *= 1f / Mathf.Sqrt(inputMagnitude);

        if (RunFovEffect)
        {
            // float rf = (IsSprinting() && m_CharacterController.isGrounded) ? runFOVAmount : 0; // old approach
            // float rf = VelocityMagnitude / runSpeed * runFOVAmount; // velocity based approach
            float rf = 0;
            if (currentState == PlayerState.Running) rf = runFOVAmount;
            else if (currentState == PlayerState.Walking) rf = runFOVAmount * 0.12f;
            else if (currentState == PlayerState.Stealth) rf = runFOVAmount * 0.05f;
            else if (currentState == PlayerState.Jumping) rf = runFOVAmount * 0.4f;

            runFov = rf;
        }

        if (wasJump) { State = PlayerState.Jumping; }
    }

    /// <summary>
    /// Force the player stop this frame
    /// </summary>
    public override void Stop()
    {
        m_Input = Vector2.zero;
        moveDirection = Vector3.zero;
        desiredMove = Vector3.zero;
        targetDirection = Vector3.zero;
        State = PlayerState.Idle;
    }

    /// <summary>
    /// 
    /// </summary>
    public override void PlayFootStepSound()
    {
        if (State == PlayerState.Sliding || footstep == null || Finish) return;
        if (!m_CharacterController.isGrounded)
            return;

        if (State == PlayerState.Stealth || State == PlayerState.Crouching)
        {
            if (footstep.settings != null) footstep.SetVolumeMuliplier(footstep.settings.stealthModeVolumeMultiplier);
        }
        else footstep.SetVolumeMuliplier(1f);

        footstep.DetectAndPlaySurface(IsSprinting());
    }

    /// <summary>
    /// 
    /// </summary>
    public override void AddForce(Vector3 force, bool fallDamageInmune = false)
    {
        nextLandInmune = fallDamageInmune;
        moveDirection = force;
        targetDirection = force;

        CollisionFlags = m_CharacterController.Move(moveDirection * Time.deltaTime);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="time"></param>
    public void AddMovementDelay(float time)
    {
        stopMoveTime = Time.time + time;
    }

    /// <summary>
    /// 
    /// </summary>
    void ToggleCrouchState()
    {
        Crounching = !Crounching;
        OnCrouchChanged();
    }

    /// <summary>
    /// 
    /// </summary>
    public override void UpdateMouseLook()
    {
        mouseLook.Update();
        mouseLook.UpdateLook(m_Transform, headRoot, bl_GameInput.InputFocus == MFPSInputFocus.Player);
    }

    /// <summary>
    /// 
    /// </summary>
    private void CheckStates()
    {
        if (lastState == State) return;
        OnStateChanged(lastState, State);
        lastState = State;
    }

    /// <summary>
    /// 
    /// </summary>
    private void PlayLandingSound(float vol = 1)
    {
        vol = Mathf.Clamp(vol, 0.05f, 1);
        PlayPlayerAudio("landing", vol);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="audioBankKey"></param>
    public void PlayPlayerAudio(string audioBankKey, float customVolume = -1, float pitch = 1)
    {
        if (playerAudioBank == null) return;

        playerAudioBank.PlayAudioInSource(m_AudioSource, audioBankKey, customVolume, pitch);
    }

    /// <summary>
    /// Check if the player has a obstacle above the head
    /// </summary>
    /// <returns></returns>
    public bool IsHeadHampered()
    {
        float distance = defaultHeight - m_CharacterController.height;
        if (distance <= 0f)
        {
            return false;
        }

        Vector3 localTop = m_CharacterController.center + (Vector3.up * ((m_CharacterController.height * 0.5f) - m_CharacterController.radius));
        Vector3 origin = m_Transform.TransformPoint(localTop);
        return Physics.SphereCast(
            origin,
            Mathf.Max(0.01f, m_CharacterController.radius - m_CharacterController.skinWidth),
            m_Transform.up,
            out _,
            distance + m_CharacterController.skinWidth,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);
    }

    #region External Events
    void OnRoundEnd()
    {
        Finish = true;
        IsControlable = false;
        Stop();
    }

    void OnChangeWeapon(int id)
    {
        isAiming = false;
        var currentWeapon = playerReferences.gunManager.GetCurrentWeapon();
        WeaponWeight = currentWeapon != null ? currentWeapon.WeaponWeight : 0;
    }

    void OnMatchStart()
    {
        IsControlable = true;
        constraintMultiplier = 1;
    }

    /// <summary>
    /// 
    /// </summary>
    void OnGameSettingsChanged()
    {
        mouseLook.FetchSettings();
        holdToCrouch = !((bool)bl_MFPS.Settings.GetSettingOf("Toggle Crouch"));
        holdToSprint = !((bool)bl_MFPS.Settings.GetSettingOf("Toggle Sprint"));
    }

    void OnAimChange(bool aim)
    {
        isAiming = aim;
        mouseLook.OnAimChange(aim);
    }
    #endregion

    /// <summary>
    /// WIP
    /// </summary>
   /* void PlatformControl()
    {
        if (SurfaceRay[0].transform.CompareTag("Platform"))
        {
            if (movingPlatform != SurfaceRay[0].transform)
            {
                movingPlatform = SurfaceRay[0].transform;
                lastPlatformPosition = movingPlatform.position;
            }

            platformVelocity = (movingPlatform.position - lastPlatformPosition) / Time.deltaTime;
            lastPlatformPosition = movingPlatform.position;
        }
        else
        {
            movingPlatform = null;
            platformVelocity = Vector3.zero;
        }
    }*/

    internal float _speed = 0;
    public float Speed
    {
        get
        {
            return _speed;
        }
        set
        {
            _speed = value - WeaponWeight;

            float min = 1.75f;
            if (State == PlayerState.Stealth)
            {
                min = 1;
            }
            _speed = Mathf.Max(_speed, min);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    public override float GetCurrentSpeed()
    {
        return Speed;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    public override float GetSpeedOnState(PlayerState playerState, bool includeModifiers)
    {
        return playerState switch
        {
            PlayerState.Walking => includeModifiers ? WalkSpeed - WeaponWeight : WalkSpeed,
            PlayerState.Running => includeModifiers ? runSpeed - WeaponWeight : runSpeed,
            PlayerState.Crouching => includeModifiers ? crouchSpeed - WeaponWeight : crouchSpeed,
            PlayerState.Dropping => dropTiltSpeedRange.y,
            _ => includeModifiers ? WalkSpeed - WeaponWeight : WalkSpeed,
        };
    }

    public override PlayerRunToAimBehave GetRunToAimBehave()
    {
        return runToAimBehave;
    }

    public override MouseLookBase GetMouseLook()
    {
        return mouseLook;
    }

    public override bl_Footstep GetFootStep()
    {
        return footstep;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="vertical"></param>
    /// <returns></returns>
    public override float GetHeadBobMagnitudes(bool vertical)
    {
        return vertical ? headVerticalBobMagnitude : headBobMagnitude;
    }

    public Vector3 GetLocalVelocity() => localVelocity;
    public Vector3 MovementDirection => targetDirection;
    public override bool isGrounded { get { return groundedThisFrame; } }

    /// <summary>
    /// Does tha player have stamina for the action?
    /// </summary>
    /// <param name="actionCost">The stamina cost of the action</param>
    /// <returns></returns>
    public bool HasStaminaFor(float actionCost)
    {
        return !useStamina || currentStamina >= actionCost;
    }

    private bool CanRun()
    {
        return HasStaminaFor(1) && GetLocalVelocity().z > 0.1f;
    }

    private bool CanJump()
    {
        if (State == PlayerState.Crouching || isDoubleJump || (Time.time - lastJumpTime) <= JumpMinRate) return false;
        if (!HasStaminaFor(staminaJumpDrain)) return false;
        if (State == PlayerState.Jumping) return canDoubleJump;

        return groundedThisFrame || Time.time <= coyoteUntil;
    }

    private bool CanSlide()
    {
        return HasStaminaFor(staminaSlideDrain) && VelocityMagnitude > WalkSpeed && GetLocalVelocity().z > 0.1f;
    }

    public bool CanMove()
    {
        return !Finish && stopMoveTime < Time.time;
    }

    private bool IsCustomState() => State == PlayerState.Custom;

    private bool TryGetSurfaceNormal(out Vector3 normal)
    {
        float radius = Mathf.Max(0.01f, m_CharacterController.radius - m_CharacterController.skinWidth);
        float halfHeight = Mathf.Max(m_CharacterController.height * 0.5f, m_CharacterController.radius);
        Vector3 worldCenter = m_Transform.TransformPoint(m_CharacterController.center);
        Vector3 bottomSphereCenter = worldCenter - (m_Transform.up * (halfHeight - m_CharacterController.radius));
        Vector3 origin = bottomSphereCenter + (m_Transform.up * (m_CharacterController.skinWidth + 0.05f));
        float distance = m_CharacterController.stepOffset + m_CharacterController.skinWidth + 0.1f;

        bool hasHit = Physics.SphereCast(
            origin,
            radius,
            -m_Transform.up,
            out SurfaceRay[0],
            distance,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        if (hasHit)
        {
            normal = SurfaceRay[0].normal;
            return true;
        }

        normal = Vector3.up;
        return false;
    }
}
