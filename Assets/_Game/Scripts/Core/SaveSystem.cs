using System;
using System.IO;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Core
{
    /// <summary>
    /// Handles local JSON serialization of PlayerSaveData and periodically
    /// syncs to Firebase cloud storage (stub for cloud — implement Firebase SDK later).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        private const string SaveFileName    = "sanctuary_save.json";
        private const float  AutoSaveInterval = 300f; // 5 minutes

        public static SaveSystem Instance { get; private set; }

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private float  _autoSaveTimer;

        public PlayerSaveData CurrentSave { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Load();
        }

        private void Update()
        {
            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= AutoSaveInterval)
            {
                _autoSaveTimer = 0f;
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        public void Save()
        {
            if (CurrentSave == null)
            {
                Debug.LogError("[SaveSystem] Attempted to save null data.");
                return;
            }

            CurrentSave.lastSessionTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            try
            {
                string json = JsonUtility.ToJson(CurrentSave, prettyPrint: true);
                File.WriteAllText(SaveFilePath, json);
                Debug.Log($"[SaveSystem] Saved to {SaveFilePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Save failed: {ex.Message}");
            }

            SyncToCloud();
        }

        public void Load()
        {
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(SaveFilePath);
                    CurrentSave = JsonUtility.FromJson<PlayerSaveData>(json);
                    Debug.Log("[SaveSystem] Loaded local save.");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveSystem] Load failed: {ex.Message}. Creating new save.");
                    CurrentSave = CreateNewSave();
                }
            }
            else
            {
                Debug.Log("[SaveSystem] No save found — creating new save.");
                CurrentSave = CreateNewSave();
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(SaveFilePath))
                File.Delete(SaveFilePath);

            CurrentSave = CreateNewSave();
            Debug.LogWarning("[SaveSystem] Save deleted and reset.");
        }

        // ─── Private Helpers ─────────────────────────────────────────────────────

        private PlayerSaveData CreateNewSave()
        {
            return new PlayerSaveData
            {
                playerId              = System.Guid.NewGuid().ToString("N"),
                playerName            = "Nephalem",
                lastSessionTimestamp  = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                totalPlaytimeSeconds  = 0L,
                currencies = new CurrencyData
                {
                    gold          = 500L,
                    essence       = 0L,
                    runeFragments = 0L,
                    gems          = 50L,
                    starShards    = 0L,
                    prestigePoints = 0L
                },
                worldProgress = new WorldProgressData
                {
                    currentDifficulty = Difficulty.Normal,
                    highestActReached = 1,
                    highestStageReached = 1,
                    actBossDefeated = new bool[5]
                },
                prestigeData = new PrestigeData
                {
                    prestigeLevel = 0,
                    currentMode   = PrestigeMode.Normal,
                    accumulatedBonuses = new PrestigeBonuses()
                }
            };
        }

        /// <summary>
        /// Stub — implement Firebase Firestore write here when Firebase SDK is integrated.
        /// Cloud save uses timestamp-wins conflict resolution: cloud is authoritative
        /// when it has a newer timestamp than local.
        /// </summary>
        private void SyncToCloud()
        {
            if (CurrentSave?.settings?.cloudSyncEnabled != true) return;
            // TODO: Firebase.Firestore.GetInstance().Collection("saves")
            //            .Document(CurrentSave.playerId).SetAsync(currentSave);
        }
    }
}
