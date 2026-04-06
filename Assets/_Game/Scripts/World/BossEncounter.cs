using System.Collections;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;
using IdleSanctuary.Economy;
using IdleSanctuary.Combat;

namespace IdleSanctuary.World
{
    /// <summary>
    /// Handles boss phase logic on top of the base AutoBattleController.
    /// Monitors boss HP, triggers phase transitions, and applies boss modifiers.
    /// </summary>
    public class BossEncounter : MonoBehaviour
    {
        public static BossEncounter Instance { get; private set; }

        private BossData    _bossData;
        private CombatUnit  _bossUnit;
        private int         _currentPhase;
        private bool        _isActive;

        public bool IsActive    => _isActive;
        public float BossHpPct  => _bossUnit != null
            ? _bossUnit.CurrentHealth / _bossUnit.Stats.maxHealth
            : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        public void StartBossEncounter(BossData boss, CombatUnit[] party)
        {
            _bossData     = boss;
            _currentPhase = 0;
            _isActive     = true;

            _bossUnit = CombatUnit.FromMonster(ApplyBossModifiers(boss.stats, boss.modifiers));
            ApplyPhase(0);

            Debug.Log($"[BossEncounter] Starting fight: {boss.displayName}");
        }

        /// <summary>
        /// Call every combat tick. Checks phase transitions.
        /// Returns true if the boss died this tick.
        /// </summary>
        public bool UpdateBoss(float deltaTime)
        {
            if (!_isActive || _bossUnit == null) return false;

            if (!_bossUnit.IsAlive)
            {
                CompleteBossEncounter();
                return true;
            }

            CheckPhaseTransitions();
            return false;
        }

        // ─── Phase Logic ──────────────────────────────────────────────────────────

        private void CheckPhaseTransitions()
        {
            if (_bossData.phases == null) return;

            for (int i = _currentPhase; i < _bossData.phases.Length; i++)
            {
                var phase = _bossData.phases[i];
                if (BossHpPct <= phase.healthThreshold && i > _currentPhase)
                {
                    _currentPhase = i;
                    ApplyPhase(i);
                    Debug.Log($"[BossEncounter] Phase {i + 1}: {phase.phaseDescription}");
                    break;
                }
            }
        }

        private void ApplyPhase(int phaseIndex)
        {
            if (_bossData.phases == null || phaseIndex >= _bossData.phases.Length) return;

            var phase = _bossData.phases[phaseIndex];

            // Apply stat changes
            _bossUnit.Stats = new BaseStats
            {
                attack       = _bossUnit.Stats.attack    * phase.damageMultiplier,
                defense      = _bossUnit.Stats.defense   * phase.defenseMultiplier,
                maxHealth    = _bossUnit.Stats.maxHealth,
                speed        = _bossUnit.Stats.speed,
                critChance   = _bossUnit.Stats.critChance,
                critMultiplier = _bossUnit.Stats.critMultiplier
            };

            // Apply status effect to all party members
            if (phase.appliesEffect != StatusEffectType.Blessed)
            {
                var party = Heroes.PartyManager.Instance?.BuildCombatParty();
                if (party != null)
                    foreach (var hero in party)
                        hero.Effects.Apply(phase.appliesEffect, 5f);
            }

            if (phase.isEnragePhase)
                Debug.LogWarning($"[BossEncounter] ENRAGE! Damage x{phase.damageMultiplier}");
        }

        // ─── Completion ───────────────────────────────────────────────────────────

        private void CompleteBossEncounter()
        {
            _isActive = false;

            // Award guaranteed loot
            if (_bossData.guaranteedLoot.entries != null)
            {
                foreach (var entry in _bossData.guaranteedLoot.entries)
                {
                    if (!entry.isGuaranteed) continue;
                    var item = Items.ItemGenerator.Generate(
                        entry.itemBaseId,
                        ItemType.Weapon, // ItemDatabase lookup would refine this
                        entry.maxRarity,
                        ActManager.Instance?.GetCurrentStage()?.actNumber * 20 ?? 1
                    );
                    Inventory.Instance?.AddItem(item);
                }
            }

            // Award Essence
            long essenceReward = 50L * (ActManager.Instance?.GetCurrentStage()?.actNumber ?? 1);
            CurrencyManager.Instance?.Add(CurrencyType.Essence, essenceReward);

            var progress = SaveSystem.Instance?.CurrentSave?.worldProgress;
            int actNum   = _bossData.bossId?.Contains("andariel") == true ? 1
                         : _bossData.bossId?.Contains("duriel")    == true ? 2
                         : _bossData.bossId?.Contains("mephisto")  == true ? 3
                         : _bossData.bossId?.Contains("diablo")    == true ? 4
                         : 5;

            EventBus.Publish(new BossDefeatedEvent
            {
                actNumber  = actNum,
                bossId     = _bossData.bossId,
                difficulty = progress?.currentDifficulty ?? Difficulty.Normal
            });

            Debug.Log($"[BossEncounter] {_bossData.displayName} defeated!");
        }

        // ─── Boss Modifier Helpers ────────────────────────────────────────────────

        private static MonsterStats ApplyBossModifiers(
            MonsterStats   stats,
            BossModifier[] modifiers)
        {
            if (modifiers == null) return stats;
            foreach (var mod in modifiers)
            {
                switch (mod)
                {
                    case BossModifier.ExtraStrong:   stats.attack    *= 1.75f; break;
                    case BossModifier.ExtraFast:     stats.speed     *= 1.50f; break;
                    case BossModifier.StoneSkin:     stats.defense   *= 2.00f; break;
                    case BossModifier.MagicResistant:
                        stats.resistances ??= new float[8];
                        for (int i = 1; i < stats.resistances.Length; i++)
                            stats.resistances[i] += 0.40f; // +40% to all non-physical
                        break;
                }
            }
            return stats;
        }
    }
}
