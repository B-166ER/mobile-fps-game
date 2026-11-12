using UnityEngine;

namespace CustomInMatchShop
{
    public class CIMS_ShopManager : MonoBehaviour
    {
        public static CIMS_ShopManager Instance { get; private set; }

        CIMS_ShopSettings settings;
        CIMS_ShopCatalog catalog;
        CIMS_ShopUI shopUi;
        CIMS_CartButton cartButton;
        CIMS_ThrowableInventory throwableInventory;
        CIMS_ThrowableSelector throwableSelector;

        int wallet;
        float buyWindowEndTime = -1f;
        bool menuOpen;
        bool inputBlockedByShop;
        bool cursorWasLocked;
        readonly System.Collections.Generic.List<Behaviour> pausedCursorGrabbers = new();
        bool roomWalletReset;
        string lastRoomKey = string.Empty;
        bool hasBuyZone;
        bool forceOpen;
        Vector3 buyZoneCenter;
        float buyZoneRadius;

        public int Wallet => wallet;
        public bool BuyWindowOpen => buyWindowEndTime > Time.time && bl_GameManager.IsLocalPlaying;
        public bool InBuyZone => !settings.requireSpawnZone || (hasBuyZone && IsInsideBuyZone());
        public bool CanShop => forceOpen || (settings != null && settings.debugAlwaysAllowShop && bl_GameManager.IsLocalPlaying) || (BuyWindowOpen && InBuyZone);
        public float BuyTimeRemaining => Mathf.Max(0f, buyWindowEndTime - Time.time);
        public CIMS_ShopSettings Settings => settings;
        public CIMS_ShopCatalog Catalog => catalog;
        public bool IsMenuOpen => menuOpen;
        public CIMS_ThrowableInventory Throwables => throwableInventory;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            settings = Resources.Load<CIMS_ShopSettings>("CIMS_ShopSettings");
            catalog = Resources.Load<CIMS_ShopCatalog>("CIMS_ShopCatalog");

            if (settings == null || catalog == null)
            {
                Debug.LogWarning("[CIMS] Missing Resources/CIMS_ShopSettings or CIMS_ShopCatalog. Run Tools/Custom In-Match Shop/Auto-fill Catalog.");
                enabled = false;
                return;
            }

            shopUi = gameObject.AddComponent<CIMS_ShopUI>();
            cartButton = gameObject.AddComponent<CIMS_CartButton>();
            throwableInventory = gameObject.AddComponent<CIMS_ThrowableInventory>();
            throwableSelector = gameObject.AddComponent<CIMS_ThrowableSelector>();
            shopUi.Initialize(this);
            cartButton.Initialize(this);
            throwableInventory.Initialize(this);
            throwableSelector.Initialize(this);
        }

        void OnEnable()
        {
            bl_EventHandler.onMatchStart += OnMatchStart;
            bl_EventHandler.onLocalPlayerSpawn += OnLocalSpawn;
            bl_EventHandler.onLocalPlayerDeath += OnLocalDeath;
            bl_EventHandler.onLocalKill += OnLocalKill;
        }

        void OnDisable()
        {
            bl_EventHandler.onMatchStart -= OnMatchStart;
            bl_EventHandler.onLocalPlayerSpawn -= OnLocalSpawn;
            bl_EventHandler.onLocalPlayerDeath -= OnLocalDeath;
            bl_EventHandler.onLocalKill -= OnLocalKill;
            CloseMenu(setInput: true);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            CloseMenu(setInput: true);
        }

        void Update()
        {
            if (settings == null) return;

            // MFPS pause menu (Leave Room / Back) has priority: close the shop under it and leave the cursor free.
            if (menuOpen && bl_PauseMenuBase.IsMenuOpen)
            {
                cursorWasLocked = false;
                CloseMenu(setInput: true);
            }

            if (menuOpen && !CanShop)
                CloseMenu(setInput: true);

            if (!CanShop)
                cartButton?.SetVisible(false);
            else
                cartButton?.SetVisible(bl_GameManager.IsLocalPlaying);

            bool showThrowables = bl_GameManager.IsLocalPlaying &&
                                  throwableInventory != null &&
                                  throwableInventory.GetTotalCount() > 0;
            throwableSelector?.SetVisible(showThrowables);

            if (CanShop && bl_GameManager.IsLocalPlaying && Input.GetKeyDown(KeyCode.B))
                ToggleMenu();

            if (menuOpen)
                shopUi.Refresh();
        }

