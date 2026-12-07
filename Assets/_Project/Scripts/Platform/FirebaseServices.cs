using System.Collections.Generic;
using System.Globalization;
using Buzzfield.Core;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using UnityEngine;

namespace Buzzfield.Platform
{
    /// <summary>
    /// Firebase Analytics and Crashlytics. Starts in the background; analytics stays off and
    /// events are queued until Firebase is up and the consent flow has answered, so nothing is
    /// sent before the player's choice is known. On Android/iOS players only (<see cref="PlatformServices.UseDeviceServices"/>),
    /// so the editor, play mode tests and desktop players never touch the network. Ad revenue
    /// arrives as the ad_impression event Analytics logs by itself once AdMob is linked to Firebase, so the game never logs its own ad_impression.
    /// </summary>
    public static class FirebaseServices
    {
        private const int MaxQueued = 64;

        private static readonly Queue<KeyValuePair<string, Parameter[]>> Queued = new Queue<KeyValuePair<string, Parameter[]>>();
        private static bool started;
        private static bool ready;
        private static bool sending;
        private static TcfConsent? pendingConsent;

        private static bool Enabled => PlatformServices.UseDeviceServices;

        public static void Start()
        {
            if (!Enabled || started)
                return;
            started = true;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning("Firebase unavailable: " + (task.IsFaulted ? task.Exception?.Message : task.Result.ToString()));
                    return;
                }
                try
                {
                    // Both settings persist on the device, so they are written every launch.
                    // Analytics comes on in ApplyConsent, once the consent flow has answered; the
                    // manifest (BuzzfieldAnalytics.androidlib) keeps it off until this line runs.
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(false);
                    Crashlytics.IsCrashlyticsCollectionEnabled = true;
                    Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                }
                catch (System.Exception e)
                {
                    // A build without google-services.json has no default app; play on without it.
                    Debug.LogWarning("Firebase failed to start: " + e.Message);
                    Queued.Clear();
                    return;
                }
                ready = true;
                ApplyConsent();
            });
        }

        /// <summary>Consent Mode v2 from the consent form; applied as soon as Firebase is up.</summary>
        public static void SetConsent(TcfConsent consent)
        {
            pendingConsent = consent;
            ApplyConsent();
        }

        /// <summary>Logs one analytics event; values are long, double or string.</summary>
        public static void Log(string name, params (string key, object value)[] parameters)
        {
            if (!Enabled)
                return;
            var list = new Parameter[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
                list[i] = ToParameter(parameters[i].key, parameters[i].value);
            if (sending)
                FirebaseAnalytics.LogEvent(name, list);
            else if (Queued.Count < MaxQueued)
                Queued.Enqueue(new KeyValuePair<string, Parameter[]>(name, list));
        }

        /// <summary>
        /// "Delete my data": drops queued events and clears the analytics data and app instance
        /// id on the device, so nothing collected so far is linked to what comes next.
        /// </summary>
        public static void ResetAnalyticsData()
        {
            Queued.Clear();
            if (!ready)
                return;
            FirebaseAnalytics.ResetAnalyticsData();
            if (sending)
                SetUserProperties();
        }

        /// <summary>Set only while collection is on: the SDK drops them otherwise.</summary>
        private static void SetUserProperties()
        {
            FirebaseAnalytics.SetUserProperty("build", Debug.isDebugBuild ? "dev" : "release");
            int ramGb = DeviceMemory.TierGb(SystemInfo.systemMemorySize);
            if (ramGb > 0)
                FirebaseAnalytics.SetUserProperty("ram_gb", ramGb.ToString(CultureInfo.InvariantCulture));
        }

        private static void ApplyConsent()
        {
            if (!ready || !pendingConsent.HasValue)
                return;
            TcfConsent c = pendingConsent.Value;
            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, c.AnalyticsStorage ? ConsentStatus.Granted : ConsentStatus.Denied },
                { ConsentType.AdStorage, c.AdStorage ? ConsentStatus.Granted : ConsentStatus.Denied },
                { ConsentType.AdUserData, c.AdUserData ? ConsentStatus.Granted : ConsentStatus.Denied },
                { ConsentType.AdPersonalization, c.AdPersonalization ? ConsentStatus.Granted : ConsentStatus.Denied },
            });
            if (sending)
                return;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            sending = true;
            SetUserProperties();
            while (Queued.Count > 0)
            {
                KeyValuePair<string, Parameter[]> e = Queued.Dequeue();
                FirebaseAnalytics.LogEvent(e.Key, e.Value);
            }
        }

        private static Parameter ToParameter(string key, object value)
        {
            switch (value)
            {
                case bool b: return new Parameter(key, b ? 1L : 0L);
                case int i: return new Parameter(key, (long)i);
                case long l: return new Parameter(key, l);
                case float f: return new Parameter(key, (double)f);
                case double d: return new Parameter(key, d);
                default: return new Parameter(key, value?.ToString() ?? string.Empty);
            }
        }
    }
}
