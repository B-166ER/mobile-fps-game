using MFPS.GameModes.Demolition;
using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class bl_DemolitionTimeManager : MonoBehaviour, IPunObservable
{
    [Tooltip("Current round state (read-only at runtime) used by the Demolition state machine.")]
    [MFPSEditor.ReadOnly] public TimeState timeState = TimeState.None;
    [Tooltip("Seconds to wait in pregame before the first round starts.")]
    public int pregameDuration = 7;
    [Tooltip("Seconds to wait between rounds after a winner is declared.")]
    public int roundEndDuration = 7;
    [Tooltip("Countdown seconds before players are released at round start.")]
    public int roundStartCountdown = 5;

    private bool initialized = false;
    private int currentTime = 0;
    private int roundDuration = 0;
    private bool pauseTimer = false;
    private int currentRound = 0;
    private int roundGoal;
    private float masterTime = 0f;
    private bool waitingForPlayers = false;

    public enum TimeState
    {
        None = 0,
        PreGame = 1,
        StartingFirstRound,
        StartingRound,
        InGame,
        EndRound,
    }

    public void Init()
    {
        bl_UIReferences.SafeUIInvoke(() =>
        {
            bl_UIReferences.Instance.SetActiveGlobalTimeUI(true);
        });

        var roomInfo = bl_RoomSettings.GetRoomInfo();
        roundDuration = roomInfo.time;
        roundGoal = roomInfo.goal;

        // Give 2 seconds for waiting room players to join.
        this.InvokeAfter(2, () =>
        {
            InitMode();
        });

    }

    private void InitMode()
    {
        // If the minimum players to play this game mode have not joined to the game yet.
        if (!bl_PhotonNetwork.OfflineMode && bl_PhotonNetwork.PlayerList.Length < bl_MFPS.RoomGameMode.CurrentGameModeData.RequiredPlayersToStart)
        {
            waitingForPlayers = true;
            string text = "Waiting for minimum amount of players to join".Localized("waitingfor_f807e");
            bl_DemolitionUI.SetWaitingText($"{text}\n<b>{bl_PhotonNetwork.PlayerList.Length}/{bl_MFPS.RoomGameMode.CurrentGameModeData.RequiredPlayersToStart}");
            return;
        }
        else
        {
            waitingForPlayers = false;
            bl_DemolitionUI.SetWaitingText(string.Empty);
        }

        if (bl_PhotonNetwork.IsMasterClient)
        {
            SetTimeState(TimeState.PreGame);
            SetTime(pregameDuration);
        }
        else
        {
            if (timeState == TimeState.InGame)
            {
                bl_DemolitionUI.SetWaitingText($"Waiting for current round to finish".Localized("waitingfor_b092b"));
            }
        }

        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;

        UpdateTimer();
    }

    private void UpdateTimer()
    {
        // Master-only timer authority. Clients receive synced values through serialization.
        if (!bl_PhotonNetwork.IsMasterClient || pauseTimer) return;

        masterTime -= Time.deltaTime;
        SetTime(Mathf.FloorToInt(masterTime), false);
    }

    private void SetTime(int seconds, bool updateMaster = true)
    {
        if (updateMaster) masterTime = seconds;
        if (currentTime == seconds) return;

        currentTime = Mathf.Max(0, seconds);
        bl_EventHandler.Match.onMatchTimeChanged?.Invoke(currentTime);

        if (bl_PhotonNetwork.IsMasterClient)
        {
            // Time-driven transitions are resolved only by Master to keep deterministic outcomes.
            if (currentTime <= 0)
            {
                if (timeState == TimeState.PreGame)
                {
                    // if the pregame time is over, start the first round
                    // we will start the first round when the state is synchronized
                    SetTimeState(TimeState.StartingFirstRound);
                    SetTime(roundDuration);
                    pauseTimer = true;
                }
                else if (timeState == TimeState.InGame)
                {
                    // if the round time is over
                    SetTimeState(TimeState.EndRound);
                    SetTime(roundDuration);
                    pauseTimer = true;
                    bl_MFPS.RoomGameMode.SetPointToTeam(1, bl_Demolition.Instance.GetDefenderTeam());
                    bl_Demolition.SendNetworkCall(bl_Demolition.DemolitionEventType.RoundWinner, bl_Demolition.Instance.GetDefenderTeam());
                }
            }
        }
    }

    public void SetTimeState(TimeState newState)
    {
        if (newState == TimeState.None || newState == timeState) return;

        timeState = newState;
        OnStateChanged();
    }

    private void OnStateChanged()
    {
        // Core round-state machine entry points. Extend here for custom phase behavior.
        if (timeState == TimeState.PreGame)
        {
            bl_Demolition.Instance.StartPreGame();
        }
        else if (timeState == TimeState.StartingFirstRound || timeState == TimeState.StartingRound)
        {
            // if the player have not selected a team yet
            if (bl_MFPS.LocalPlayer.Team == Team.None)
            {
                if (initialized) bl_MFPS.LocalPlayer.Team = bl_RoomSettings.Instance.SelectTeamAutomatically(false);
            }

            SetRound(currentRound + 1);
            SetTime(roundDuration);
            bl_Demolition.Instance.UI.ShowIndication("");
            bl_DemolitionUI.ShowRoundWinnerAnnounce(false, false);
            bl_DemolitionUI.SetPlayerIconsActive(false);
            bl_DemolitionUI.SetWaitingText(string.Empty);
            bl_MatchTimeManagerBase.Instance.TimeState = RoomTimeState.Countdown; // this prevent the player from moving.
            bl_GameManager.AllowPlayerToSpawn();
            bl_GameManager.Instance.SpawnPlayer(bl_MFPS.LocalPlayer.Team);
            bl_CountDownBase.Instance.StartCountdown(roundStartCountdown);
            Invoke(nameof(GameOn), roundStartCountdown);
        }
        else if (timeState == TimeState.EndRound)
        {
            bl_EventHandler.onRoundEnd?.Invoke();
            bl_Demolition.Instance.OnRoundFinish();
            pauseTimer = true;

            if (currentRound >= roundGoal)
            {
                // match ends
                bl_GameManager.FinishGameModeMatch();
                bl_MatchFinishResumeBase.Instance.CollectMatchData();
                bl_Demolition.Instance.FinishMatch(bl_GameModeBase.FinishMatchMode.LeaveMap);
                bl_RoundFinishScreenBase.Instance.StartCountdown(bl_GameData.CoreSettings.afterMatchCountdown, () =>
                {
                    bl_MatchFinishResumeBase.Instance.SetActive(true);
                });
                return;
            }

            // start the next round
            RoundFinishWait(roundEndDuration, () =>
            {
                SetTimeState(TimeState.StartingRound);
            });
        }
    }

    private void SetRound(int roundId)
    {
        if (roundId == currentRound) return;

        currentRound = roundId;
    }

    /// <summary>
    /// Called when the round start (after the countdown finish)
    /// </summary>
    private void GameOn()
    {
        // Final step of round startup after countdown: release control and begin active play.
        bl_MatchTimeManagerBase.Instance.TimeState = RoomTimeState.Started;
        bl_GameManager.Instance.SetGameState(MatchState.Playing, false);
        bl_EventHandler.onMatchStart?.Invoke();
        pauseTimer = false;
        SetTimeState(TimeState.InGame);
        bl_Demolition.Instance.ReceiveStartRoundCall();
    }

    void RoundFinishWait(float wait, Action onFinish)
    {
        StartCoroutine(FinishRoundSequence());
        IEnumerator FinishRoundSequence()
        {
            var UI = bl_Demolition.Instance.UI;
            float d = 0;
            while (d < 1)
            {
                d += Time.deltaTime / wait;
                int countdown = Mathf.CeilToInt(wait * (1 - d));
                string text = "Next Round In".Localized("nextround");
                UI.ShowIndication(string.Format($"{text}: {0}", countdown));
                yield return null;
            }

            UI.ShowIndication("");
            onFinish?.Invoke();
        }
    }

    public static void SetPause(bool pause)
    {
        Instance.pauseTimer = pause;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(currentTime);
            stream.SendNext(timeState);
            stream.SendNext(currentRound);
        }
        else
        {
            SetTime((int)stream.ReceiveNext());
            SetTimeState((TimeState)stream.ReceiveNext());
            SetRound((int)stream.ReceiveNext());
        }
    }

    private void SetNetworkCall(byte command, Dictionary<byte, object> data)
    {
        var hashtable = bl_UtilityHelper.CreatePhotonHashTable();
        hashtable.Add(0, command);
        foreach (var item in data)
        {
            hashtable.Add(item.Key, item.Value);
        }

        hashtable.Add("type", bl_Demolition.DemolitionEventType.Time);
        bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DemolitionEvent, hashtable);
    }

    public void OnNetworkCall(ExitGames.Client.Photon.Hashtable data)
    {
        var command = (byte)data[0];
        switch (command)
        {
            default:
                Debug.LogError("Unknown command: " + command);
                break;
        }
    }

    public void OnPlayerJoined()
    {
        if (waitingForPlayers) InitMode();
    }

    private static bl_DemolitionTimeManager _instance;
    public static bl_DemolitionTimeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<bl_DemolitionTimeManager>();
            }
            return _instance;
        }
    }
}