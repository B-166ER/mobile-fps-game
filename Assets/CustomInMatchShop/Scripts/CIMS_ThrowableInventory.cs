using System.Collections;
using System.Collections.Generic;
using CustomWeaponSystem;
using UnityEngine;

namespace CustomInMatchShop
{
    public class CIMS_ThrowableInventory : MonoBehaviour
    {
        const float AutoSelectDelay = 0.6f;
        const int MfpsPickupAmmoCap = 4;

        sealed class TypeState
        {
            public int count;
            public int bonusCount;
        }

        CIMS_ShopManager manager;
        readonly Dictionary<int, TypeState> types = new();
        int selectedResolvedId = -1;
        Vector3 lastPlayerPosition;
        float selectedBecameEmptyTime = -1f;
        int grenadeSlot = 2;
        int lastSyncedSlotAmmo = -1;
        Coroutine spawnCoroutine;
        int lastNonGrenadeSlot = 0;
        float throwHandledAt = -1f;      // time of the last normal (held) throw still waiting for follow-up
        const float AfterThrowDelay = 0.3f;
        const float AfterThrowTimeout = 2f;

        public int SelectedResolvedId => selectedResolvedId;

        public int GetSelectedTypeCount()
        {
            if (selectedResolvedId < 0 || !types.TryGetValue(selectedResolvedId, out var state))
                return 0;
            return state.count;
        }

        public void Initialize(CIMS_ShopManager shopManager)
        {
            manager = shopManager;
            grenadeSlot = CIMS_WeaponSlots.GetLoadoutSlot(GunType.Grenade);
        }

        void OnEnable()
        {
            bl_EventHandler.onLocalPlayerSpawn += OnLocalSpawn;
            bl_EventHandler.onLocalPlayerDeath += OnLocalDeath;
        }

        void OnDisable()
        {
            bl_EventHandler.onLocalPlayerSpawn -= OnLocalSpawn;
            bl_EventHandler.onLocalPlayerDeath -= OnLocalDeath;
            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);
        }

