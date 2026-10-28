using UnityEngine;

namespace Thorba
{
    /// <summary>Plant zone. The BoxCollider is a trigger; use Contains() from your bomb logic.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ThorbaBombSite : MonoBehaviour
    {
        public string siteName = "A";

        public bool Contains(Vector3 worldPoint)
        {
            var box = GetComponent<BoxCollider>();
            var p = transform.InverseTransformPoint(worldPoint) - box.center;
            var h = box.size * 0.5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.84f, 0.2f, 0.16f, 0.22f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.84f, 0.2f, 0.16f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
