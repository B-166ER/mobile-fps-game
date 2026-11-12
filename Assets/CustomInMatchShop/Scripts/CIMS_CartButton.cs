using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CustomInMatchShop
{
    /// <summary>
    /// HUD cart button, styled like the FPSMobileControl buttons (Fire/Aim/Reload): a semi-transparent
    /// outline circle with a line icon inside, no filled background. Docked left of the Reload button.
    /// Click -> CIMS_ShopManager.ToggleMenu() (listener is added in code, so it does not show in the
    /// Button's OnClick list in the Inspector; that list only shows persistent listeners).
    /// </summary>
    public class CIMS_CartButton : MonoBehaviour
    {
        CIMS_ShopManager manager;
        GameObject buttonRoot;
        Image ring;
        Image icon;
        bool docked;

        public Button Button { get; private set; }

        public void Initialize(CIMS_ShopManager shopManager)
        {
            manager = shopManager;
            BuildButton();
            SetVisible(false);
        }

        void BuildButton()
        {
            var canvas = FindMobileCanvas();
            if (canvas == null)
            {
                var fallbackCanvas = new GameObject("CIMS_CartCanvas");
                fallbackCanvas.transform.SetParent(transform, false);
                var c = fallbackCanvas.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 4500;
                var scaler = fallbackCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                fallbackCanvas.AddComponent<GraphicRaycaster>();
                canvas = c;
            }

            buttonRoot = new GameObject("CIMS_CartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonRoot.transform.SetParent(canvas.transform, false);

            var rt = buttonRoot.GetComponent<RectTransform>();
            var settings = manager.Settings;
            rt.sizeDelta = settings != null ? settings.cartFallbackSize : new Vector2(56f, 56f);

            // Ring: same look as the HUD's OutLineCircle (white, 50% alpha). Fallback sprite is ours.
            ring = buttonRoot.GetComponent<Image>();
            ring.sprite = null;
            ring.color = new Color(1f, 1f, 1f, 0f); // invisible hit area until the HUD ring is copied from Reload
            ring.preserveAspect = true;
            ring.raycastTarget = true;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(buttonRoot.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.24f, 0.24f);
            iconRt.anchorMax = new Vector2(0.76f, 0.76f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            icon = iconGo.GetComponent<Image>();
            icon.sprite = Resources.Load<Sprite>("CIMS_CartIcon");
            icon.preserveAspect = true;
            icon.color = new Color(1f, 1f, 1f, 0.5f);
            icon.raycastTarget = false;

            Button = buttonRoot.GetComponent<Button>();
            Button.targetGraphic = ring;
            Button.transition = Selectable.Transition.None; // keep the HUD look; no tint/white flash
            Button.onClick.AddListener(OnClicked);

            TryDockLeftOfReload(rt, settings);
        }

        void OnClicked()
        {
            if (manager != null) manager.ToggleMenu();
        }

        void TryDockLeftOfReload(RectTransform cartRt, CIMS_ShopSettings settings)
        {
            Transform reload = null;
            if (bl_TouchHelper.Instance != null)
                reload = bl_TouchHelper.Instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Reload");
            if (reload == null)
                reload = GameObject.Find("Reload")?.transform;

            if (reload is RectTransform reloadRt)
            {
                cartRt.SetParent(reloadRt.parent, false);
                cartRt.anchorMin = reloadRt.anchorMin;
                cartRt.anchorMax = reloadRt.anchorMax;
                cartRt.pivot = reloadRt.pivot;
                Vector2 offset = settings != null ? settings.cartOffsetFromReload : new Vector2(-175.7f, 34.7f);
                cartRt.anchoredPosition = reloadRt.anchoredPosition + offset;
                cartRt.sizeDelta = reloadRt.sizeDelta;

                // Copy the exact ring sprite/tint of the HUD buttons so it matches 1:1.
                var reloadImg = reloadRt.GetComponent<Image>();
                if (reloadImg != null && reloadImg.sprite != null)
                {
                    ring.sprite = reloadImg.sprite;
                    ring.color = reloadImg.color;
                    ring.type = reloadImg.type;
                }
                var reloadIcon = reloadRt.Find("Icon")?.GetComponent<Image>();
                if (reloadIcon != null) icon.color = reloadIcon.color;

                docked = true;
                return;
            }

            if (settings != null)
            {
                cartRt.anchorMin = settings.cartFallbackAnchorMin;
                cartRt.anchorMax = settings.cartFallbackAnchorMax;
                cartRt.pivot = new Vector2(1f, 0f);
                cartRt.anchoredPosition = settings.cartFallbackAnchoredPosition;
            }
        }

        static Canvas FindMobileCanvas()
        {
            if (bl_TouchHelper.Instance != null)
            {
                var canvas = bl_TouchHelper.Instance.GetComponentInParent<Canvas>();
                if (canvas != null) return canvas;
                canvas = bl_TouchHelper.Instance.GetComponentInChildren<Canvas>(true);
                if (canvas != null) return canvas;
            }

            return Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name.Contains("Mobile") || c.renderMode == RenderMode.ScreenSpaceOverlay);
        }

        public void SetVisible(bool visible)
        {
            if (buttonRoot == null) return;
            if (visible && !docked)
                TryDockLeftOfReload(buttonRoot.GetComponent<RectTransform>(), manager?.Settings);
            if (buttonRoot.activeSelf != visible)
                buttonRoot.SetActive(visible);
        }
    }
}