        void OnMatchStart()
        {
            ResetWallet();
        }

        void OnLocalSpawn()
        {
            TryResetWalletForNewRoom();
            CaptureBuyZone();
            OpenBuyWindow();
        }

        void OnLocalDeath()
        {
            CloseMenu(setInput: true);
            buyWindowEndTime = -1f;
            hasBuyZone = false;
            cartButton?.SetVisible(false);
            throwableSelector?.SetVisible(false);
        }

        void OnLocalKill(KillInfo info)
        {
            if (info == null || settings == null) return;
            if (!string.IsNullOrEmpty(info.Killer) && !string.IsNullOrEmpty(info.Killed) &&
                info.Killer == info.Killed)
                return;

            wallet += settings.killReward;
            if (menuOpen)
                shopUi.Refresh();
        }

        void TryResetWalletForNewRoom()
        {
            string roomKey = GetRoomKey();
            if (roomKey != lastRoomKey)
            {
                lastRoomKey = roomKey;
                roomWalletReset = false;
            }

            if (roomWalletReset) return;
            roomWalletReset = true;
            ResetWallet();
        }

        static string GetRoomKey()
        {
            if (bl_PhotonNetwork.InRoom && bl_PhotonNetwork.CurrentRoom != null)
                return bl_PhotonNetwork.CurrentRoom.Name ?? "room";
            return "offline";
        }

        /// <summary>Buy zone = the spawn point the local player was just placed at (its Spawn Radius + extra margin).</summary>
        void CaptureBuyZone()
        {
            hasBuyZone = false;
            var refs = bl_GameManager.Instance != null ? bl_GameManager.Instance.LocalPlayerReferences : null;
            if (refs == null) return;

            Vector3 spawnPos = refs.transform.position;
            bl_SpawnPoint nearest = null;
            float best = float.MaxValue;
            foreach (var point in FindObjectsByType<bl_SpawnPoint>(FindObjectsSortMode.None))
            {
                float d = (point.transform.position - spawnPos).sqrMagnitude;
                if (d < best) { best = d; nearest = point; }
            }

            // Use the spawn point only if the player actually spawned in its area; otherwise use the spawn position itself.
            if (nearest != null && Mathf.Sqrt(best) <= nearest.SpawnSpace + 1.5f)
            {
                buyZoneCenter = nearest.transform.position;
                buyZoneRadius = nearest.SpawnSpace + settings.buyZoneExtraRadius;
            }
            else
            {
                buyZoneCenter = spawnPos;
                buyZoneRadius = settings.buyZoneExtraRadius;
            }
            hasBuyZone = true;
        }

        bool IsInsideBuyZone()
        {
            var refs = bl_GameManager.Instance != null ? bl_GameManager.Instance.LocalPlayerReferences : null;
            if (refs == null) return false;
            Vector3 delta = refs.transform.position - buyZoneCenter;
            if (Mathf.Abs(delta.y) > settings.buyZoneMaxHeight) return false;
            delta.y = 0f;
            return delta.sqrMagnitude <= buyZoneRadius * buyZoneRadius;
        }

#if UNITY_EDITOR
        /// <summary>Editor-only: build and show the menu outside a match, for layout previews.</summary>
        public Canvas EditorPreview(int money, float secondsLeft)
        {
            Instance = this; // preview object owns the singleton
            if (shopUi == null) Awake();
            wallet = money;
            buyWindowEndTime = Time.time + secondsLeft;
            shopUi.SetVisible(true);
            shopUi.Refresh();
            return GetComponentInChildren<Canvas>(true);
        }
#endif

        public void ResetWallet()
        {
            wallet = settings.startingMoney;
            shopUi?.Refresh();
        }

