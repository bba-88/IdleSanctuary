using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;

namespace IdleSanctuary.World
{
    /// <summary>
    /// Manages act and stage unlock/progression state.
    /// Orchestrates starting stages through AutoBattleController.
    /// </summary>
    public class ActManager : MonoBehaviour
    {
        public static ActManager Instance { get; private set; }

        [SerializeField] private StageData[][] _acts; // _acts[actIdx][stageIdx]

        private WorldProgressData _progress;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            _progress = SaveSystem.Instance?.CurrentSave?.worldProgress
                        ?? new WorldProgressData();

            // Subscribe to stage completion to advance progress
            EventBus.Subscribe<StageCompletedEvent>(OnStageCompleted);
            EventBus.Subscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<StageCompletedEvent>(OnStageCompleted);
            EventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        public StageData GetStage(int actNumber, int stageNumber)
        {
            int aIdx = actNumber - 1;
            int sIdx = stageNumber - 1;
            if (_acts == null || aIdx >= _acts.Length) return null;
            if (_acts[aIdx] == null || sIdx >= _acts[aIdx].Length) return null;
            return _acts[aIdx][sIdx];
        }

        public StageData GetCurrentStage()
        {
            return GetStage(_progress.highestActReached, _progress.highestStageReached);
        }

        public bool IsStageUnlocked(int actNumber, int stageNumber)
        {
            if (actNumber < _progress.highestActReached) return true;
            if (actNumber == _progress.highestActReached)
                return stageNumber <= _progress.highestStageReached;
            return false;
        }

        public bool IsActBossDefeated(int actNumber)
        {
            int idx = actNumber - 1;
            return idx >= 0 && idx < _progress.actBossDefeated.Length &&
                   _progress.actBossDefeated[idx];
        }

        /// <summary>Returns the DPS threshold required to auto-clear the current stage.</summary>
        public float GetCurrentStageDpsRequirement()
        {
            var stage = GetCurrentStage();
            if (stage == null) return 0f;

            float totalHp = 0f;
            foreach (var wave in stage.waves)
                foreach (var m in wave.monsters)
                    totalHp += m.health * wave.count;

            // Require clearing all waves in under 60 seconds
            return totalHp / 60f;
        }

        public void StartCurrentStage()
        {
            var stage = GetCurrentStage();
            if (stage == null) return;

            var party = Heroes.PartyManager.Instance?.BuildCombatParty();
            Combat.AutoBattleController.Instance?.StartStage(stage, party);
        }

        // ─── Event Handlers ───────────────────────────────────────────────────────

        private void OnStageCompleted(StageCompletedEvent evt)
        {
            // Record clear
            _progress.clearedStages.Add(new StageProgress
            {
                actNumber          = evt.actNumber,
                stageNumber        = evt.stageNumber,
                isCleared          = true,
                bestClearTimeSeconds = evt.clearTimeSeconds
            });

            // Advance to next stage
            AdvanceProgress(evt.actNumber, evt.stageNumber);
            SaveSystem.Instance?.Save();
        }

        private void OnBossDefeated(BossDefeatedEvent evt)
        {
            int idx = evt.actNumber - 1;
            if (idx >= 0 && idx < _progress.actBossDefeated.Length)
                _progress.actBossDefeated[idx] = true;

            Debug.Log($"[ActManager] Act {evt.actNumber} boss defeated on {evt.difficulty}!");
        }

        private void AdvanceProgress(int actNumber, int stageNumber)
        {
            var currentAct = _acts?[actNumber - 1];
            if (currentAct == null) return;

            bool isLastStageInAct = stageNumber >= currentAct.Length;

            if (isLastStageInAct)
            {
                // Check if this is a boss stage — boss must be cleared first
                var boss = currentAct[stageNumber - 1];
                if (boss.isBossStage && !IsActBossDefeated(actNumber)) return;

                // Advance to next act if available
                if (actNumber < 5)
                {
                    _progress.highestActReached   = actNumber + 1;
                    _progress.highestStageReached = 1;
                    Debug.Log($"[ActManager] Advanced to Act {actNumber + 1}!");
                }
            }
            else
            {
                // Advance to next stage in current act
                if (stageNumber >= _progress.highestStageReached)
                    _progress.highestStageReached = stageNumber + 1;
            }
        }
    }
}
