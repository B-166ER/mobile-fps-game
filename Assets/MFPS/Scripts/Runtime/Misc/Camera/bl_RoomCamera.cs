using System.Collections;
using UnityEngine;
using UnityEngine.Animations;

public class bl_RoomCamera : bl_RoomCameraBase
{
    #region Public members
    [Header("Auto Rotation")]
    [LovattoToogle] public bool autoRotation = true;
    public Axis rotationDirection = Axis.X;
    public float rotationSpeed = 4;

    [Header("Fly Camera")]
    public float cameraSensitivity = 90;
    public float climbSpeed = 4;
    public float normalMoveSpeed = 10;
    public float slowMoveFactor = 0.25f;
    public float fastMoveFactor = 3;

    [Header("Mouse Look Smoothing")]
    [Tooltip("Enable smoothing for spectator camera mouse look.")]
    public bool smoothMouseLook = true;
    [Tooltip("Smoothing time in seconds for yaw and pitch interpolation.")]
    [Range(0.01f, 0.2f)] public float mouseLookSmoothTime = 0.045f;
    [Tooltip("Amount of recent mouse frames used for input averaging.")]
    [Range(1, 30)] public int mouseInputAverageFrames = 6;
    #endregion

    #region Private members
    private float rotationX = 0.0f;
    private float rotationY = 0.0f;
    private Transform m_Transform;
    private Quaternion origiRotation;
    private Vector3 originPosition;
    private CameraMode currentCameraMode = CameraMode.MapPreview;
    private Camera cameraComponent;
    private float defaultFov;
    private float smoothRotationX;
    private float smoothRotationY;
    private float rotationXVelocity;
    private float rotationYVelocity;

    private float[] mouseInputXFrames = new float[6];
    private float[] mouseInputYFrames = new float[6];
    private int mouseInputFrameIndex = 0;
    private int mouseInputFilledFrames = 0;
    private float mouseInputXTotal = 0f;
    private float mouseInputYTotal = 0f;
    #endregion

