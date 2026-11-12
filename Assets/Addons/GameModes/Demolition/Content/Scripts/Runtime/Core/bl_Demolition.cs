using MFPS.Audio;
using MFPS.GameModes.Demolition;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Hastable = ExitGames.Client.Photon.Hashtable;

public class bl_Demolition : bl_GameModeBase
{

    [Serializable]
    public enum BombAssignMethod
    {
        AutomaticallyRandom,
        PlayerPicked,
    }

    [Serializable]
    public enum DemolitionEventType
    {
        CarrierAssign = 0,
        StartRound,
        LocalDeath,
        GameSync,
        Time,
        RoundWinner,
    }

    [Serializable]
    public enum TerroristWinRequire
    {
        DefuseBomb = 0,
        KillAllEnemysOrDefuse = 1
    }

    [Header("SETTINGS")]
    [Tooltip("Seconds from bomb plant until explosion if defenders do not defuse.")]
    public int DetonationTime = 30;
    [Tooltip("Seconds attackers must hold interact to complete bomb planting.")]
    [Range(1, 10)] public float plantDuration = 5;
    [Tooltip("Seconds defenders must hold interact to complete bomb defusing.")]
    [Range(1, 10)] public float defuseDuration = 5;
    [Tooltip("Legacy field kept for compatibility. Round transition delay is controlled by the time manager.")]
    [Range(1, 10)] public int FinishRoundWait = 6;
    [Tooltip("Team that acts as attackers (bomb planters). The opposite team is treated as defenders.")]
    public Team terroristsTeam = Team.Team2;
    [Tooltip("Rule used when a team is eliminated: require bomb defuse flow or allow elimination to end round.")]
    public TerroristWinRequire terroristWinRequire = TerroristWinRequire.DefuseBomb;
    [Tooltip("How bomb carrier is selected at round start. AutomaticallyRandom picks one attacker, PlayerPicked uses pickup flow.")]
    public BombAssignMethod bombAssignMethod = BombAssignMethod.PlayerPicked;
    [Tooltip("Reserved for future animation path. Keep disabled unless custom plant-hand implementation is provided.")]
    [HideInInspector] public bool useHandsAnimation = false;//WIP
    [Header("References")]
    [Tooltip("Root object for Demolition mode content. Enabled only when this game mode is active.")]
    public GameObject Content;
    [Tooltip("Round-end one-shot sound played locally when the round finishes.")]
    [SerializeField] private AudioClip RoundFinishSound;
    [Tooltip("Camera used while waiting/spectating between rounds.")]
    [SerializeField] private GameObject SpectatorCamera;
    [Tooltip("Optional first-person arms prefab shown during planting interaction.")]
    public GameObject bombFPArms = null;
    [Tooltip("State machine that controls pregame, round start, in-round, and round-end timers.")]
    [SerializeField] private bl_DemolitionTimeManager timeManager = null;
    [Header("Audio")]
    [Tooltip("Virtual audio controller used to play shared Demolition SFX by clip key.")]
    public bl_VirtualAudioController virtualAudioController;
    public delegate void EnterInZoneEvent(bool enter);
    public static EnterInZoneEvent EnterInZone;

    private readonly Dictionary<int, Player> Team1AlivePlayers = new();
    private readonly Dictionary<int, Player> Team2AlivePlayers = new();
    private bool InitializatedRound = false;
    private bool subscribed = false;
    private bool waitingForNewMaster = false;

