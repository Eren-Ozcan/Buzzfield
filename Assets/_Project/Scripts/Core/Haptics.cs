namespace Buzzfield.Core
{
    /// <summary>The player's vibration setting.</summary>
    public enum VibrationMode
    {
        Off = 0,
        /// <summary>Only the big moments: a goal claimed, a butterfly caught, a garden completed, a Queen move.</summary>
        Important = 1,
        /// <summary>Also a light tick for every shake and purchase.</summary>
        All = 2,
    }

    /// <summary>How firm one vibration is: light for small taps, heavy for the biggest moments.</summary>
    public enum HapticStrength
    {
        None = 0,
        Light = 1,
        Medium = 2,
        Heavy = 3,
    }

    /// <summary>Short vibrations on the device; silent where there is no motor.</summary>
    public interface IHapticService
    {
        /// <summary>One pulse of the given strength; <see cref="HapticStrength.None"/> does nothing.</summary>
        void Pulse(HapticStrength strength);
    }

    /// <summary>Editor and desktop stand-in: never vibrates.</summary>
    public sealed class NullHaptics : IHapticService
    {
        public void Pulse(HapticStrength strength)
        {
        }
    }

    public static class HapticRules
    {
        /// <summary>
        /// Whether a pulse of this strength plays under the player's setting: "big moments" lets
        /// medium and heavy pulses through, light ticks only play with everything on.
        /// </summary>
        public static bool Plays(VibrationMode mode, HapticStrength strength)
        {
            if (strength == HapticStrength.None)
                return false;
            return mode == VibrationMode.All || (mode == VibrationMode.Important && strength >= HapticStrength.Medium);
        }

        /// <summary>
        /// Light ticks closer together than this merge into one: a swipe can shake several
        /// flowers in one frame, and one tick says enough.
        /// </summary>
        public const double MinTickGapSeconds = 0.07;
    }
}
