using UnityEngine;

public class bl_MFPSMobileControl
{
    /// <summary>
    /// 
    /// </summary>
    public static bool HandleWeaponFireInput(bl_Gun weapon)
    {
        if (bl_MobileControlSettings.Instance.AutoWeaponFire && bl_AutoWeaponFire.Instance != null)
        {
            HandleAutoFire(weapon);
        }

        if (bl_UtilityHelper.isMobile)
        {
            weapon.isAiming = bl_TouchHelper.Instance.isAim && weapon.CanAiming;

            if (weapon.WeaponType == GunType.Machinegun && bl_TouchHelper.Instance != null)
            {
                if (bl_TouchHelper.Instance.FireDown && weapon.CanFire)
                {
                    weapon.LoopFire();
                    bl_AutoWeaponFire.OnManualFire();
                }

                if (!bl_MobileControlSettings.Instance.AutoWeaponFire)
                {
                    weapon.isFiring = (bl_TouchHelper.Instance.FireDown && weapon.CanFire);

                }
            }
            return true;
        }

        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="weapon"></param>
    static void HandleAutoFire(bl_Gun weapon)
    {
        if (!weapon.CanFire || !bl_AutoWeaponFire.RuntimeAutoFire) return;

#if MFPSM
        bool fireDown = bl_AutoWeaponFire.Instance.Fire();
        weapon.isFiring = fireDown;
        if (fireDown)
        {
            if (weapon.WeaponType == GunType.Machinegun)
                weapon.LoopFire();
            else
                weapon.SingleFire();
        }
#endif
    }

    public static Vector2 GetMovementAxis()
    {
        var th = bl_TouchHelper.Instance;
        if (th == null || th.movementJoystick == null) return Vector2.zero;

        return new Vector2(th.movementJoystick.Horizontal, th.movementJoystick.Vertical);
    }
}