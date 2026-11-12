using Photon.Pun;
using TMPro;
using UnityEngine;
using HashTable = ExitGames.Client.Photon.Hashtable;

namespace MFPS.GameModes.Demolition
{
    public class bl_DemolitionBomb : MonoBehaviour
    {
        [Tooltip("Current bomb state used to drive pickup, plant, defuse, and round-end logic.")]
        public BombStatus bombStatus = BombStatus.Initial;
        [Tooltip("Surfaces valid for plant/drop raycasts.")]
        public LayerMask layerMask;
        [HideInInspector] public Vector3 InitialPosition;
        [HideInInspector] public Vector3 InitialRotation;

        [Header("On Carrier Position")]
        [Tooltip("Local offset from carrier point while the bomb is attached to the player.")]
        public Vector3 onCarrierPosition;
        [Tooltip("Local rotation offset from carrier point while the bomb is attached to the player.")]
        public Vector3 onCarrierRotation;
        [Tooltip("Visible bomb model object.")]
        public GameObject bombModel;
        [Tooltip("Looping/visual FX object enabled while bomb is planted.")]
        public GameObject bombEffects;
        [Tooltip("HUD icon drawn for attackers when bomb is dropped/initial on world.")]
        public Texture2D bombIcon;
        [Tooltip("One-shot sound played on pickup.")]
        public AudioClip pickUpSound;

        public float plantedTime { get; set; }
        private bool visibleForLocal = false;
        private Collider[] colliders;
        private int plantedActorId = -1;

        /// <summary>
        /// 
        /// </summary>
        private void OnEnable()
        {
            if (bl_PhotonNetwork.Instance == null) return;

            //use custom event system instead of RPC
            bl_PhotonNetwork.Instance.AddCallback(PropertiesKeys.DMBombEvent, this.OnEventReceived);
            colliders = transform.GetComponentsInChildren<Collider>();
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnDestroy()
        {
            if (bl_PhotonNetwork.Instance == null) return;

            bl_PhotonNetwork.Instance.RemoveCallback(this.OnEventReceived);
        }

        public void ManualDisable()
        {
            bl_PhotonNetwork.Instance.RemoveCallback(this.OnEventReceived);
        }

        /// <summary>
        /// 
        /// </summary>
        public void ResetToInit()
        {
            bombStatus = BombStatus.Initial;
            transform.parent = null;
            transform.position = InitialPosition;
            transform.eulerAngles = InitialRotation;
            plantedActorId = -1;
            bombModel.SetActive(true);
            SetColliderActive(true);
            visibleForLocal = bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == bl_Demolition.Instance.terroristsTeam;
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            if (other.isLocalPlayerCollider())
            {
                if (!other.TryGetComponent<PhotonView>(out var pv)) return;
                if (bombStatus == BombStatus.Initial || bombStatus == BombStatus.Droped)//if the bomb is in the ground
                {
                    if (pv.Owner.GetPlayerTeam() == bl_Demolition.Instance.terroristsTeam)//and picked by a terrorist player
                    {
                        var data = bl_UtilityHelper.CreatePhotonHashTable();
                        data.Add("type", (int)BombStatus.Carried);
                        data.Add("carrierID", pv.Owner.ActorNumber);
                        data.Add("viewID", pv.ViewID);
                        bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DMBombEvent, data);
                        if (pickUpSound != null) { AudioSource.PlayClipAtPoint(pickUpSound, transform.position); }
                    }
                }
            }
        }

