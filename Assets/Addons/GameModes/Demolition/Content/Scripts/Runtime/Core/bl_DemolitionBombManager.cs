using System.Collections;
using UnityEngine;
using HashTable = ExitGames.Client.Photon.Hashtable;

namespace MFPS.GameModes.Demolition
{
    public class bl_DemolitionBombManager : bl_PhotonHelper
    {
        [Header("References")]
        [Tooltip("Runtime bomb instance controller for pickup/plant/defuse state.")]
        public bl_DemolitionBomb Bomb;
        [Tooltip("Explosion effect prefab spawned when detonation is completed.")]
        public GameObject ExplosionPrefab;

        private GameObject backupBomb;

        public int carrierActorNumber { get; set; }
        public bool isPlating { get; set; }
        public float detonationTime { get; set; }

        public bool isPlantButtonPressed { get; set; }
        public bool isDefuseButtonPressed { get; set; }

        public enum CancelOpCause
        {
            PlayerDeath,
            PlayerInput,
            GameReset
        }

        private GameObject armInstance;
        private Collider bombCollider;
        private bool isPlantingInProgress;
        private bool isDefusingInProgress;
        private Coroutine detonationCountdownRoutine;

        private void Awake()
        {
            backupBomb = Instantiate(Bomb.gameObject, Bomb.transform.position, Bomb.transform.rotation);
            backupBomb.transform.SetParent(transform);
            backupBomb.GetComponent<bl_DemolitionBomb>().ManualDisable();
            backupBomb.SetActive(false);
        }

        /// <summary>
        /// 
        /// </summary>
        private void Update()
        {
            InputControl();
        }

