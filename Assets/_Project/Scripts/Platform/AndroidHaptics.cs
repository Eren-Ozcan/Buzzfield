using Buzzfield.Core;
using UnityEngine;

namespace Buzzfield.Platform
{
    /// <summary>
    /// Short vibrations through Android's Vibrator: a light tick, a medium pulse or a heavy one, each
    /// longer and stronger than the last. Phones below Android 8 (no VibrationEffect) only get Unity's
    /// fixed buzz for medium and heavy moments, which also makes Unity add the VIBRATE permission to
    /// the manifest. Any failure turns it off.
    /// </summary>
    public sealed class AndroidHaptics : IHapticService
    {
        private const long LightMs = 12;
        private const int LightAmplitude = 60;
        private const long MediumMs = 30;
        private const int MediumAmplitude = 150;
        private const long HeavyMs = 55;
        private const int HeavyAmplitude = 255;
        private const int OneShotApi = 26;

        private bool broken;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject vibrator;
        private int sdk = -1;
#endif

        public void Pulse(HapticStrength strength)
        {
            if (broken || strength == HapticStrength.None)
                return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (sdk < 0)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        sdk = version.GetStatic<int>("SDK_INT");
                }
                if (sdk < OneShotApi)
                {
                    if (strength >= HapticStrength.Medium)
                        Handheld.Vibrate();
                    return;
                }
                if (vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot",
                           Milliseconds(strength), Amplitude(strength)))
                    vibrator?.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("Vibration failed: " + e.Message);
                broken = true;
            }
#endif
        }

        private static long Milliseconds(HapticStrength strength) =>
            strength == HapticStrength.Heavy ? HeavyMs : strength == HapticStrength.Medium ? MediumMs : LightMs;

        private static int Amplitude(HapticStrength strength) =>
            strength == HapticStrength.Heavy ? HeavyAmplitude : strength == HapticStrength.Medium ? MediumAmplitude : LightAmplitude;
    }
}
