using MFPS.Mobile;
using UnityEngine;

public class bl_TouchPad : bl_MonoBehaviour
{
    public float Vertical { get; private set; }
    public float Horizontal { get; private set; }

    private const float ReferenceFrameDuration = 1f / 60f;
    private int m_TouchID = -1;
    private Vector2 vector;
    private int cachedScreenHeight;
    private float resolutionScale = 1f;

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        CameraRotation();
    }

    /// <summary>
    /// 
    /// </summary>
    void CameraRotation()
    {
        bl_MobileControlSettings settings = bl_MobileControlSettings.Instance;
        m_TouchID = bl_MobileUtility.GetUsableTouch(settings.TouchLookArea);

        float v = 0f, h = 0f;

        if (m_TouchID != -1)
        {
            for (int i = 0, n = Input.touchCount; i < n; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId == m_TouchID)
                {
                    if (t.phase == TouchPhase.Moved)
                    {
                        v = t.deltaPosition.y;
                        h = t.deltaPosition.x;
                    }
                    break;
                }
            }
        }

        Vertical = v;
        Horizontal = h;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="sensitivity"></param>
    /// <returns></returns>
    public Vector2 GetInput(float sensitivity)
    {
        vector.Set(Horizontal, Vertical);
        ApplyTouchResponse();
        vector *= sensitivity * ReferenceFrameDuration;

        return vector;
    }

    private void ApplyTouchResponse()
    {
        bl_MobileControlSettings settings = bl_MobileControlSettings.Instance;
        if (settings.NormalizeTouchInput)
        {
            int screenHeight = Screen.height;
            if (cachedScreenHeight != screenHeight)
            {
                cachedScreenHeight = screenHeight;
                resolutionScale = settings.TouchReferenceHeight / screenHeight;
            }

            vector *= resolutionScale;
        }

        float magnitude = vector.magnitude;
        if (magnitude <= 0f) return;

        float curvePosition = Mathf.Clamp01(magnitude / settings.MaximumCurveSwipeDelta);
        float multiplier = Mathf.Max(0f, settings.TouchResponseCurve.Evaluate(curvePosition));
        vector *= multiplier;
    }

    /// <summary>
    /// Adjusts the movement direction by applying the specified horizontal and vertical influences.
    /// </summary>
    /// <param name="dir">A <see cref="Vector2"/> representing the desired movement direction. The x-component influences horizontal
    /// movement, and the y-component influences vertical movement. Values are clamped between -1 and 1.</param>
    public static void InfluenceMovement(Vector2 dir)
    {
        if (Instance != null)
        {
            Instance.Horizontal = Mathf.Clamp(dir.x, -1, 1);
            Instance.Vertical = Mathf.Clamp(dir.y, -1, 1);
        }
    }

    private static bl_TouchPad m_Instance;
    public static bl_TouchPad Instance
    {
        get
        {
            if (m_Instance == null)
            {
                m_Instance = FindAnyObjectByType(typeof(bl_TouchPad)) as bl_TouchPad;
            }
            return m_Instance;
        }
    }
}