        /// <summary>
        /// 
        /// </summary>
        void InputControl()
        {
            if (bl_UtilityHelper.isMobile) return;

            // Hold-input workflow:
            // - Interact held => start/continue operation
            // - Interact up => cancel operation
            // Guards in PlantBomb/DefuseBomb prevent coroutine stacking.
            if (canLocalPlant && GetBomb().isAvailableToPlant)
            {
                //and him press the plant button
                if (bl_GameInput.Interact())
                {
                    PlantBomb();
                }
                else if (bl_GameInput.Interact(GameInputType.Up))//if for some reason him is not keep pressing the plant button
                {
                    CancelPlant(CancelOpCause.PlayerInput);
                }
            }
            else if (bl_Demolition.Instance.IsPlayerLookingAtBomb && GetBomb().isAvailableToDefuse)
            {
                if (bl_GameInput.Interact())
                {
                    DefuseBomb();
                }
                else if (bl_GameInput.Interact(GameInputType.Up))//if for some reason him is not keep pressing the plant button
                {
                    CancelDefuse(CancelOpCause.PlayerInput);
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnPlantButton(bool press)
        {
            if (!canLocalPlant || !GetBomb().isAvailableToPlant) return;

            if (press) PlantBomb();
            else CancelPlant(CancelOpCause.PlayerInput);
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnDefuseButton(bool press)
        {
            if (!bl_Demolition.Instance.IsPlayerLookingAtBomb || !GetBomb().isAvailableToDefuse) return;

            if (press) DefuseBomb();
            else CancelDefuse(CancelOpCause.PlayerInput);
        }

        /// <summary>
        /// 
        /// </summary>
        public void StopAll()
        {
            StopAllCoroutines();
            detonationCountdownRoutine = null;
            CancelInvoke();
            GetBomb().bombEffects.SetActive(false);
            CancelDefuse(CancelOpCause.GameReset);
            CancelPlant(CancelOpCause.GameReset);
            bl_Demolition.Instance.virtualAudioController.StopClip("planted loop");
        }

        /// <summary>
        /// 
        /// </summary>
        public void PlantBomb()
        {
            // Re-entry guard avoids duplicate coroutines while interact is held.
            if (isPlantingInProgress || isDefusingInProgress) return;
            if (!canLocalPlant || !GetBomb().isAvailableToPlant) return;

            isPlantingInProgress = true;
            isPlating = true;
            StartCoroutine(nameof(DoPlant));
            bl_DemolitionUI.Instance.BarImg.fillAmount = 0;
            bl_DemolitionUI.Instance.ProgressUI.SetActive(true);
            bl_DemolitionUI.Instance.ShowPlantGuide(false);
            //here you can replace the BlockAllWeapons() with your custom code in order to show a bomb activation hand animation instead of just hide the weapons.
            var arms = bl_Demolition.Instance.bombFPArms;
            if (arms != null)
            {
                armInstance = Instantiate(arms, bl_MFPS.LocalPlayerReferences.gunManager.transform);
                armInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            bl_MFPS.LocalPlayerReferences.gunManager.BlockAllWeapons();
            bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = false;
            bl_Demolition.PlaySound("bomb connect", bl_MFPS.LocalPlayerReferences.Position);
        }

        /// <summary>
        /// 
        /// </summary>
        public void DefuseBomb()
        {
            // Re-entry guard avoids duplicate coroutines while interact is held.
            if (isDefusingInProgress || isPlantingInProgress) return;
            if (!bl_Demolition.Instance.IsPlayerLookingAtBomb || !GetBomb().isAvailableToDefuse) return;

            isDefusingInProgress = true;
            StartCoroutine(nameof(DoDefuse));
            bl_DemolitionUI.Instance.BarImg.fillAmount = 1;
            bl_DemolitionUI.Instance.ProgressUI.SetActive(true);
            bl_DemolitionUI.Instance.ShowDefuseGuide(false);
            //here you can replace the BlockAllWeapons() with your custom code in order to show a bomb activation hand animation instead of just hide the weapons.
            bl_GameManager.Instance.LocalPlayer.GetComponent<bl_PlayerReferences>().gunManager.BlockAllWeapons();
            bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = false;

            bl_Demolition.PlaySound("bomb connect", bl_MFPS.LocalPlayerReferences.Position);
        }

        /// <summary>
        /// 
        /// </summary>
        public void CancelPlant(CancelOpCause cancelOpCause)
        {
            StopCoroutine(nameof(DoPlant));
            isPlantingInProgress = false;
            isPlating = false;
            bl_DemolitionUI.Instance.ProgressUI.SetActive(false);
            if (cancelOpCause != CancelOpCause.PlayerDeath)
            {
                if (cancelOpCause != CancelOpCause.GameReset && bl_MFPS.LocalPlayerReferences != null)
                {
                    bl_MFPS.LocalPlayerReferences.gunManager.ReleaseWeapons(true);
                    bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = true;
                }
                if (bl_Demolition.Instance.isLocalInZone && cancelOpCause != CancelOpCause.GameReset) bl_DemolitionUI.Instance.ShowPlantGuide(true);
            }
            if (armInstance != null)
            {
                Destroy(armInstance);
                armInstance = null;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void CancelDefuse(CancelOpCause cancelOpCause)
        {
            StopCoroutine(nameof(DoDefuse));
            isDefusingInProgress = false;
            bl_DemolitionUI.Instance.ProgressUI.SetActive(false);
            bl_DemolitionUI.Instance.ShowDefuseGuide(false);
            if (cancelOpCause != CancelOpCause.PlayerDeath)
            {
                if (cancelOpCause != CancelOpCause.GameReset && bl_MFPS.LocalPlayerReferences != null)
                {
                    bl_MFPS.LocalPlayerReferences.gunManager.ReleaseWeapons(true);
                    bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = true;
                }
                if (bl_Demolition.Instance.IsPlayerLookingAtBomb) bl_DemolitionUI.Instance.ShowDefuseGuide(true);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void StartDetonationCountDown(bool start)
        {
            // Keep a single detonation coroutine alive to prevent duplicated end-round execution.
            if (start)
            {
                if (detonationCountdownRoutine == null)
                {
                    detonationCountdownRoutine = StartCoroutine(nameof(DoDetonationCountDown));
                }
            }
            else if (detonationCountdownRoutine != null)
            {
                StopCoroutine(detonationCountdownRoutine);
                detonationCountdownRoutine = null;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        IEnumerator DoPlant()
        {
            float plantTime = 0;
            float d = 0;
            float duration = Mathf.Max(0.01f, bl_Demolition.Instance.plantDuration);
            while (d < 1)
            {
                d += Time.deltaTime / duration;
                d = Mathf.Clamp01(d);
                // d = normalized progress (0..1), plantTime = remaining seconds for UI.
                plantTime = duration * (1 - d);
                bl_DemolitionUI.Instance.UpdateProgress(plantTime, d);
                yield return null;
            }
            isPlantingInProgress = false;
            isPlating = false;
            //plant complete
            bl_DemolitionUI.Instance.ProgressUI.SetActive(false);
            bl_DemolitionUI.Instance.ShowPlantGuide(false);
            bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = true;
            bl_MFPS.LocalPlayerReferences.gunManager.ReleaseWeapons(true);
            if (armInstance != null)
            {
                Destroy(armInstance);
                armInstance = null;
            }
            //send plantation event
            GetBomb().OnLocalPlant();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        IEnumerator DoDefuse()
        {
            float plantTime = 0;
            float d = 0;
            float duration = Mathf.Max(0.01f, bl_Demolition.Instance.defuseDuration);
            while (d < 1)
            {
                d += Time.deltaTime / duration;
                d = Mathf.Clamp01(d);
                // d = normalized progress (0..1), plantTime = remaining seconds for UI.
                plantTime = duration * (1 - d);
                bl_DemolitionUI.Instance.UpdateProgress(plantTime, 1 - d);
                yield return null;
            }
            isDefusingInProgress = false;
            //defuse complete
            bl_DemolitionUI.Instance.ProgressUI.SetActive(false);
            bl_DemolitionUI.Instance.ShowPlantGuide(false);
            bl_MFPS.LocalPlayerReferences.firstPersonController.IsControlable = true;
            bl_MFPS.LocalPlayerReferences.gunManager.ReleaseWeapons(true);
            //send defuse event
            GetBomb().OnLocalDefuse();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public IEnumerator DoDetonationCountDown()
        {
            while (true)
            {
                detonationTime = bl_Demolition.Instance.DetonationTime - ((float)bl_PhotonNetwork.Time - Bomb.plantedTime);
                if (detonationTime <= 0)
                {
                    yield return new WaitForSeconds(1);
                    //explosion and round finish with the terrorist team win
                    GetBomb().bombEffects.SetActive(false);
                    bl_DemolitionUI.Instance.onPlantUI.SetActive(false);
                    //instance explosions effects
                    StartCoroutine(ExplosionSequence());
                    yield return new WaitForSeconds(1);

                    StopAll();
                    if (bl_PhotonNetwork.IsMasterClient)
                    {
                        // Master applies score + round transition; clients only play local FX/UI.
                        bl_MFPS.RoomGameMode.SetPointToTeam(bl_Demolition.Instance.terroristsTeam);
                        //send the round finish event and let others know who win
                        bl_DemolitionTimeManager.Instance.SetTimeState(bl_DemolitionTimeManager.TimeState.EndRound);
                        bl_Demolition.SendNetworkCall(bl_Demolition.DemolitionEventType.RoundWinner, bl_Demolition.Instance.terroristsTeam);
                    }

                    detonationCountdownRoutine = null;
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        IEnumerator ExplosionSequence()
        {
            //change the 3 for the number of explosion that you want
            for (int i = 0; i < 3; i++)
            {
                //select a random position around the bomb to instance the explosion effect
                Vector3 rp = GetBomb().transform.position + (Random.insideUnitSphere * 5);
                rp.y = GetBomb().transform.position.y;
                var exp = Instantiate(ExplosionPrefab, rp, Quaternion.identity) as GameObject;
                var script = exp.GetComponent<bl_ExplosionBase>();
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnSelectPlayerToCarrieBomb(HashTable data)
        {
            GetBomb().PickUp(data);
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnLocalDeath()
        {
            if (carrierActorNumber == bl_PhotonNetwork.LocalPlayer.ActorNumber)
            {
                Vector3 playerPos = bl_GameManager.Instance.LocalPlayer.transform.position;
                Vector3 dropPosition = playerPos;
                Quaternion rot = Quaternion.identity;
                if (Physics.Raycast(playerPos, Vector3.down * 5, out RaycastHit hit, 5, Bomb.layerMask, QueryTriggerInteraction.Ignore))
                {
                    dropPosition = hit.point;
                    rot = Quaternion.LookRotation(hit.normal, Vector3.up);
                }
                //drop the bomb activator
                var data = bl_UtilityHelper.CreatePhotonHashTable();
                data.Add("type", bl_DemolitionBomb.BombStatus.Droped);
                data.Add("position", dropPosition);
                data.Add("rotation", rot);
                bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DMBombEvent, data);
                CancelPlant(CancelOpCause.PlayerDeath);
                CancelDefuse(CancelOpCause.PlayerDeath);
                GetBomb().transform.parent = null;
            }
        }

        public void OnPlayerLeft(int actorNumber)
        {
            if (!bl_PhotonNetwork.IsMasterClient) return;
            if (carrierActorNumber != actorNumber) return;

            // Carrier-disconnect recovery: force a drop so the round is not soft-locked.
            var bomb = GetBomb();
            if (bomb.bombStatus != bl_DemolitionBomb.BombStatus.Carried) return;

            Vector3 dropPosition = bomb.transform.position;
            Quaternion rot = Quaternion.identity;
            if (Physics.Raycast(dropPosition + Vector3.up, Vector3.down, out RaycastHit hit, 10, bomb.layerMask, QueryTriggerInteraction.Ignore))
            {
                dropPosition = hit.point;
                rot = Quaternion.LookRotation(hit.normal, Vector3.up);
            }

            var data = bl_UtilityHelper.CreatePhotonHashTable();
            data.Add("type", bl_DemolitionBomb.BombStatus.Droped);
            data.Add("position", dropPosition);
            data.Add("rotation", rot);
            bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DMBombEvent, data);
        }

        public static Collider GetBombCollider()
        {
            if (Instance.bombCollider == null)
            {
                Instance.bombCollider = Instance.Bomb.bombModel.GetComponentInChildren<Collider>(true);
            }
            return Instance.bombCollider;
        }

        public bl_DemolitionBomb GetBomb()
        {
            if (Bomb == null)
            {
                var newBomb = Instantiate(backupBomb, backupBomb.transform.position, Quaternion.identity) as GameObject;
                Bomb = newBomb.GetComponent<bl_DemolitionBomb>();
                Bomb.name = Bomb.name.Replace("(Clone)", "");
                newBomb.SetActive(true);
            }

            return Bomb;
        }

        public bool isLocalPlayerTheCarrier { get { return carrierActorNumber == bl_PhotonNetwork.LocalPlayer.ActorNumber; } }
        public bool canLocalPlant { get { return bl_Demolition.Instance.isLocalInZone && bl_Demolition.Instance.CanPlant; } }
        public float getFinalCountPercentage { get { if (detonationTime > 0) { return detonationTime / bl_Demolition.Instance.DetonationTime; } else { return 0; } } }

        private static bl_DemolitionBombManager _instance;
        public static bl_DemolitionBombManager Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_DemolitionBombManager>(); }
                return _instance;
            }
        }
    }
}