    public bl_DemolitionBombZone plantingZone { get; set; }
    public bool IsPlayerLookingAtBomb { get; set; }
    public bool isLocalInZone { get; set; }
    public bool CanPlant { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public override void Awake()
    {
        base.Awake();
        if (!bl_PhotonNetwork.IsConnectedInRoom)
            return;

        bl_PhotonNetwork.AddCallbackTarget(this);
    }

    /// <summary>
    /// Called locally only when the local player enter in the bomb zone trigger
    /// </summary>
    public void OnEnterInZone(bool enter, bl_DemolitionBombZone zone)
    {
        isLocalInZone = enter;
        if (enter)
        {
            //since is locally call, check if the local player is the bomb carrier
            if (bl_DemolitionBombManager.Instance.isLocalPlayerTheCarrier)
            {
                if (bl_DemolitionBombManager.Instance.Bomb.bombStatus == bl_DemolitionBomb.BombStatus.Carried)
                {
                    plantingZone = zone;
                    //so the player is in zone and he got the bomb that means he can plant it.
                    CanPlant = true;
                    UI.ShowPlantGuide(true);
                }
            }
            //When a counter terrorist player enter in a bomb zone that have the bomb activated
            else if (bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == GetDefenderTeam())
            {
                bl_MFPS.LocalPlayer.AddCameraRayDetection(new bl_CameraRayBase.DetecableInfo()
                {
                    Name = bl_DemolitionBombManager.GetBombCollider().name,
                    ID = 40,
                    Callback = OnBombInSight
                });
            }
        }
        else
        {
            CanPlant = false;
            UI.ShowPlantGuide(false);
            if (bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == GetDefenderTeam())
            {
                bl_MFPS.LocalPlayer.RemoveCameraDetection(new bl_CameraRayBase.DetecableInfo()
                {
                    Name = bl_DemolitionBombManager.GetBombCollider().name,
                    ID = 40,
                });
            }
        }
        EnterInZone?.Invoke(enter);
    }

    /// <summary>
    /// Called when the local player is or stop looking at the bomb (and it is not being carried)
    /// </summary>
    void OnBombInSight(bool inSight)
    {
        IsPlayerLookingAtBomb = inSight;
        UI.ShowDefuseGuide(inSight);
    }

    #region ELIMINATION
    /// <summary>
    /// This is called when a player join but the game is already started
    /// so the player will wait until this round finish
    /// </summary>
    public void SetSpectatorCamera(bool active)
    {
        if (active) bl_RoomCameraBase.Instance?.SetActive(!active);
        SpectatorCamera.SetActive(active);
    }

    public static void SendNetworkCall(DemolitionEventType eventType, params object[] data)
    {
        // Shared event envelope: fixed type key + positional payload indexes (byte 0..N)
        // so lightweight events can be extended without adding many dedicated RPCs.
        var hashtable = bl_UtilityHelper.CreatePhotonHashTable();
        hashtable.Add("type", eventType);

        byte dataId = 0;
        foreach (var item in data)
        {
            hashtable.Add(dataId, item);
            dataId++;
        }

        bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DemolitionEvent, hashtable);
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnEventReceived(Hastable data)
    {
        // Central event router for Demolition-specific network events.
        // Add new event types here to keep gameplay sync logic in one place.
        DemolitionEventType t = (DemolitionEventType)data["type"];
        switch (t)
        {
            case DemolitionEventType.CarrierAssign:
                bl_DemolitionBombManager.Instance.OnSelectPlayerToCarrieBomb(data);
                break;
            case DemolitionEventType.StartRound:
                ReceiveStartRoundCall();
                break;
            case DemolitionEventType.LocalDeath:
                ReceivePlayerDeathCall(data);
                break;
            case DemolitionEventType.GameSync:
                ReceiveGameSyncCall(data);
                break;
            case DemolitionEventType.Time:
                timeManager.OnNetworkCall(data);
                break;
            case DemolitionEventType.RoundWinner:
                ReceiveRoundWinnerCall(data);
                break;
        }
    }

    /// <summary>
    /// Called on all clients to start a new round
    /// </summary>
    public void ReceiveStartRoundCall(bool fastSpawn = false)
    {
        bl_GameManager.Instance.SetGameState(MatchState.Playing);
        //if we was death and was expecting
        Team1AlivePlayers.Clear();
        Team2AlivePlayers.Clear();
        //listed all players ready to play this round
        var t1 = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team1);
        var t2 = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team2);
        //instance the player icons next to the scoreboard
        for (int i = 0; i < t1.Length; i++)
        {
            Team1AlivePlayers.Add(t1[i].ActorNumber, t1[i]);
        }
        for (int i = 0; i < t2.Length; i++)
        {
            Team2AlivePlayers.Add(t2[i].ActorNumber, t2[i]);
        }
        // Only the Master selects/announces the carrier to keep a single authority source.
        if (bl_PhotonNetwork.IsMasterClient && bombAssignMethod == BombAssignMethod.AutomaticallyRandom)
        {
            //select the carrier
            SelectPlayerToCarrieBomb(out int viewID, out int actorNumber);
            if (viewID != -1)
            {
                var data = new Hastable()
            {
                {"type", DemolitionEventType.CarrierAssign },
                {"carrierID", actorNumber },
                { "viewID", viewID }
            };
                bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DemolitionEvent, data);
            }
            else
            {
                Debug.LogWarning("No player found in the terrrorist team to carry the bomb.");
            }
        }
        else if (bombAssignMethod == BombAssignMethod.PlayerPicked)
        {
            bl_DemolitionBombManager.Instance.Bomb.ResetToInit();
        }

        UI.OnRoundStart();
        bl_DemolitionUI.SetPlayerIconsActive(true);
        UI.InstancePlayers();
        UI.WaitingForRoundUI.SetActive(false);
        bl_GameManager.AllowPlayerToSpawn();
        SpectatorCamera.SetActive(false);
        bl_UIReferences.Instance.ShowScoreboard(false);
        InitializatedRound = true;
    }

    /// <summary>
    /// Called on all clients when a player dies
    /// </summary>
    void ReceivePlayerDeathCall(Hastable data)
    {
        if (!InitializatedRound) return;

        Team t = (Team)data["team"];
        var player = (Player)data["player"];
        int actorNumber = player.ActorNumber;
        //remove the death players from alive player list
        if (t == Team.Team1)
        {
            Team1AlivePlayers.Remove(actorNumber);
        }
        else
        {
            Team2AlivePlayers.Remove(actorNumber);
        }
        UI.OnPlayerDeath(player, t);

        bool isMaster = false;
        if (data.ContainsKey("master")) isMaster = (int)data["master"] == 1;

        // 'isMaster' is only true if the Master Client left the game
        if (isMaster)
        {
            waitingForNewMaster = true;
        }

        if (!bl_PhotonNetwork.IsMasterClient) return;

        CheckPlayersRemaining();
    }

    private void CheckPlayersRemaining()
    {
        // Evaluated by Master only: if one team is eliminated, decide whether round should
        // end now or continue because planted-bomb rules still require a defuse outcome.
        if (Team1AlivePlayers.Count <= 0 || Team2AlivePlayers.Count <= 0)
        {
            //if to win require always defuse the bomb and the bomb is planted
            if (terroristWinRequire == TerroristWinRequire.DefuseBomb && bl_DemolitionBombManager.Instance.Bomb.bombStatus == bl_DemolitionBomb.BombStatus.Actived)
            {
                //check if the eliminated team is the counter terrorist team (that need to defuse the bomb)
                if (terroristsTeam == Team.Team1 && Team1AlivePlayers.Count <= 0) return;//don't finish the round yet
                else if (terroristsTeam == Team.Team2 && Team2AlivePlayers.Count <= 0) return;
            }

            // Increase the winner team score
            Team winner = Team.Team1;
            if (Team1AlivePlayers.Count <= 0) winner = Team.Team2;

            bl_MFPS.RoomGameMode.SetPointToTeam(1, winner);
            //if so finish the round, master set the call to finish this round
            timeManager.SetTimeState(bl_DemolitionTimeManager.TimeState.EndRound);
            SendNetworkCall(DemolitionEventType.RoundWinner, winner);
        }
    }

    private void ReceiveRoundWinnerCall(Hastable data)
    {
        Team winnerTeam = (Team)data[(byte)0];

        bool isLocalWinner = bl_MFPS.LocalPlayer.Team == winnerTeam;
        bl_DemolitionUI.ShowRoundWinnerAnnounce(true, isLocalWinner);
    }

    private void ReceiveGameSyncCall(Hastable data)
    {
        if (!data.ContainsKey("alives")) return;

        // Join-in-progress snapshot: rebuild local alive dictionaries from actor IDs sent by Master.
        int[] alivePlayers = (int[])data["alives"];
        var aliveSet = new HashSet<int>(alivePlayers);

        Team1AlivePlayers.Clear();
        Team2AlivePlayers.Clear();

        var t1 = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team1);
        for (int i = 0; i < t1.Length; i++)
        {
            if (aliveSet.Contains(t1[i].ActorNumber)) Team1AlivePlayers[t1[i].ActorNumber] = t1[i];
        }

        var t2 = bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team2);
        for (int i = 0; i < t2.Length; i++)
        {
            if (aliveSet.Contains(t2[i].ActorNumber)) Team2AlivePlayers[t2[i].ActorNumber] = t2[i];
        }

        UI.InstancePlayers();
        bl_DemolitionUI.SetPlayerIconsActive(true);
        InitializatedRound = Team1AlivePlayers.Count > 0 || Team2AlivePlayers.Count > 0;
    }
    #endregion

    #region Game Mode Interface
    public override bool IsLocalPlayerWinner()
    {
        var winnerTeam = bl_UtilityHelper.CheckIfATeamWon(bl_RoomSettings.Instance.GameGoal);
        if (winnerTeam == Team.None) return false;

        return bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == winnerTeam;
    }

    public override void Initialize()
    {
        //check if this is the game mode of this room
        if (bl_GameManager.Instance.IsGameMode(GameMode.DM, this))
        {
            Content.SetActive(true);
            UI.Init();
            virtualAudioController.Initialized(this);

            subscribed = true;
            bl_PhotonNetwork.Instance.AddCallback(PropertiesKeys.DemolitionEvent, OnEventReceived);
            bl_PhotonCallbacks.MasterClientSwitched += OnNewMasterClient;
            bl_MatchTimeManagerBase.Instance.SetActive(false);
            timeManager.Init();
        }
        else
        {
            Content.SetActive(false);
            enabled = false;
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();

        if (!subscribed) return;

        if (bl_PhotonNetwork.Instance != null) bl_PhotonNetwork.Instance.RemoveCallback(OnEventReceived);
        bl_PhotonCallbacks.MasterClientSwitched -= OnNewMasterClient;
    }

    public override void OnLocalPlayerDeath()
    {
        // notify other players
        var data = bl_UtilityHelper.CreatePhotonHashTable();
        data.Add("type", DemolitionEventType.LocalDeath);
        data.Add("team", bl_PhotonNetwork.LocalPlayer.GetPlayerTeam());
        data.Add("player", bl_PhotonNetwork.LocalPlayer);

        bl_PhotonNetwork.Instance.SendDataOverNetwork(PropertiesKeys.DemolitionEvent, data);

        ResetAll();
        bl_DemolitionBombManager.Instance.OnLocalDeath();
        Player friend = null;
        //after local die, and round have not finish, find a team player to spectating
        var alives = Team1AlivePlayers.Values.ToList();
        if (bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == Team.Team2) alives = Team2AlivePlayers.Values.ToList();

        if (alives.Count > 0)
        {
            int localAliveIndex = alives.FindIndex(x => x.NickName == bl_PhotonNetwork.NickName);
            if (localAliveIndex != -1)
            {
                alives.RemoveAt(localAliveIndex);
            }

            if (alives.Count > 0) friend = alives[UnityEngine.Random.Range(0, alives.Count)];
        }

        if (friend != null)
        {
            GameObject player = FindPhotonPlayer(friend);
            if (player != null) bl_KillCamBase.Instance.SetTarget(new bl_KillCamBase.KillCamInfo() { Target = player.transform });
        }
    }

    public override void OnOtherPlayerEnter(Player newPlayer)
    {
        if (!bl_PhotonNetwork.IsMasterClient) return;

        bl_DemolitionTimeManager.Instance.OnPlayerJoined();

        if (Team1AlivePlayers.Count <= 0 && Team2AlivePlayers.Count <= 0) return;

        List<int> alivePlayers = new();
        alivePlayers.AddRange(Team1AlivePlayers.Keys.ToArray());
        alivePlayers.AddRange(Team2AlivePlayers.Keys.ToArray());

        var data = bl_UtilityHelper.CreatePhotonHashTable();
        data.Add("type", DemolitionEventType.GameSync);
        data.Add("alives", alivePlayers.ToArray());

        bl_PhotonNetwork.Instance.SendDataOverNetworkToPlayer(PropertiesKeys.DemolitionEvent, data, newPlayer);
    }

    public override void OnOtherPlayerLeave(Player otherPlayer)
    {
        Team t = otherPlayer.GetPlayerTeam();
        Debug.Log($"Player {otherPlayer.NickName} ({otherPlayer.ActorNumber}) left, team was: {t}");
        // Handles carrier-disconnect edge case by forcing a network bomb drop when needed.
        bl_DemolitionBombManager.Instance.OnPlayerLeft(otherPlayer.ActorNumber);

        if (t != Team.None)
        {
            var data = bl_UtilityHelper.CreatePhotonHashTable();
            data.Add("team", t);
            data.Add("player", otherPlayer);
            data.Add("master", otherPlayer.IsMasterClient ? 1 : 0);

            ReceivePlayerDeathCall(data);
        }

        //if match already start
        if (bl_GameManager.Instance.GameMatchState == MatchState.Playing)
        {
            //and half of the match has pass
            if (bl_MatchTimeManagerBase.Instance.CurrentTime < (bl_MatchTimeManagerBase.Instance.RoundDuration * 0.5f))
            {
                // and one of the team have 0 player lefts
                if (bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team1).Length <= 0 || bl_PhotonNetwork.PlayerList.GetPlayersInTeam(Team.Team2).Length <= 0)
                {
                    //finish match
                    FinishRound(FinishRoundCause.NoEnoughPlayers);
                }
            }
        }
    }

    private void OnNewMasterClient(Player newMaster)
    {
        // if the local player is the new master client
        if (newMaster.IsLocal && waitingForNewMaster)
        {
            // check the game state
            CheckPlayersRemaining();
            waitingForNewMaster = false;
        }
    }
    #endregion

    public void StartPreGame()
    {
        if (bl_MFPS.LocalPlayer.Team != Team.None)
        {
            bl_UIReferences.Instance.AutoTeam(false);
            bl_PauseMenuBase.Instance.CloseMenu();
            bl_GameManager.Instance.SpawnPlayerWithCurrentTeam();
        }
        else
        {
            if (bl_RoomSettings.Instance.AutoTeamSelection)
            {

            }
        }
    }

    public void OnRoundFinish()
    {
        bl_AudioController.GetAudioInstance()
            .SetClip(RoundFinishSound)
             .SetSpatialBlend(0).Play();

        virtualAudioController.StopClip("planted loop");
        bl_GameManager.Instance.IsLocalWaitingForSpawn = true;
        bl_DemolitionBombManager.Instance.StopAll();
    }

    public static void PlaySound(string soundName, Vector3 position = default)
    {
        if (Instance == null) return;

        if (position == default) Instance.virtualAudioController.PlayClip(soundName);
        else Instance.virtualAudioController.PlayClipAtPoint(soundName, position);
    }

    void SelectPlayerToCarrieBomb(out int viewID, out int actorNumber)
    {
        // Includes local player fallback because OthersActorsInScene does not include local actor.
        MFPSPlayer[] players = bl_GameManager.Instance.OthersActorsInScene.Where(x => x.Team == terroristsTeam).ToArray();
        if (players.Length <= 0)
        {
            if (bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() == terroristsTeam)
            {
                actorNumber = bl_PhotonNetwork.LocalPlayer.ActorNumber;
                viewID = bl_MFPS.LocalPlayer.ViewID;
            }
            else
            {
                Debug.Log("There's not players in Terrorist team");
                actorNumber = 0;
                viewID = -1;
            }
        }
        else
        {
            MFPSPlayer p = players[UnityEngine.Random.Range(0, players.Length)];
            actorNumber = p.ActorView.Owner.ActorNumber;
            viewID = p.ActorView.ViewID;
        }
    }

    public void ResetAll()
    {
        CanPlant = false;
        isLocalInZone = false;
        IsPlayerLookingAtBomb = false;
    }

    public Team GetDefenderTeam() => terroristsTeam.OppsositeTeam();

    private bl_DemolitionUI _ui;
    public bl_DemolitionUI UI
    {
        get
        {
            if (_ui == null) _ui = bl_DemolitionUI.Instance;
            if (_ui == null) _ui = transform.GetComponentInChildren<bl_DemolitionUI>(true);
            return _ui;
        }
    }

    private static bl_Demolition _instance;
    public static bl_Demolition Instance
    {
        get
        {
            if (_instance == null) { _instance = FindAnyObjectByType<bl_Demolition>(); }
            return _instance;
        }
    }
}