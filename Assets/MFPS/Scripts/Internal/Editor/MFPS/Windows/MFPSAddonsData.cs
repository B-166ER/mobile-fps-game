//#define DEV_MODE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine.Networking;
using Version = System.Version;
using System;
using System.Text;
using System.IO;
#if DEV_MODE
using Lovatto.DevTools;
#else
using MFPSEditor.Account;
#endif
using UnityEditor.IMGUI.Controls;

namespace MFPSEditor.Addons
{
    public class MFPSAddonsData : ScriptableObject
    {
        [Tooltip("Registered MFPS addons displayed and managed by the Addons Manager.")]
        public List<MFPSAddonsInfo> Addons = new();
        [Tooltip("When enabled, checks the remote addon metadata at most once per hour while this asset is inspected.")]
        public bool AutoUpdate = false;

        [ContextMenu("Get Version Json")]
        void VersionJson()
        {
            AddonsVersionList avl = new();
            for (int i = 0; i < Addons.Count; i++)
            {
                MFPSAddonVersion version = new()
                {
                    Name = Addons[i].NiceName,
                    Version = Addons[i].Info == null ? Addons[i].LastVersion : Addons[i].Info.Version,
                    ChangeLog = Addons[i].ChangeLog
                };
                avl.Data.Add(version);
            }
            string json = JsonUtility.ToJson(avl);
            TextEditor te = new()
            {
                text = json
            };
            te.SelectAll();
            te.Copy();
        }

