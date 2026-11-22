using System;
using Buzzfield.Core;
using Buzzfield.Flowers;

namespace Buzzfield.Economy
{
    /// <summary>
    /// State that survives a Queen move: Royal Jelly, lifetime jelly (Queen XP) and the
    /// garden index. Answers the gate, cost and reward questions; GameManager performs the
    /// actual reset because it owns every system that is reset.
    /// </summary>
    public sealed class PrestigeManager
    {
        private readonly PrestigeSettings settings;

        public PrestigeManager(PrestigeSettings settings)
        {
            if (settings.Gardens.Count == 0)
                throw new ArgumentException("PrestigeSettings has no gardens.", nameof(settings));
            this.settings = settings;
        }

        public BigNumber RoyalJelly { get; private set; }

        /// <summary>Every Royal Jelly ever earned; the Queen level is read from this.</summary>
        public BigNumber LifetimeJelly { get; private set; }

        /// <summary>Gardens moved through so far; 0 = the first garden. Keeps counting past the authored ones.</summary>
        public int GardenIndex { get; private set; }

        public int MovesMade { get; private set; }

        public float MoveUnlockBloom => settings.MoveUnlockBloom;

        /// <summary>
        /// The garden being played. Past the last authored garden it repeats with more flowers each
        /// loop (<see cref="PrestigeSettings.LoopExtraFlowers"/>, up to <see cref="PrestigeSettings.MaxFlowers"/>):
        /// a copy laid out again from the garden's own seed, so a loop always gets the same slots.
        /// </summary>
        public GardenConfig CurrentGarden
        {
            get
            {
                GardenConfig authored = settings.Gardens[PrestigeMath.ConfigIndex(GardenIndex, settings.Gardens.Count)];
                int loops = GardenIndex - (settings.Gardens.Count - 1);
                int total = Math.Min(settings.MaxFlowers, authored.Slots.Count + Math.Max(0, loops) * settings.LoopExtraFlowers);
                if (loops <= 0 || total <= authored.Slots.Count)
                    return authored;
                if (grown == null || grownIndex != GardenIndex)
                {
                    if (grown != null)
                    {
                        if (UnityEngine.Application.isPlaying)
                            UnityEngine.Object.Destroy(grown);
                        else
                            UnityEngine.Object.DestroyImmediate(grown);
                    }
                    grown = authored.Grown(total, authored.DecorSeed * 7919 + loops,
                        GardenLayout.CrowdScale(total, authored.ViewSize, settings.FullSizeRoom, settings.MinFlowerScale));
                    grownIndex = GardenIndex;
                }
                return grown;
            }
        }

        private GardenConfig grown;
        private int grownIndex = -1;

        /// <summary>Extra factor on garden value and move cost once the last authored garden repeats.</summary>
        public double LoopMultiplier => PrestigeMath.LoopMultiplier(GardenIndex, settings.Gardens.Count, settings.LoopValueBonus);

        /// <summary>Nectar value factor of the current garden, loop bonus included.</summary>
        public double GardenValueMultiplier => CurrentGarden.GardenValueMultiplier * LoopMultiplier;

        public BigNumber MoveCost => BigNumber.FromDouble(CurrentGarden.MoveHoneyCost) * LoopMultiplier;

        /// <summary>Permanent factor on the Royal Jelly a move gives (the Carpenter Bee).</summary>
        public double JellyMultiplier { get; set; } = 1;

        /// <summary>Raised after a move has been committed: the jelly gained.</summary>
        public event Action<BigNumber> OnQueenMoved;

        /// <summary>Raised whenever Royal Jelly or lifetime jelly changes (moves, grants, spending, loading).</summary>
        public event Action OnJellyChanged;

        public bool IsUnlocked(float bloom) => PrestigeMath.IsUnlocked(bloom, settings.MoveUnlockBloom);

        public bool CanMove(float bloom, BigNumber honey) => IsUnlocked(bloom) && honey >= MoveCost;

        public double BloomBonus(float bloom) =>
            PrestigeMath.BloomBonus(bloom, settings.MoveUnlockBloom, settings.BloomBonusAtFull, settings.GardenCompleteBonus);

        /// <summary>Royal Jelly a move would give right now.</summary>
        public BigNumber PreviewJelly(BigNumber runHoney, float bloom) =>
            PrestigeMath.Jelly(runHoney, settings.JellyBase, settings.JellyScale, BloomBonus(bloom), JellyMultiplier);

        /// <summary>Loads saved prestige state.</summary>
        public void Restore(BigNumber royalJelly, BigNumber lifetimeJelly, int gardenIndex, int movesMade)
        {
            RoyalJelly = royalJelly.IsNegative ? BigNumber.Zero : royalJelly;
            LifetimeJelly = BigNumber.Max(lifetimeJelly, RoyalJelly);
            GardenIndex = Math.Max(0, gardenIndex);
            MovesMade = Math.Max(0, movesMade);
            OnJellyChanged?.Invoke();
        }

        /// <summary>Adds Royal Jelly from outside a move (store grants). It counts as earned jelly.</summary>
        public void GrantJelly(BigNumber jelly)
        {
            if (jelly.IsZero || jelly.IsNegative)
                return;
            RoyalJelly += jelly;
            LifetimeJelly += jelly;
            OnJellyChanged?.Invoke();
        }

        /// <summary>Spends Royal Jelly (Queen abilities). Lifetime jelly, the Queen XP, is not reduced.</summary>
        public bool TrySpendJelly(BigNumber cost)
        {
            if (cost.IsNegative || RoyalJelly < cost)
                return false;
            RoyalJelly -= cost;
            OnJellyChanged?.Invoke();
            return true;
        }

        /// <summary>Credits the jelly and advances to the next garden. The caller resets the run.</summary>
        public void CommitMove(BigNumber jelly)
        {
            if (!jelly.IsNegative)
            {
                RoyalJelly += jelly;
                LifetimeJelly += jelly;
            }
            GardenIndex++;
            MovesMade++;
            OnJellyChanged?.Invoke();
            OnQueenMoved?.Invoke(jelly);
        }
    }
}
