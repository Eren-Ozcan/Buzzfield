using System;
using System.Collections.Generic;
using Buzzfield.Core;
using Buzzfield.Economy;
using Buzzfield.Flowers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Buzzfield.UI
{
    /// <summary>
    /// Queen button in the top bar and the Queen panel behind it: Queen level and honey bonus,
    /// the ability rows, Royal Jelly, the "Move the Queen" gate, cost and jelly preview, and
    /// the confirm dialog. Events only mark it dirty;
    /// the button badge is re-checked once per frame at most, the open panel's texts on a
    /// slow timer because honey changes with every deposit. The badge pops in when it appears.
    /// </summary>
    public sealed class QueenPanelView : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] private Button openButton;
        [Tooltip("Shown on the Queen button while a move is possible.")]
        [SerializeField] private GameObject readyBadge;

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text nextLevelText;
        [SerializeField] private QueenAbilityRowView[] abilityRows;
        [SerializeField] private TMP_Text jellyText;
        [SerializeField] private TMP_Text gardenText;
        [SerializeField] private TMP_Text requirementText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text previewText;
        [SerializeField] private TMP_Text bonusText;
        [SerializeField] private Button moveButton;
        [SerializeField] private Image moveButtonImage;
        [SerializeField] private Color moveEnabledColor = new Color(0.98f, 0.76f, 0.2f);
        [SerializeField] private Color moveDisabledColor = new Color(0.45f, 0.42f, 0.38f);

        [Header("Confirm")]
        [SerializeField] private GameObject confirm;
        [SerializeField] private TMP_Text confirmBodyText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        [SerializeField, Min(0.05f)] private float refreshSeconds = 0.25f;

        private PrestigeManager prestige;
        private QueenManager queen;
        private EconomyManager economy;
        private GardenBloomManager bloom;
        private Func<bool> moveQueen;
        private Tweener tweener;
        private UiFeedbackSettings feedback;
        private bool dirty;
        private float refreshTimer;
        private bool shownReady;

        public bool IsOpen => panel.activeSelf;

        /// <summary>The Queen button in the top bar, for the "show me" hint.</summary>
        public RectTransform OpenButton => (RectTransform)openButton.transform;
        public bool IsConfirming => confirm.activeSelf;

        public IReadOnlyList<QueenAbilityRowView> AbilityRows => abilityRows;

        public void Init(PrestigeManager prestigeManager, QueenManager queenManager, EconomyManager economyManager,
            GardenBloomManager bloomManager, Func<bool> onMove, Tweener tweenRunner, UiFeedbackSettings feedbackSettings)
        {
            Unsubscribe();
            prestige = prestigeManager;
            queen = queenManager;
            economy = economyManager;
            bloom = bloomManager;
            moveQueen = onMove;
            tweener = tweenRunner;
            feedback = feedbackSettings;

            economy.OnHoneyChanged += HandleHoneyChanged;
            bloom.OnBloomChanged += MarkDirty;
            prestige.OnQueenMoved += HandleQueenMoved;
            queen.OnChanged += MarkDirty;

            for (int i = 0; i < abilityRows.Length; i++)
            {
                QueenAbilityRowView row = abilityRows[i];
                bool known = row.AbilityIndex >= 0 && row.AbilityIndex < queen.AbilityCount;
                // Rows are built from the data; a row left over from older data is hidden.
                row.gameObject.SetActive(known);
                if (known)
                {
                    QueenAbility ability = queen.Abilities[row.AbilityIndex];
                    row.Init(AbilityName(ability), AbilityBody(ability), queen.TryBuy);
                    int index = row.AbilityIndex;
                    row.SetRefusalReason(() => JellyReason(index));
                }
            }

            AddListener(openButton, Open);
            AddListener(closeButton, Close);
            AddListener(moveButton, AskConfirm);
            AddListener(confirmButton, ConfirmMove);
            AddListener(cancelButton, CancelConfirm);

            panel.SetActive(false);
            confirm.SetActive(false);
            shownReady = false;
            readyBadge.SetActive(false);
            MarkDirty();
        }

        public void Open()
        {
            panel.SetActive(true);
            confirm.SetActive(false);
            RefreshPanel();
        }

        public void Close()
        {
            confirm.SetActive(false);
            panel.SetActive(false);
        }

        /// <summary>Move button: shows the confirm dialog if the move is still possible.</summary>
        public void AskConfirm()
        {
            if (!CanMove())
                return;
            confirmBodyText.text = string.Format(Strings.MoveConfirmBody, prestige.GardenIndex + 2);
            confirm.SetActive(true);
        }

        public void ConfirmMove()
        {
            confirm.SetActive(false);
            if (moveQueen != null && moveQueen())
                Close();
            else
                RefreshPanel();
        }

        public void CancelConfirm() => confirm.SetActive(false);

        private void LateUpdate()
        {
            if (prestige == null)
                return;
            if (dirty)
            {
                dirty = false;
                bool ready = CanMove();
                if (ready != shownReady)
                {
                    shownReady = ready;
                    readyBadge.SetActive(ready);
                    if (ready)
                        tweener.PopIn(readyBadge.transform, feedback.BadgePop, feedback.BadgePopDuration);
                }
            }
            if (!panel.activeSelf)
                return;
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
                RefreshPanel();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            RemoveListener(openButton, Open);
            RemoveListener(closeButton, Close);
            RemoveListener(moveButton, AskConfirm);
            RemoveListener(confirmButton, ConfirmMove);
            RemoveListener(cancelButton, CancelConfirm);
        }

        private bool CanMove() => prestige.CanMove(bloom.Fraction, economy.Honey);

        private void RefreshPanel()
        {
            refreshTimer = refreshSeconds;
            float fraction = bloom.Fraction;
            bool unlocked = prestige.IsUnlocked(fraction);
            BigNumber cost = prestige.MoveCost;

            RefreshQueen();
            SetText(jellyText, string.Format(Strings.RoyalJellyFormat, NumberFormat.Abbreviate(prestige.RoyalJelly)));
            SetText(gardenText, string.Format(Strings.GardenNumberFormat, prestige.GardenIndex + 1));
            SetText(requirementText, unlocked
                ? string.Format(Strings.MoveBloomReadyFormat, bloom.Percent)
                : string.Format(Strings.MoveNeedsBloomFormat, Mathf.CeilToInt(prestige.MoveUnlockBloom * 100f - 1e-3f), bloom.Percent));
            SetText(costText, string.Format(Strings.MoveCostFormat, NumberFormat.Abbreviate(cost)));
            SetText(previewText, string.Format(Strings.JellyPreviewFormat,
                NumberFormat.Abbreviate(prestige.PreviewJelly(economy.RunHoneyEarned, fraction))));
            SetText(bonusText, string.Format(Strings.BloomBonusFormat, Mathf.RoundToInt((float)prestige.BloomBonus(fraction) * 100f)));

            bool ready = unlocked && economy.Honey >= cost;
            moveButton.interactable = ready;
            moveButtonImage.color = ready ? moveEnabledColor : moveDisabledColor;
            if (!ready && confirm.activeSelf)
                confirm.SetActive(false);
        }

        private void RefreshQueen()
        {
            SetText(levelText, string.Format(Strings.QueenLevelFormat, queen.Level, queen.HoneyMultiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
            SetText(nextLevelText, queen.IsMaxLevel
                ? Strings.QueenMaxLevel
                : string.Format(Strings.QueenNextLevelFormat, NumberFormat.Abbreviate(prestige.LifetimeJelly),
                    NumberFormat.Abbreviate(BigNumber.FromDouble(Math.Ceiling(queen.NextLevelJelly - 1e-6))),
                    queen.Level + 1, queen.NextHoneyMultiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));

            for (int i = 0; i < abilityRows.Length; i++)
            {
                QueenAbilityRowView row = abilityRows[i];
                int index = row.AbilityIndex;
                if (index < 0 || index >= queen.AbilityCount)
                    continue;
                bool maxed = queen.IsMaxed(index);
                row.Show(string.Format(Strings.AbilityLevelFormat, queen.AbilityLevel(index), queen.Abilities[index].MaxLevel),
                    maxed ? Strings.Max : string.Format(Strings.AbilityCostFormat, NumberFormat.Abbreviate(queen.AbilityCost(index))),
                    queen.CanBuy(index), maxed);
            }
        }

        /// <summary>Why an ability row refuses a tap: maxed, or how much Royal Jelly is missing.</summary>
        private string JellyReason(int index)
        {
            if (queen == null || index < 0 || index >= queen.AbilityCount)
                return null;
            if (queen.IsMaxed(index))
                return Strings.MaxedReason;
            BigNumber missing = queen.AbilityCost(index) - prestige.RoyalJelly;
            return missing > BigNumber.Zero ? string.Format(Strings.NeedJellyFormat, NumberFormat.Abbreviate(missing)) : null;
        }

        private static string AbilityName(QueenAbility ability)
        {
            switch (ability.Id)
            {
                case QueenAbilityIds.RoyalBrood: return Strings.AbilityRoyalBrood;
                case QueenAbilityIds.RoyalWings: return Strings.AbilityRoyalWings;
                case QueenAbilityIds.SweetMemory: return Strings.AbilitySweetMemory;
                case QueenAbilityIds.PollenTouch: return Strings.AbilityPollenTouch;
                default: return ability.Id;
            }
        }

        /// <summary>Described by effect, so a new ability that reuses an effect needs no new text.</summary>
        private static string AbilityBody(QueenAbility ability)
        {
            string amount = ability.EffectPerLevel.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            string format;
            switch (ability.Effect)
            {
                case QueenEffect.StartingWorkers: format = Strings.EffectStartingWorkersFormat; break;
                case QueenEffect.FlightSpeedPercent: format = Strings.EffectFlightSpeedFormat; break;
                case QueenEffect.OfflineCapHours: format = Strings.EffectOfflineCapFormat; break;
                case QueenEffect.BloomSpeedPercent: format = Strings.EffectBloomSpeedFormat; break;
                default: return string.Empty;
            }
            return string.Format(format, amount) + Strings.PerLevelSuffix;
        }

        private void HandleHoneyChanged(BigNumber _) => dirty = true;

        private void HandleQueenMoved(BigNumber _) => MarkDirty();

        private void MarkDirty()
        {
            dirty = true;
            refreshTimer = 0f;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text.text != value)
                text.text = value;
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
            if (economy != null)
                economy.OnHoneyChanged -= HandleHoneyChanged;
            if (bloom != null)
                bloom.OnBloomChanged -= MarkDirty;
            if (prestige != null)
                prestige.OnQueenMoved -= HandleQueenMoved;
            if (queen != null)
                queen.OnChanged -= MarkDirty;
        }
    }
}
