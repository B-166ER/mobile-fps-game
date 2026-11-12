using System.Collections.Generic;
using CustomWeaponSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomInMatchShop
{
    public class CIMS_ShopUI : MonoBehaviour
    {
        const float RefWidth = 1920f;
        const float RefHeight = 1080f;

        CIMS_ShopManager manager;
        Canvas canvas;
        GameObject root;
        TextMeshProUGUI moneyLabel;
        TextMeshProUGUI timerLabel;
        readonly List<CIMS_CardBinding> cards = new();

        static readonly Color OwnedFill = new Color(0.17f, 0.47f, 0.22f, 0.95f);
        static readonly Color DefaultFill = new Color(0.20f, 0.20f, 0.21f, 0.92f);

        struct CIMS_CardBinding
        {
            public CIMS_CatalogEntry entry;
            public Image background;
            public Outline outline;
            public CanvasGroup group;
            public TextMeshProUGUI priceLabel;
        }

        public void Initialize(CIMS_ShopManager shopManager)
        {
            manager = shopManager;
            try { BuildUi(); }
            catch (System.Exception e) { Debug.LogException(e); }
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (root != null)
                root.SetActive(visible);
            if (canvas != null)
                canvas.enabled = visible;
        }

        public void Refresh()
        {
            if (manager == null || moneyLabel == null) return;

            moneyLabel.text = $"${manager.Wallet}";
            timerLabel.text = $"<color=#CCCCCC>Buy Time Remaining</color>  <b>{FormatTime(manager.BuyTimeRemaining)}</b>";

            var gunManager = manager.GetLocalGunManager();
            var throwables = manager.Throwables;
            foreach (var card in cards)
            {
                if (card.entry == null) continue;

                bool isGrenade = card.entry.category == CIMS_ShopCategory.Grenades;
                int resolved = CWS_Resolver.Resolve(card.entry.gunId);
                bool canAfford = manager.Wallet >= card.entry.price;

                bool ownedLook;
                bool canBuy;

                if (isGrenade)
                {
                    int carried = throwables != null ? throwables.GetTypeCount(card.entry.gunId) : 0;
                    int bought = throwables != null ? throwables.GetBoughtCount(card.entry.gunId) : 0;
                    int maxCarry = CIMS_ThrowableInventory.GetMaxCarryForEntry(card.entry);
                    bool atLimit = throwables == null || !throwables.CanBuy(card.entry);
                    ownedLook = carried >= 1;
                    canBuy = canAfford && !atLimit;

                    if (card.priceLabel != null)
                        card.priceLabel.text = $"${card.entry.price}  {bought}/{maxCarry}";
                }
                else
                {
                    bool owned = gunManager != null && CIMS_WeaponPurchase.IsEquipped(gunManager, resolved, card.entry.gunId);
                    ownedLook = owned;
                    canBuy = canAfford && !owned;

                    if (card.priceLabel != null)
                        card.priceLabel.text = $"${card.entry.price}";
                }

                if (card.background != null)
                    card.background.color = ownedLook ? OwnedFill : DefaultFill;

                if (card.outline != null)
                {
                    card.outline.effectColor = ownedLook ? new Color(0.55f, 0.95f, 0.55f, 1f) : new Color(0.38f, 0.38f, 0.40f, 1f);
                    card.outline.effectDistance = ownedLook ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
                }

                if (card.group != null)
                {
                    card.group.alpha = (ownedLook || canAfford) ? 1f : 0.4f;
                    card.group.interactable = canBuy;
                }

                if (card.priceLabel != null)
                    card.priceLabel.color = canAfford ? new Color(1f, 0.85f, 0.35f) : new Color(0.55f, 0.55f, 0.55f);
            }
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            int m = s / 60;
            int r = s % 60;
            return $"{m:00}:{r:00}";
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("CIMS_ShopCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            root = new GameObject("CIMS_Panel");
            root.transform.SetParent(canvasGo.transform, false);
            var panelRt = root.AddComponent<RectTransform>();
            Stretch(panelRt);
            var panelImage = root.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.07f, 0.08f, 0.86f);
            panelImage.raycastTarget = true;

            BuildTopBar(root.transform);
            BuildColumns(root.transform);
            BuildCloseButton(root.transform);
        }

        void BuildTopBar(Transform parent)
        {
            var bar = CreateRect("TopBar", parent);
            var barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 72f);
            barRt.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.035f, 0.9f);

            moneyLabel = CreateText("Money", bar.transform, 40, TextAlignmentOptions.Left);
            var moneyRt = moneyLabel.rectTransform;
            moneyRt.anchorMin = new Vector2(0f, 0.5f);
            moneyRt.anchorMax = new Vector2(0f, 0.5f);
            moneyRt.pivot = new Vector2(0f, 0.5f);
            moneyRt.anchoredPosition = new Vector2(48f, 0f);
            moneyRt.sizeDelta = new Vector2(400f, 60f);
            moneyLabel.color = new Color(1f, 0.9f, 0.55f);

            timerLabel = CreateText("Timer", bar.transform, 32, TextAlignmentOptions.Center);
            var timerRt = timerLabel.rectTransform;
            Stretch(timerRt);
            timerLabel.color = Color.white;
        }

        void BuildColumns(Transform parent)
        {
            var columns = CreateRect("Columns", parent);
            var colRt = columns.GetComponent<RectTransform>();
            colRt.anchorMin = new Vector2(0.03f, 0.06f);
            colRt.anchorMax = new Vector2(0.97f, 0.88f);
            colRt.offsetMin = Vector2.zero;
            colRt.offsetMax = Vector2.zero;

            var layout = columns.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            BuildCategoryColumn(columns.transform, CIMS_ShopCategory.Pistols, "1 Pistols");
            BuildCategoryColumn(columns.transform, CIMS_ShopCategory.MidTier, "2 Mid-Tier");
            BuildCategoryColumn(columns.transform, CIMS_ShopCategory.Rifles, "3 Rifles");
            BuildCategoryColumn(columns.transform, CIMS_ShopCategory.Grenades, "4 Grenades");
        }

        void BuildCategoryColumn(Transform parent, CIMS_ShopCategory category, string header)
        {
            var column = CreateRect($"Col_{category}", parent);
            var vlg = column.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            var headerText = CreateText("Header", column.transform, 30, TextAlignmentOptions.Left);
            int sp = header.IndexOf(' ');
            headerText.text = sp > 0 ? $"<color=#BBBBBB>{header.Substring(0, sp)}</color>   {header.Substring(sp + 1)}" : header;
            headerText.fontStyle = FontStyles.Bold;
            var headerLe = headerText.gameObject.AddComponent<LayoutElement>();
            headerLe.preferredHeight = 52f;

            var scrollGo = CreateRect("Scroll", column.transform);
            var scrollLe = scrollGo.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 200f;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = CreateRect("Viewport", scrollGo.transform);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();
            scroll.viewport = viewport.GetComponent<RectTransform>();

            var content = CreateRect("Content", viewport.transform);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);
            var contentVlg = content.AddComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 10f;
            contentVlg.childControlHeight = true;
            contentVlg.childControlWidth = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRt;

            int indexInColumn = 1;
            if (manager?.Catalog?.entries == null) return;

            foreach (var entry in manager.Catalog.entries)
            {
                if (entry == null || entry.category != category) continue;
                BuildCard(content.transform, entry, indexInColumn++);
            }
        }

        void BuildCard(Transform parent, CIMS_CatalogEntry entry, int indexInColumn)
        {
            var cardGo = CreateRect($"Card_{entry.gunId}", parent);
            var cardLe = cardGo.AddComponent<LayoutElement>();
            cardLe.preferredHeight = 140f;

            var bg = cardGo.GetComponent<Image>();
            bg.color = new Color(0.20f, 0.20f, 0.21f, 0.92f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => manager.TryBuy(entry));

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.38f, 0.38f, 0.40f, 1f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var group = cardGo.AddComponent<CanvasGroup>();

            var indexLabel = CreateText("Index", cardGo.transform, 22, TextAlignmentOptions.TopLeft);
            var indexRt = indexLabel.rectTransform;
            indexRt.anchorMin = new Vector2(0f, 1f);
            indexRt.anchorMax = new Vector2(0f, 1f);
            indexRt.pivot = new Vector2(0f, 1f);
            indexRt.anchoredPosition = new Vector2(10f, -6f);
            indexRt.sizeDelta = new Vector2(48f, 28f);
            indexLabel.text = indexInColumn.ToString();
            indexLabel.color = new Color(0.75f, 0.75f, 0.75f);

            var gunInfo = bl_GameData.Instance != null ? bl_GameData.Instance.GetWeapon(entry.gunId) : null;
            string weaponName = gunInfo != null ? gunInfo.Name : $"Gun {entry.gunId}";

            var nameLabel = CreateText("Name", cardGo.transform, 20, TextAlignmentOptions.TopRight);
            var nameRt = nameLabel.rectTransform;
            nameRt.anchorMin = new Vector2(1f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(1f, 1f);
            nameRt.anchoredPosition = new Vector2(-10f, -6f);
            nameRt.sizeDelta = new Vector2(220f, 28f);
            nameLabel.text = weaponName;
            nameLabel.color = Color.white;

            var iconGo = CreateRect("Icon", cardGo.transform);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(96f, 64f);
            iconRt.anchorMin = new Vector2(0.12f, 0.2f);
            iconRt.anchorMax = new Vector2(0.88f, 0.74f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            var sprite = entry.iconOverride != null ? entry.iconOverride : gunInfo?.GunIcon;
            icon.sprite = sprite;
            icon.color = new Color(0.96f, 0.76f, 0.30f, sprite != null ? 1f : 0.25f);
            icon.raycastTarget = false;

            var priceLabel = CreateText("Price", cardGo.transform, 20, TextAlignmentOptions.BottomRight);
            var priceRt = priceLabel.rectTransform;
            priceRt.anchorMin = new Vector2(1f, 0f);
            priceRt.anchorMax = new Vector2(1f, 0f);
            priceRt.pivot = new Vector2(1f, 0f);
            priceRt.anchoredPosition = new Vector2(-12f, 8f);
            priceRt.sizeDelta = new Vector2(120f, 30f);
            priceLabel.text = $"${entry.price}";
            priceLabel.color = new Color(1f, 0.85f, 0.35f);

            cards.Add(new CIMS_CardBinding
            {
                entry = entry,
                background = bg,
                outline = outline,
                group = group,
                priceLabel = priceLabel,
            });
        }

        void BuildCloseButton(Transform parent)
        {
            var close = CreateRect("Close", parent);
            var closeRt = close.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-24f, -84f);
            closeRt.sizeDelta = new Vector2(160f, 48f);

            var img = close.GetComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.22f, 0.95f);
            var btn = close.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => manager.CloseMenu(setInput: true));

            var label = CreateText("Label", close.transform, 24, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.text = "Close";
            label.color = Color.white;
        }

        static GameObject CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            return go;
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, float fontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
