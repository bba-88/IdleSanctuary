using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using IdleSanctuary.Data;
using IdleSanctuary.Economy;

namespace IdleSanctuary.Core
{
    /// <summary>
    /// Central singleton coordinating app lifecycle, scene transitions,
    /// and boot sequencing. All other managers are initialized through here.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string MainScene   = "Main";
        private const string BootScene   = "Boot";
        private const string BattleScene = "Battle";

        public static GameManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }

        [Header("Manager References")]
        [SerializeField] private SaveSystem         _saveSystem;
        [SerializeField] private TimeManager        _timeManager;
        [SerializeField] private CurrencyManager    _currencyManager;
        [SerializeField] private OfflineRewardSystem _offlineRewardSystem;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            yield return StartCoroutine(InitializeManagers());
            yield return StartCoroutine(ProcessOfflineRewards());

            IsInitialized = true;
            Debug.Log("[GameManager] Initialization complete.");

            LoadMainScene();
        }

        // ─── Initialization ──────────────────────────────────────────────────────

        private IEnumerator InitializeManagers()
        {
            // SaveSystem must be first — others depend on CurrentSave
            if (_saveSystem == null)
                _saveSystem = FindObjectOfType<SaveSystem>();

            if (_timeManager == null)
                _timeManager = FindObjectOfType<TimeManager>();

            if (_currencyManager == null)
                _currencyManager = FindObjectOfType<CurrencyManager>();

            if (_offlineRewardSystem == null)
                _offlineRewardSystem = FindObjectOfType<OfflineRewardSystem>();

            yield return null; // let managers' Awake run
        }

        private IEnumerator ProcessOfflineRewards()
        {
            if (_timeManager == null || _offlineRewardSystem == null)
                yield break;

            long offlineSeconds = _timeManager.OfflineDeltaSeconds;
            if (offlineSeconds <= 0L)
                yield break;

            Debug.Log($"[GameManager] Processing {offlineSeconds}s of offline rewards.");
            _offlineRewardSystem.ProcessOfflineTime(offlineSeconds);
            yield return null;
        }

        // ─── Scene Management ────────────────────────────────────────────────────

        public void LoadMainScene()
        {
            SceneManager.LoadSceneAsync(MainScene);
        }

        public void LoadBattleScene()
        {
            SceneManager.LoadSceneAsync(BattleScene, LoadSceneMode.Additive);
        }

        public void UnloadBattleScene()
        {
            SceneManager.UnloadSceneAsync(BattleScene);
        }

        // ─── App Lifecycle ───────────────────────────────────────────────────────

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && IsInitialized)
            {
                // Re-check offline delta if returning from background mid-session
                long delta = _timeManager?.OfflineDeltaSeconds ?? 0L;
                if (delta > 60L)
                    _offlineRewardSystem?.ProcessOfflineTime(delta);
            }
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        public PlayerSaveData GetSaveData()
        {
            return _saveSystem?.CurrentSave
                ?? throw new System.InvalidOperationException("SaveSystem not ready");
        }

        public void RequestSave()
        {
            _saveSystem?.Save();
        }
    }
}