        void OnLocalSpawn()
        {
            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);
            spawnCoroutine = StartCoroutine(SpawnSetupRoutine());
        }

        void OnLocalDeath()
        {
            DropInventoryOnDeath();
            ClearInventory();
        }

        IEnumerator SpawnSetupRoutine()
        {
            ClearInventory();
            yield return null;

            var gunManager = manager?.GetLocalGunManager();
            int waitFrames = 0;
            while (gunManager == null || gunManager.PlayerEquip == null || gunManager.PlayerEquip.Count <= grenadeSlot)
            {
                yield return null;
                gunManager = manager?.GetLocalGunManager();
                if (++waitFrames > 180)
                    yield break;
            }

            var slotGun = gunManager.PlayerEquip[grenadeSlot];
            if (slotGun == null || slotGun.Info.Type != GunType.Grenade)
            {
                spawnCoroutine = null;
                yield break;
            }

            int resolvedId = slotGun.GunID;
            int freeCount = Mathf.Max(1, manager.Settings != null ? manager.Settings.freeSpawnGrenadeCount : 1);
            ApplyAmmoToGun(slotGun, freeCount);

            var state = GetOrCreate(resolvedId);
            state.count = freeCount;
            state.bonusCount = freeCount;
            selectedResolvedId = resolvedId;
            selectedBecameEmptyTime = -1f;
            lastSyncedSlotAmmo = freeCount;
            spawnCoroutine = null;
        }

        void Update()
        {
            if (!bl_GameManager.IsLocalPlaying || manager == null)
                return;

            var gunManager = manager.GetLocalGunManager();
            if (gunManager == null)
                return;

            lastPlayerPosition = gunManager.transform.position;
            if (spawnCoroutine != null) return; // wait until the free spawn grenade is set up

            int cur = gunManager.currentWeaponIndex;
            if (cur != grenadeSlot && gunManager.PlayerEquip != null && cur >= 0 && cur < gunManager.PlayerEquip.Count && gunManager.PlayerEquip[cur] != null)
                lastNonGrenadeSlot = cur;

            PollSlotSync(gunManager);
            HandleAfterThrow(gunManager);
            if (throwHandledAt < 0f)
                TryAutoSelectNextType(gunManager);
        }

        public int GetTotalCount()
        {
            int total = 0;
            foreach (var pair in types)
                total += pair.Value.count;
            return total;
        }

        public int GetTypeCount(int catalogGunId)
        {
            int resolved = CWS_Resolver.Resolve(catalogGunId);
            return types.TryGetValue(resolved, out var state) ? state.count : 0;
        }

        public int GetBoughtCount(int catalogGunId)
        {
            int resolved = CWS_Resolver.Resolve(catalogGunId);
            if (!types.TryGetValue(resolved, out var state))
                return 0;
            return Mathf.Max(0, state.count - state.bonusCount);
        }

        public int GetDistinctTypesWithCount()
        {
            int n = 0;
            foreach (var pair in types)
            {
                if (pair.Value.count > 0)
                    n++;
            }
            return n;
        }

        public static int GetMaxCarryForEntry(CIMS_CatalogEntry entry)
        {
            if (entry == null)
                return 1;
            return entry.maxCarry > 0 ? entry.maxCarry : 1;
        }

        public int SumBoughtAcrossTypes()
        {
            int sum = 0;
            foreach (var pair in types)
                sum += Mathf.Max(0, pair.Value.count - pair.Value.bonusCount);
            return sum;
        }

        public bool CanBuy(CIMS_CatalogEntry entry)
        {
            if (entry == null || entry.category != CIMS_ShopCategory.Grenades)
                return false;

            int maxCarry = GetMaxCarryForEntry(entry);
            if (GetBoughtCount(entry.gunId) >= maxCarry)
                return false;

            int maxTotal = manager.Settings != null ? manager.Settings.maxThrowablesTotal : 4;
            return SumBoughtAcrossTypes() < maxTotal;
        }

        public bool TryPurchase(CIMS_CatalogEntry entry, ref int wallet)
        {
            if (entry == null || entry.category != CIMS_ShopCategory.Grenades)
            {
                Debug.Log("[CIMS] Buy refused: not a grenade catalog entry.");
                return false;
            }

            if (!CanBuy(entry))
            {
                Debug.Log($"[CIMS] Buy refused: grenade limit (per-type or total {manager.Settings?.maxThrowablesTotal ?? 4}).");
                return false;
            }

            if (wallet < entry.price)
            {
                Debug.Log($"[CIMS] Buy refused: not enough money ({wallet} < {entry.price}).");
                return false;
            }

            var gunManager = manager.GetLocalGunManager();
            if (gunManager == null)
            {
                Debug.Log("[CIMS] Buy refused: local player has no bl_GunManager.");
                return false;
            }

            int resolvedId = CWS_Resolver.Resolve(entry.gunId);
            var weapon = gunManager.GetWeapon(resolvedId);
            if (weapon == null)
            {
                Debug.Log($"[CIMS] Buy refused: weapon id {resolvedId} is not in the local player's FP weapon list.");
                return false;
            }

            var state = GetOrCreate(resolvedId);
            state.count++;

            bool hasActiveSelection = selectedResolvedId >= 0 &&
                                      types.TryGetValue(selectedResolvedId, out var activeSel) &&
                                      activeSel.count > 0;

            if (selectedResolvedId == resolvedId && hasActiveSelection)
            {
                var slotGun = GetSlotGrenade(gunManager);
                if (slotGun != null && slotGun.GunID == resolvedId)
                {
                    ApplyAmmoToGun(slotGun, state.count);
                    lastSyncedSlotAmmo = state.count;
                }
                else
                    EquipTypeInSlot(gunManager, weapon, state.count);
            }
            else if (!hasActiveSelection)
            {
                selectedResolvedId = resolvedId;
                selectedBecameEmptyTime = -1f;
                EquipTypeInSlot(gunManager, weapon, state.count);
            }

            wallet -= entry.price;
            Debug.Log($"[CIMS] Bought throwable {weapon.Info.Name} (id {resolvedId}), count={state.count}, balance ${wallet}.");
            return true;
        }

        public void CycleToNextType()
        {
            if (manager?.Catalog?.entries == null)
                return;

            var gunManager = manager.GetLocalGunManager();
            if (gunManager == null)
                return;

            int current = selectedResolvedId;
            bool started = false;

            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var entry in manager.Catalog.entries)
                {
                    if (entry == null || entry.category != CIMS_ShopCategory.Grenades)
                        continue;

                    int resolved = CWS_Resolver.Resolve(entry.gunId);
                    if (!types.TryGetValue(resolved, out var state) || state.count <= 0)
                        continue;

                    if (current < 0)
                    {
                        SelectAndEquip(gunManager, resolved, state);
                        return;
                    }

                    if (!started)
                    {
                        if (resolved == current)
                            started = true;
                        continue;
                    }

                    SelectAndEquip(gunManager, resolved, state);
                    return;
                }
            }
        }

        void SelectAndEquip(bl_GunManager gunManager, int resolvedId, TypeState state)
        {
            selectedResolvedId = resolvedId;
            selectedBecameEmptyTime = -1f;
            var weapon = gunManager.GetWeapon(resolvedId);
            if (weapon == null)
                return;
            EquipTypeInSlot(gunManager, weapon, state.count);
        }

        void PollSlotSync(bl_GunManager gunManager)
        {
            var slotGun = GetSlotGrenade(gunManager);
            if (slotGun == null)
                return;

            int slotResolved = slotGun.GunID;
            int ammo = GetGunTotalAmmo(slotGun);

            if (slotResolved != selectedResolvedId)
            {
                HandleExternalSlotChange(gunManager, slotGun, slotResolved, ammo);
                return;
            }

            if (selectedResolvedId < 0 || !types.TryGetValue(selectedResolvedId, out var state))
                return;

            if (ammo < state.count)
            {
                int thrown = state.count - ammo;
                state.count = ammo;
                state.bonusCount = Mathf.Max(0, state.bonusCount - thrown);
                if (gunManager.currentWeaponIndex == grenadeSlot && gunManager.CanSwich)
                    throwHandledAt = Time.time;
                if (state.count <= 0)
                    selectedBecameEmptyTime = Time.time;
            }
            else if (ammo > state.count)
            {
                state.count = ammo;
            }

            lastSyncedSlotAmmo = ammo;
        }

        void HandleExternalSlotChange(bl_GunManager gunManager, bl_Gun slotGun, int slotResolved, int ammo)
        {
            if (selectedResolvedId >= 0 && types.TryGetValue(selectedResolvedId, out var oldState))
            {
                oldState.count = 0;
                oldState.bonusCount = 0;
            }

            var newState = GetOrCreate(slotResolved);
            int existing = newState.count;
            newState.count = existing + ammo;
            newState.bonusCount = Mathf.Min(newState.bonusCount, newState.count);

            selectedResolvedId = slotResolved;
            selectedBecameEmptyTime = newState.count <= 0 ? Time.time : -1f;
            ApplyAmmoToGun(slotGun, newState.count);
            lastSyncedSlotAmmo = newState.count;
        }

        /// <summary>
        /// After a normal throw while holding the grenade slot:
        /// same type left -> reload it; else another type left -> put it in hand; else -> back to the last used weapon.
        /// </summary>
        void HandleAfterThrow(bl_GunManager gunManager)
        {
            if (throwHandledAt < 0f) return;
            float since = Time.time - throwHandledAt;
            if (since < AfterThrowDelay) return;
            if (since > AfterThrowTimeout) { throwHandledAt = -1f; return; }

            bool holding = gunManager.currentWeaponIndex == grenadeSlot;
            types.TryGetValue(selectedResolvedId, out var sel);
            int selCount = sel != null ? sel.count : 0;
            var slotGun = GetSlotGrenade(gunManager);

            // 1) more of the same type: reload (MFPS does it itself when AutoReload is on)
            if (selCount > 0)
            {
                if (holding && slotGun != null && !slotGun.AutoReload && slotGun.bulletsLeft <= 0 && slotGun.RemainingClips > 0 && !slotGun.isReloading)
                    slotGun.Reload(0f);
                throwHandledAt = -1f;
                return;
            }

            // 2) another type: put it in hand
            int next = FindNextTypeWithCount();
            if (next >= 0 && types.TryGetValue(next, out var nextState))
            {
                if (holding)
                {
                    SelectAndEquip(gunManager, next, nextState); // ChangeToInstant while holding
                }
                else
                {
                    // MFPS already returned to the previous weapon: slot the next type and draw it.
                    SelectAndEquip(gunManager, next, nextState);
                    TrySwitchTo(gunManager, grenadeSlot);
                }
                throwHandledAt = -1f;
                return;
            }

            // 3) nothing left: back to the last used primary/secondary/melee
            if (!holding) { throwHandledAt = -1f; return; }
            if (TrySwitchTo(gunManager, lastNonGrenadeSlot))
                throwHandledAt = -1f; // otherwise retry next frame until timeout
        }

        int FindNextTypeWithCount()
        {
            foreach (var pair in types)
                if (pair.Key != selectedResolvedId && pair.Value.count > 0)
                    return pair.Key;
            return -1;
        }

        static bool TrySwitchTo(bl_GunManager gunManager, int slot)
        {
            if (gunManager.PlayerEquip == null || slot < 0 || slot >= gunManager.PlayerEquip.Count || gunManager.PlayerEquip[slot] == null)
                return false;
            if (gunManager.currentWeaponIndex == slot) return true;
            bool wasChatting = bl_GameData.isChatting;
            bl_GameData.isChatting = false;
            gunManager.ChangeCurrentWeaponTo(slot);
            bl_GameData.isChatting = wasChatting;
            return gunManager.currentWeaponIndex == slot;
        }

        void TryAutoSelectNextType(bl_GunManager gunManager)
        {
            if (selectedResolvedId >= 0 && types.TryGetValue(selectedResolvedId, out var sel) && sel.count > 0)
                return;

            int nextResolved = -1;
            foreach (var pair in types)
            {
                if (pair.Value.count > 0)
                {
                    nextResolved = pair.Key;
                    break;
                }
            }

            if (nextResolved < 0)
                return;

            bool holdingGrenade = gunManager.currentWeaponIndex == grenadeSlot;
            if (holdingGrenade)
            {
                if (selectedBecameEmptyTime < 0f || Time.time - selectedBecameEmptyTime < AutoSelectDelay)
                    return;
            }

            if (types.TryGetValue(nextResolved, out var nextState))
                SelectAndEquip(gunManager, nextResolved, nextState);
        }

        void EquipTypeInSlot(bl_GunManager gunManager, bl_Gun weapon, int count)
        {
            weapon.Setup(initial: true);
            ApplyAmmoToGun(weapon, count);
            bool holdingGrenadeSlot = gunManager.currentWeaponIndex == grenadeSlot;

            var previous = gunManager.PlayerEquip != null && gunManager.PlayerEquip.Count > grenadeSlot
                ? gunManager.PlayerEquip[grenadeSlot]
                : null;
            if (previous != null && previous != weapon && !holdingGrenadeSlot)
                previous.gameObject.SetActive(false);

            gunManager.AddWeaponToSlot(grenadeSlot, weapon, addSlotIfNotExist: true, fireEvents: false);

            if (holdingGrenadeSlot)
            {
                gunManager.ChangeToInstant(weapon);
                bl_EventHandler.ChangeWeaponEvent(weapon.GunID);
                bl_EventHandler.Player.onLocalEquipamentChanged?.Invoke();
            }

            lastSyncedSlotAmmo = count;
        }

        void DropInventoryOnDeath()
        {
            var gunManager = manager?.GetLocalGunManager();
            var pickupManager = bl_GunPickUpManagerBase.Instance;
            if (gunManager == null || pickupManager == null)
                return;

            bool dropHeldOnDeath = bl_GameData.CoreSettings.DropWeaponOnDeath &&
                                   gunManager.currentWeaponIndex == grenadeSlot;

            Transform view = gunManager.transform;
            Vector3 forward = view.forward;
            int dropIndex = 0;

            foreach (var pair in types)
            {
                if (pair.Value.count <= 0)
                    continue;
                if (dropHeldOnDeath && pair.Key == selectedResolvedId)
                    continue;

                int count = pair.Value.count;
                int clipData = Mathf.Clamp(count - 1, 0, MfpsPickupAmmoCap);
                int bulletData = Mathf.Clamp(1, 0, MfpsPickupAmmoCap);

                Vector2 spread = Random.insideUnitCircle * 0.35f;
                Vector3 origin = lastPlayerPosition + view.right * spread.x + view.up * 0.15f + Vector3.up * spread.y * 0.1f;
                Vector3 dir = (forward + view.right * spread.x * 0.2f + Vector3.up * spread.y * 0.05f).normalized;

                pickupManager.ThrowGun(new bl_GunPickUpManagerBase.ThrowData
                {
                    GunID = pair.Key,
                    Origin = origin + forward * (0.4f + dropIndex * 0.15f),
                    Direction = dir,
                    Data = new[] { clipData, bulletData },
                    AutoDestroy = false,
                    WeaponType = GunType.Grenade,
                });
                dropIndex++;
            }
        }

        void ClearInventory()
        {
            throwHandledAt = -1f;
            types.Clear();
            selectedResolvedId = -1;
            selectedBecameEmptyTime = -1f;
            lastSyncedSlotAmmo = -1;
        }

        TypeState GetOrCreate(int resolvedId)
        {
            if (!types.TryGetValue(resolvedId, out var state))
            {
                state = new TypeState();
                types[resolvedId] = state;
            }
            return state;
        }

        static bl_Gun GetSlotGrenade(bl_GunManager gunManager)
        {
            int slot = CIMS_WeaponSlots.GetLoadoutSlot(GunType.Grenade);
            if (gunManager.PlayerEquip == null || gunManager.PlayerEquip.Count <= slot)
                return null;
            var gun = gunManager.PlayerEquip[slot];
            return gun != null && gun.Info.Type == GunType.Grenade ? gun : null;
        }

        static int GetGunTotalAmmo(bl_Gun gun)
        {
            return gun.bulletsLeft + gun.RemainingClips;
        }

        static void ApplyAmmoToGun(bl_Gun gun, int count)
        {
            count = Mathf.Max(0, count);
            gun.bulletsLeft = Mathf.Min(1, count);
            gun.RemainingClips = count - gun.bulletsLeft;
        }
    }
}