        /// <summary>
        /// This called when the local player finish the bomb plant sequence
        /// Here we do  sync the bomb plant position and send the start the detonation countdown call.
        /// </summary>
        public void OnLocalPlant()
        {
            var pr = bl_MFPS.LocalPlayerReferences;
            Transform camera = pr.playerCamera.transform;
            Vector3 dir = camera.forward;
            Vector3 origin = camera.position;
            Vector3 finalPoint = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            bool hasPlacementPoint = false;
            Ray r = new(origin, dir);
            bombStatus = BombStatus.Actived;

            // Primary placement trace from camera forward for intuitive plant positioning.
            if (Physics.Raycast(r, out RaycastHit hit, 3 + pr.cameraRay.ExtraRayDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                finalPoint = hit.point;
                rot = Quaternion.LookRotation(hit.normal, Vector3.up);
                hasPlacementPoint = true;
            }
            // Fallback trace to find floor in front of player.
            else
            {
                r = new Ray(origin + dir, Vector3.down);
                if (Physics.Raycast(r, out hit, 10, layerMask, QueryTriggerInteraction.Ignore))
                {
                    finalPoint = hit.point;
                    rot = Quaternion.LookRotation(hit.normal, Vector3.up);
                    hasPlacementPoint = true;
                }
            }

            if (!hasPlacementPoint)
            {
                // Final fallback to guarantee a valid network payload even on irregular geometry.
                Vector3 fallbackOrigin = pr.Position + (dir * 1.5f) + Vector3.up;
                if (Physics.Raycast(fallbackOrigin, Vector3.down, out RaycastHit fallbackHit, 20, layerMask, QueryTriggerInteraction.Ignore))
                {
                    finalPoint = fallbackHit.point;
                    rot = Quaternion.LookRotation(fallbackHit.normal, Vector3.up);
                }
                else
                {
                    finalPoint = pr.Position;
                    rot = Quaternion.identity;
                }
            }

            string zoneName = bl_Demolition.Instance.plantingZone != null ? bl_Demolition.Instance.plantingZone.ZoneName : "Unknown";
            // Broadcast authoritative plant payload used by all clients to start detonation sync.
            var data = bl_UtilityHelper.CreatePhotonHashTable();
            data.Add("type", (int)BombStatus.Actived);
            data.Add("position", finalPoint);
            data.Add("rotation", rot);
            data.Add("time", (float)bl_PhotonNetwork.Time);
            data.Add("zone", zoneName);
            data.Add("actorId", bl_MFPS.LocalPlayer.ActorNumber);
            bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DMBombEvent, data);

            bl_KillFeedBase.Instance.SendTeamHighlightMessage(bl_PhotonNetwork.LocalPlayer.NickName, string.Format("has planted the bomb in <b>{0}</b>", zoneName), bl_PhotonNetwork.LocalPlayer.GetPlayerTeam());
            bl_GameManager.Instance.LocalPlayer.GetComponent<bl_PlayerReferences>().gunManager.ReleaseWeapons(false);
        }

        /// <summary>
        /// Called when the local player finish the bomb defuse sequence
        /// 
        /// </summary>
        public void OnLocalDefuse()
        {
            //send the bomb plant event to all players
            var data = bl_UtilityHelper.CreatePhotonHashTable();
            data.Add("type", (int)BombStatus.Defused);
            bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DMBombEvent, data);

