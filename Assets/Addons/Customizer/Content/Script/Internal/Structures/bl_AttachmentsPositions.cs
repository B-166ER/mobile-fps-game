using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MFPS.Addon.Customizer
{
    [Serializable]
    public class bl_AttachmentsPositions
    {
        [Header("Settings")]
        public float transferSizeMultiplier = 1;

        [Header("Root Attachments")]
        public GameObject BarrelRoot;
        public GameObject OpticsRoot;
        public GameObject FeederRoot;
        public GameObject CylinderRoot;

        [Header("Positions References")]
        public Transform ModelParent;

        public bool useRelativePositions = false;
        public Vector3 barrelRelativePosition = Vector3.zero;
        public Vector3 opticRelativePosition = Vector3.zero;
        public Vector3 gripRelativePosition = Vector3.zero;
        public Vector3 magazineRelativePosition = Vector3.zero;

        [HideInInspector] public Vector3[] defaultPositions = new Vector3[] { Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, };

        /// <summary>
        /// 
        /// </summary>
        public void Init()
        {
            if (BarrelRoot != null)
            {
                defaultPositions[0] = BarrelRoot.transform.localPosition;
            }
            if (OpticsRoot != null)
            {
                defaultPositions[1] = OpticsRoot.transform.localPosition;
            }
            if (FeederRoot != null)
            {
                defaultPositions[2] = FeederRoot.transform.localPosition;
            }
            if (CylinderRoot != null)
            {
                defaultPositions[3] = CylinderRoot.transform.localPosition;
            }
        }

        public void SetRootPosition(int type, float time)
        {
            Transform t = null;
            switch (type)
            {
                case 0:
                    t = BarrelRoot.transform;
                    break;
                case 1:
                    t = OpticsRoot.transform;
                    break;
                case 2:
                    t = FeederRoot.transform;
                    break;
                case 3:
                    t = CylinderRoot.transform;
                    break;
            }

            if (t == null) return;

            Vector3 target = GetRelativePosition(type, true);
            t.localPosition = Vector3.Lerp(defaultPositions[type], target, time);
        }

        public Vector3 GetRelativePosition(int type, bool defaultPos)
        {
            Vector3 basePos;
            switch (type)
            {
                case 0:
                    basePos = defaultPos ? defaultPositions[type] : BarrelRoot.transform.position;
                    return defaultPos ? basePos + barrelRelativePosition : basePos + (BarrelRoot.transform.rotation * barrelRelativePosition);
                case 1:
                    basePos = defaultPos ? defaultPositions[type] : OpticsRoot.transform.position;
                    return defaultPos ? basePos + opticRelativePosition : basePos + (OpticsRoot.transform.rotation * opticRelativePosition);
                case 2:
                    basePos = defaultPos ? defaultPositions[type] : FeederRoot.transform.position;
                    return defaultPos ? basePos + gripRelativePosition : basePos + (FeederRoot.transform.rotation * gripRelativePosition);
                case 3:
                    basePos = defaultPos ? defaultPositions[type] : CylinderRoot.transform.position;
                    return defaultPos ? basePos + magazineRelativePosition : basePos + (CylinderRoot.transform.rotation * magazineRelativePosition);
            }
            return Vector3.zero;
        }

        public void DrawGizmos()
        {
            Gizmos.color = new Color(1.00f, 0.76f, 0.39f, 0.8f);
            const float size = 0.04f;

            if (useRelativePositions)
            {
                Gizmos.DrawSphere(BarrelRoot.transform.position, size);
                Gizmos.DrawSphere(OpticsRoot.transform.position, size);
                Gizmos.DrawSphere(FeederRoot.transform.position, size);
                Gizmos.DrawSphere(CylinderRoot.transform.position, size);

                Gizmos.DrawWireSphere(GetRelativePosition(0, false), size);
                Gizmos.DrawWireSphere(GetRelativePosition(1, false), size);
                Gizmos.DrawWireSphere(GetRelativePosition(2, false), size);
                Gizmos.DrawWireSphere(GetRelativePosition(3, false), size);

#if UNITY_EDITOR
                Handles.DrawDottedLine(GetRelativePosition(0, false), BarrelRoot.transform.position, 3);
                Handles.DrawDottedLine(GetRelativePosition(1, false), OpticsRoot.transform.position, 3);
                Handles.DrawDottedLine(GetRelativePosition(2, false), FeederRoot.transform.position, 3);
                Handles.DrawDottedLine(GetRelativePosition(3, false), CylinderRoot.transform.position, 3);
#endif

                return;
            }
        }
    }
}