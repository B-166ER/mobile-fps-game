using UnityEngine;

namespace Thorba
{
    /// <summary>
    /// Callout zones (the HUD location name, like "Rampart Road"). Each zone is a polygon on the XZ plane
    /// with a height band; when zones overlap, the smallest one wins (e.g. "Iwan" inside "B Site").
    /// </summary>
    public class ThorbaCallouts : MonoBehaviour
    {
        public ZoneData[] zones;

        public string GetCallout(Vector3 p)
        {
            ZoneData best = null;
            foreach (var zone in zones)
            {
                if (p.y < zone.yMin - 1.5f || p.y > zone.yMax + 2.5f) continue;
                if (!Inside(zone.points, p.x, p.z)) continue;
                if (best == null || zone.area < best.area) best = zone;
            }
            return best != null ? best.name : "";
        }

        static bool Inside(V2[] poly, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].z > z) != (poly[j].z > z) &&
                    x < (poly[j].x - poly[i].x) * (z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (zones == null) return;
            Gizmos.color = new Color(1f, 0.82f, 0.25f, 0.9f);
            foreach (var zone in zones)
            {
                float y = zone.yMax + 0.1f;
                Vector3 c = Vector3.zero;
                for (int i = 0; i < zone.points.Length; i++)
                {
                    var a = zone.points[i];
                    var b = zone.points[(i + 1) % zone.points.Length];
                    Gizmos.DrawLine(new Vector3(a.x, y, a.z), new Vector3(b.x, y, b.z));
                    c += new Vector3(a.x, y, a.z);
                }
                UnityEditor.Handles.Label(c / zone.points.Length, zone.name);
            }
        }
#endif
    }
}
