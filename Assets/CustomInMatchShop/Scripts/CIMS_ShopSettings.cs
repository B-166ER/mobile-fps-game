using UnityEngine;

namespace CustomInMatchShop
{
    [CreateAssetMenu(fileName = "CIMS_ShopSettings", menuName = "Custom In-Match Shop/Settings")]
    public class CIMS_ShopSettings : ScriptableObject
    {
        public int startingMoney = 5000;
        public int killReward = 1000;
        public float buyWindowSeconds = 90f;

        [Header("Dropping replaced weapons")]
        [Tooltip("Buying a primary while holding one throws the old primary's pickup in front of the player.")]
        public bool dropReplacedPrimary = true;
        [Tooltip("Same for pistols (CS behaviour).")]
        public bool dropReplacedPistol = false;

        [Header("Testing")]
        [Tooltip("Cart button always visible and usable while alive (ignores the 90s window and the spawn zone). Turn OFF for release.")]
        public bool debugAlwaysAllowShop = false;

        [Header("Buy zone (around the spawn point the player spawned at)")]
        [Tooltip("If on, the cart only works near the player's own spawn point.")]
        public bool requireSpawnZone = true;
        [Tooltip("Meters added on top of the spawn point's own Spawn Radius.")]
        public float buyZoneExtraRadius = 4f;
        [Tooltip("Max height difference (m) from the spawn point still counted as inside.")]
        public float buyZoneMaxHeight = 3f;

        [Header("Cart button position")]
        [Tooltip("Offset of the cart button from the HUD Reload button (same anchors/pivot as Reload).")]
        public Vector2 cartOffsetFromReload = new Vector2(-175.7f, 34.7f);

        [Header("Cart button fallback (only if the Reload button isn't found)")]
        public Vector2 cartFallbackAnchorMin = new Vector2(1f, 0f);
        public Vector2 cartFallbackAnchorMax = new Vector2(1f, 0f);
        public Vector2 cartFallbackAnchoredPosition = new Vector2(-90f, 32f);
        public Vector2 cartFallbackSize = new Vector2(56f, 56f);
    }
}
