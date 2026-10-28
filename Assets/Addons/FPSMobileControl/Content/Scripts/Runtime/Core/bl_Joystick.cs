using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MFPS.Mobile;
using System.Collections.Generic;

public class bl_Joystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("Settings")]
    [Tooltip("Unique name used to retrieve this joystick from code.")]
    public string Name = "movement";
    [Tooltip("Reserved for compatibility with existing joystick configurations.")]
    public bool SmoothReturn = true;
    [Tooltip("Distance the stick can travel, expressed as a ratio of the joystick background size.")]
    [SerializeField, Range(0.1f, 2f)] private float EdgeWidth = 0.5f;
    [Tooltip("Radial input ignored around the joystick center. The remaining range is rescaled so full movement speed remains available.")]
    [SerializeField, Range(0f, 0.9f)] private float deadZone = 0.08f;
    [Tooltip("Maps joystick distance to output magnitude. The recommended curve provides finer low-speed movement while retaining full speed.")]
    [SerializeField]
    private AnimationCurve responseCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 0.35f),
        new Keyframe(1f, 1f));

    [Tooltip("Color applied to the joystick while it is idle.")]
    public Color NormalColor = new Color(1, 1, 1, 1);
    [Tooltip("Color applied to the joystick while it is pressed.")]
    public Color PressColor = new Color(1, 1, 1, 1);
    [Tooltip("Duration of the color transition when the joystick is pressed or released.")]
    [SerializeField, Range(0.1f, 5)] private float Duration = 1;

    [Header("Reference")]
    [Tooltip("RectTransform of the movable joystick handle.")]
    [SerializeField] private RectTransform StickRect;

    //Privates
    private int lastId = -2;
    private Image stickImage;
    private Image backImage;
    private RectTransform backRect;
    private static Dictionary<string, bl_Joystick> cachedJoystickInstances;

    private Vector3 _inputVector;
    public Vector3 InputVector
    {
        get
        {
            return _inputVector;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    void Start()
    {
        if (StickRect == null)
        {
            Debug.LogError("Please add the stick for joystick work!.");
            this.enabled = false;
            return;
        }

        backRect = (RectTransform)transform;
        backImage = GetComponent<Image>();
        if (backImage != null)
        {
            stickImage = StickRect.GetComponent<Image>();
            backImage.CrossFadeColor(NormalColor, 0.1f, true, true);
            stickImage.CrossFadeColor(NormalColor, 0.1f, true, true);
        }
    }

    /// <summary>
    /// When click here event
    /// </summary>
    /// <param name="data"></param>
    public void OnPointerDown(PointerEventData data)
    {
        //Detect if is the default touchID
        if (lastId == -2)
        {
            //then get the current id of the current touch.
            //this for avoid that other touch can take effect in the drag position event.
            //we only need get the position of this touch
            lastId = data.pointerId;
            OnDrag(data);
            if (backImage != null)
            {
                backImage.CrossFadeColor(PressColor, Duration, true, true);
                stickImage.CrossFadeColor(PressColor, Duration, true, true);
            }
            bl_TouchHelper.onMobileButton?.Invoke(FPSMobileButton.MovementJoystick);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="data"></param>
    public void OnDrag(PointerEventData data)
    {
        //If this touch id is the first touch in the event
        if (data.pointerId == lastId)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(backRect, data.position, data.pressEventCamera, out Vector2 pos))
            {
                Rect rect = backRect.rect;
                float halfWidth = rect.width * 0.5f;
                float halfHeight = rect.height * 0.5f;
                Vector2 centeredPosition = pos - rect.center;
                Vector2 normalized = new Vector2(centeredPosition.x / halfWidth, centeredPosition.y / halfHeight);
                normalized = Vector2.ClampMagnitude(normalized, 1f);

                Vector2 output = ApplyResponse(normalized);
                _inputVector.Set(output.x, 0f, output.y);
                StickRect.anchoredPosition = new Vector2(normalized.x * rect.width * EdgeWidth, normalized.y * rect.height * EdgeWidth);
            }
        }
    }

    private Vector2 ApplyResponse(Vector2 input)
    {
        float magnitude = input.magnitude;
        if (magnitude <= deadZone) return Vector2.zero;

        float normalizedMagnitude = (magnitude - deadZone) / (1f - deadZone);
        float outputMagnitude = Mathf.Clamp01(responseCurve.Evaluate(normalizedMagnitude));
        return input * (outputMagnitude / magnitude);
    }

    /// <summary>
    /// When touch is Up
    /// </summary>
    /// <param name="data"></param>
    public void OnPointerUp(PointerEventData data)
    {
        //leave the default id again
        if (data.pointerId == lastId)
        {
            //-2 due -1 is the first touch id
            lastId = -2;
            StickRect.anchoredPosition = Vector3.zero;
            _inputVector = Vector3.zero;
            if (backImage != null)
            {
                backImage.CrossFadeColor(NormalColor, Duration, true, true);
                stickImage.CrossFadeColor(NormalColor, Duration, true, true);
            }
        }
    }

    /// <summary>
    /// Get the touch by the store touchID 
    /// </summary>
    public int GetTouchID
    {
        get
        {
            //find in all touches
            for (int i = 0, count = Input.touchCount; i < count; i++)
            {
                if (Input.GetTouch(i).fingerId == lastId)
                {
                    return i;
                }
            }
            return -1;
        }
    }

    /// <summary>
    /// Value Horizontal of the Joystick
    /// Get this for get the horizontal value of joystick
    /// </summary>
    public float Horizontal
    {
        get
        {
            return _inputVector.x;
        }
    }

    /// <summary>
    /// Value Vertical of the Joystick
    /// Get this for get the vertical value of joystick
    /// </summary>
    public float Vertical
    {
        get
        {
            return _inputVector.z;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitMethod()
    {
        cachedJoystickInstances = new Dictionary<string, bl_Joystick>();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="joystickName"></param>
    /// <returns></returns>
    public static bl_Joystick Get(string joystickName)
    {
        if (cachedJoystickInstances == null) cachedJoystickInstances = new Dictionary<string, bl_Joystick>();
        if (cachedJoystickInstances.ContainsKey(joystickName)) return cachedJoystickInstances[joystickName];

#if UNITY_6000_4_OR_NEWER
        var all = UnityEngine.Object.FindObjectsByType<bl_Joystick>();
#else
        var all = Object.FindObjectsByType<bl_Joystick>(FindObjectsSortMode.None);
#endif
        foreach (var joystick in all)
        {
            if (cachedJoystickInstances.ContainsKey(joystickName)) continue;

            cachedJoystickInstances.Add(joystick.Name, joystick);
        }
        if (cachedJoystickInstances.ContainsKey(joystickName)) return cachedJoystickInstances[joystickName];

        return null;
    }
}