        void OpenBuyWindow()
        {
            buyWindowEndTime = Time.time + settings.buyWindowSeconds;
        }

        public void ToggleMenu()
        {
            if (!CanShop || !bl_GameManager.IsLocalPlaying)
                return;

            if (menuOpen)
                CloseMenu(setInput: true);
            else
                OpenMenu();
        }

        /// <summary>Open the shop ignoring buy time and buy zone (testing / manual open). Closing clears it.</summary>
        [ContextMenu("Open Shop Now")]
        public void ForceOpenMenu()
        {
            forceOpen = true;
            OpenMenu();
        }

        public void OpenMenu()
        {
            if (!CanShop || bl_PauseMenuBase.IsMenuOpen) return;
            menuOpen = true;
            BlockGameplayInput(true);
            shopUi.SetVisible(true);
            shopUi.Refresh();
        }

        public void CloseMenu(bool setInput)
        {
            if (!menuOpen && !inputBlockedByShop) return;
            menuOpen = false;
            forceOpen = false;
            shopUi?.SetVisible(false);
            if (setInput)
                BlockGameplayInput(false);
        }

        public bool TryBuy(CIMS_CatalogEntry entry)
        {
            if (entry == null) return false;
            if (!CanShop)
            {
                Debug.Log($"[CIMS] Buy refused: shop closed (window open={BuyWindowOpen}, in zone={InBuyZone}).");
                return false;
            }

            int newBalance = wallet;
            bool bought;
            if (entry.category == CIMS_ShopCategory.Grenades)
            {
                if (throwableInventory == null)
                {
                    Debug.Log("[CIMS] Buy refused: throwable inventory not initialized.");
                    return false;
                }
                bought = throwableInventory.TryPurchase(entry, ref newBalance);
            }
            else
            {
                bought = CIMS_WeaponPurchase.TryPurchase(entry, wallet, settings, out newBalance);
            }

            if (!bought)
                return false;

            wallet = newBalance;
            shopUi.Refresh();
            return true;
        }

        public bl_GunManager GetLocalGunManager()
        {
            return bl_GameManager.Instance?.LocalPlayerReferences?.gunManager;
        }

        // PC: keep the mouse free while the menu is open, even if another script re-locks it this frame.
        void LateUpdate()
        {
            if (!menuOpen) return;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        // Scripts that lock the cursor on click (e.g. the Thorba walk-test controller) are paused while the menu is open.
        static readonly string[] CursorGrabberTypes = { "Thorba.ThorbaWalker, Assembly-CSharp" };

        void PauseCursorGrabbers(bool pause)
        {
            if (pause)
            {
                pausedCursorGrabbers.Clear();
                foreach (var typeName in CursorGrabberTypes)
                {
                    var type = System.Type.GetType(typeName);
                    if (type == null) continue;
                    foreach (var obj in FindObjectsByType(type, FindObjectsSortMode.None))
                    {
                        if (obj is Behaviour b && b.enabled)
                        {
                            b.enabled = false;
                            pausedCursorGrabbers.Add(b);
                        }
                    }
                }
            }
            else
            {
                foreach (var b in pausedCursorGrabbers)
                    if (b != null) b.enabled = true;
                pausedCursorGrabbers.Clear();
            }
        }

        void BlockGameplayInput(bool block)
        {
            if (block && !inputBlockedByShop)
            {
                inputBlockedByShop = true;
                bl_GameData.isChatting = true;
                bl_GameInput.InputFocus = MFPSInputFocus.Interface;
                // PC/editor: a locked cursor sends every click to screen centre, so the cards can't be clicked.
                cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
                bl_UtilityHelper.LockCursor(false);
                PauseCursorGrabbers(true);
            }
            else if (!block && inputBlockedByShop)
            {
                inputBlockedByShop = false;
                bl_GameData.isChatting = false;
                bl_GameInput.InputFocus = MFPSInputFocus.Player;
                PauseCursorGrabbers(false);
                if (cursorWasLocked && bl_GameManager.IsLocalPlaying)
                    bl_UtilityHelper.LockCursor(true);
                cursorWasLocked = false;
            }
        }
    }
}
