using MFPS.Runtime.AI;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class bl_PlayerScoreboard : bl_PlayerScoreboardBase
{
    #region Public members
    [Header("Settings")]
    [LovattoToogle] public bool updateOnEnable = true;
    [LovattoToogle] public bool autoUpdate = true;

    [Header("References")]
    public bl_PlayerScoreboardTableBase[] TwoTeamScoreboards;
    public bl_PlayerScoreboardTableBase OneTeamScoreboard;
    public bl_ScoreboardPopUpMenuBase popUpMenu;
    public GameObject playerscoreboardUIBinding;
    public TextMeshProUGUI SpectatorsCountText;
    #endregion

    #region Private members
    readonly Dictionary<int, bl_PlayerScoreboardUIBase> cachedUIBindings = new();
    readonly Dictionary<MFPSBotProperties, bl_PlayerScoreboardUIBase> cachedBotsUIBindings = new();
    bool botsScoreInstance = false;
    private readonly List<bl_PlayerScoreboardUIBase> cachePlayerScoreboardSorted = new();
    private readonly List<bl_PlayerScoreboardUIBase> cachePlayerScoreboardSorted2 = new();
    private readonly List<bl_PlayerScoreboardUIBase> cachedBotBindingsSnapshot = new();
    private static readonly Comparison<bl_PlayerScoreboardUIBase> ScoreComparison = CompareByScore;
    #endregion

    public bool IsShowingTables { get; set; } = false;

    #region Unity Methods
    /// <summary>
    /// 
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        bl_PhotonCallbacks.PlayerLeftRoom += OnPlayerLeftRoom;
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        bl_PhotonCallbacks.PlayerPropertiesUpdate += OnPlayerPropertiesUpdate;
        bl_PhotonCallbacks.RoomPropertiesUpdate += OnRoomPropertiesUpdate;
        if (updateOnEnable) ForceUpdateAll();
        if (popUpMenu != null) popUpMenu.SetActive(false);
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnDisable()
    {
        base.OnDisable();
        bl_PhotonCallbacks.PlayerPropertiesUpdate -= OnPlayerPropertiesUpdate;
        bl_PhotonCallbacks.RoomPropertiesUpdate -= OnRoomPropertiesUpdate;
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnDestroy()
    {
        base.OnDestroy();
        bl_PhotonCallbacks.PlayerLeftRoom -= OnPlayerLeftRoom;
    }
    #endregion

    /// <summary>
    /// 
    /// </summary>
    public void UpdateTables()
    {
        int spectators = 0;
        var players = bl_PhotonNetwork.PlayerList;
        for (int i = 0; i < players.Length; i++)
        {
            Player p = players[i];
            //check if the player has selected a team
            if (p.GetPlayerTeam() != Team.None)
            {
                //is the ui binding already created for this player?
                if (cachedUIBindings.TryGetValue(p.ActorNumber, out bl_PlayerScoreboardUIBase cachedBinding))
                {
                    //if it's so, then simply refresh his info
                    cachedBinding?.Refresh();
                }
                else
                {
                    bl_PlayerScoreboardUIBase script;
                    if (!isOneTeamMode)
                    {
                        if (p.GetPlayerTeam() == Team.Team1)
                            script = TwoTeamScoreboards[0].Instance(p, playerscoreboardUIBinding);
                        else
                            script = TwoTeamScoreboards[1].Instance(p, playerscoreboardUIBinding);
                    }
                    else
                    {
                        script = OneTeamScoreboard.Instance(p, playerscoreboardUIBinding);
                    }
                    cachedUIBindings.Add(p.ActorNumber, script);
                }
            }
            else { spectators++; }//if has not team
        }
        UpdateBotScoreboard();
        if (SpectatorsCountText != null)
        {
            SpectatorsCountText.text = string.Format(bl_GameTexts.Spectators.Localized(36), spectators);
        }
        SortScoreboard();
    }

    /// <summary>
    /// Update the scoreboard players and bots fields
    /// </summary>
    void UpdateBotScoreboard()
    {
        if (bl_AIMananger.Instance == null || !bl_AIMananger.Instance.BotsActive || bl_AIMananger.Instance.BotsStatistics.Count <= 0) return;

        int c = bl_AIMananger.Instance.BotsStatistics.Count;
        for (int i = 0; i < c; i++)
        {
            MFPSBotProperties stat = bl_AIMananger.Instance.BotsStatistics[i];
            if (botsScoreInstance)
            {
                if (cachedBotsUIBindings.TryGetValue(stat, out bl_PlayerScoreboardUIBase cachedBinding))
                {
                    cachedBinding?.UpdateBot();
                }
                else
                {
                    InstanceBotUIBinding(stat);
                }
            }
            else
            {
                InstanceBotUIBinding(stat);
            }
        }
        botsScoreInstance = true;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="info"></param>
    void InstanceBotUIBinding(MFPSBotProperties info)
    {
        bl_PlayerScoreboardUIBase script;
        if (!isOneTeamMode)
        {
            if (info.Team == Team.Team1)
                script = TwoTeamScoreboards[0].InstanceBot(info, playerscoreboardUIBinding);
            else
                script = TwoTeamScoreboards[1].InstanceBot(info, playerscoreboardUIBinding);
        }
        else
        {
            script = OneTeamScoreboard.InstanceBot(info, playerscoreboardUIBinding);
        }
        cachedBotsUIBindings.Add(info, script);
    }

    /// <summary>
    /// Force update the scoreboard information
    /// </summary>
    public override void ForceUpdateAll()
    {
        cachedBotBindingsSnapshot.Clear();
        AddValidBindings(cachedBotsUIBindings.Values, cachedBotBindingsSnapshot);
        for (int i = 0; i < cachedBotBindingsSnapshot.Count; i++)
        {
            cachedBotBindingsSnapshot[i].Refresh();
        }
        cachedBotBindingsSnapshot.Clear();
        UpdateTables();
    }

    /// <summary>
    /// Sort the scoreboard players by their score
    /// </summary>
    void SortScoreboard()
    {
        if (isOneTeamMode)
        {
            cachePlayerScoreboardSorted.Clear();
            AddValidBindings(cachedUIBindings.Values, cachePlayerScoreboardSorted);
            AddValidBindings(cachedBotsUIBindings.Values, cachePlayerScoreboardSorted);
            cachePlayerScoreboardSorted.Sort(ScoreComparison);

            for (int i = 0; i < cachePlayerScoreboardSorted.Count; i++)
            {
                cachePlayerScoreboardSorted[i].transform.SetSiblingIndex(cachePlayerScoreboardSorted.Count - 1 - i);
            }
        }
        else
        {
            cachePlayerScoreboardSorted.Clear();
            cachePlayerScoreboardSorted2.Clear();
            AddBindingsByTeam(cachedUIBindings.Values);
            AddBindingsByTeam(cachedBotsUIBindings.Values);
            cachePlayerScoreboardSorted.Sort(ScoreComparison);
            cachePlayerScoreboardSorted2.Sort(ScoreComparison);
            for (int i = 0; i < cachePlayerScoreboardSorted.Count; i++)
            {
                cachePlayerScoreboardSorted[i].transform.SetSiblingIndex(cachePlayerScoreboardSorted.Count - 1 - i);
            }
            for (int i = 0; i < cachePlayerScoreboardSorted2.Count; i++)
            {
                cachePlayerScoreboardSorted2[i].transform.SetSiblingIndex(cachePlayerScoreboardSorted2.Count - 1 - i);
            }
        }
    }

    /// <summary>
    /// Adds non-null bindings to a reused sort buffer.
    /// </summary>
    private static void AddValidBindings<TKey>(Dictionary<TKey, bl_PlayerScoreboardUIBase>.ValueCollection source, List<bl_PlayerScoreboardUIBase> destination)
    {
        foreach (bl_PlayerScoreboardUIBase binding in source)
        {
            if (binding != null) destination.Add(binding);
        }
    }

    /// <summary>
    /// Splits bindings into the reused team sort buffers.
    /// </summary>
    private void AddBindingsByTeam<TKey>(Dictionary<TKey, bl_PlayerScoreboardUIBase>.ValueCollection source)
    {
        foreach (bl_PlayerScoreboardUIBase binding in source)
        {
            if (binding == null) continue;

            Team team = binding.GetTeam();
            if (team == Team.Team1) cachePlayerScoreboardSorted.Add(binding);
            else if (team == Team.Team2) cachePlayerScoreboardSorted2.Add(binding);
        }
    }

    private static int CompareByScore(bl_PlayerScoreboardUIBase a, bl_PlayerScoreboardUIBase b)
    {
        return a.GetScore().CompareTo(b.GetScore());
    }

    /// <summary>
    /// 
    /// </summary>
    public override void SetActiveByTeamMode(bool enableJoinButtons = false)
    {
        if (BlockScoreboards) return;

        bool tm = isOneTeamMode;
        OneTeamScoreboard.SetActive(tm);
        foreach (var table in TwoTeamScoreboards) { table.SetActive(!tm); }
        SetActiveJoinButtons(enableJoinButtons);
        IsShowingTables = true;
        ForceUpdateAll();
    }

    /// <summary>
    /// 
    /// </summary>
    public override void SetActive(bool active, bool enableJoinButtons = false)
    {
        if (BlockScoreboards) return;

        bool tm = isOneTeamMode;
        OneTeamScoreboard?.SetActive(tm && active);
        foreach (var table in TwoTeamScoreboards) { table?.SetActive(!tm && active); }
        SetActiveJoinButtons(enableJoinButtons);
        IsShowingTables = active;
        if (active) { ForceUpdateAll(); }
    }

    /// <summary>
    /// 
    /// </summary>
    public override void SetActiveByGameState(bool active)
    {
        SetActive(active, (bl_GameManager.Instance != null && !bl_GameManager.Instance.FirstSpawnDone && bl_GameManager.Joined));
    }

    /// <summary>
    /// 
    /// </summary>
    public override void ResetJoinButtons()
    {
        OneTeamScoreboard?.ResetJoinButton();
        foreach (var table in TwoTeamScoreboards) { table?.ResetJoinButton(); }
    }

    /// <summary>
    /// 
    /// </summary>
    public override void SetActiveJoinButtons(bool active)
    {
        bool tm = isOneTeamMode;
        OneTeamScoreboard?.SetActiveJoinButton(active && tm);
        foreach (var table in TwoTeamScoreboards) { table?.SetActiveJoinButton(active && !tm); }
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnPlayerClicked(Player player)
    {
        if (popUpMenu != null)
        {
            bool localPlayer = player != null && player.IsLocal;
            popUpMenu
                .SetTargetPlayer(player)
                .SetActive(true)
               .FilterMenuOptions(new bl_ScoreboardPopUpMenuBase.MenuFilter()
               {
                   IsLocalPlayer = localPlayer,
                   IsBot = player == null,
               });
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public override bool RemoveUIBinding(bl_PlayerScoreboardUIBase uiBinding)
    {
        if (uiBinding.isBotBinding)
        {
            if (cachedBotsUIBindings.TryGetValue(uiBinding.Bot, out bl_PlayerScoreboardUIBase botBinding))
            {
                if (botBinding != null) Destroy(botBinding.gameObject);
                cachedBotsUIBindings.Remove(uiBinding.Bot);
                return true;
            }
        }
        else
        {
            if (cachedUIBindings.TryGetValue(uiBinding.RealPlayer.ActorNumber, out bl_PlayerScoreboardUIBase playerBinding))
            {
                if (playerBinding != null) Destroy(playerBinding.gameObject);
                cachedUIBindings.Remove(uiBinding.RealPlayer.ActorNumber);
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (!autoUpdate) return;

        if (cachedUIBindings.TryGetValue(otherPlayer.ActorNumber, out bl_PlayerScoreboardUIBase binding))
        {
            if (binding != null) Destroy(binding.gameObject);
            cachedUIBindings.Remove(otherPlayer.ActorNumber);
        }
    }

    public void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (!IsShowingTables || !autoUpdate) return;
        UpdateTables();
    }

    public void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable propertiesThatChanged)
    {
        if (!IsShowingTables || !autoUpdate) return;
        UpdateTables();
    }
}