using System;
using System.Collections.Generic;
using Buzzfield.Audio;
using Buzzfield.Core;
using UnityEngine;

namespace Buzzfield.Game
{
    /// <summary>What one tier of moment plays besides its own sound.</summary>
    [Serializable]
    public struct TierFeel
    {
        public FeelTier tier;
        public HapticStrength haptic;
        [Tooltip("Sparkles burst around where it happened (a card, a button, the banner).")]
        public bool sparkle;
        [Tooltip("Sparkles thrown; rarer prizes throw up to the reveal maximum.")]
        [Min(0)] public int sparkles;
    }

    /// <summary>One player-facing moment: its tier and its sound.</summary>
    [Serializable]
    public struct EventFeel
    {
        public FeelEvent feelEvent;
        public FeelTier tier;
        [Tooltip("Off when the moment's sound plays elsewhere (the shake's climbing note, the Dewdrops chime).")]
        public bool hasSound;
        public Sfx sound;
    }

    /// <summary>
    /// The feel table: every player-facing moment, its tier (micro, small, big, epic) and its
    /// sound, and per tier the vibration strength and sparkles. The more often a moment happens,
    /// the lower its tier. Every moment shows something and plays a sound or vibration; big and epic
    /// ones do both, epic ones also get a banner. Change feel here, not in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Buzzfield/Feel Settings", fileName = "FeelSettings")]
    public sealed class FeelSettings : ScriptableObject
    {
        [SerializeField] private List<TierFeel> tiers = new List<TierFeel>();
        [SerializeField] private List<EventFeel> events = new List<EventFeel>();

        private TierFeel[] tierTable;
        private EventFeel[] eventTable;
        private bool[] eventKnown;
        private int builtEvents = -1;
        private int builtTiers = -1;

        public IReadOnlyList<TierFeel> Tiers => tiers;
        public IReadOnlyList<EventFeel> Events => events;

        /// <summary>The moment's row; a moment missing from the table is a silent micro one.</summary>
        public EventFeel Event(FeelEvent feelEvent)
        {
            Build();
            int i = (int)feelEvent;
            if (i >= 0 && i < eventTable.Length && eventKnown[i])
                return eventTable[i];
            return new EventFeel { feelEvent = feelEvent, tier = FeelTier.Micro };
        }

        /// <summary>The tier's channels; a tier missing from the table plays nothing extra.</summary>
        public TierFeel Tier(FeelTier tier)
        {
            Build();
            int i = (int)tier;
            return i >= 0 && i < tierTable.Length ? tierTable[i] : new TierFeel { tier = tier };
        }

        /// <summary>The moment is in the table.</summary>
        public bool Has(FeelEvent feelEvent)
        {
            Build();
            int i = (int)feelEvent;
            return i >= 0 && i < eventKnown.Length && eventKnown[i];
        }

        private void OnValidate()
        {
            tierTable = null;
            eventTable = null;
        }

        private void Build()
        {
            // Rebuilt when the lists change size (an editor tool filled them in after the first read).
            if (eventTable != null && tierTable != null && builtEvents == events.Count && builtTiers == tiers.Count)
                return;
            builtEvents = events.Count;
            builtTiers = tiers.Count;
            tierTable = new TierFeel[Enum.GetValues(typeof(FeelTier)).Length];
            for (int i = 0; i < tierTable.Length; i++)
                tierTable[i] = new TierFeel { tier = (FeelTier)i };
            foreach (TierFeel tier in tiers)
            {
                int i = (int)tier.tier;
                if (i >= 0 && i < tierTable.Length)
                    tierTable[i] = tier;
            }
            eventTable = new EventFeel[FeelMath.EventCount];
            eventKnown = new bool[FeelMath.EventCount];
            foreach (EventFeel row in events)
            {
                int i = (int)row.feelEvent;
                if (i < 0 || i >= eventTable.Length)
                    continue;
                eventTable[i] = row;
                eventKnown[i] = true;
            }
        }
    }
}
