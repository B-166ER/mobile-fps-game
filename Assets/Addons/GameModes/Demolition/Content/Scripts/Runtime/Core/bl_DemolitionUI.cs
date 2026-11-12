using Photon.Realtime;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MFPS.GameModes.Demolition
{
    public class bl_DemolitionUI : MonoBehaviour
    {
        public TextMeshProUGUI inZoneText;
        public GameObject ProgressUI;
        public GameObject pickUpIndicationUI;
        public Image BarImg;
        public GameObject WaitingForRoundUI;
        [SerializeField] private TextMeshProUGUI waitingPlayersText = null;
        public GameObject BombCarrierUI;
        public GameObject PlantButtonForMobile;
        public GameObject DefuseButtonForMobile;
        public TextMeshProUGUI RoundStateText;
        public TextMeshProUGUI Team1ScoreText;
        public TextMeshProUGUI Team2ScoreText;
        public GameObject onPlantUI;
        [SerializeField] private GameObject[] roundResultAnnounce = null;
        [SerializeField] private GameObject ScoreUI = null;
        [SerializeField] private GameObject PlayerHolderUI = null;
        [SerializeField] private Transform Team1Panel = null;
        [SerializeField] private Transform Team2Panel = null;
        [SerializeField] private Sprite Team1FaceSprite = null;
        [SerializeField] private Sprite Team2FaceSprite = null;
        [SerializeField] private bl_DemolitionTimeManager timeManager = null;

        private readonly List<GameObject> cacheHolders = new();

        /// <summary>
        /// 
        /// </summary>
        private void Start()
        {
            RoundStateText.gameObject.SetActive(false);
            inZoneText.gameObject.SetActive(false);
            ProgressUI.SetActive(false);
            BombCarrierUI.SetActive(false);
            PlantButtonForMobile.SetActive(false);
            DefuseButtonForMobile.SetActive(false);
            if (bl_GameManager.IsGamePlaying())
            {
                UpdateTeamScores();
                if (bl_UIReferences.Instance.UIMask.IsEnumFlagPresent(RoomUILayers.TopScoreBoard))
                    ScoreUI.SetActive(true);
            }
            else
            {
                ScoreUI.SetActive(false);
            }
        }

        private void OnEnable()
        {
            bl_EventHandler.Match.onMatchTimeChanged += OnTimeChanged;
            bl_PhotonCallbacks.RoomPropertiesUpdate += OnRoomPropsUpdated;
        }

        private void OnDisable()
        {
            bl_EventHandler.Match.onMatchTimeChanged -= OnTimeChanged;
            bl_PhotonCallbacks.RoomPropertiesUpdate -= OnRoomPropsUpdated;
        }

        private void OnTimeChanged(int seconds)
        {
            if (timeManager.timeState == bl_DemolitionTimeManager.TimeState.PreGame)
            {
                string text = "The game will start in".Localized("thegame_55ef09d6");
                ShowIndication($"{text}:\n<b>{bl_StringUtility.GetTimeFormat(seconds)}</b>");
            }
        }

        public void UpdateProgress(float time, float normalizedTime)
        {
            BarImg.fillAmount = normalizedTime;
        }

        public void ShowIndication(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                RoundStateText.gameObject.SetActive(false);
                return;
            }

            RoundStateText.gameObject.SetActive(true);
            RoundStateText.text = text;
        }

        public void ShowPlantGuide(bool show)
        {
            if (bl_UtilityHelper.isMobile)
            {
                PlantButtonForMobile.SetActive(show);
            }
            else
            {
                if (show)
                {
                    bl_InputInteractionIndicator.ShowIndication(bl_Input.GetButtonName("Interact"), "To plant the bomb.".Localized("plantthe_100902f"));
                }
                else
                {
                    bl_InputInteractionIndicator.SetActiveIfSame(false, "To plant the bomb.".Localized("plantthe_100902f"));
                }
            }
        }

        public void ShowDefuseGuide(bool show)
        {
            if (bl_UtilityHelper.isMobile)
            {
                DefuseButtonForMobile.SetActive(show);
            }
            else
            {
                if (show)
                {
                    bl_InputInteractionIndicator.ShowIndication(bl_Input.GetButtonName("Interact"), "To defuse the bomb.".Localized("defusethe_5c9d37"));
                }
                else
                {
                    bl_InputInteractionIndicator.SetActiveIfSame(false, "To defuse the bomb.".Localized("defusethe_5c9d37"));
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void OnRoundStart()
        {
            if (bl_Demolition.Instance.bombAssignMethod == bl_Demolition.BombAssignMethod.PlayerPicked)
            {
                if (bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == bl_Demolition.Instance.terroristsTeam)
                {
                    pickUpIndicationUI.SetActive(true);
                }
            }
            onPlantUI.SetActive(false);
            inZoneText.gameObject.SetActive(false);
            bl_InputInteractionIndicator.SetActive(false);
            PlantButtonForMobile.SetActive(false);
            DefuseButtonForMobile.SetActive(false);
        }

        /// <summary>
        /// 
        /// </summary>
        public void Init()
        {
            onPlantUI.SetActive(false);
            BombCarrierUI.SetActive(false);
            ProgressUI.SetActive(false);
            inZoneText.gameObject.SetActive(false);
            PlantButtonForMobile.SetActive(false);
            DefuseButtonForMobile.SetActive(false);
        }

        public void OnBombDefuse()
        {
            onPlantUI.SetActive(false);
        }

        /// <summary>
        /// 
        /// </summary>
        public void InstancePlayers()
        {
            CleanCache();
            Player[] list = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team1);
            for (int i = 0; i < list.Length; i++)
            {
                GameObject g = Instantiate(PlayerHolderUI) as GameObject;
                g.name = list[i].NickName;
                g.GetComponent<Image>().sprite = Team1FaceSprite;
                g.transform.SetParent(Team1Panel, false);
                cacheHolders.Add(g);
            }
            list = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team2);
            for (int i = 0; i < list.Length; i++)
            {
                GameObject g = Instantiate(PlayerHolderUI) as GameObject;
                g.name = list[i].NickName;
                g.GetComponent<Image>().sprite = Team2FaceSprite;
                g.transform.SetParent(Team2Panel, false);
                cacheHolders.Add(g);
            }

            bl_UIReferences.SafeUIInvoke(() =>
            {
                if (bl_UIReferences.Instance.UIMask.IsEnumFlagPresent(RoomUILayers.TopScoreBoard))
                    ScoreUI.SetActive(true);
            });
        }

        public void OnPlayerDeath(Player player, Team t)
        {
            for (int i = 0; i < cacheHolders.Count; i++)
            {
                if (cacheHolders[i].name == player.NickName)
                {
                    cacheHolders[i].GetComponent<Image>().color = Color.red;
                    break;
                }
            }
        }

        public void UpdateTeamScores()
        {
            int t1 = bl_PhotonNetwork.CurrentRoom.GetRoomScore(Team.Team1);
            Team1ScoreText.text = t1.ToString();
            int t2 = bl_PhotonNetwork.CurrentRoom.GetRoomScore(Team.Team2);
            Team2ScoreText.text = t2.ToString();
        }

        /// <summary>
        /// 
        /// </summary>
        void CleanCache()
        {
            foreach (GameObject g in cacheHolders) { Destroy(g); }
            cacheHolders.Clear();
        }

        private void OnRoomPropsUpdated(ExitGames.Client.Photon.Hashtable data)
        {
            UpdateTeamScores();
        }

        public static void ShowRoundWinnerAnnounce(bool show, bool localWinner)
        {
            if (Instance == null) return;

            foreach (GameObject g in Instance.roundResultAnnounce)
            {
                g.SetActive(false);
            }
            if (!show) return;

            int id = localWinner ? 0 : 1;
            Instance.roundResultAnnounce[id].SetActive(show);
        }

        public static void SetWaitingText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                Instance.WaitingForRoundUI.SetActive(false);
                return;
            }

            Instance.waitingPlayersText.text = text;
            Instance.WaitingForRoundUI.SetActive(true);
        }

        public static void SetPlayerIconsActive(bool active)
        {
            if (Instance == null) return;

            Instance.Team1Panel.gameObject.SetActive(active);
            Instance.Team2Panel.gameObject.SetActive(active);
        }

        private static bl_DemolitionUI _instance;
        public static bl_DemolitionUI Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_DemolitionUI>(); }
                return _instance;
            }
        }
    }
}