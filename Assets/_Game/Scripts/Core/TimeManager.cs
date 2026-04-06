using System;
using UnityEngine;

namespace IdleSanctuary.Core
{
    /// <summary>
    /// Manages real-world time tracking for offline idle income.
    /// Records the last session timestamp and computes offline delta on load.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        private const long MaxOfflineSeconds = 43_200L; // 12 hours cap
        private const string TimestampKey    = "LastSessionTimestamp";

        public static TimeManager Instance { get; private set; }

        /// <summary>Seconds elapsed since the player last had the app open, capped at 12h.</summary>
        public long OfflineDeltaSeconds { get; private set; }

        /// <summary>Unix timestamp (ms) when this session started.</summary>
        public long SessionStartTimestamp { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ComputeOfflineDelta();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveSessionTimestamp();
        }

        private void OnApplicationQuit()
        {
            SaveSessionTimestamp();
        }

        private void ComputeOfflineDelta()
        {
            SessionStartTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            long savedTimestampMs = PlayerPrefs.GetInt(TimestampKey, 0) * 1000L;
            if (savedTimestampMs <= 0L)
            {
                // First launch — no offline time
                OfflineDeltaSeconds = 0L;
                return;
            }

            long deltaMs      = SessionStartTimestamp - savedTimestampMs;
            long deltaSeconds = deltaMs / 1000L;

            // Clamp to [0, MaxOfflineSeconds]
            OfflineDeltaSeconds = Math.Min(Math.Max(deltaSeconds, 0L), MaxOfflineSeconds);

            Debug.Log($"[TimeManager] Offline for {OfflineDeltaSeconds}s " +
                      $"({OfflineDeltaSeconds / 3600.0:F1}h) — capped at {MaxOfflineSeconds}s");
        }

        private void SaveSessionTimestamp()
        {
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            // PlayerPrefs stores int; divide by 1000 to fit in seconds
            PlayerPrefs.SetInt(TimestampKey, (int)(nowMs / 1000L));
            PlayerPrefs.Save();
        }

        /// <summary>Formats offline seconds as a human-readable string.</summary>
        public static string FormatOfflineTime(long seconds)
        {
            if (seconds < 60)   return $"{seconds}s";
            if (seconds < 3600) return $"{seconds / 60}m {seconds % 60}s";
            return $"{seconds / 3600}h {seconds % 3600 / 60}m";
        }
    }
}
