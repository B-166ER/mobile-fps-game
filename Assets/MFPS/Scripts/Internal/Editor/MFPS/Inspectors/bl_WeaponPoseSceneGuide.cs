using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws a shared third-person weapon alignment guide for MFPS IK setup tools.
/// </summary>
internal static class bl_WeaponPoseSceneGuide
{
    private static readonly Color AimLineColor = new(1f, 0.72f, 0.08f, 0.9f);
    private static readonly Color WeaponForwardColor = new(1f, 0.38f, 0.06f, 0.8f);
    private static readonly Vector3[] LinePoints = new Vector3[2];

    public static void Draw(bl_NetworkGun weapon, bl_PlayerReferences playerReferences)
    {
        if (weapon == null || playerReferences == null || playerReferences.playerCamera == null) return;

        Transform cameraTransform = playerReferences.playerCamera.transform;
        Transform firePoint = weapon.GetFirePoint();
        Vector3 origin = firePoint.position;
        Vector3 target = cameraTransform.position + (cameraTransform.forward * 25f);
        Vector3 aimDirection = target - origin;
        if (aimDirection.sqrMagnitude <= 0.0001f) return;

        CompareFunction previousZTest = Handles.zTest;
        Color previousColor = Handles.color;
        Handles.zTest = CompareFunction.LessEqual;

        LinePoints[0] = origin;
        LinePoints[1] = target;
        Handles.color = AimLineColor;
        Handles.DrawAAPolyLine(3f, LinePoints);
        Handles.DrawDottedLine(origin, target, 6f);

        float originSize = HandleUtility.GetHandleSize(origin);
        Quaternion aimRotation = Quaternion.LookRotation(aimDirection.normalized, cameraTransform.up);
        Handles.ConeHandleCap(0, origin + (aimDirection.normalized * originSize * 0.3f), aimRotation, originSize * 0.09f, EventType.Repaint);

        float markerSize = Mathf.Min(0.3f, HandleUtility.GetHandleSize(target) * 0.06f);
        Handles.DrawWireDisc(target, cameraTransform.forward, markerSize);
        Handles.DrawLine(target - (cameraTransform.right * markerSize), target + (cameraTransform.right * markerSize));
        Handles.DrawLine(target - (cameraTransform.up * markerSize), target + (cameraTransform.up * markerSize));

        Handles.color = WeaponForwardColor;
        Vector3 weaponForwardEnd = origin + (firePoint.forward * originSize * 0.8f);
        Handles.DrawAAPolyLine(2f, origin, weaponForwardEnd);
        Handles.ArrowHandleCap(0, weaponForwardEnd, Quaternion.LookRotation(firePoint.forward), originSize * 0.12f, EventType.Repaint);

        Handles.color = previousColor;
        Handles.zTest = previousZTest;
    }
}
