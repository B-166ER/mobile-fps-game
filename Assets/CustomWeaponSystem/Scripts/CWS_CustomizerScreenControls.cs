using System.Reflection;
using MFPS.Addon.Customizer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomWeaponSystem
{
    /// <summary>
    /// Customizer screen tweaks, without editing MFPS scripts or UI objects in the scene:
    /// - SEPARATE / RANDOMIZE hidden. The top bar becomes a centred row in the buttons' original
    ///   left-to-right order, so AUTOROTATE sits in the middle; turning them back on here restores
    ///   AUTOROTATE · SEPARATE · RANDOMIZE in their original places.
    /// - Weapons never explode (always shown assembled with their current attachments).
    /// - A CAMO button (right middle, inside the right side panel) opens MFPS's camo list for the
    ///   weapon on screen; picking a camo works exactly like MFPS's exploded-view camo list.
    /// Lives on the "[CWS] Custom Weapon System" object in the Customizer scene.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class CWS_CustomizerScreenControls : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] private bool showSeparateButton = false;
        [SerializeField] private bool showRandomizeButton = false;
        [Tooltip("Off: weapons are always shown assembled (the separate / explode view is blocked).")]
        [SerializeField] private bool allowExplode = false;

        [Header("Camo button")]
        [SerializeField] private string camoButtonLabel = "CAMO";
        [SerializeField] private Vector2 camoButtonSize = new Vector2(100f, 22f);
        [Tooltip("Only show the button when the weapon has more camos than just 'Default'.")]
        [SerializeField] private bool hideWhenOnlyDefaultCamo = true;

        private static readonly FieldInfo CamoPanelField = typeof(bl_CustomizerManager).GetField(
            "CamoPanel", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo ClearUIListMethod = typeof(bl_CustomizerManager).GetMethod(
            "ClearUIList", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo CacheButtonsField = typeof(bl_CustomizerManager).GetField(
            "cacheButtons", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo SidePanelsField = typeof(bl_CustomizerUI).GetField(
            "sidePanels", BindingFlags.NonPublic | BindingFlags.Instance);

        private bl_CustomizerManager _manager;
        private Transform _camoPanel;
        private GameObject _camoButton;
        private bl_Customizer _lastWeapon;
        private bool _ready;

        private void Start()
        {
            _manager = bl_CustomizerManager.Instance;
            if (_manager == null)
            {
                Debug.LogWarning("[CWS] CWS_CustomizerScreenControls: no bl_CustomizerManager in scene.");
                return;
            }

            _camoPanel = CamoPanelField?.GetValue(_manager) as Transform;

            var rotate = FindManagerButton(nameof(bl_CustomizerManager.AutoRotate));
            var separate = FindManagerButton(nameof(bl_CustomizerManager.Separate));
            var randomize = FindManagerButton(nameof(bl_CustomizerManager.Randomize));

            SetupTopBar(rotate, separate, randomize);
            CreateCamoButton(rotate);
            _ready = true;
        }

        private void LateUpdate()
        {
            if (!_ready || _manager == null) return;
            var current = _manager.CurrentCustomizer;

            // Keep every weapon assembled.
            if (!allowExplode && current != null && current.Customize)
                _manager.Separate(); // MFPS toggles it back to the assembled view

            if (current != _lastWeapon)
            {
                _lastWeapon = current;
                RefreshCamoButton();
            }
        }

        #region Top bar

        private void SetupTopBar(Button rotate, Button separate, Button randomize)
        {
            if (rotate == null)
            {
                Debug.LogWarning("[CWS] AUTOROTATE button not found; top bar left unchanged.");
                return;
            }

            var bar = rotate.transform.parent as RectTransform;
            if (bar != null && bar.GetComponent<HorizontalLayoutGroup>() == null)
            {
                // Order the bar's buttons by their original x position, then let a centred row place
                // whichever of them are visible. Anything else in the bar keeps its own placement.
                var buttons = bar.GetComponentsInChildren<Button>(true);
                System.Array.Sort(buttons, (a, b) =>
                    ((RectTransform)a.transform).anchoredPosition.x.CompareTo(((RectTransform)b.transform).anchoredPosition.x));
                for (int i = 0; i < bar.childCount; i++)
                {
                    var child = bar.GetChild(i);
                    if (child.GetComponent<Button>() != null) continue;
                    var ignore = child.GetComponent<LayoutElement>();
                    if (ignore == null) ignore = child.gameObject.AddComponent<LayoutElement>();
                    ignore.ignoreLayout = true;
                }
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (buttons[i].transform.parent == bar) buttons[i].transform.SetSiblingIndex(bar.childCount - 1);
                }

                var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                layout.spacing = 0f;
            }

            if (separate != null) separate.gameObject.SetActive(showSeparateButton && allowExplode);
            if (randomize != null) randomize.gameObject.SetActive(showRandomizeButton);
        }

        #endregion

        #region Camo button

        private void CreateCamoButton(Button template)
        {
            if (template == null || _camoPanel == null)
            {
                Debug.LogWarning("[CWS] Camo button not created (template button or camo list missing).");
                return;
            }

            Transform parent = FindRightSidePanel();
            if (parent == null) parent = template.transform.parent;

            _camoButton = Instantiate(template.gameObject, parent, false);
            _camoButton.name = "CWS_CamoButton";

            var rt = (RectTransform)_camoButton.transform;
            if (parent.GetComponent<RectTransform>() != null && parent != template.transform.parent)
            {
                // Centre of the right side panel = right middle of the screen.
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            }
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = camoButtonSize;

            var layoutElement = _camoButton.GetComponent<LayoutElement>();
            if (layoutElement == null) layoutElement = _camoButton.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var button = _camoButton.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // drop the AUTOROTATE call copied from the template
            button.onClick.AddListener(ToggleCamoList);
            button.interactable = true;

            var label = _camoButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = camoButtonLabel;

            _camoButton.SetActive(true);
            RefreshCamoButton();
        }

        private Transform FindRightSidePanel()
        {
            var ui = bl_CustomizerUI.Instance;
            if (ui == null || SidePanelsField == null) return null;
            var panels = SidePanelsField.GetValue(ui) as GameObject[];
            if (panels == null) return null;
            for (int i = 0; i < panels.Length; i++)
            {
                var rt = panels[i] != null ? panels[i].transform as RectTransform : null;
                if (rt != null && rt.anchorMin.x >= 0.5f) return rt; // anchored to the right edge
            }
            return null;
        }

        private void RefreshCamoButton()
        {
            if (_camoButton == null) return;
            bool show = true;
            if (hideWhenOnlyDefaultCamo)
            {
                var current = _manager.CurrentCustomizer;
                var info = current != null ? bl_CustomizerData.Instance.GetWeapon(current.WeaponName) : null;
                show = info != null && info.Camos != null && info.Camos.Count > 1;
            }
            if (_camoButton.activeSelf != show) _camoButton.SetActive(show);
            if (!show) CloseCamoList();
        }

        /// <summary>Opens MFPS's camo list for the weapon on screen, or closes it if it is open.</summary>
        public void ToggleCamoList()
        {
            var current = _manager != null ? _manager.CurrentCustomizer : null;
            if (current == null) return;

            if (IsCamoListOpen())
            {
                CloseCamoList();
                return;
            }
            _manager.ShowCamos(current.WeaponName);
        }

        /// <summary>True if MFPS currently shows camo buttons it created (its list also holds attachment buttons).</summary>
        private bool IsCamoListOpen()
        {
            var created = CacheButtonsField?.GetValue(_manager) as System.Collections.Generic.List<GameObject>;
            if (created == null || _camoPanel == null) return false;
            for (int i = 0; i < created.Count; i++)
                if (created[i] != null && created[i].transform.parent == _camoPanel) return true;
            return false;
        }
        private void CloseCamoList()
        {
            if (_manager != null) ClearUIListMethod?.Invoke(_manager, null);
        }

        #endregion

        private Button FindManagerButton(string methodName)
        {
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                for (int e = 0; e < b.onClick.GetPersistentEventCount(); e++)
                {
                    if (b.onClick.GetPersistentTarget(e) == _manager && b.onClick.GetPersistentMethodName(e) == methodName)
                        return b;
                }
            }
            return null;
        }
    }
}