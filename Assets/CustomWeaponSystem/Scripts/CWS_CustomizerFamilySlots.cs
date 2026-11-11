using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MFPS.Addon.Customizer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomWeaponSystem
{
    /// <summary>
    /// Customizer weapon list: one button per multi-weapon family (e.g. "KNIFE  >").
    /// Pressing it shows the family's current weapon and opens a dropdown NEXT TO the button with every
    /// weapon of that family. The dropdown is scrollable and always kept inside the screen, so families
    /// with many weapons still fit. Picking a weapon shows it (to adjust it as usual) and closes the
    /// dropdown; tapping anywhere else also closes it. Save stores the picked weapon as the player's choice.
    /// Lives on its own scene object; added by Tools/Custom Weapon System/Setup Family Customizers.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CWS_CustomizerFamilySlots : MonoBehaviour
    {
        private const string SavedSuffix = " *";          // ASCII: the menu font may lack a check-mark glyph
        private const string FamilyLabelSuffix = "  >";   // hints that the family button opens a dropdown

        [Header("Dropdown")]
        [SerializeField] private Color dropdownBackground = new Color(0f, 0f, 0f, 0.8f);
        [SerializeField] private Color scrollbarTrack = new Color(1f, 1f, 1f, 0.08f);
        [SerializeField] private Color scrollbarHandle = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Space between the family button and the dropdown (canvas units).")]
        [SerializeField] private float gap = 4f;
        [Tooltip("The dropdown never gets closer than this to the screen edges (canvas units).")]
        [SerializeField] private float screenMargin = 6f;
        [Tooltip("Same spacing as MFPS's weapon list.")]
        [SerializeField] private float rowSpacing = 2f;
        [SerializeField] private float padding = 2f;
        [SerializeField] private float scrollbarWidth = 4f;
        [SerializeField] private Button saveButtonOverride;

        private static readonly FieldInfo CustomizerWeaponField = typeof(bl_CustomizerInfoButton).GetField(
            "customizerWeapon", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo WeaponLabelField = typeof(bl_CustomizerInfoButton).GetField(
            "m_Text", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo SelectedUiField = typeof(bl_CustomizerInfoButton).GetField(
            "selectedUI", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo AllButtonsField = typeof(bl_CustomizerInfoButton).GetField(
            "AllButtons", BindingFlags.NonPublic | BindingFlags.Instance);

        private bl_CustomizerManager _manager;
        private Transform _weaponListPanel;
        private GameObject _buttonPrefab;
        private RectTransform _canvasRect;
        private readonly List<FamilySlotState> _families = new List<FamilySlotState>();
        private static bool _warnedMissingFamilies;

        // Currently open dropdown (only one at a time).
        private FamilySlotState _openFamily;
        private GameObject _blocker;
        private RectTransform _dropdown;
        private RectTransform _dropdownViewport;
        private RectTransform _dropdownContent;
        private GameObject _dropdownScrollbar;
        private int _openRowCount;
        private float _rowHeight;
        private readonly Vector3[] _corners = new Vector3[4];
        private Vector3 _lastButtonCorner;
        private Vector2Int _lastScreen;

        private sealed class FamilySlotState
        {
            public WeaponFamily Family;
            public readonly HashSet<int> GunIds = new HashSet<int>();
            public GameObject FamilyButtonObject;
            public bl_CustomizerInfoButton FamilyInfoButton;
            public bl_Customizer CurrentCustomizer;
            public int SessionGunId = -1;
        }

        #region Setup

        private void Start()
        {
            _manager = bl_CustomizerManager.Instance;
            if (_manager == null)
            {
                Debug.LogWarning("[CWS] CWS_CustomizerFamilySlots: no bl_CustomizerManager in scene.");
                return;
            }

            var familiesAsset = CWS_Families.Asset;
            if (familiesAsset == null)
            {
                if (!_warnedMissingFamilies)
                {
                    _warnedMissingFamilies = true;
                    Debug.LogWarning("[CWS] WeaponFamilies asset missing; family slots disabled.");
                }
                return;
            }

            StartCoroutine(SetupAfterManagerAwake(familiesAsset));
        }

        private IEnumerator SetupAfterManagerAwake(CWS_WeaponFamilies familiesAsset)
        {
            yield return null; // let bl_CustomizerManager build its weapon buttons first

            _weaponListPanel = GetPrivate<Transform>(_manager, "CustomizerPanel");
            _buttonPrefab = GetPrivate<GameObject>(_manager, "CustomizerButtonPrefab");
            if (_weaponListPanel == null || _buttonPrefab == null)
            {
                Debug.LogWarning("[CWS] Customizer weapon list or button prefab not found.");
                yield break;
            }

            var canvas = _weaponListPanel.GetComponentInParent<Canvas>();
            _canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;

            for (int i = 0; i < familiesAsset.Families.Count; i++)
            {
                var family = familiesAsset.Families[i];
                if (family == null || family.Variants == null || family.Variants.Count <= 1)
                    continue;
                TrySetupFamily(family);
            }

            ResetSiblingCaches();
            HookSaveButton();
        }

        private void TrySetupFamily(WeaponFamily family)
        {
            int withCustomizer = 0;
            for (int v = 0; v < family.Variants.Count; v++)
                if (FindCustomizerForGunId(family.Variants[v]) != null) withCustomizer++;
            if (withCustomizer < 2)
                return; // leave MFPS's own buttons alone

            var state = new FamilySlotState { Family = family };
            for (int i = 0; i < family.Variants.Count; i++)
                state.GunIds.Add(family.Variants[i]);

            int insertIndex = RemoveFamilyWeaponButtons(state);
            if (insertIndex < 0) insertIndex = _weaponListPanel.childCount;

            state.CurrentCustomizer = FindCustomizerForGunId(ResolveGunIdForFamily(state));
            if (state.CurrentCustomizer == null)
                state.CurrentCustomizer = FindCustomizerForGunId(family.DefaultGunID);
            if (state.CurrentCustomizer == null)
                return;

            var familyGo = Instantiate(_buttonPrefab, _weaponListPanel, false);
            familyGo.name = "CWS_Family_" + family.Name;
            familyGo.SetActive(true);
            familyGo.transform.SetSiblingIndex(Mathf.Min(insertIndex, _weaponListPanel.childCount - 1));

            state.FamilyButtonObject = familyGo;
            state.FamilyInfoButton = familyGo.GetComponent<bl_CustomizerInfoButton>();
            if (state.FamilyInfoButton == null)
            {
                Destroy(familyGo);
                return;
            }

            state.FamilyInfoButton.Init(state.CurrentCustomizer); // icon of the current weapon
            ApplyFamilyButtonLabel(state);
            // Replace the click event: the prefab's own OnSelect (MFPS) would slide in a weapon. The family
            // button only opens the dropdown; a weapon is shown when the player picks one there.
            state.FamilyInfoButton.button.onClick = new Button.ButtonClickedEvent();
            state.FamilyInfoButton.button.onClick.AddListener(() => OnFamilyButtonClicked(state));

            _families.Add(state);
        }

        private int RemoveFamilyWeaponButtons(FamilySlotState state)
        {
            int minSibling = -1;
            var buttons = _weaponListPanel.GetComponentsInChildren<bl_CustomizerInfoButton>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                if (btn == null) continue;
                var customizer = CustomizerWeaponField?.GetValue(btn) as bl_Customizer;
                if (customizer == null || !state.GunIds.Contains(customizer.GunID())) continue;

                int idx = btn.transform.GetSiblingIndex();
                if (minSibling < 0 || idx < minSibling) minSibling = idx;
                Destroy(btn.gameObject);
            }
            return minSibling;
        }

        #endregion

        #region Family button + dropdown

        private void OnFamilyButtonClicked(FamilySlotState state)
        {
            bool wasOpen = _openFamily == state;
            CloseDropdown();

            var resolved = FindCustomizerForGunId(ResolveGunIdForFamily(state));
            if (resolved != null) state.CurrentCustomizer = resolved;

            // No weapon change here: only the dropdown opens/closes.
            if (!wasOpen) OpenDropdown(state);
        }

        private void OpenDropdown(FamilySlotState state)
        {
            if (_canvasRect == null) return;
            _openFamily = state;

            // Transparent full-screen blocker: tapping outside the dropdown closes it (like uGUI's Dropdown).
            _blocker = CreateUIObject("CWS_DropdownBlocker", _canvasRect);
            Stretch((RectTransform)_blocker.transform);
            var blockerImage = _blocker.AddComponent<UnityEngine.UI.Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0f);
            var blockerButton = _blocker.AddComponent<Button>();
            blockerButton.transition = Selectable.Transition.None;
            blockerButton.onClick.AddListener(CloseDropdown);

            // Dropdown panel
            var root = CreateUIObject("CWS_FamilyDropdown_" + state.Family.Name, _canvasRect);
            _dropdown = (RectTransform)root.transform;
            _dropdown.anchorMin = _dropdown.anchorMax = new Vector2(0.5f, 0.5f);
            _dropdown.pivot = new Vector2(0f, 1f);
            root.AddComponent<UnityEngine.UI.Image>().color = dropdownBackground;

            var viewport = CreateUIObject("Viewport", _dropdown);
            _dropdownViewport = (RectTransform)viewport.transform;
            Stretch(_dropdownViewport);
            viewport.AddComponent<RectMask2D>();

            var content = CreateUIObject("Content", _dropdownViewport);
            _dropdownContent = (RectTransform)content.transform;
            _dropdownContent.anchorMin = new Vector2(0f, 1f);
            _dropdownContent.anchorMax = new Vector2(1f, 1f);
            _dropdownContent.pivot = new Vector2(0.5f, 1f);
            _dropdownContent.sizeDelta = Vector2.zero;
            _dropdownContent.anchoredPosition = Vector2.zero;
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = rowSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollbar = CreateScrollbar(_dropdown);
            _dropdownScrollbar = scrollbar.gameObject;

            var scroll = root.AddComponent<ScrollRect>();
            scroll.viewport = _dropdownViewport;
            scroll.content = _dropdownContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // One row per family weapon, using MFPS's own weapon button so it looks the same.
            int savedGunId = CWS_PlayerSelection.Get(state.Family.Name);
            int currentGunId = state.CurrentCustomizer != null ? state.CurrentCustomizer.GunID() : savedGunId;
            int currentIndex = 0;
            bl_CustomizerInfoButton currentRow = null;
            _openRowCount = 0;

            for (int v = 0; v < state.Family.Variants.Count; v++)
            {
                int gunId = state.Family.Variants[v];
                var customizer = FindCustomizerForGunId(gunId);
                if (customizer == null) continue;

                var row = Instantiate(_buttonPrefab, _dropdownContent, false);
                row.SetActive(true);
                if (row.GetComponent<LayoutElement>() == null) row.AddComponent<LayoutElement>();

                var infoBtn = row.GetComponent<bl_CustomizerInfoButton>();
                if (infoBtn == null)
                {
                    Destroy(row);
                    continue;
                }

                infoBtn.Init(customizer);
                ApplySavedMarker(infoBtn, gunId == savedGunId);

                int capturedGunId = gunId;
                // Our own click handler shows the weapon (slides it in) every time; MFPS's OnSelect is dropped
                // so a row can never be blocked by its "selected" state.
                infoBtn.button.onClick = new Button.ButtonClickedEvent();
                bool mfpsShowsIt = false;
                infoBtn.button.onClick.AddListener(() => OnVariantSelected(state, capturedGunId, mfpsShowsIt));

                if (gunId == currentGunId)
                {
                    currentRow = infoBtn;
                    currentIndex = _openRowCount;
                }
                _openRowCount++;
            }

            LayoutDropdown();
            // Every row stays clickable (MFPS's "selected" look disables the button, which made the saved
            // weapon impossible to pick while another weapon was on screen). Only highlight the row whose
            // weapon is actually on screen right now.
            if (currentRow != null && _manager.CurrentCustomizer != null &&
                CustomizerWeaponField?.GetValue(currentRow) as bl_Customizer == _manager.CurrentCustomizer)
            {
                ApplyListSelection(currentRow);
                currentRow.button.interactable = true;
            }
            ScrollToRow(currentIndex);
        }

        private void OnVariantSelected(FamilySlotState state, int gunId, bool mfpsShowsIt)
        {
            var customizer = FindCustomizerForGunId(gunId);
            if (customizer == null) return;

            var info = customizer.GetWeaponInfo();
            if (info != null && !info.Unlockability.IsUnlocked(gunId))
                return; // locked: MFPS's OnSelect ignores it too

            state.SessionGunId = gunId;
            state.CurrentCustomizer = customizer;
            if (!mfpsShowsIt) _manager.ShowCustomizerWeapon(customizer);

            state.FamilyInfoButton.Init(customizer); // family button now shows this weapon's icon
            ApplyFamilyButtonLabel(state);
            MarkFamilySelected(state);
            CloseDropdown();
        }

        /// <summary>Sizes and places the open dropdown next to its family button, inside the screen.</summary>
        private void LayoutDropdown()
        {
            if (_dropdown == null || _openFamily == null || _openFamily.FamilyButtonObject == null) return;

            var buttonRect = (RectTransform)_openFamily.FamilyButtonObject.transform;
            buttonRect.GetWorldCorners(_corners);
            _lastButtonCorner = _corners[2];
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            Vector3 bottomLeft = _canvasRect.InverseTransformPoint(_corners[0]);
            Vector3 topRight = _canvasRect.InverseTransformPoint(_corners[2]);
            float rowWidth = Mathf.Max(40f, topRight.x - bottomLeft.x);
            _rowHeight = Mathf.Max(10f, topRight.y - bottomLeft.y);
            Rect area = _canvasRect.rect;

            for (int i = 0; i < _dropdownContent.childCount; i++)
            {
                var le = _dropdownContent.GetChild(i).GetComponent<LayoutElement>();
                if (le == null) continue;
                le.minHeight = _rowHeight;
                le.preferredHeight = _rowHeight;
                le.flexibleHeight = 0f;
            }

            float listHeight = _openRowCount * _rowHeight + Mathf.Max(0, _openRowCount - 1) * rowSpacing;
            float fullHeight = listHeight + padding * 2f;
            float maxHeight = Mathf.Max(_rowHeight + padding * 2f, area.height - screenMargin * 2f);
            bool overflow = fullHeight > maxHeight + 0.5f;
            float height = overflow ? maxHeight : fullHeight;
            float barSpace = overflow ? scrollbarWidth + 1f : 0f;
            float width = rowWidth + padding * 2f + barSpace;

            // Right of the button; if there is no room, left of it. Always inside the screen.
            float x = topRight.x + gap;
            if (x + width > area.xMax - screenMargin) x = bottomLeft.x - gap - width;
            x = Mathf.Clamp(x, area.xMin + screenMargin, Mathf.Max(area.xMin + screenMargin, area.xMax - screenMargin - width));

            // First row lines up with the family button; slide up if it would go off the bottom.
            float top = topRight.y + padding;
            if (top - height < area.yMin + screenMargin) top = area.yMin + screenMargin + height;
            if (top > area.yMax - screenMargin) top = area.yMax - screenMargin;

            _dropdown.sizeDelta = new Vector2(width, height);
            _dropdown.localPosition = new Vector3(x, top, 0f);
            _dropdownViewport.offsetMin = new Vector2(padding, padding);
            _dropdownViewport.offsetMax = new Vector2(-(padding + barSpace), -padding);
            if (_dropdownScrollbar.activeSelf != overflow) _dropdownScrollbar.SetActive(overflow);
        }

        private void ScrollToRow(int index)
        {
            if (_dropdownContent == null || _dropdownScrollbar == null || !_dropdownScrollbar.activeSelf) return;
            float step = _rowHeight + rowSpacing;
            float listHeight = _openRowCount * _rowHeight + Mathf.Max(0, _openRowCount - 1) * rowSpacing;
            float viewHeight = _dropdown.sizeDelta.y - padding * 2f;
            float y = Mathf.Clamp(index * step - (viewHeight - _rowHeight) * 0.5f, 0f, Mathf.Max(0f, listHeight - viewHeight));
            _dropdownContent.anchoredPosition = new Vector2(_dropdownContent.anchoredPosition.x, y);
        }

        private void LateUpdate()
        {
            if (_dropdown == null) return;

            // Hide together with MFPS's side panels (they are switched off while rotating the weapon).
            if (_weaponListPanel == null || !_weaponListPanel.gameObject.activeInHierarchy ||
                _openFamily == null || _openFamily.FamilyButtonObject == null)
            {
                CloseDropdown();
                return;
            }

            // Re-layout only when the screen size changed or the family button moved.
            ((RectTransform)_openFamily.FamilyButtonObject.transform).GetWorldCorners(_corners);
            if (_corners[2] != _lastButtonCorner || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                LayoutDropdown();
        }

        private void CloseDropdown()
        {
            if (_blocker != null) Destroy(_blocker);
            if (_dropdown != null) Destroy(_dropdown.gameObject);
            _blocker = null;
            _dropdown = null;
            _dropdownViewport = null;
            _dropdownContent = null;
            _dropdownScrollbar = null;
            _openFamily = null;
            _openRowCount = 0;
        }

        private void OnDisable()
        {
            CloseDropdown();
        }

        private Scrollbar CreateScrollbar(RectTransform parent)
        {
            var go = CreateUIObject("Scrollbar", parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(scrollbarWidth, -padding * 2f);
            rt.anchoredPosition = new Vector2(-padding, 0f);
            go.AddComponent<UnityEngine.UI.Image>().color = scrollbarTrack;

            var slidingArea = CreateUIObject("Sliding Area", rt);
            Stretch((RectTransform)slidingArea.transform);
            var handle = CreateUIObject("Handle", (RectTransform)slidingArea.transform);
            var handleRect = (RectTransform)handle.transform;
            Stretch(handleRect);
            var handleImage = handle.AddComponent<UnityEngine.UI.Image>();
            handleImage.color = scrollbarHandle;

            var scrollbar = go.AddComponent<Scrollbar>();
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            go.SetActive(false);
            return scrollbar;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        #endregion

        #region Labels and selection visuals

        private static TextMeshProUGUI GetWeaponLabel(bl_CustomizerInfoButton infoBtn)
        {
            return WeaponLabelField?.GetValue(infoBtn) as TextMeshProUGUI;
        }

        private static void ApplySavedMarker(bl_CustomizerInfoButton infoBtn, bool isSaved)
        {
            var customizer = CustomizerWeaponField?.GetValue(infoBtn) as bl_Customizer;
            var label = GetWeaponLabel(infoBtn);
            if (customizer == null || label == null) return;
            label.text = isSaved ? customizer.WeaponName + SavedSuffix : customizer.WeaponName;
        }

        private static void ApplyFamilyButtonLabel(FamilySlotState state)
        {
            if (state.FamilyInfoButton == null || state.Family == null) return;
            var label = GetWeaponLabel(state.FamilyInfoButton);
            if (label != null) label.text = state.Family.Name.ToUpperInvariant() + FamilyLabelSuffix;
        }

        /// <summary>Highlights the family button in MFPS's list but keeps it clickable so it can reopen the dropdown.</summary>
        private static void MarkFamilySelected(FamilySlotState state)
        {
            ApplyListSelection(state.FamilyInfoButton);
            state.FamilyInfoButton.button.interactable = true;
        }

        /// <summary>Same visual as MFPS's OnSelect: deselect siblings, highlight this one.</summary>
        private static void ApplyListSelection(bl_CustomizerInfoButton selected)
        {
            if (selected == null || selected.transform.parent == null) return;
            var all = selected.transform.parent.GetComponentsInChildren<bl_CustomizerInfoButton>();
            for (int i = 0; i < all.Length; i++) all[i].Deselect();
            selected.button.interactable = false;
            var selectedUi = SelectedUiField?.GetValue(selected) as GameObject;
            if (selectedUi != null) selectedUi.SetActive(true);
        }

        /// <summary>
        /// bl_CustomizerInfoButton caches its siblings on first click; after we replace buttons in the list
        /// that cache could hold destroyed buttons. Clear it so MFPS rebuilds it on the next click.
        /// </summary>
        private void ResetSiblingCaches()
        {
            if (_weaponListPanel == null || AllButtonsField == null) return;
            var all = _weaponListPanel.GetComponentsInChildren<bl_CustomizerInfoButton>(true);
            for (int i = 0; i < all.Length; i++) AllButtonsField.SetValue(all[i], null);
        }

        #endregion

        #region Selection + save

        private int ResolveGunIdForFamily(FamilySlotState state)
        {
            if (state.SessionGunId >= 0 && state.GunIds.Contains(state.SessionGunId))
                return state.SessionGunId;
            return CWS_PlayerSelection.Get(state.Family.Name);
        }

        private void HookSaveButton()
        {
            var saveBtn = saveButtonOverride != null ? saveButtonOverride : FindSaveButton(_manager);
            if (saveBtn == null)
            {
                Debug.LogWarning("[CWS] Save button not found; family selection will not persist on Save.");
                return;
            }
            saveBtn.onClick.AddListener(OnAfterSave);
        }

        private void OnAfterSave()
        {
            if (_manager == null || _manager.CurrentCustomizer == null) return;
            var families = CWS_Families.Asset;
            if (families == null) return;

            int gunId = _manager.CurrentCustomizer.GunID();
            var family = families.GetFamilyOf(gunId);
            if (family == null || family.Variants == null || family.Variants.Count <= 1) return;
            CWS_PlayerSelection.Set(family.Name, gunId);
        }

        private bl_Customizer FindCustomizerForGunId(int gunId)
        {
            for (int i = 0; i < _manager.AllCustom.Count; i++)
            {
                var c = _manager.AllCustom[i];
                if (c != null && c.GunID() == gunId) return c;
            }
            return null;
        }

        private static T GetPrivate<T>(bl_CustomizerManager manager, string fieldName) where T : class
        {
            var field = typeof(bl_CustomizerManager).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(manager) as T;
        }

        private static Button FindSaveButton(bl_CustomizerManager manager)
        {
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                int count = b.onClick.GetPersistentEventCount();
                for (int e = 0; e < count; e++)
                {
                    if (b.onClick.GetPersistentTarget(e) == manager &&
                        b.onClick.GetPersistentMethodName(e) == nameof(bl_CustomizerManager.Save))
                        return b;
                }
            }
            return null;
        }

        #endregion
    }
}
