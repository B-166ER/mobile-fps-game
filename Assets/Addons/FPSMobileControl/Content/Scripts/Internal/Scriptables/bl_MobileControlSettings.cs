using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MobileControlSettings", menuName = "MFPS/Mobile/Settings")]
public class bl_MobileControlSettings : ScriptableObject
{
    [Header("Touch Look Settings")]
    [Tooltip("Limits camera-look touch ownership to this normalized screen area. The recommended default uses the right half of the screen.")]
    [SerializeField] private Rect touchLookArea = new Rect(0.5f, 0f, 0.5f, 1f);
    [Tooltip("Normalizes swipe distance against a reference screen height for consistent camera response across resolutions.")]
    [SerializeField] private bool normalizeTouchInput = true;
    [Tooltip("Screen height used as the baseline for touch-look input normalization.")]
    [SerializeField, Min(1f)] private float touchReferenceHeight = 1080f;
    [Tooltip("Swipe speed in normalized reference pixels that maps to the end of the touch response curve.")]
    [SerializeField, Min(1f)] private float maximumCurveSwipeDelta = 100f;
    [Tooltip("Multiplier applied by swipe speed. The recommended curve favors precision on slow swipes and faster turning on quick swipes.")]
    [SerializeField] private AnimationCurve touchResponseCurve = new AnimationCurve(
        new Keyframe(0f, 0.55f),
        new Keyframe(0.35f, 0.8f),
        new Keyframe(1f, 1.35f));

    [Tooltip("Automatically enters aim mode while the fire control is held for supported weapon types.")]
    [LovattoToogle] public bool autoAimWhenFire = false;
    [Tooltip("Uses tap-to-scope-and-fire behavior for sniper weapons.")]
    [LovattoToogle] public bool autoAimForSniper = true;
    [Tooltip("Disables weapon recoil for mobile players.")]
    [LovattoToogle] public bool disableRecoil = true;
    [Tooltip("Automatically fires when the crosshair is held over a valid enemy target.")]
    [LovattoToogle] public bool AutoWeaponFire = false;
    [Tooltip("Weapon types allowed to use automatic aim while firing.")]
    public List<GunType> autoAimWeaponTypes;

    [Header("Auto Fire Settings")]
    [Tooltip("Time the crosshair must remain over an enemy before automatic fire begins.")]
    [Min(0f)] public float autoFireDelay = 0.5f;
    [Tooltip("Maximum distance at which automatic fire can detect an enemy.")]
    [Min(0f)] public float detectRange = 50;
    [Tooltip("Multiplier applied to the automatic-fire detection range for sniper weapons.")]
    [Range(1, 7)] public float SniperRangeMultiplier = 3;

    public Rect TouchLookArea => touchLookArea;
    public bool NormalizeTouchInput => normalizeTouchInput;
    public float TouchReferenceHeight => touchReferenceHeight;
    public float MaximumCurveSwipeDelta => maximumCurveSwipeDelta;
    public AnimationCurve TouchResponseCurve => touchResponseCurve;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="gunType"></param>
    /// <returns></returns>
    public static bool CanAutoAimWeaponType(GunType gunType)
    {
        if (Instance == null) return false;

        return Instance.autoAimWeaponTypes.Contains(gunType);
    }

    private static bl_MobileControlSettings instance;
    public static bl_MobileControlSettings Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<bl_MobileControlSettings>("MobileControlSettings");
            }
            return instance;
        }
    }
}