            bl_KillFeedBase.Instance.SendTeamHighlightMessage(bl_PhotonNetwork.LocalPlayer.NickName, "has defuse the bomb!", bl_PhotonNetwork.LocalPlayer.GetPlayerTeam());
            bl_GameManager.Instance.LocalPlayer.GetComponent<bl_PlayerReferences>().gunManager.ReleaseWeapons(false);
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnTriggerExit(Collider other)
        {
            if (other.isLocalPlayerCollider())
            {
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnEventReceived(ExitGames.Client.Photon.Hashtable data)
        {
            // Bomb event dispatcher. Keep event->method mapping explicit for easier extension.
            BombStatus getStatus = (BombStatus)(int)data["type"];
            if (getStatus == BombStatus.Carried)
            {
                PickUp(data);
            }
            else if (getStatus == BombStatus.Droped)
            {
                Drop(data);
            }
            else if (getStatus == BombStatus.Actived)
            {
                Plant(data);
            }
            else if (getStatus == BombStatus.Defused)
            {
                Defuse(data);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void PickUp(ExitGames.Client.Photon.Hashtable data)
        {
            bombStatus = BombStatus.Carried;
            int actorID = (int)data["carrierID"];
            int viewID = (int)data["viewID"];
            bl_DemolitionBombManager.Instance.carrierActorNumber = actorID;
            PhotonView carrierView;
            //if local player is the carrier
            if (actorID == bl_PhotonNetwork.LocalPlayer.ActorNumber)
            {
                bl_DemolitionUI.Instance.BombCarrierUI.SetActive(true);
                // bombModel.SetActive(false);
                carrierView = bl_MFPS.LocalPlayerReferences.NetworkView;
            }
            else
            {
                carrierView = bl_GameManager.Instance.FindPlayerView(viewID);
            }

            if (carrierView != null)
            {
                Transform carrierParent = carrierView.GetComponent<bl_PlayerSettings>().carrierPoint;
                transform.parent = carrierParent;
                transform.localPosition = onCarrierPosition;
                transform.localEulerAngles = onCarrierRotation;
            }
            else
            {
                Debug.LogError($"Couldn't find the carrier view {viewID}");
            }

            SetColliderActive(false);
            bl_DemolitionUI.Instance.pickUpIndicationUI.SetActive(false);
            bombEffects.SetActive(false);
        }

        /// <summary>
        /// 
        /// </summary>
        public void Drop(ExitGames.Client.Photon.Hashtable data)
        {
            bombModel.SetActive(true);
            Vector3 pos = (Vector3)data["position"];
            transform.parent = null;
            transform.position = pos;
            transform.rotation = (Quaternion)data["rotation"];
            bombStatus = BombStatus.Droped;
            bl_DemolitionBombManager.Instance.carrierActorNumber = -1;
            bombEffects.SetActive(false);
            SetColliderActive(true);
            bl_DemolitionUI.Instance.BombCarrierUI.SetActive(false);
        }

        /// <summary>
        /// Called on all clients when the bomb is planted
        /// </summary>
        void Plant(ExitGames.Client.Photon.Hashtable data)
        {
            bombStatus = BombStatus.Actived;
            transform.parent = null;
            bombModel.SetActive(true);
            Vector3 position = (Vector3)data["position"];
            Quaternion rot = (Quaternion)data["rotation"];
            plantedTime = (float)data["time"];
            transform.position = position;
            transform.rotation = rot;
            bl_DemolitionBombManager.Instance.StartDetonationCountDown(true);
            bl_DemolitionBombManager.Instance.carrierActorNumber = -1;
            bombEffects.SetActive(true);
            string text1 = "Has been planted in".Localized("hasbeenplanted_6");
            string text2 = "seconds before detonation".Localized("secondsbeforedet");
            bl_DemolitionUI.Instance.onPlantUI.GetComponentInChildren<TextMeshProUGUI>().text = $"{text1} <b>{(string)data["zone"]}</b>\n<size=8>{bl_Demolition.Instance.DetonationTime} {text2}</size>";
            bl_DemolitionUI.Instance.onPlantUI.SetActive(true);
            bl_DemolitionUI.Instance.BombCarrierUI.SetActive(false);
            SetColliderActive(true);
            bl_Demolition.Instance.virtualAudioController.PlayClip("bomb planted");
            bl_Demolition.Instance.virtualAudioController.PlayClip("planted loop");
            // Pause shared round timer while planted phase is active; planted bomb drives round resolution.
            bl_DemolitionTimeManager.SetPause(true);

            plantedActorId = (int)data["actorId"];
        }

        /// <summary>
        /// Called on all clients when the bomb is defused
        /// </summary>
        void Defuse(HashTable data)
        {
            if (bombStatus == BombStatus.Defused) return;

            bombStatus = BombStatus.Defused;
            bombEffects.SetActive(false);
            bl_DemolitionBombManager.Instance.CancelDefuse(bl_DemolitionBombManager.CancelOpCause.PlayerInput);
            bl_Demolition.Instance.virtualAudioController.StopClip("planted loop");
            bl_Demolition.Instance.virtualAudioController.PlayClip("bomb defuse");
            bl_DemolitionBombManager.Instance.StopAll();
            bl_DemolitionUI.Instance.OnBombDefuse();

            if (bl_PhotonNetwork.IsMasterClient)
            {
                // Master is the only authority that applies score and transitions round state.
                bl_MFPS.RoomGameMode.SetPointToTeam(bl_Demolition.Instance.GetDefenderTeam());
                bl_DemolitionTimeManager.Instance.SetTimeState(bl_DemolitionTimeManager.TimeState.EndRound);
                bl_Demolition.SendNetworkCall(bl_Demolition.DemolitionEventType.RoundWinner, bl_Demolition.Instance.GetDefenderTeam());
            }
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnGUI()
        {
            if (!visibleForLocal) return;
            if (bombStatus != BombStatus.Droped && bombStatus != BombStatus.Initial) return;

            if (bl_CameraIdentity.CurrentCamera)
            {
                Vector3 vector = bl_CameraIdentity.CurrentCamera.WorldToScreenPoint(transform.position);
                if (vector.z > 0)
                {
                    GUI.DrawTexture(new Rect(vector.x - 15, (Screen.height - vector.y) - 15, 30, 30), bombIcon);
                }
            }
        }

        void SetColliderActive(bool active)
        {
            if (colliders == null || colliders.Length <= 0)
            {
                colliders = transform.GetComponentsInChildren<Collider>();
            }
            foreach (var item in colliders)
            {
                if (item != null)
                    item.enabled = active;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            InitialPosition = transform.position;
            InitialRotation = transform.eulerAngles;
        }
#endif

        public bool isAvailableToPlant { get { return bombStatus == BombStatus.Carried; } }
        public bool isAvailableToDefuse { get { return bombStatus == BombStatus.Actived; } }

        [System.Serializable]
        public enum BombStatus
        {
            Initial = 0,
            Carried = 1,
            Droped = 2,
            Actived = 3,
            Defused = 4,
        }
    }
}