    /// <summary>
    /// 
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        m_Transform = transform;
        origiRotation = m_Transform.localRotation;
        originPosition = m_Transform.localPosition;
        SyncRotationFromTransform();
        EnsureMouseInputBufferSize();
        ResetMouseSmoothingState();
        if (TryGetComponent(out cameraComponent)) defaultFov = cameraComponent.fieldOfView;
        if (currentCameraMode != CameraMode.Spectator) SetCameraMode(CameraMode.MapPreview);
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        Camera.SetupCurrent(cameraComponent);
        m_Transform = transform;
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnDisable()
    {
        base.OnDisable();
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        if (BlockSelfMovement) return;

        FlyMovement();
        Rotate();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="cameraMode"></param>
    public override void SetCameraMode(CameraMode cameraMode)
    {
        currentCameraMode = cameraMode;
#if MFPSM
        if (bl_TouchHelper.Instance != null) bl_TouchHelper.Instance.SetMobileCanvasVisible(cameraMode == CameraMode.Spectator);
#endif

        if (cameraMode == CameraMode.Spectator)
        {
            bl_RoomCameraPositions.SetRoomCameraToPosition("spectator-start");
            SyncRotationFromTransform();
            EnsureMouseInputBufferSize();
            ResetMouseSmoothingState();
        }
        else if (cameraMode == CameraMode.MatchFinish)
        {
            bl_UIReferences.Instance.blackScreen.FadeOut(0.5f);
            SetActive(true);
            bl_RoomCameraPositions.SetRoomCameraToPosition("match-finish");
            // make sure that the player camera or kill cam is not visible
            if (bl_MFPS.LocalPlayerReferences != null)
            {
                bl_MFPS.LocalPlayerReferences.playerSettings.LocalObjects.SetActive(false);
            }
            bl_KillCamBase.Instance.SetActive(false);
        }
        else if (cameraMode == CameraMode.MapPreview)
        {
            bl_RoomCameraPositions.SetRoomCameraToPosition("match-start");
        }
    }

    /// <summary>
    /// 
    /// </summary>
    void Rotate()
    {
        if (!autoRotation || currentCameraMode != CameraMode.MapPreview || rotationDirection == Axis.None) return;

        Vector3 dir = Vector3.up;
        if (rotationDirection == Axis.X) dir = Vector3.right;
        else if (rotationDirection == Axis.Z) dir = Vector3.forward;

        m_Transform.Rotate(rotationSpeed * Time.deltaTime * dir);
    }

    /// <summary>
    /// 
    /// </summary>
    void FlyMovement()
    {
        if (currentCameraMode != CameraMode.Spectator) return;

        float mouseX = bl_GameInput.MouseX;
        float mouseY = bl_GameInput.MouseY;
        float moveV = bl_GameInput.Vertical;
        float moveH = bl_GameInput.Horizontal;

#if MFPSM
        if (bl_UtilityHelper.isMobile && bl_TouchPad.Instance != null)
        {
            Vector2 minput = bl_TouchPad.Instance.GetInput(cameraSensitivity * 0.1f);
            mouseX = minput.x;
            mouseY = minput.y;

            var joystick = bl_Joystick.Get("movement");
            if (joystick != null)
            {
                moveV = joystick.Vertical;
                moveH = joystick.Horizontal;
            }
        }
#endif

        if (Input.GetMouseButton(0))
        {
            bl_UtilityHelper.LockCursor(true);
        }

        if (smoothMouseLook)
        {
            SmoothMouseInput(ref mouseX, ref mouseY);
        }

        rotationX += mouseX * cameraSensitivity * Time.deltaTime;
        rotationY += mouseY * cameraSensitivity * Time.deltaTime;
        rotationY = Mathf.Clamp(rotationY, -90, 90);

        float targetYaw = rotationX;
        float targetPitch = rotationY;

        if (smoothMouseLook)
        {
            float smoothDelta = Mathf.Max(Time.smoothDeltaTime, 0.0001f);
            smoothRotationX = Mathf.SmoothDampAngle(smoothRotationX, targetYaw, ref rotationXVelocity, mouseLookSmoothTime, Mathf.Infinity, smoothDelta);
            smoothRotationY = Mathf.SmoothDampAngle(smoothRotationY, targetPitch, ref rotationYVelocity, mouseLookSmoothTime, Mathf.Infinity, smoothDelta);
        }
        else
        {
            smoothRotationX = targetYaw;
            smoothRotationY = targetPitch;
            rotationXVelocity = 0f;
            rotationYVelocity = 0f;
        }

        m_Transform.localRotation = Quaternion.AngleAxis(smoothRotationX, Vector3.up);
        m_Transform.localRotation *= Quaternion.AngleAxis(smoothRotationY, Vector3.left);

        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            m_Transform.position += normalMoveSpeed * fastMoveFactor * moveV * Time.deltaTime * m_Transform.forward;
            m_Transform.position += normalMoveSpeed * fastMoveFactor * moveH * Time.deltaTime * m_Transform.right;
        }
        else if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
        {
            m_Transform.position += normalMoveSpeed * slowMoveFactor * moveV * Time.deltaTime * m_Transform.forward;
            m_Transform.position += normalMoveSpeed * slowMoveFactor * moveH * Time.deltaTime * m_Transform.right;
        }
        else
        {
            m_Transform.position += moveV * normalMoveSpeed * Time.deltaTime * m_Transform.forward;
            m_Transform.position += moveH * normalMoveSpeed * Time.deltaTime * m_Transform.right;
        }


        if (Input.GetKey(KeyCode.Q)) { m_Transform.position += m_Transform.up * climbSpeed * Time.deltaTime; }
        if (Input.GetKey(KeyCode.E)) { m_Transform.position -= m_Transform.up * climbSpeed * Time.deltaTime; }

        if (bl_GameInput.Jump())
        {
            bl_UtilityHelper.LockCursor((bl_GameInput.IsCursorLocked == false) ? true : false);
        }
    }

