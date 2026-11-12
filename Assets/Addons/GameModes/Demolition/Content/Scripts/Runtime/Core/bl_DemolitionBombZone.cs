using UnityEngine;

namespace MFPS.GameModes.Demolition
{
    public class bl_DemolitionBombZone : MonoBehaviour
    {
        [Tooltip("Display name for this bomb site (for example A, B, C). Used in plant announcements and UI.")]
        public string ZoneName = "A";

        private void OnTriggerEnter(Collider other)
        {
            if (other.isLocalPlayerCollider())
            {
                // Site enter/exit is handled locally then mirrored through gameplay state events.
                bl_Demolition.Instance.OnEnterInZone(true, this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.isLocalPlayerCollider())
            {
                bl_Demolition.Instance.OnEnterInZone(false, this);
            }
        }
    }
}