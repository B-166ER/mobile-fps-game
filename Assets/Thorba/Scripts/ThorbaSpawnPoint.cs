using UnityEngine;

namespace Thorba
{
    public enum Team { T, CT }

    /// <summary>A team spawn point. Forward (+Z) is the facing direction at round start.</summary>
    public class ThorbaSpawnPoint : MonoBehaviour
    {
        public Team team;

        void OnDrawGizmos()
        {
            Gizmos.color = team == Team.T ? new Color(0.89f, 0.6f, 0.18f) : new Color(0.31f, 0.5f, 0.88f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.915f, new Vector3(0.8f, 1.83f, 0.8f));
            var eye = transform.position + Vector3.up * 1.5f;
            Gizmos.DrawLine(eye, eye + transform.forward * 0.9f);
        }
    }
}
