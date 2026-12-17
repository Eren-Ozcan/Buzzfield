using System;
using Buzzfield.Ads;
using Buzzfield.Core;
using Buzzfield.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Buzzfield.UI
{
    public enum ShopTab
    {
        Dewdrops,
        Boosts,
    }

    /// <summary>
    /// Shop button in the top bar and the shop panel behind it, in two tabs (docs/DEWDROPS.md 9):
    /// Dewdrops (one row per store product, a restore button) and Boosts (<see cref="DewBoostsTabView"/>).
    /// The Dewdrops balance sits in the header, a status line reports the last purchase or
    /// restore, and a Privacy button reopens the ad consent choices where the law asks for one
    /// (EEA, UK). Store events only mark it dirty; the rows are refreshed at most once per frame
    /// while the panel is open. A badge on the shop button pops in once the store is ready with
    /// something to buy and the player has played a few minutes, and goes away for the rest of
    /// the session when the shop is opened.
    /// </summary>
    public sealed class ShopPanelView : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] private Button openButton;
        [Tooltip("Also opens the shop: the Dewdrops counter in the top bar.")]
        [SerializeField] private Button dewButton;
        [Tooltip("Shown on the shop button until the shop is opened this session.")]
        [SerializeField] private GameObject newBadge;

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private ShopItemView[] items;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button restoreButton;
        [SerializeField] private Button privacyButton;
        [SerializeField] private TMP_Text dewBalanceText;

        [Header("Tabs")]
        [SerializeField] private Button dewTabButton;
        [SerializeField] private Image dewTabImage;
        [SerializeField] private TMP_Text dewTabLabel;
        [SerializeField] private Button boostsTabButton;
        [SerializeField] private Image boostsTabImage;
        [SerializeField] private TMP_Text boostsTabLabel;
        [SerializeField] private GameObject dewTab;
        [SerializeField] private DewBoostsTabView boostsTab;
        [SerializeField] private Color tabOnColor = new Color(0.3f, 0.75f, 0.6f);
        [SerializeField] private Color tabOffColor = new Color(0.79f, 0.73f, 0.63f);
        [SerializeField] private Color tabOnTextColor = new Color(1f, 0.97f, 0.9f);
        [SerializeField] private Color tabOffTextColor = new Color(0.29f, 0.17f, 0.05f);

        private StoreManager store;
        private Tweener tweener;
        private UiFeedbackSettings feedback;
        private bool dirty;
        private bool badgeDirty;
        private bool openedThisSession;
        private Func<bool> privacyRequired;
        private Action showPrivacy;
        private Func<bool> badgeAllowed;
        private DewManager dew;
        private NumberLabel dewLabel;
        private bool dewDirty;

        public bool IsOpen => panel.activeSelf;

        public ShopTab Tab { get; private set; }

        public DewBoostsTabView BoostsTab => boostsTab;

        /// <param name="privacyOptionsRequired">True where the Privacy button must be offered.</param>
        /// <param name="showPrivacyOptions">Reopens the consent choices.</param>
        /// <param name="badgeShowable">True once the badge may point at the shop (not in the first minutes).</param>
        public void Init(StoreManager storeManager, DewManager dewManager, Tweener tweenRunner, UiFeedbackSettings feedbackSettings,
            Func<bool> privacyOptionsRequired, Action showPrivacyOptions, Func<bool> badgeShowable)
        {
            Unsubscribe();
            store = storeManager;
            dew = dewManager;
            tweener = tweenRunner;
            feedback = feedbackSettings;
            privacyRequired = privacyOptionsRequired ?? (() => false);
            showPrivacy = showPrivacyOptions;
            badgeAllowed = badgeShowable ?? (() => true);
            store.OnChanged += MarkDirty;
            store.OnPurchaseFinished += HandlePurchaseFinished;
            store.OnRestoreFinished += HandleRestoreFinished;
            dew.OnChanged += MarkDewDirty;
            dewLabel ??= new NumberLabel(dewBalanceText);
            dewDirty = true;

            AddListener(openButton, Open);
            if (dewButton != null)
                AddListener(dewButton, Open);
            AddListener(closeButton, Close);
            AddListener(restoreButton, Restore);
            AddListener(privacyButton, ShowPrivacy);
            AddListener(dewTabButton, ShowDewTab);
            AddListener(boostsTabButton, ShowBoostsTab);

            StoreCatalog catalog = store.Catalog;
            for (int i = 0; i < items.Length; i++)
            {
                ShopItemView item = items[i];
                item.Init(Title(item.ProductId, catalog), Body(item.ProductId, catalog), Buy);
            }
            panel.SetActive(false);
            newBadge.SetActive(false);
            MarkDirty();
        }

        /// <summary>Opens the shop on the Dewdrops tab.</summary>
        public void Open() => Open(ShopTab.Dewdrops);

        /// <summary>Opens the shop on the Boosts tab (the boost chip).</summary>
        public void OpenBoosts() => Open(ShopTab.Boosts);

        public void Open(ShopTab tab)
        {
            openedThisSession = true;
            newBadge.SetActive(false);
            panel.SetActive(true);
            statusText.text = store.IsReady ? string.Empty : Strings.StoreConnecting;
            ShowTab(tab);
            dewDirty = true;
            Refresh();
        }

        public void Close()
        {
            boostsTab.CancelConfirm();
            panel.SetActive(false);
        }

        public void ShowTab(ShopTab tab)
        {
            Tab = tab;
            bool boosts = tab == ShopTab.Boosts;
            dewTab.SetActive(!boosts);
            boostsTab.gameObject.SetActive(boosts);
            dewTabImage.color = boosts ? tabOffColor : tabOnColor;
            boostsTabImage.color = boosts ? tabOnColor : tabOffColor;
            dewTabLabel.color = boosts ? tabOffTextColor : tabOnTextColor;
            boostsTabLabel.color = boosts ? tabOnTextColor : tabOffTextColor;
            if (boosts)
                boostsTab.OnShown();
            else
                boostsTab.CancelConfirm();
            dirty = true;
        }

        private void ShowDewTab()
        {
            if (Tab != ShopTab.Dewdrops && statusText.text != Strings.StoreConnecting)
                statusText.text = string.Empty;
            ShowTab(ShopTab.Dewdrops);
        }

        private void ShowBoostsTab()
        {
            if (Tab != ShopTab.Boosts && statusText.text != Strings.StoreConnecting)
                statusText.text = string.Empty;
            ShowTab(ShopTab.Boosts);
        }

        /// <summary>The shop's status line; the Boosts tab writes its results here.</summary>
        public void SetStatus(string text) => statusText.text = text;

        private void LateUpdate()
        {
            if (store == null)
                return;
            // The badge also waits for play time, which no event announces.
            if (badgeDirty || (!openedThisSession && !newBadge.activeSelf))
                RefreshBadge();
            if (!panel.activeSelf)
                return;
            if (dewDirty)
            {
                dewDirty = false;
                dewLabel.ShowAbbreviated(BigNumber.FromDouble(dew.Balance));
            }
            if (dirty)
                Refresh();
            if (Tab == ShopTab.Boosts)
                boostsTab.Refresh(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            RemoveListener(openButton, Open);
            RemoveListener(dewButton, Open);
            RemoveListener(closeButton, Close);
            RemoveListener(restoreButton, Restore);
            RemoveListener(privacyButton, ShowPrivacy);
            RemoveListener(dewTabButton, ShowDewTab);
            RemoveListener(boostsTabButton, ShowBoostsTab);
        }

        private void Refresh()
        {
            dirty = false;
            for (int i = 0; i < items.Length; i++)
            {
                string id = items[i].ProductId;
                items[i].Show(store.GetState(id), store.PriceText(id, items[i].CanDrawPrice));
            }
            restoreButton.interactable = store.IsReady && !store.IsPurchasing;
            privacyButton.gameObject.SetActive(privacyRequired());
            if (store.IsReady && statusText.text == Strings.StoreConnecting)
                statusText.text = string.Empty;
        }

        private void Buy(string productId)
        {
            if (store.TryPurchase(productId))
                statusText.text = string.Empty;
        }

        private void Restore()
        {
            restoreButton.interactable = false;
            store.RestorePurchases();
        }

        private void ShowPrivacy() => showPrivacy?.Invoke();

        private void HandlePurchaseFinished(PurchaseResult result)
        {
            switch (result.Status)
            {
                case PurchaseStatus.Success: statusText.text = Strings.PurchaseThanks; break;
                case PurchaseStatus.Cancelled: statusText.text = Strings.PurchaseCancelled; break;
                case PurchaseStatus.Pending: statusText.text = Strings.PurchasePending; break;
                default: statusText.text = Strings.PurchaseFailed; break;
            }
            MarkDirty();
        }

        private void HandleRestoreFinished(int granted)
        {
            statusText.text = granted > 0 ? Strings.RestoreDone : Strings.RestoreNothing;
            MarkDirty();
        }

        private void MarkDirty()
        {
            dirty = true;
            badgeDirty = true;
        }

        private void MarkDewDirty() => dewDirty = true;

        private void RefreshBadge()
        {
            badgeDirty = false;
            bool show = !openedThisSession && store.IsReady && badgeAllowed() && AnyBuyable();
            if (show == newBadge.activeSelf)
                return;
            newBadge.SetActive(show);
            if (show)
                tweener.PopIn(newBadge.transform, feedback.BadgePop, feedback.BadgePopDuration);
        }

        private bool AnyBuyable()
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (store.GetState(items[i].ProductId) == ShopItemState.Buyable)
                    return true;
            }
            return false;
        }

        private static string Title(string productId, StoreCatalog catalog)
        {
            switch (productId)
            {
                case ProductIds.RemoveAds: return Strings.ProductRemoveAds;
                case ProductIds.PermanentHoney2x: return Strings.ProductHoney2x;
                case ProductIds.StarterPack: return Strings.ProductStarterPack;
                default:
                    return catalog.TryGet(productId, out StoreProduct product) && product.dewGrant > 0
                        ? string.Format(Strings.ProductDewPackFormat, product.dewGrant)
                        : productId;
            }
        }

        private static string Body(string productId, StoreCatalog catalog)
        {
            switch (productId)
            {
                case ProductIds.RemoveAds:
                    return Strings.ProductRemoveAdsBody;
                case ProductIds.PermanentHoney2x:
                    return string.Format(Strings.ProductHoney2xBodyFormat, catalog.PermanentHoneyMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
                case ProductIds.StarterPack:
                    catalog.TryGet(productId, out StoreProduct pack);
                    return string.Format(Strings.ProductStarterPackBodyFormat, pack.dewGrant, TimeFormat.Duration(pack.honeySecondsGrant));
                default:
                    return catalog.TryGet(productId, out StoreProduct product) && product.dewGrant > 0
                        ? Strings.ProductDewPackBody
                        : string.Empty;
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }

        private void Unsubscribe()
        {
            if (store == null)
                return;
            store.OnChanged -= MarkDirty;
            store.OnPurchaseFinished -= HandlePurchaseFinished;
            store.OnRestoreFinished -= HandleRestoreFinished;
            if (dew != null)
                dew.OnChanged -= MarkDewDirty;
        }
    }
}