        [ContextMenu("Order by Name")]
        void OrderByName()
        {
            Addons ??= new List<MFPSAddonsInfo>();
            Addons.RemoveAll(x => x == null);
            Addons.Sort((a, b) => string.Compare(a.NiceName, b.NiceName, StringComparison.OrdinalIgnoreCase));
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        [ContextMenu("Check Folders")]
        void CheckFolders()
        {
            if (Addons == null) return;

            for (int i = 0; i < Addons.Count; i++)
            {
                MFPSAddonsInfo addon = Addons[i];
                if (addon == null || string.IsNullOrWhiteSpace(addon.FolderName))
                {
                    Debug.LogWarning($"Addon entry at index {i} has no folder name.", this);
                    continue;
                }

                string path = addon.GetFolderPath();
                bool isFolder = AssetDatabase.IsValidFolder(path);
                if (!isFolder)
                {
                    Debug.LogWarning($"Folder not found for addon {addon.NiceName} at '{path}'.", this);
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void UpdateValues()
        {
            if (Addons == null) return;

            for (int i = 0; i < Addons.Count; i++)
            {
                MFPSAddonsInfo info = Addons[i];
                if (info == null) continue;
                string cv = info.Info == null ? "--" : info.Info.Version;
                info.CurrentVersion = cv;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string GetVersionJson()
        {
            AddonsVersionList avl = new();
            if (Addons == null) return JsonUtility.ToJson(avl, true);

            for (int i = 0; i < Addons.Count; i++)
            {
                if (Addons[i] == null) continue;
                MFPSAddonVersion version = new()
                {
                    Name = Addons[i].NiceName,
                    Version = Addons[i].Info == null ? Addons[i].LastVersion : Addons[i].Info.Version,
                    MinMFPS = Addons[i].Info == null ? Addons[i].MinVersion : Addons[i].Info.MinMFPSVersion,
                    ChangeLog = Addons[i].ChangeLog
                };
                avl.Data.Add(version);
            }
            string json = JsonUtility.ToJson(avl, true);
            return json;
        }

        /// <summary>
        /// 
        /// </summary>
        public MFPSAddonsInfo GetAddonInfoByKey(string addonKey)
        {
            if (Addons == null || string.IsNullOrEmpty(addonKey)) return null;
            return Addons.Find(x => x != null && string.Equals(x.KeyName, addonKey, StringComparison.Ordinal));
        }

        private static MFPSAddonsData m_Data;
        public static MFPSAddonsData Instance
        {
            get
            {
                if (m_Data == null)
                {
                    m_Data = Resources.Load("MFPSAddonsData", typeof(MFPSAddonsData)) as MFPSAddonsData;
                }
                return m_Data;
            }
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(MFPSAddonsData))]
    public class MFPSAddonsDataEditor : Editor
    {
        private MFPSAddonsData script;
        private SerializedProperty list;

        private EditorWWW WWW;
        private AddonsVersionList VersionData;
        private int State = 0;
        public const string VersionURL = "https://www.lovattostudio.com/game-system/mfps-addons-info/addons-versions.txt";
        private const string lastCheckKey = "addons.version.lastcheck";
        private const double AutoUpdateIntervalSeconds = 3600d;
        private string lastCheckTime = "--";
        Version MFPSVersion;

        /// <summary>
        /// 
        /// </summary>
        private void OnEnable()
        {
            script = (MFPSAddonsData)target;
            serializedObject.Update();
            list = serializedObject.FindProperty("Addons");
            WWW = new EditorWWW();
            long lastCheckTicks = 0;
            long.TryParse(EditorPrefs.GetString(lastCheckKey, "0"), out lastCheckTicks);
            double secondsSinceLastCheck = lastCheckTicks <= 0 ? double.MaxValue :
                (DateTime.UtcNow - new DateTime(lastCheckTicks, DateTimeKind.Utc)).TotalSeconds;
            bool checkNow = secondsSinceLastCheck >= AutoUpdateIntervalSeconds;
            if (lastCheckTicks > 0) lastCheckTime = new DateTime(lastCheckTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss");
            MFPSVersion = ParseVersionOrDefault(AssetData.Version);

            if (State == 0 && checkNow && script.AutoUpdate)
            {
                WWW.SendRequest(VersionURL, null, ReceiveInfo);
                State = 1;
            }
            script.UpdateValues();
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.BeginHorizontal("box");
            GUILayout.Space(10);
            if (State == 0)
            {
                GUILayout.Label("Data not update.");
            }
            else if (State == 1)
            {
                GUILayout.Label("Loading...");
            }
            else
            {
                GUILayout.Label("Last Check: " + lastCheckTime);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                WWW.SendRequest(VersionURL, null, ReceiveInfo);
                State = 1;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            serializedObject.Update();
            EditorGUILayout.BeginVertical("window");
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(10);
            EditorGUILayout.PropertyField(list, true);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("AutoUpdate"), new GUIContent("Auto Update", "Automatically check for addon metadata updates at most once per hour."));
            serializedObject.ApplyModifiedProperties();
            if (EditorGUI.EndChangeCheck())
            {
                for (int i = 0; i < script.Addons.Count; i++)
                {
                    script.Addons[i].CurrentVersion = script.Addons[i].Info == null ? "--" : script.Addons[i].Info.Version;
                }
            }
        }

        public void ReceiveInfo(string data, bool isError)
        {
            if (!isError && TryDeserialize(data, out VersionData))
            {
                State = 2;
                CheckForNewAddons(VersionData);
                for (int i = 0; i < script.Addons.Count; i++)
                {
                    MFPSAddonsInfo addon = script.Addons[i];
                    BuildAddon(ref addon);
                }
            }
            else
            {
                State = 0;
                if (!isError) Debug.LogWarning("The addon version response was empty or invalid.", script);
            }

            lastCheckTime = DateTime.Now.ToString("HH:mm:ss");
            if (!isError) EditorPrefs.SetString(lastCheckKey, DateTime.UtcNow.Ticks.ToString());
            script.UpdateValues();
            Repaint();
        }

        void CheckForNewAddons(AddonsVersionList addons)
        {
            if (addons?.Data == null || script.Addons == null) return;

            for (int i = 0; i < addons.Data.Count; i++)
            {
                var addon = addons.Data[i];
                if (addon != null && !script.Addons.Exists(x => x != null && string.Equals(x.NiceName, addon.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    //New addon
                    EditorCoroutines.StartBackgroundTask(DownloadAddonsPackagesInfo());
                    break;
                }
            }
        }

        IEnumerator DownloadAddonsPackagesInfo()
        {
            using (UnityWebRequest w = UnityWebRequest.Get("https://www.lovattostudio.com/game-system/mfps-addons-info/addons-packages.txt"))
            {
                var r = w.SendWebRequest();
                while (!r.isDone) yield return null;

                if (!bl_UtilityHelper.IsNetworkError(w))
                {
                    var packages = JsonUtility.FromJson<AddonsPackages>(w.downloadHandler.text);
                    if (packages?.packages != null)
                    {
                        for (int i = 0; i < packages.packages.Count; i++)
                        {
                            var pack = packages.packages[i];
                            if (pack == null || string.IsNullOrWhiteSpace(pack.NiceName)) continue;
                            if (!script.Addons.Exists(x => x != null && string.Equals(x.NiceName, pack.NiceName, StringComparison.OrdinalIgnoreCase)))
                            {
                                var info = new MFPSAddonsInfo
                                {
                                    NiceName = pack.NiceName,
                                    KeyName = pack.Key,
                                    MinVersion = pack.MinVersion,
                                    FolderName = pack.FolderName
                                };
                                script.Addons.Add(info);

                                EditorUtility.SetDirty(script);
                            }
                        }
                    }
                }
            }
        }

        void BuildAddon(ref MFPSAddonsInfo addon)
        {
            if (addon == null) return;

            addon.isInProject = addon.IsAddonInProject();
            addon.isIntegrated = addon.DoNotRequireEnabled ? addon.isInProject :
                !string.IsNullOrEmpty(addon.KeyName) && EditorUtils.CompilerIsDefine(addon.KeyName);
            addon.CompatibleWithThisMFPS = false;
            if (addon.Info != null)
            {
                addon.CompatibleWithThisMFPS = Version.TryParse(addon.Info.MinMFPSVersion, out Version minimumVersion) &&
                    MFPSVersion.CompareTo(minimumVersion) >= 0;
            }

            if (VersionData?.Data != null)
            {
                for (int i = 0; i < VersionData.Data.Count; i++)
                {
                    if (VersionData.Data[i].Name == addon.NiceName)
                    {
                        addon.LastVersion = VersionData.Data[i].Version;
                        addon.ChangeLog = VersionData.Data[i].ChangeLog;
                        return;
                    }
                }
            }
            addon.LastVersion = "--";
        }

        private static bool TryDeserialize(string json, out AddonsVersionList result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                result = JsonUtility.FromJson<AddonsVersionList>(json);
                return result?.Data != null;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static bool TryParseVersion(string value, out Version version) => Version.TryParse(value, out version);

        private static Version ParseVersionOrDefault(string value) =>
            TryParseVersion(value, out Version version) ? version : new Version(0, 0);
    }

    public class MFPSAddonsWindow : EditorWindow
    {
        #region Parameters
        public TutorialWizardText superText { get; set; }
        public AddonsVersionList VersionData;
        public EditorSpinnerGUI loadingSpinner { get; set; }
        public LovattoStudioAccount lsAccount;
        public List<string> addonsWithNewVersions = new();
        private readonly HashSet<string> addonsWithUpdates = new(StringComparer.OrdinalIgnoreCase);
        public GUISkin mfpsSkin;
        public Dictionary<string, GUIStyle> styles { get; set; } = new() { { "titleH2", null }, { "borders", null }, { "text", null }, { "button", null }, { "foldout", null } };
        public Dictionary<string, List<AddonsChangeHistory>> addonsChangeLogs { get; set; } = new();
        private Vector2 addonsList = new();
        private Vector2 changeList = new();
        private int addonID = -1;
        private readonly EditorWWW WWW = new();
        private StoreData AddonsInfoData = null;
        Version MFPSVersion;
        private int WindowState = 0;
        private GUIStyle TextStyleFlat, inputFieldStyle = null;
        private CustomWindows contentWindow = CustomWindows.Addons;
        private readonly float leftPanelWidth = 230;
        private readonly bool[] questionFoulds = new bool[] { false, false, false, false, false, false, false };
        Rect contentAreaSize;
        private bool initGUI = false;
        public GUIStyle outLineStyle, outlineOrange;
        private GUIStyle changeLogStyle, rightSideText;
        private GUIStyle textStyle, miniBold, miniLabel;
        public Texture2D downloadIcon;
        private readonly List<int> sortedAddonIndices = new();
        public string userName, userEmail = "";
        public string userPass = "";
        public LovattoStudioAccount.AccountAddons accountAddons;
        private float downloadProgress = 0;
        public bool recheckCache = false;
        private bool init = false;
        Vector2 updateScroll, downloadScroll = Vector2.zero;
        private MFPSAddonsData Data => MFPSAddonsData.Instance;
        public SearchField m_searchField { get; set; }
        private string searchStr = "";
        private string normalizedSearch = "";
        private string statusMessage = "";
        private string statusDetails = "";
        private MessageType statusType = MessageType.None;
        private AddonStatusFilter statusFilter = AddonStatusFilter.All;
        private int refreshGeneration;
        private bool refreshInProgress;
        private bool packageInfoRequestInProgress;
        private bool isShowingCachedData;
        private string cachedVersionsJson;
        private string cachedStoreJson;
        private DateTime cacheUpdatedUtc;
        public int showPerPage = 25;
        public int currentPage = 0;
        public int changeLogsCount = 0;
        #endregion

        /// <summary>
        /// 
        /// </summary>
        private void OnEnable()
        {
            minSize = new Vector2(800, 500);
            MFPSVersion = ParseVersionOrDefault(AssetData.Version);
            LoadMetadataCache();
            if (!init || VersionData == null)
            {
                LovattoStats.SetStat("addons_window", 1, LovattoStats.OpType.ADD);
                Data?.UpdateValues();
                PrepareData();
                StartRefresh();
                init = true;
            }
            else
            {
                WindowState = 0;
                if (VersionData != null) { PrepareData(); }
            }

            loadingSpinner = new EditorSpinnerGUI();
            loadingSpinner.Initializated(this);
            titleContent = new GUIContent("Addons", bl_MFPSManagerWindow.GetUnityIcon("d_PreMatCube"));
            mfpsSkin = Resources.Load<GUISkin>("content/MFPSEditorSkin") as GUISkin;
            initGUI = false;
            superText ??= new TutorialWizardText();
            if (lsAccount == null)
            {
                lsAccount = new LovattoStudioAccount(this);
                var credentials = lsAccount.CheckSession();
                if (credentials != null)
                {
                    userName = credentials.Username;
                    userEmail = credentials.Email;
                    userPass = credentials.Password;
                }
            }
            m_searchField = new SearchField();
        }

        private void OnDisable()
        {
            refreshGeneration++;
            refreshInProgress = false;
        }

        /// <summary>
        /// 
        /// </summary>
        public void OpenAddonPage(string addonName)
        {
            if (Data?.Addons == null || string.IsNullOrEmpty(addonName)) return;

            for (int i = 0; i < Data.Addons.Count; i++)
            {
                if (Data.Addons[i] != null && string.Equals(Data.Addons[i].NiceName, addonName, StringComparison.OrdinalIgnoreCase))
                {
                    addonID = i;
                    contentWindow = CustomWindows.Addons;
                    changeList = Vector2.zero;
                    break;
                }
            }
            Data.UpdateValues();
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnGUI()
        {
            MFPSEditorStyles.DrawBackground(new Rect(0, 0, position.width, position.height), MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor());
            InitGUI();
            if (Data == null)
            {
                EditorGUILayout.HelpBox("MFPSAddonsData could not be loaded from Resources. Reimport MFPS or restore the missing asset.", MessageType.Error);
                return;
            }

            EditorStyles.toolbarButton.richText = true;
            Header();
            DrawStatusMessage();
            GUILayout.BeginHorizontal();
            LeftPanel();
            GUILayout.Space(5);
            ContentArea();
            GUILayout.EndHorizontal();

            if (refreshInProgress || WindowState == 1) { Loading(); }
            DownloadBar();
        }

        /// <summary>
        /// 
        /// </summary>
        void Loading()
        {
            EditorGUI.DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.5f));
            Vector2 sp = new(position.width - 20, position.height - 20);
            loadingSpinner.DrawSpinner(sp);
#if !CONST_UPDATE
            Repaint();
#endif
        }

        /// <summary>
        /// 
        /// </summary>
        void Header()
        {
            var r = EditorGUILayout.BeginVertical(GUILayout.Height(22));
            GUILayout.Space(2);
            EditorGUILayout.BeginHorizontal();
            EditorGUI.DrawRect(r, MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true));
            GUILayout.Space(4);
            var bt = MFPSEditorStyles.EditorSkin.customStyles[11];
            if (GUILayout.Button("Home", bt))
            {
                contentWindow = CustomWindows.Addons;
                addonID = -1;
            }
            GUILayout.Space(4);
            if (GUILayout.Button("Store", bt))
            {
                if (AllowLSLinks())
                {
                    Application.OpenURL("https://www.lovattostudio.com/en/shop/");
                }
                else
                {
                    contentWindow = CustomWindows.ASCompliance;
                }
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Downloads", bt))
            {
                if (AllowLSLinks())
                {
                    contentWindow = CustomWindows.Auth;
                    if (!string.IsNullOrEmpty(userName) && accountAddons == null && lsAccount.AccountStatus != LovattoStudioAccount.Status.AuthFailed)
                    {
                        AuthWithAccount();
                    }
                }
                else
                {
                    contentWindow = CustomWindows.ASCompliance;
                }
            }
            GUI.enabled = true;

            GUILayout.Space(4);
            if (GUILayout.Button("Help", bt))
            {
                contentWindow = CustomWindows.Help;
            }
            GUILayout.Space(4);
            using (new EditorGUI.DisabledScope(refreshInProgress))
            {
                if (GUILayout.Button(new GUIContent(TutorialWizard.CustomImages.GetUnityIcon("Refresh"), refreshInProgress ? "Refreshing addon metadata..." : "Refresh addon metadata"), bt))
                {
                    StartRefresh();
                }
            }
            GUI.color = MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true);
            var rbtmr = GUILayoutUtility.GetLastRect();
            GUI.Label(rbtmr, TutorialWizard.CustomImages.GetUnityIcon("Refresh"));
            GUI.color = Color.white;

            GUILayout.Space(4);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(2);
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// 
        /// </summary>
        void LeftPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(leftPanelWidth));

            GUILayout.Space(2);
            var seachrRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none);
            m_searchField ??= new SearchField();
            string newSearch = m_searchField.OnGUI(seachrRect, searchStr);
            if (!string.Equals(newSearch, searchStr, StringComparison.Ordinal))
            {
                searchStr = newSearch;
                normalizedSearch = searchStr.Trim();
            }
            GUILayout.Space(2);

            AddonStatusFilter newFilter = (AddonStatusFilter)EditorGUILayout.EnumPopup(statusFilter, EditorStyles.toolbarPopup);
            if (newFilter != statusFilter)
            {
                statusFilter = newFilter;
                addonsList = Vector2.zero;
            }
            GUILayout.Space(2);

            addonsList = GUILayout.BeginScrollView(addonsList);
            GUILayout.Space(2);
            bool primaryColor = true;
            for (int sortedIndex = 0; sortedIndex < sortedAddonIndices.Count; sortedIndex++)
            {
                int i = sortedAddonIndices[sortedIndex];
                if (i < 0 || i >= Data.Addons.Count) continue;
                MFPSAddonsInfo addon = Data.Addons[i];
                if (addon == null) continue;
                if (!MatchesStatusFilter(addon)) continue;

                if (normalizedSearch.Length > 0)
                {
                    if (string.IsNullOrEmpty(addon.NiceName) || addon.NiceName.IndexOf(normalizedSearch, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                }

                Rect r = GUILayoutUtility.GetRect(205, 18);
                var bc = MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true);
                bc.a = primaryColor ? 1 : 0.7f;
                TutorialWizard.Style.DrawGlowRect(r, bc, Color.white);
                primaryColor = !primaryColor;

                if (GUI.Button(r, "", GUIStyle.none))
                {
                    addonID = i;
                    changeList = Vector2.zero;
                    contentWindow = CustomWindows.Addons;
                }
                if (i == addonID)
                {
                    Rect rs = r;
                    rs.width = 4;
                    EditorGUI.DrawRect(rs, MFPSEditorStyles.LovattoEditorPalette.GetHighlightColor());
                }
                r.x += 5;
                GUI.Label(r, addon.NiceName, miniLabel);
                r.x += 140;
                Rect rr = r;
                rr.width = 75;
                GUI.Label(rr, addon.CurrentVersion, miniLabel);

                if (addon.isIntegrated)
                {
                    rr.x += 34;
                    rr.width = 40;
                    string color = "C0E738";
                    if (addon.DoNotRequireEnabled)
                    {
                        color = "8A8A8AFF";
                    }
                    GUI.Label(rr, $"<color=#{color}>✓</color>", miniLabel);
                }
                else rr.x += 15;

                if (addonsWithNewVersions.Contains(addon.NiceName))
                {
                    rr.x += 14;
                    rr.width = 40;
                    rr.y += 1;
                    GUI.Label(rr, new GUIContent(downloadIcon, "Update Available"));
                }
                GUILayout.Space(2);
            }
            GUILayout.Space(40);
            GUILayout.EndScrollView();
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
        }

        private bool MatchesStatusFilter(MFPSAddonsInfo addon)
        {
            switch (statusFilter)
            {
                case AddonStatusFilter.Installed:
                    return addon.isInProject;
                case AddonStatusFilter.Enabled:
                    return addon.isIntegrated;
                case AddonStatusFilter.Updates:
                    return addonsWithUpdates.Contains(addon.NiceName);
                case AddonStatusFilter.Incompatible:
                    return addon.isInProject && addon.Info != null && !addon.CompatibleWithThisMFPS;
                default:
                    return true;
            }
        }

        private void DrawStatusMessage()
        {
            if (string.IsNullOrEmpty(statusMessage)) return;

            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(EditorGUIUtility.IconContent(statusType == MessageType.Error ? "console.erroricon" :
                    statusType == MessageType.Warning ? "console.warnicon" : "console.infoicon"), GUILayout.Width(22), GUILayout.Height(22));
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(statusMessage, EditorStyles.wordWrappedLabel);
                    if (!string.IsNullOrEmpty(statusDetails))
                    {
                        GUILayout.Label(statusDetails, EditorStyles.miniLabel);
                    }
                }
                GUILayout.FlexibleSpace();
                if (statusType == MessageType.Error || statusType == MessageType.Warning)
                {
                    if (GUILayout.Button("Copy details", EditorStyles.miniButton, GUILayout.Width(85)))
                    {
                        EditorGUIUtility.systemCopyBuffer = $"{statusMessage}\n{statusDetails}";
                    }
                    using (new EditorGUI.DisabledScope(refreshInProgress))
                    {
                        if (GUILayout.Button("Retry", EditorStyles.miniButton, GUILayout.Width(50))) StartRefresh();
                    }
                }
                if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24)))
                {
                    statusMessage = "";
                    statusDetails = "";
                    statusType = MessageType.None;
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        void ContentArea()
        {
            contentAreaSize = EditorGUILayout.BeginVertical();
            EditorStyles.boldLabel.richText = true;
            EditorStyles.label.richText = true;
            EditorStyles.miniLabel.richText = true;
            GUI.skin.label.richText = true;
            if (contentWindow == CustomWindows.Addons)
            {
                DrawAddons();
            }
            else if (contentWindow == CustomWindows.Help) { DrawHelp(); }
            else if (contentWindow == CustomWindows.Auth) { DrawAuth(); }
            else if (contentWindow == CustomWindows.ASCompliance) { DrawAsCompliance(); }

            if (contentWindow != CustomWindows.Addons)
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("BACK", EditorStyles.toolbarButton, GUILayout.Width(50)))
                {
                    contentWindow = CustomWindows.Addons;
                }
            }
            EditorGUILayout.EndVertical();
        }

        void DrawAddons()
        {
            if (addonID >= Data.Addons.Count) addonID = -1;

            if (addonID >= 0 && Data.Addons[addonID] != null)
            {
                MFPSAddonsInfo addon = Data.Addons[addonID];
                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label(string.Format("<size=22><color=white>{0}</color></size> ", addon.NiceName.ToUpper()), EditorStyles.boldLabel);
                string it = addon.isIntegrated ? "<color=#BAFF00FF>ENABLED</color>" : "<color=red>DISABLED</color>";
                Color ic = addon.isIntegrated ? Color.green : Color.red;
                Rect rt = GUILayoutUtility.GetRect(outlineOrange.CalcSize(new GUIContent(it)).x, 20);
                rt.y += 5;
                if (!string.IsNullOrEmpty(addon.KeyName))
                {
                    GUI.color = ic;
                    GUI.Label(rt, it, outlineOrange);
                    GUI.color = Color.white;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                string currentVersion = addon.Info == null ? addon.CurrentVersion : addon.Info.Version;
                GUILayout.Label(string.Format("<size=14>Version <b>{0}</b></size>", currentVersion), TextStyleFlat);
                GUILayout.Space(20);
                GUILayout.Label(string.Format("<size=14>Last Version <b>{0}</b></size>", addon.LastVersion), TextStyleFlat);
                bool notKnowVersion = false;
                //check version
                if (!Version.TryParse(addon.LastVersion, out Version nv))
                {
                    nv = new Version("1.0");
                    notKnowVersion = true;
                }
                if (!Version.TryParse(currentVersion, out Version lv))
                {
                    lv = new Version("1.0");
                    notKnowVersion = true;
                }
                if (nv.CompareTo(lv) == 1 && !notKnowVersion)
                {
                    GUILayout.Space(10);
                    GUI.color = new Color(0, 0.8256686f, 1, 1);
                    GUILayout.Label($"<size=8>NEW VERSION AVAILABLE</size>", outlineOrange);
                    GUI.color = Color.white;
                }
                GUILayout.Space(10);
                if (addon.Info != null && !string.IsNullOrEmpty(addon.Info.TutorialScript))
                {
                    GUI.color = new Color(1, 0.6938923f, 0, 1);
                    if (GUILayout.Button("DOCUMENTATION", outlineOrange))
                    {
                        Type tutorialType = FindEditorType(addon.Info.TutorialScript);
                        if (tutorialType != null && typeof(EditorWindow).IsAssignableFrom(tutorialType))
                        {
                            GetWindow(tutorialType);
                        }
                        else
                        {
                            Debug.LogWarning($"Documentation window type '{addon.Info.TutorialScript}' was not found for {addon.NiceName}.");
                        }
                    }
                    GUI.color = Color.white;
                }
                GUILayout.FlexibleSpace();

                StoreProduct sp = AddonInfo(addon.NiceName);
                if (!addon.isInProject && sp != null)
                {
                    Rect br = GUILayoutUtility.GetRect(50, 20);
                    br.y -= 20;
                    br.height += 30;
                    GUI.color = new Color(0, 0.8256686f, 1, 1);
                    if (GUI.Button(br, new GUIContent("<b>GET</b>", bl_MFPSManagerWindow.GetUnityIcon("Favorite Icon")), MFPSEditorStyles.OutlineButtonStyle))
                    {
                        if (AllowLSLinks())
                        {
                            OpenUrlIfValid(sp.Url);
                        }
                        else
                        {
                            Debug.LogWarning("The Asset Store version of MFPS doesn't allow open lovattostudio.com links from the editor due to AS policies.");
                        }
                    }
                    GUI.color = Color.white;
                    GUILayout.Space(30);
                }

                GUILayout.EndHorizontal();

                GUILayout.Space(5);

                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.Space(20);
                    if (addon.isInProject)
                    {
                        string ct = addon.CompatibleWithThisMFPS ? "Compatible with <b>MFPS" : "No Compatible with <b>MFPS";
                        GUILayout.Label(string.Format("■  {0} {1}</b>", ct, AssetData.Version), miniLabel);
                        if (string.IsNullOrEmpty(addon.KeyName) || addon.DoNotRequireEnabled)
                        {
                            GUILayout.Label(" ■  This addon does not require to be enabled", miniLabel);
                        }
                    }
                    else
                    {
                        GUILayout.Label("This Addons is not present in this project.");
                    }
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();

                if (addon.isInProject)
                {
                    EditorGUILayout.BeginHorizontal();
                    {
                        GUILayout.Space(20);
                        string path = $"Assets/Addons/{addon.FolderName}";
                        path = path.Replace("/", " > ");
                        string location = $"■  <b>Location:</b> {path}";
                        GUILayout.Label(location, miniLabel);
                    }
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.Space(10);
                    changeList = GUILayout.BeginScrollView(changeList);
                    GUILayout.Space(10);
                    if (sp != null)
                    {
                        Rect r = EditorGUILayout.BeginVertical(styles["borders"]);
                        EditorGUI.DrawRect(r, new Color(1, 1, 1, 0.02f));
                        GUILayout.Label("<b>Description</b>", TextStyleFlat);
                        GUILayout.Label(sp.Description, TextStyleFlat);
                        EditorGUILayout.EndVertical();
                        GUILayout.Space(20);
                    }
                    if (addon.Info != null && !string.IsNullOrEmpty(addon.Info.Instructions))
                    {
                        //DrawSeparator();
                        Rect r = EditorGUILayout.BeginVertical(styles["borders"]);
                        EditorGUI.DrawRect(r, new Color(1, 1, 1, 0.02f));
                        superText?.DrawText(addon.Info.Instructions, TextStyleFlat);
                        EditorGUILayout.EndVertical();
                    }
                    if (addonsChangeLogs != null && addonsChangeLogs.Count > 0)
                    {
                        List<AddonsChangeHistory> changesOfThisAddon = null;
                        if (addonsChangeLogs.ContainsKey(addon.NiceName))
                        {
                            changesOfThisAddon = addonsChangeLogs[addon.NiceName];
                        }
                        if (changesOfThisAddon != null && changesOfThisAddon.Count > 0)
                        {
                            GUILayout.Space(20);
                            Rect r = EditorGUILayout.BeginVertical(styles["borders"]);
                            EditorGUI.DrawRect(r, new Color(1, 1, 1, 0.02f));
                            GUILayout.Label("<size=18><b>CHANGE LOG</b></size>", TextStyleFlat);
                            GUILayout.Space(10);
                            for (int i = changesOfThisAddon.Count - 1; i >= 0; i--)
                            {
                                DrawChangeLogBox(changesOfThisAddon[i]);
                                GUILayout.Space(5);
                            }
                            EditorGUILayout.EndVertical();
                        }
                    }
                    GUILayout.Space(50);
                    GUILayout.EndScrollView();
                }
                GUILayout.Space(25);
                EditorGUILayout.EndHorizontal();

                //footarea

                GUILayout.FlexibleSpace();

                var fr = EditorGUILayout.BeginVertical(GUILayout.Height(30));
                GUILayout.Space(4);
                EditorGUILayout.BeginHorizontal();
                EditorGUI.DrawRect(fr, MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true));

                GUILayout.FlexibleSpace();
                string ipt = addon.isInProject ? "Addon is present in the project" : "Addon is not present in the Project";
                GUILayout.Label(ipt, miniLabel, GUILayout.ExpandHeight(true));
                if (!addon.isInProject)
                {
                    GUILayout.Space(4);
                    if (GUILayout.Button("GET THIS ADDON", MFPSEditorStyles.EditorSkin.customStyles[12]))
                    {
                        if (sp != null)
                        {
                            if (AllowLSLinks())
                            {
                                OpenUrlIfValid(sp.Url);
                            }
                            else
                            {
                                if (sp.GetAssetStoreUrl(out string url))
                                {
                                    Application.OpenURL(url);
                                }
                                else
                                    Debug.LogWarning("The Asset Store version of MFPS doesn't allow open lovattostudio.com links from the editor due to AS policies.");
                            }
                        }
                    }
                }

                GUILayout.Space(5);
                if (!string.IsNullOrEmpty(addon.KeyName) && !addon.DoNotRequireEnabled)
                {
                    GUI.enabled = addon.isInProject;
                    string idt = addon.isIntegrated ? "DISABLE" : "ENABLE";
                    if (GUILayout.Button(idt, MFPSEditorStyles.EditorSkin.customStyles[12]))
                    {
                        if (!addon.isIntegrated) LovattoStats.SetStat($"addon-active-{addon.NiceName}", 1);
                        EditorUtils.SetEnabled(addon.KeyName, !addon.isIntegrated);
                        WindowState = 1;
                    }
                    GUI.enabled = true;
                }
                GUILayout.Space(20);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
                EditorGUILayout.EndVertical();
            }
            else
            {
                DrawUpdates();
            }
        }

        void DrawUpdates()
        {
            if (VersionData?.ChangeHistory == null || VersionData.ChangeHistory.Count == 0)
            {
                EditorGUILayout.HelpBox(string.IsNullOrEmpty(statusMessage) ? "No addon update history is available." : statusMessage, MessageType.Info);
                return;
            }

            GUILayout.Space(10);
            updateScroll = GUILayout.BeginScrollView(updateScroll);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(10);
                GUILayout.BeginVertical();
                GUILayout.Label("<size=20>ADDONS UPDATES</size>", mfpsSkin.customStyles[4]);
                GUILayout.Space(10);

                int pageSize = Mathf.Max(1, showPerPage);
                int pageCount = Mathf.CeilToInt(changeLogsCount / (float)pageSize);
                currentPage = Mathf.Clamp(currentPage, 0, Mathf.Max(0, pageCount - 1));
                int startIndex = changeLogsCount - 1 - (currentPage * pageSize);
                int endIndex = Mathf.Max(0, startIndex - pageSize + 1);

                for (int i = startIndex; i >= endIndex; i--)
                {
                    AddonsChangeHistory history = VersionData.ChangeHistory[i];
                    if (history != null) DrawChangeLogBox(history);
                    GUILayout.Space(5);
                }

                GUILayout.Space(10);
                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.FlexibleSpace();
                    for (int i = 0; i < pageCount; i++)
                    {
                        GUI.enabled = currentPage != i;
                        if (GUILayout.Button($"{i + 1}"))
                        {
                            currentPage = i;
                            updateScroll = Vector2.zero;
                        }
                        GUI.enabled = true;
                    }
                    GUILayout.FlexibleSpace();
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.EndVertical();
                GUILayout.Space(10);
            }
            GUILayout.EndScrollView();
        }

        void DrawAuth()
        {
            var lw = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 75;
            var accr = EditorGUILayout.BeginVertical();
            {
                GUILayout.Space(4);
                EditorGUI.DrawRect(accr, MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true));
                if (lsAccount.AccountStatus != LovattoStudioAccount.Status.Authenticated)
                    DrawText("Login with your <b>lovattostudio.com</b> account to access to your owned addons.", GUILayout.Height(22));
                EditorGUILayout.BeginHorizontal(GUILayout.Height(22));
                GUILayout.Space(10);
                if (lsAccount.AccountStatus != LovattoStudioAccount.Status.Authenticated)
                {
                    GUI.enabled = lsAccount.AccountStatus != LovattoStudioAccount.Status.Authenticating;
                    userEmail = EditorGUILayout.TextField("<color=#white>Email</color>", userEmail, inputFieldStyle, GUILayout.Width(275));
                    GUILayout.Space(10);
                    userPass = EditorGUILayout.PasswordField("<color=#white>Password</color>", userPass, inputFieldStyle, GUILayout.Width(200));
                    EditorGUIUtility.labelWidth = lw;
                    GUILayout.Space(30);
                    GUI.enabled = GUI.enabled && !string.IsNullOrEmpty(userEmail) && !string.IsNullOrEmpty(userPass);
                    if (GUILayout.Button("Auth", MFPSEditorStyles.EditorSkin.customStyles[12], GUILayout.Width(100)))
                    {
                        AuthWithAccount();
                    }
                    GUI.enabled = true;
                }
                else
                {
                    DrawText($"Logged as: <b>{userName}</b>", GUILayout.Height(22));
                    GUILayout.Space(30);
                    if (GUILayout.Button("Log Out", MFPSEditorStyles.EditorSkin.customStyles[12], GUILayout.Width(100)))
                    {
                        userName = userEmail = userPass = "";
                        lsAccount.Logout();
                        accountAddons = null;
#if !CONST_UPDATE
            Repaint();
#endif
                    }
                }
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            EditorGUILayout.EndVertical();

            if (accountAddons == null || accountAddons.data == null || accountAddons.data.Count <= 0) return;

            GUILayout.Space(30);

            EditorGUILayout.BeginHorizontal();
            DrawText($"Addons available to download ({accountAddons.data.Count})");
            GUILayout.FlexibleSpace();
            if (DrawButton("Refresh", GUILayout.Width(100)))
            {
                AuthWithAccount();
            }
            EditorGUILayout.EndHorizontal();
            DrawSeparator();

            downloadScroll = GUILayout.BeginScrollView(downloadScroll);
            foreach (var addon in accountAddons.data)
            {
                bool v = EditorGUILayout.Foldout(addon._isExpanded, addon.asset, styles["foldout"]);
                if ((v != addon._isExpanded && v == true) || (recheckCache && addon._isExpanded))
                {
                    for (int i = 0; i < addon.links.Count; i++)
                    {
                        addon.links[i].CheckIfCached(addon, i);
                    }
                }

                addon._isExpanded = v;

                if (addon._isExpanded)
                {
                    var br = EditorGUILayout.BeginVertical();
                    EditorGUI.DrawRect(br, MFPSEditorStyles.LovattoEditorPalette.GetBackgroundColor(true));
                    GUILayout.Space(5);
                    for (int i = addon.links.Count - 1; i >= 0; i--)
                    {
                        var link = addon.links[i];
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(20);
                        DrawText(link.name, GUILayout.MinWidth(150));
                        GUILayout.Space(20);
                        GUI.enabled = !lsAccount.IsLoading;

                        string btnName = link._isCached ? "Import" : $"Download <size=10>({link.GetFileLength()})</size>";
                        if (DrawButton(btnName, GUILayout.MinWidth(120)))
                        {
                            if (link._isCached)
                            {
                                addon.ImportCachedPackage(i);
                            }
                            else
                            {
                                lsAccount.DownloadAddon(addon, i, OnDownloadingAddon, () =>
                                {
                                    recheckCache = true;
                                });
                            }
                        }

                        if (link._isCached)
                        {
                            if (DrawButton("Download again", GUILayout.MinWidth(120)))
                            {
                                lsAccount.DownloadAddon(addon, i, OnDownloadingAddon, () =>
                                {
                                    recheckCache = true;
                                }, true);
                            }
                        }

                        GUI.enabled = true;
                        GUILayout.FlexibleSpace();

                        GUILayout.Space(10);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(5);
                    }
                    EditorGUILayout.EndVertical();
                }
                DrawSeparator();
            }
            GUILayout.EndScrollView();
            recheckCache = false;
        }

        void DrawAsCompliance()
        {
            GUILayout.Space(20);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.TextArea("If you downloaded <b>MFPS</b> from the Unity Asset Store, you may notice that the <b>Downloads</b> tab in the Addons Manager window is inaccessible, and links to external web pages for addons do not open. This limitation is in place to comply with Unity Asset Store policies.\n\nHowever, as the end user, you can manually enable these features if you wish. To do so:\n\n1. Navigate to the following folder in your project:  • <b>Assets ➔ MFPS ➔ Scripts ➔ Internal ➔ Editor ➔ MFPS ➔ Resources</b>\n\n2. Locate and delete the prefab named <b><i>_ASCOMPLIANCE_</i></b>.\n\nOnce this object is removed, the restrictions will no longer apply, and you will be able to access the Downloads tab and open external links as intended.", TextStyleFlat);
            EditorGUILayout.EndVertical();
        }

        void DownloadBar()
        {
            if (downloadProgress <= 0) return;

            float x = 205 + 50;
            var r = new Rect(x, position.height - 40, position.width - x - 50, 10);
            var p = r;
            p.width = r.width * downloadProgress;

            EditorGUI.DrawRect(r, new Color(1, 1, 1, 0.3f));
            EditorGUI.DrawRect(p, MFPSEditorStyles.LovattoEditorPalette.GetHighlightColor());
        }

        private void OnDownloadingAddon(float progress)
        {
            downloadProgress = progress;
#if !CONST_UPDATE
            Repaint();
#endif
        }

        private void AuthWithAccount()
        {
            if (lsAccount == null || lsAccount.IsLoading) return;
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrEmpty(userPass))
            {
                statusMessage = "Enter both your email address and password.";
                return;
            }

            WindowState = 1;
            lsAccount.Authenticate(userEmail, userPass, (r) =>
            {
                if (r.Success)
                {
                    accountAddons = r.Addons;
                    userName = accountAddons?.username ?? userEmail;
                    statusMessage = "";
                }
                else
                {
                    statusMessage = string.IsNullOrEmpty(r.Message) ? "Authentication failed." : r.Message;
                    Debug.LogError(r.Message);
                }
                WindowState = 0;
#if !CONST_UPDATE
            Repaint();
#endif
            });
        }

        void DrawChangeLogBox(AddonsChangeHistory a)
        {
            Rect r = EditorGUILayout.BeginVertical(styles["borders"], GUILayout.MaxHeight(50));
            {
                GUILayout.Space(4);
                using (new GUILayout.HorizontalScope())
                {
                    var content = new GUIContent($"<b><color=black>{a.Addon}</color></b>");
                    var size = textStyle.CalcSize(content);
                    var lr = GUILayoutUtility.GetRect(content, textStyle, GUILayout.Width(size.x));

                    if (Data != null && Data.Addons != null)
                    {
                        if (GUI.Button(lr, GUIContent.none, GUIStyle.none))
                        {
                            int aid = Data.Addons.FindIndex(x => x.NiceName == a.Addon);
                            addonID = aid;
                            contentWindow = CustomWindows.Addons;
                        }
                    }
                    lr.x -= 7; lr.width += 4;
                    lr.y -= 7; lr.height += 4;
                    MFPSEditorStyles.DrawBackground(lr, Color.white);
                    lr.y += 2; lr.x += 2;
                    GUI.Label(lr, content, textStyle);

                    lr.x = lr.width + 30;
                    lr.width = 200;
                    GUI.Label(lr, $"<color=#FFBBC5>{a.From}</color> ➞ <color=#EEFBA9>{a.To}</color>", textStyle);
                    //GUILayout.Label($"<color=#FFBBC5>{a.From}</color> ➞ <color=#EEFBA9>{a.To}</color>", textStyle);
                    GUILayout.Label($"{a.Date}", rightSideText);
                }
                GUILayout.Label(a.Changes, changeLogStyle, GUILayout.MaxHeight(50));
                GUILayout.Space(4);
            }
            EditorGUILayout.EndVertical();
            GUILayout.Space(8);
        }

        void DrawHelp()
        {
            EditorStyles.foldout.richText = true;
            GUILayout.Space(20);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[6] = EditorGUILayout.Foldout(questionFoulds[6], "<i>Downloads and Links do not open?</i>", EditorStyles.foldout);
            if (questionFoulds[6])
            {
                EditorGUILayout.TextArea("If you downloaded <b>MFPS</b> from the Unity Asset Store, you may notice that the <b>Downloads</b> tab in the Addons Manager window is inaccessible, and links to external web pages for addons do not open. This limitation is in place to comply with Unity Asset Store policies.\n\nHowever, as the end user, you can manually enable these features if you wish. To do so:\n1. Navigate to the following folder in your project:  • <b>Assets ➔ MFPS ➔ Scripts ➔ Internal ➔ Editor ➔ MFPS ➔ Resources</b>\n\n2. Locate and delete the prefab named <b><i>_ASCOMPLIANCE_</i></b>.\n\nOnce this object is removed, the restrictions will no longer apply, and you will be able to access the Downloads tab and open external links as intended.", TextStyleFlat);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[0] = EditorGUILayout.Foldout(questionFoulds[0], "<i>How to report a bug/error with an addon?</i>", EditorStyles.foldout);
            if (questionFoulds[0])
            {
                EditorGUILayout.TextArea("If you have a problem with one of the addons or any relate question, you can get in touch with us in multiple ways:", TextStyleFlat);
                GUILayout.Space(10);
                if (GUILayout.Button("<color=yellow>Discord</color>", TextStyleFlat)) { Application.OpenURL("https://discord.gg/8zF5B4G"); }
                if (GUILayout.Button("<color=yellow>Email Form</color>", TextStyleFlat)) { Application.OpenURL("https://www.lovattostudio.com/en/select-support/"); }
                if (GUILayout.Button("<color=yellow>Direct Email</color>", TextStyleFlat)) { Application.OpenURL("mailto:contact.lovattostudio@gmail.com"); }
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[1] = EditorGUILayout.Foldout(questionFoulds[1], "<i>Where I can get these addons?</i>", EditorStyles.foldout);
            if (questionFoulds[1])
            {
                EditorGUILayout.TextArea("All addons listed here are available at lovattostudio.com store:", TextStyleFlat);
                GUILayout.Space(10);
                if (GUILayout.Button("Addons Shop", EditorStyles.toolbarButton))
                {
                    if (AllowLSLinks())
                        Application.OpenURL("https://www.lovattostudio.com/en/shop/");
                    else
                        Debug.LogWarning("The Asset Store version of MFPS doesn't allow open lovattostudio.com links from the editor due to AS policies.");
                }
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[2] = EditorGUILayout.Foldout(questionFoulds[2], "<i>Why addons are not include in the package?</i>", EditorStyles.foldout);
            if (questionFoulds[2])
            {
                EditorGUILayout.TextArea("basically it is to maintain a relatively low price for the main core package, if all the addons are added by default, the price of the package would rise to at least $250.00 or more for being a complete set," +
                    "so we decided to add the essential features to the core and let developers choose which extra extensions they want to integrate, that way developers just pay for what they want and we can keep improve the template and addons.", TextStyleFlat);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[3] = EditorGUILayout.Foldout(questionFoulds[3], "<i>How I can get a bundle of addons already integrated?</i>", EditorStyles.foldout);
            if (questionFoulds[3])
            {
                EditorGUILayout.TextArea("If you precise of certain addons and you wanna pay for all once and get all of them integrated in one package, you can contact us and request a price for that.", TextStyleFlat);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[4] = EditorGUILayout.Foldout(questionFoulds[4], "<i>How to know when there's an update of my addons?</i>", EditorStyles.foldout);
            if (questionFoulds[4])
            {
                EditorGUILayout.TextArea("If you purchase the addon in lovattostudio.com store, you should receive a email notifying about the update, as alternative you can check MFPS News in the Unity Editor <i>(MFPS -> News)</i> or " +
                    "check the forum addon page.", TextStyleFlat);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            questionFoulds[5] = EditorGUILayout.Foldout(questionFoulds[5], "<i>Is Lovatto an Alien?</i>", EditorStyles.foldout);
            if (questionFoulds[5])
            {
                EditorGUILayout.TextArea("Yes.", TextStyleFlat);
            }
            EditorGUILayout.EndVertical();
        }

        void DrawSeparator()
        {
            GUILayout.Space(7);
            Rect r = GUILayoutUtility.GetRect(contentAreaSize.width, 1);
            EditorGUI.DrawRect(r, new Color(1, 1, 1, 0.33f));
            GUILayout.Space(7);
        }

        void DrawText(string text, params GUILayoutOption[] options)
        {
            GUILayout.Label(text, TextStyleFlat, options);
        }

        bool DrawButton(string text, params GUILayoutOption[] options)
        {
            bool b = GUILayout.Button(text, MFPSEditorStyles.EditorSkin.customStyles[11], options);
            return b;
        }

        public void ReceiveInfo(string data, bool isError)
        {
            ReceiveVersionInfo(data, isError, refreshGeneration);
        }

        private void StartRefresh()
        {
            if (refreshInProgress) return;

            refreshInProgress = true;
            WindowState = 1;
            statusMessage = "";
            statusDetails = "";
            statusType = MessageType.None;
            int generation = ++refreshGeneration;
            WWW.SendRequest(MFPSAddonsDataEditor.VersionURL, null,
                (data, isError) => ReceiveVersionInfo(data, isError, generation));
            Repaint();
        }

        private void ReceiveVersionInfo(string data, bool isError, int generation)
        {
            if (generation != refreshGeneration) return;

            if (!isError && TryDeserialize(data, out VersionData))
            {
                cachedVersionsJson = data;
                isShowingCachedData = false;
                PrepareData();
                WWW.SendRequest("https://www.lovattostudio.com/game-system/mfps-addons-info/addons.txt", null,
                    (storeData, storeError) => ReceiveStoreInfo(storeData, storeError, generation));
            }
            else
            {
                FinishRefreshWithError(
                    isError ? "Could not retrieve addon updates." : "The addon update response was invalid.",
                    data,
                    generation);
            }
            Repaint();
        }

        /// <summary>
        /// 
        /// </summary>
        private void PrepareData()
        {
            if (Data?.Addons == null) return;

            CheckForNewAddons(VersionData);
            CheckNewVersions();
            FetchChangeLogsPerAddon();

            sortedAddonIndices.Clear();
            for (int i = 0; i < Data.Addons.Count; i++)
            {
                MFPSAddonsInfo addon = Data.Addons[i];
                if (addon == null) continue;
                BuildAddon(ref addon);
                sortedAddonIndices.Add(i);
            }

            sortedAddonIndices.Sort((left, right) => string.Compare(Data.Addons[left].NiceName, Data.Addons[right].NiceName, StringComparison.OrdinalIgnoreCase));

            if (VersionData?.ChangeHistory != null)
            {
                currentPage = 0;
                changeLogsCount = VersionData.ChangeHistory.Count;
            }
        }

        void CheckNewVersions()
        {
            if (VersionData?.Data == null || Data?.Addons == null) return;

            addonsWithNewVersions.Clear();
            addonsWithUpdates.Clear();
            for (int i = 0; i < VersionData.Data.Count; i++)
            {
                MFPSAddonVersion updated = VersionData.Data[i];
                if (updated == null) continue;
                MFPSAddonsInfo mai = Data.Addons.Find(x => x != null && string.Equals(x.NiceName, updated.Name, StringComparison.OrdinalIgnoreCase));
                if (mai == null || string.IsNullOrEmpty(updated.Version)) continue;
                if (!Version.TryParse(updated.Version, out Version nv)) continue;
                string lvs = mai.Info == null ? mai.CurrentVersion : mai.Info.Version;
                if (string.IsNullOrEmpty(lvs)) continue;
                if (!Version.TryParse(lvs, out Version lv)) continue;

                if (nv.CompareTo(lv) <= 0) continue;
                addonsWithNewVersions.Add(updated.Name);
                addonsWithUpdates.Add(updated.Name);
            }
        }

        void CheckForNewAddons(AddonsVersionList addons)
        {
            if (addons?.Data == null || Data?.Addons == null) return;

            for (int i = 0; i < addons.Data.Count; i++)
            {
                var addon = addons.Data[i];
                if (addon != null && !Data.Addons.Exists(x => x != null && string.Equals(x.NiceName, addon.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    if (!packageInfoRequestInProgress)
                    {
                        packageInfoRequestInProgress = true;
                        EditorCoroutines.StartBackgroundTask(DownloadAddonsPackagesInfo());
                    }
                    break;
                }
            }
        }

        void FetchChangeLogsPerAddon()
        {
            if (VersionData?.ChangeHistory == null) return;

            addonsChangeLogs = new Dictionary<string, List<AddonsChangeHistory>>();
            for (int i = 0; i < VersionData.ChangeHistory.Count; i++)
            {
                var log = VersionData.ChangeHistory[i];
                if (log == null || string.IsNullOrEmpty(log.Addon)) continue;
                if (!addonsChangeLogs.ContainsKey(log.Addon))
                {
                    addonsChangeLogs.Add(log.Addon, new List<AddonsChangeHistory>());
                }
                addonsChangeLogs[log.Addon].Add(log);
            }
        }

        IEnumerator DownloadAddonsPackagesInfo()
        {
            using (UnityWebRequest w = UnityWebRequest.Get("https://www.lovattostudio.com/game-system/mfps-addons-info/addons-packages.txt"))
            {
                var r = w.SendWebRequest();
                while (!r.isDone) yield return null;

                if (!bl_UtilityHelper.IsNetworkError(w))
                {
                    var packages = JsonUtility.FromJson<AddonsPackages>(w.downloadHandler.text);
                    if (packages?.packages != null && Data?.Addons != null)
                    {
                        for (int i = 0; i < packages.packages.Count; i++)
                        {
                            var pack = packages.packages[i];
                            if (pack == null || string.IsNullOrWhiteSpace(pack.NiceName)) continue;
                            if (!Data.Addons.Exists(x => x != null && string.Equals(x.NiceName, pack.NiceName, StringComparison.OrdinalIgnoreCase)))
                            {
                                var info = new MFPSAddonsInfo
                                {
                                    NiceName = pack.NiceName,
                                    KeyName = pack.Key,
                                    MinVersion = pack.MinVersion,
                                    FolderName = pack.FolderName
                                };
                                Data.Addons.Add(info);
                                EditorUtility.SetDirty(Data);
                            }
                        }
                    }
                }
            }
            packageInfoRequestInProgress = false;
            PrepareData();
            Repaint();
        }

        void AddonsInfoDataReceive(string text, bool isError)
        {
            ReceiveStoreInfo(text, isError, refreshGeneration);
        }

        private void ReceiveStoreInfo(string text, bool isError, int generation)
        {
            if (generation != refreshGeneration) return;

            if (!isError)
            {
                try
                {
                    AddonsInfoData = string.IsNullOrWhiteSpace(text) ? null : JsonUtility.FromJson<StoreData>(text);
                    if (AddonsInfoData != null)
                    {
                        cachedStoreJson = text;
                        SaveMetadataCache();
                        statusMessage = $"Addon metadata updated at {DateTime.Now:HH:mm}.";
                        statusDetails = "Versions, changelogs, and store information were refreshed successfully.";
                        statusType = MessageType.Info;
                    }
                    else
                    {
                        FinishRefreshWithError("Addon store information was unavailable.", text, generation);
                        return;
                    }
                }
                catch (ArgumentException)
                {
                    FinishRefreshWithError("Addon store information was invalid.", text, generation);
                    return;
                }
            }
            else
            {
                FinishRefreshWithError("Could not retrieve addon store information.", text, generation);
                return;
            }
            refreshInProgress = false;
            WindowState = 0;
            Repaint();
        }

        void BuildAddon(ref MFPSAddonsInfo addon)
        {
            if (addon == null) return;

            string addonFolderPath = addon.GetFolderPath();
            addon.isInProject = addon.IsAddonInProject();
            addon.isIntegrated = addon.DoNotRequireEnabled ? addon.isInProject :
                !string.IsNullOrEmpty(addon.KeyName) && EditorUtils.CompilerIsDefine(addon.KeyName);
            bool dataChanged = false;

            if (addon.Info == null && addon.isInProject)
            {
                string[] guids = AssetDatabase.FindAssets("t:MFPSAddon", new[] { addonFolderPath });
                for (int i = 0; i < guids.Length; i++)
                {
                    string guidPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    MFPSAddon addonInfo = AssetDatabase.LoadAssetAtPath<MFPSAddon>(guidPath);
                    if (addonInfo == null) continue;
                    addon.Info = addonInfo;
                    dataChanged = true;
                    break;
                }
                LovattoStats.SetStat($"aa-{addon.NiceName}", 1);
            }

            addon.CompatibleWithThisMFPS = false;
            if (addon.Info != null)
            {
                addon.CompatibleWithThisMFPS = Version.TryParse(addon.Info.MinMFPSVersion, out Version minimumVersion) &&
                    MFPSVersion.CompareTo(minimumVersion) >= 0;
            }

            if (dataChanged) EditorUtility.SetDirty(Data);

            if (VersionData?.Data != null)
            {
                for (int i = 0; i < VersionData.Data.Count; i++)
                {
                    if (VersionData.Data[i].Name == addon.NiceName)
                    {
                        addon.LastVersion = VersionData.Data[i].Version;
                        addon.ChangeLog = VersionData.Data[i].ChangeLog;
                        return;
                    }
                }
            }
            addon.LastVersion = "--";
        }

        public StoreProduct AddonInfo(string addonName)
        {
            if (AddonsInfoData?.Products == null || string.IsNullOrEmpty(addonName)) return null;
            return AddonsInfoData.Products.Find(x => x != null && string.Equals(x.Name, addonName, StringComparison.OrdinalIgnoreCase));
        }

        private static bool TryDeserialize(string json, out AddonsVersionList result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                result = JsonUtility.FromJson<AddonsVersionList>(json);
                return result?.Data != null;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static Version ParseVersionOrDefault(string value) =>
            Version.TryParse(value, out Version version) ? version : new Version(0, 0);

        private static Type FindEditorType(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName)) return null;

            Type type = Type.GetType(typeName, false);
            if (type != null) return type;

            System.Reflection.Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                type = assemblies[i].GetType(typeName, false);
                if (type != null) return type;
            }
            return null;
        }

        private static void OpenUrlIfValid(string url)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out Uri parsed) &&
                (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
            {
                Application.OpenURL(parsed.AbsoluteUri);
                return;
            }

            Debug.LogWarning($"Cannot open invalid addon URL: '{url}'.");
        }

        private void FinishRefreshWithError(string message, string details, int generation)
        {
            if (generation != refreshGeneration) return;

            refreshInProgress = false;
            WindowState = 0;
            statusMessage = message;
            statusDetails = BuildFailureDetails(details);
            statusType = MessageType.Error;

            // A valid versions response is still useful even if the optional store request failed.
            if (!string.IsNullOrEmpty(cachedVersionsJson)) SaveMetadataCache();
            Repaint();
        }

        private string BuildFailureDetails(string details)
        {
            string fallback = isShowingCachedData && cacheUpdatedUtc != default ?
                $"Showing cached metadata from {cacheUpdatedUtc.ToLocalTime():g}." :
                "Local addon detection remains available. No cached remote metadata was found.";
            if (string.IsNullOrWhiteSpace(details)) return fallback;

            string compactDetails = details.Trim();
            const int maxDetailsLength = 500;
            if (compactDetails.Length > maxDetailsLength) compactDetails = compactDetails.Substring(0, maxDetailsLength) + "…";
            return $"{fallback}\nServer response: {compactDetails}";
        }

        private void LoadMetadataCache()
        {
            string path = GetMetadataCachePath();
            if (!File.Exists(path)) return;

            try
            {
                AddonMetadataCache cache = JsonUtility.FromJson<AddonMetadataCache>(File.ReadAllText(path));
                if (cache == null) return;

                cachedVersionsJson = cache.VersionsJson;
                cachedStoreJson = cache.StoreJson;
                DateTime.TryParse(cache.UpdatedUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out cacheUpdatedUtc);

                bool loadedVersions = TryDeserialize(cachedVersionsJson, out AddonsVersionList cachedVersions);
                if (loadedVersions)
                {
                    VersionData = cachedVersions;
                    isShowingCachedData = true;
                }

                if (!string.IsNullOrWhiteSpace(cachedStoreJson))
                {
                    AddonsInfoData = JsonUtility.FromJson<StoreData>(cachedStoreJson);
                }

                if (loadedVersions)
                {
                    statusMessage = cacheUpdatedUtc == default ? "Showing cached addon metadata." :
                        $"Showing cached addon metadata from {cacheUpdatedUtc.ToLocalTime():g}.";
                    statusDetails = "Refreshing in the background. Local addon status is current.";
                    statusType = MessageType.Info;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                statusMessage = "The local addon metadata cache could not be loaded.";
                statusDetails = exception.Message;
                statusType = MessageType.Warning;
            }
        }

        private void SaveMetadataCache()
        {
            if (string.IsNullOrWhiteSpace(cachedVersionsJson)) return;

            try
            {
                string path = GetMetadataCachePath();
                string directory = Path.GetDirectoryName(path);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);

                cacheUpdatedUtc = DateTime.UtcNow;
                AddonMetadataCache cache = new()
                {
                    VersionsJson = cachedVersionsJson,
                    StoreJson = cachedStoreJson,
                    UpdatedUtc = cacheUpdatedUtc.ToString("O")
                };
                File.WriteAllText(path, JsonUtility.ToJson(cache));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                statusMessage = "Addon metadata refreshed, but its local cache could not be saved.";
                statusDetails = exception.Message;
                statusType = MessageType.Warning;
            }
        }

        private static string GetMetadataCachePath() => Path.GetFullPath(Path.Combine("Library", "MFPS", "AddonManagerMetadata.json"));

        void InitGUI()
        {
            if (initGUI && styles["borders"] != null) return;

            TextStyleFlat = new(Resources.Load<GUISkin>("content/MFPSEditorSkin").customStyles[1])
            {
                wordWrap = true
            };

            inputFieldStyle = new(EditorStyles.textField)
            {
                richText = true
            };

            outLineStyle = new GUIStyle("ColorPickerCurrentExposureSwatchBorder");
            outLineStyle.padding.left -= 10;
            outLineStyle.padding.right -= 10;
            initGUI = true;
            EditorStyles.label.richText = true;
            changeLogStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = true,
                richText = true,
                fontStyle = FontStyle.Italic
            };
            changeLogStyle.normal.textColor = new Color(1, 1, 1, 0.7f);

            textStyle = new GUIStyle(EditorStyles.label);
            textStyle.normal.textColor = new Color(1, 1, 1, 0.7f);

            miniBold = new GUIStyle(EditorStyles.miniBoldLabel);
            miniLabel = new GUIStyle(EditorStyles.miniLabel);
            miniBold.normal.textColor = Color.white;
            miniLabel.normal.textColor = Color.white;
            miniLabel.richText = true;

            rightSideText = new GUIStyle(changeLogStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            outlineOrange = new GUIStyle("grey_border");
            outlineOrange.normal.textColor = Color.white;
            outlineOrange.padding.left += 4;
            outlineOrange.padding.right += 2;
            outlineOrange.padding.bottom += 2;
            outlineOrange.padding.top -= 2;

            downloadIcon = (Texture2D)EditorGUIUtility.IconContent("d_RotateTool").image;

            styles["textC"] = GetStyle("textac", (ref GUIStyle style) =>
            {
                style.alignment = TextAnchor.MiddleCenter;
                style.normal.textColor = new Color(0.399f, 0.399f, 0.399f, 1.00f);
                style.richText = true;
            }, "label");
            styles["titleH2"] = GetStyle("titleH2a", (ref GUIStyle style) =>
            {
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = Color.white;
                style.fontStyle = FontStyle.Bold;
                style.fontSize = 18;
            }, "label");
            styles["borders"] = GetStyle("grey_border", (ref GUIStyle style) =>
            {
                style.normal.textColor = new Color(0.399f, 0.399f, 0.399f, 1.00f);
                style.overflow.left = style.overflow.right = style.overflow.top = style.overflow.bottom = 5;
                style.padding.left = -5; style.padding.right = 5;
                style.margin.left = style.margin.right = 10;
            });

            styles["button"] = GetStyle("button", (ref GUIStyle style) =>
            {
                style.alignment = TextAnchor.MiddleCenter;
                style.normal.textColor = new Color(0.799f, 0.799f, 0.799f, 1.00f);
                style.richText = true;
            }, "button");

            styles["foldout"] = new GUIStyle(EditorStyles.foldout);
            styles["foldout"].normal.textColor = new Color(0.799f, 0.799f, 0.799f, 1.00f);
            styles["foldout"].focused.textColor = styles["foldout"].active.textColor =
                styles["foldout"].onNormal.textColor = styles["foldout"].onFocused.textColor = new Color(0.899f, 0.899f, 0.899f, 1.00f);
        }

        private GUIStyle GetStyle(string name, TutorialWizard.Style.OnCreateStyleOp onCreate, string overlap = "") => TutorialWizard.Style.GetUnityStyle(name, onCreate, overlap);

        [MenuItem("MFPS/Addons/Addons Manager", false, -10100)]
        public static void Open()
        {
            GetWindow<MFPSAddonsWindow>(true, "Addons");
        }

        /* [MenuItem("MFPS/Addons/Addons Manager", true)]
         static bool AllowedToOpen()
         {
             return AssetData.AssetStoreCompliant() == false;
         }*/

        public static bool AllowLSLinks()
        {
            return AssetData.AssetStoreCompliant() == false;
        }

        [System.Serializable]
        public enum CustomWindows
        {
            Addons = 0,
            Help = 1,
            AddonsToolbar = 2,
            Support = 3,
            Auth = 4,
            ASCompliance = 5,
        }

        private enum AddonStatusFilter
        {
            All,
            Installed,
            Enabled,
            Updates,
            Incompatible
        }

        [Serializable]
        private sealed class AddonMetadataCache
        {
            public string VersionsJson;
            public string StoreJson;
            public string UpdatedUtc;
        }
    }
#endif

    [System.Serializable]
    public class MFPSAddonsInfo
    {
        [Tooltip("Human-readable addon name shown in the Addons Manager.")]
        public string NiceName;
        [Tooltip("Scripting define symbol used to enable this addon.")]
        public string KeyName;
        [Tooltip("Latest addon version reported by the remote metadata.")]
        public string LastVersion;
        [Tooltip("Optional addon metadata asset found inside the installed addon folder.")]
        public MFPSAddon Info;
        [Tooltip("Installed version cached when no addon metadata asset is available.")]
        public string CurrentVersion = "--";
        [Tooltip("Minimum compatible MFPS version used when no addon metadata asset is available.")]
        public string MinVersion;
        [Tooltip("Folder name below Assets/Addons that identifies the installed addon.")]
        public string FolderName;
        [Tooltip("Enable when the addon works without a scripting define symbol.")]
        public bool DoNotRequireEnabled = false;
        [Tooltip("Legacy per-version changelog entries retained for metadata export compatibility.")]
        public List<VersionHistory> ChangeLog = new();

        [NonSerialized]
        public bool isInProject = false;
        [NonSerialized]
        public bool isIntegrated = false;
        [NonSerialized]
        public bool CompatibleWithThisMFPS = false;

        public Dictionary<string, string> GetInfoInDictionary()
        {
            Dictionary<string, string> data = new()
            {
                { "name", Info == null ? NiceName : Info.Name },
                { "currentVersion", Info == null ? CurrentVersion : Info.Version },
                { "TutorialScript", Info == null ? "" : Info.TutorialScript }
            };
            return data;
        }

        public string GetCurrentVersion
        {
            get
            {
                return Info != null ? Info.Version : CurrentVersion;
            }
        }

#if UNITY_EDITOR
        public string GetFolderPath() => string.IsNullOrWhiteSpace(FolderName) ? string.Empty : $"Assets/Addons/{FolderName.Trim().Trim('/', '\\')}";

        public bool IsAddonInProject()
        {
            string path = GetFolderPath();
            return !string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path);
        }
#endif
    }

    [System.Serializable]
    public class MFPSAddonVersion
    {
        [Tooltip("Addon name that this version metadata belongs to.")]
        public string Name;
        [Tooltip("Latest published addon version.")]
        public string Version;
        [Tooltip("Minimum MFPS version supported by this addon version.")]
        public string MinMFPS;
        [Tooltip("Legacy changelog entries associated with this addon.")]
        public List<VersionHistory> ChangeLog = new();
    }

    [System.Serializable]
    public class AddonsChangeHistory
    {
        [Tooltip("Addon name associated with this change.")]
        public string Addon;
        [Tooltip("Previous addon version.")]
        public string From;
        [Tooltip("New addon version.")]
        public string To;
        [Tooltip("Release date formatted as MM/dd/yyyy.")]
        public string Date;
        [Tooltip("Line-separated list of changes in this release.")]
        public string Changes;

        public DateTime DateTime => TryGetDate(out DateTime value) ? value : System.DateTime.MinValue;

        public bool TryGetDate(out DateTime value) => System.DateTime.TryParseExact(Date, "MM/dd/yyyy",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out value);

        public string GetDiscordChanges()
        {
            if (string.IsNullOrWhiteSpace(Changes)) return string.Empty;

            string[] changes = Changes.Split('\n');
            StringBuilder builder = new(Changes.Length + changes.Length * 3);
            for (int i = 0; i < changes.Length; i++)
            {
                string change = changes[i].Trim();
                if (change.Length == 0) continue;
                if (change[0] == '-') change = change.Substring(1).TrimStart();
                if (change.Length == 0) continue;

                builder.Append("- ").Append(change).Append('\n');
            }
            return builder.ToString();
        }
    }

    [Serializable]
    public class VersionHistory
    {
        [Tooltip("Version represented by this changelog entry.")]
        public string Version;
        [TextArea(3, 10)]
        [Tooltip("Summary of changes included in this version.")]
        public string ChangeLog;
    }

    [Serializable]
    public class AddonsVersionList
    {
        [Tooltip("Latest version metadata for each known addon.")]
        public List<MFPSAddonVersion> Data = new();
        [Tooltip("Combined chronological addon release history.")]
        public List<AddonsChangeHistory> ChangeHistory = new();
    }

    [Serializable]
    public class AddonsPackages
    {
        [Tooltip("Addon registrations available from the remote package catalog.")]
        public List<Package> packages = new();

        [Serializable]
        public class Package
        {
            [Tooltip("Human-readable addon name.")]
            public string NiceName;
            [Tooltip("Scripting define symbol used by the addon.")]
            public string Key;
            [Tooltip("Minimum compatible MFPS version.")]
            public string MinVersion;
            [Tooltip("Folder name expected below Assets/Addons.")]
            public string FolderName;
        }
    }
}
