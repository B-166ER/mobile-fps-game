using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomInMatchShop
{
    /// <summary>
    /// HUD grenade type cycle button, styled like CIMS_CartButton (Reload ring sprite, no fill flash).
    /// </summary>
    public class CIMS_ThrowableSelector : MonoBehaviour
    {
        CIMS_ShopManager manager;
        GameObject buttonRoot;
        Image ring;
        Image icon;
        TextMeshProUGUI countLabel;
        bool docked;
        Vector2 buttonSize = new Vector2(56f, 56f);

        public void Initialize(CIMS_ShopManager shopManager)
        {
            manager = shopManager;
            BuildButton();
            SetVisible(false);
        }

        void Update()
        {
            if (buttonRoot == null || !buttonRoot.activeSelf)
                return;
            RefreshDisplay();
        }

        void BuildButton()
        {
            var canvas = FindHudCanvas();
            if (canvas == null)
            {
                var fallbackCanvas = new GameObject("CIMS_ThrowableSelectorCanvas");
                fallbackCanvas.transform.SetParent(transform, false);
                var c = fallbackCanvas.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 4490;
                var scaler = fallbackCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                fallbackCanvas.AddComponent<GraphicRaycaster>();
                canvas = c;
            }

            buttonRoot = new GameObject("CIMS_ThrowableSelector", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonRoot.transform.SetParent(canvas.transform, false);

            var rt = buttonRoot.GetComponent<RectTransform>();
            rt.sizeDelta = buttonSize;

            ring = buttonRoot.GetComponent<Image>();
            ring.sprite = null;
            ring.color = new Color(1f, 1f, 1f, 0f);
            ring.preserveAspect = true;
            ring.raycastTarget = true;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(buttonRoot.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.22f, 0.28f);
            iconRt.anchorMax = new Vector2(0.78f, 0.72f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.color = new Color(0.96f, 0.76f, 0.30f, 1f);
            icon.raycastTarget = false;

            var st = manager != null ? manager.Settings : null;
            countLabel = CreateLabel("Count", buttonRoot.transform,
                st != null ? st.selectorCountFontSize : 14f,
                st != null ? st.selectorCountAnchor : new Vector2(0.5f, 0.88f));
            var countRt = countLabel.rectTransform;
            countRt.anchoredPosition = st != null ? st.selectorCountOffset : new Vector2(0f, -3.5f);
            countRt.sizeDelta = st != null ? st.selectorCountSize : new Vector2(48f, 13.76f);
            if (st != null && st.selectorCountFont != null)
                countLabel.font = st.selectorCountFont;

            var btn = buttonRoot.GetComponent<Button>();
            btn.targetGraphic = ring;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnClicked);

            TryDockNearWeaponSwitcher(rt);
            CopyReloadRingStyle(rt);
        }

        TextMeshProUGUI CreateLabel(string name, Transform parent, float fontSize, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(48f, 22f);
            rt.anchoredPosition = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        void OnClicked()
        {
            manager?.Throwables?.CycleToNextType();
            RefreshDisplay();
        }

        void TryDockNearWeaponSwitcher(RectTransform selectorRt)
        {
            Transform switcher = FindWeaponSwitcher();
            var settings = manager?.Settings;
            Vector2 offset = settings != null
                ? settings.selectorOffsetFromWeaponSwitcher
                : new Vector2(-130f, 40f);

            if (switcher is RectTransform switcherRt)
            {
                selectorRt.SetParent(switcherRt.parent, false);
                selectorRt.anchorMin = switcherRt.anchorMin;
                selectorRt.anchorMax = switcherRt.anchorMax;
                selectorRt.pivot = switcherRt.pivot;
                selectorRt.anchoredPosition = switcherRt.anchoredPosition + offset;
                docked = true;
                return;
            }

            if (settings != null)
            {
                selectorRt.anchorMin = settings.cartFallbackAnchorMin;
                selectorRt.anchorMax = settings.cartFallbackAnchorMax;
                selectorRt.pivot = new Vector2(1f, 0f);
                selectorRt.anchoredPosition = settings.cartFallbackAnchoredPosition + offset;
            }
        }

        void CopyReloadRingStyle(RectTransform selectorRt)
        {
            Transform reload = null;
            if (bl_TouchHelper.Instance != null)
                reload = bl_TouchHelper.Instance.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Reload");
            if (reload == null)
                reload = GameObject.Find("Reload")?.transform;

            if (reload is RectTransform reloadRt)
            {
                selectorRt.sizeDelta = reloadRt.sizeDelta;
                buttonSize = reloadRt.sizeDelta;
                var reloadImg = reloadRt.GetComponent<Image>();
                if (reloadImg != null && reloadImg.sprite != null)
                {
                    ring.sprite = reloadImg.sprite;
                    ring.color = reloadImg.color;
                    ring.type = reloadImg.type;
                }

                var reloadIcon = reloadRt.Find("Icon")?.GetComponent<Image>();
                if (reloadIcon != null)
                    icon.color = reloadIcon.color;
            }
        }

        static Transform FindWeaponSwitcher()
        {
            var playerButtons = GameObject.Find("Player Buttons");
            if (playerButtons != null)
            {
                var ws = playerButtons.transform.Find("WeaponSwitcher");
                if (ws != null)
                    return ws;
            }

            return GameObject.Find("WeaponSwitcher")?.transform;
        }

        static Canvas FindHudCanvas()
        {
            if (bl_TouchHelper.Instance != null)
            {
                var canvas = bl_TouchHelper.Instance.GetComponentInParent<Canvas>();
                if (canvas != null)
                    return canvas;
                canvas = bl_TouchHelper.Instance.GetComponentInChildren<Canvas>(true);
                if (canvas != null)
                    return canvas;
            }

            return Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name.Contains("Mobile") || c.renderMode == RenderMode.ScreenSpaceOverlay);
        }

        public void SetVisible(bool visible)
        {
            if (buttonRoot == null)
                return;

            if (visible && !docked)
                TryDockNearWeaponSwitcher(buttonRoot.GetComponent<RectTransform>());
            // The HUD may not exist yet when the selector is built: copy the Reload ring once it does.
            if (visible && ring != null && ring.sprite == null)
                CopyReloadRingStyle(buttonRoot.GetComponent<RectTransform>());

            if (buttonRoot.activeSelf != visible)
                buttonRoot.SetActive(visible);

            if (visible)
                RefreshDisplay();
        }

        void RefreshDisplay()
        {
            var throwables = manager?.Throwables;
            if (throwables == null || countLabel == null)
                return;

            int selected = throwables.SelectedResolvedId;
            int count = throwables.GetSelectedTypeCount();

            if (selected < 0 || count <= 0)
            {
                countLabel.text = string.Empty;
                icon.sprite = null;
                icon.color = new Color(0.96f, 0.76f, 0.30f, 0.35f);
            }
            else
            {
                countLabel.text = count.ToString();
                var gunInfo = bl_GameData.Instance != null ? bl_GameData.Instance.GetWeapon(selected) : null;
                if (gunInfo != null)
                {
                    icon.sprite = gunInfo.GunIcon;
                    icon.color = new Color(0.96f, 0.76f, 0.30f, gunInfo.GunIcon != null ? 1f : 0.5f);
                }
            }

        }
    }
}