    /// <summary>
    /// Sync yaw and pitch state with the current local rotation to avoid snapping.
    /// </summary>
    private void SyncRotationFromTransform()
    {
        Vector3 angles = transform.localEulerAngles;
        rotationX = angles.y;
        rotationY = NormalizePitchFromEulerX(angles.x);
        smoothRotationX = rotationX;
        smoothRotationY = rotationY;
        rotationXVelocity = 0f;
        rotationYVelocity = 0f;
    }

    /// <summary>
    /// Keep the frame-average buffers aligned with inspector configuration.
    /// </summary>
    private void EnsureMouseInputBufferSize()
    {
        int desiredSize = Mathf.Clamp(mouseInputAverageFrames, 1, 30);
        if (mouseInputXFrames != null && mouseInputXFrames.Length == desiredSize) return;

        mouseInputXFrames = new float[desiredSize];
        mouseInputYFrames = new float[desiredSize];
        mouseInputAverageFrames = desiredSize;
        ResetMouseSmoothingState();
    }

    /// <summary>
    /// Reset smoothed mouse history.
    /// </summary>
    private void ResetMouseSmoothingState()
    {
        mouseInputFrameIndex = 0;
        mouseInputFilledFrames = 0;
        mouseInputXTotal = 0f;
        mouseInputYTotal = 0f;
        if (mouseInputXFrames != null) System.Array.Clear(mouseInputXFrames, 0, mouseInputXFrames.Length);
        if (mouseInputYFrames != null) System.Array.Clear(mouseInputYFrames, 0, mouseInputYFrames.Length);
    }

    /// <summary>
    /// Apply moving-average smoothing to raw mouse input.
    /// </summary>
    private void SmoothMouseInput(ref float mouseX, ref float mouseY)
    {
        EnsureMouseInputBufferSize();

        if (mouseInputFilledFrames >= mouseInputXFrames.Length)
        {
            mouseInputXTotal -= mouseInputXFrames[mouseInputFrameIndex];
            mouseInputYTotal -= mouseInputYFrames[mouseInputFrameIndex];
        }
        else
        {
            mouseInputFilledFrames++;
        }

        mouseInputXFrames[mouseInputFrameIndex] = mouseX;
        mouseInputYFrames[mouseInputFrameIndex] = mouseY;
        mouseInputXTotal += mouseX;
        mouseInputYTotal += mouseY;

        mouseInputFrameIndex = (mouseInputFrameIndex + 1) % mouseInputXFrames.Length;

        float invCount = 1f / mouseInputFilledFrames;
        mouseX = mouseInputXTotal * invCount;
        mouseY = mouseInputYTotal * invCount;
    }

    /// <summary>
    /// Convert euler x angle to signed pitch.
    /// </summary>
    private static float NormalizePitchFromEulerX(float xAngle)
    {
        if (xAngle > 180f) xAngle -= 360f;
        return Mathf.Clamp(-xAngle, -90f, 90f);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="active"></param>
    public override void SetActive(bool active)
    {
        gameObject.SetActive(active);
    }

    /// <summary>
    /// 
    /// </summary>
    public override void ResetCamera()
    {
        currentCameraMode = CameraMode.MapPreview;
        if (!gameObject.activeInHierarchy)
        {
            m_Transform.localRotation = origiRotation;
            m_Transform.localPosition = originPosition;
            if (cameraComponent != null) cameraComponent.fieldOfView = defaultFov;
            return;
        }

        StartCoroutine(Transition());
        IEnumerator Transition()
        {
            //smooth transition of the camera position to the original position
            float t = 0.0f;
            while (t < 1.0f)
            {
                t += Time.deltaTime * (Time.timeScale / 0.5f);
                m_Transform.localPosition = Vector3.Lerp(m_Transform.localPosition, originPosition, t);
                m_Transform.localRotation = Quaternion.Lerp(m_Transform.localRotation, origiRotation, t);
                if (cameraComponent != null) cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, defaultFov, t);
                yield return null;
            }
            m_Transform.localPosition = originPosition;
            m_Transform.localRotation = origiRotation;
            SyncRotationFromTransform();
            ResetMouseSmoothingState();
            if (cameraComponent != null) cameraComponent.fieldOfView = defaultFov;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    public override CameraMode GetCameraMode()
    {
        return currentCameraMode;
    }
}