using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;
using IdleSanctuary.Economy;

namespace IdleSanctuary.Combat
{
    /// <summary>
    /// Drives the tick-based auto-battle system.
    /// Each tick: party attacks, enemies attack, check wave/stage completion.
    /// Runs in foreground while app is active; simulated offline by OfflineRewardSystem.
    /// </summary>
    public class AutoBattleController : MonoBehaviour
    {
        private const float TickInterval  = 0.5f;   // seconds per combat tick
        private const float StallTimeout  = 30f;    // seconds before declaring a stall

        public static AutoBattleController Instance { get; private set; }

        [Header("Current Stage State")]
        private CombatUnit[]       _party;           // up to 5
        private List<CombatUnit>   _activeEnemies;
        private StageData          _currentStage;
        private int                _currentWaveIndex;
        private float              _tickTimer;
        private float              _stageTimer;
        private bool               _isRunning;
        private bool               _isStalled;       // party too weak to advance

        // ─── Public State ─────────────────────────────────────────────────────────

        public bool   IsRunning  => _isRunning;
        public bool   IsStalled  => _isStalled;
        public float  StageTimer => _stageTimer;
        public int    CurrentWave => _currentWaveIndex;

        // ─── Unity ───────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (!_isRunning || _isStalled) return;

            _tickTimer  += Time.deltaTime;
            _stageTimer += Time.deltaTime;

            if (_tickTimer >= TickInterval)
            {
                _tickTimer -= TickInterval;
                RunCombatTick();
            }

            if (_stageTimer >= StallTimeout && !AreEnemiesDead())
                DeclareStall();
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        public void StartStage(StageData stage, CombatUnit[] party)
        {
            _currentStage    = stage;
            _party           = party;
            _currentWaveIndex = 0;
            _stageTimer      = 0f;
            _tickTimer       = 0f;
            _isStalled       = false;
            _isRunning       = true;

            SpawnWave(_currentWaveIndex);
            EventBus.Publish(new WaveStartedEvent
            {
                waveIndex  = 0,
                totalWaves = stage.waves.Length
            });
        }

        public void StopBattle()
        {
            _isRunning = false;
        }

        // ─── Combat Tick ──────────────────────────────────────────────────────────

        private void RunCombatTick()
        {
            if (_activeEnemies == null || _party == null) return;

            // Party attacks enemies (front target first)
            CombatUnit primaryTarget = GetPrimaryEnemyTarget();
            if (primaryTarget == null) return;

            foreach (var hero in _party)
            {
                if (!hero.IsAlive) continue;

                float spd = hero.Stats.speed * hero.Effects.GetAttackSpeedMultiplier();
                hero.AttackCooldown -= TickInterval;

                if (hero.AttackCooldown > 0f) continue;
                hero.AttackCooldown = 1f / Mathf.Max(spd, 0.01f);

                var (dmg, crit) = DamageCalculator.ComputeHit(
                    hero.Stats.attack,
                    hero.Stats.critChance,
                    hero.Stats.critMultiplier,
                    primaryTarget.Stats.defense * primaryTarget.Effects.GetDefenseMultiplier(),
                    GetResistance(primaryTarget, hero.DamageType),
                    hero.DamageType
                );

                float incomingMult = primaryTarget.Effects.GetIncomingDamageMultiplier();
                primaryTarget.TakeDamage(dmg * incomingMult);

                if (!primaryTarget.IsAlive)
                {
                    HandleEnemyKill(primaryTarget);
                    primaryTarget = GetPrimaryEnemyTarget();
                    if (primaryTarget == null) break;
                }
            }

            // Enemies attack party (random hero, weighted toward front row)
            foreach (var enemy in _activeEnemies)
            {
                if (!enemy.IsAlive) continue;

                float spd = enemy.Stats.speed * enemy.Effects.GetAttackSpeedMultiplier();
                enemy.AttackCooldown -= TickInterval;
                if (enemy.AttackCooldown > 0f) continue;
                enemy.AttackCooldown = 1f / Mathf.Max(spd, 0.01f);

                CombatUnit heroTarget = GetPartyTarget();
                if (heroTarget == null) break; // party wiped

                var (dmg, _) = DamageCalculator.ComputeHit(
                    enemy.Stats.attack,
                    0.05f, 1.5f,
                    heroTarget.Stats.defense,
                    0f,
                    enemy.DamageType
                );
                heroTarget.TakeDamage(dmg);

                if (!heroTarget.IsAlive && IsPartyWiped())
                {
                    HandlePartyWipe();
                    return;
                }
            }

            // Tick status effects
            foreach (var hero in _party)
                hero.CurrentHealth -= hero.Effects.Tick(TickInterval);
            foreach (var enemy in _activeEnemies)
            {
                float dot = enemy.Effects.Tick(TickInterval);
                enemy.TakeDamage(dot);
                if (!enemy.IsAlive) HandleEnemyKill(enemy);
            }

            // Clean up dead enemies
            _activeEnemies.RemoveAll(e => !e.IsAlive);

            // Check wave completion
            if (AreEnemiesDead())
                HandleWaveCleared();
        }

        // ─── Wave / Stage Logic ───────────────────────────────────────────────────

        private void SpawnWave(int waveIndex)
        {
            _activeEnemies = new List<CombatUnit>();
            var wave = _currentStage.waves[waveIndex];

            for (int i = 0; i < wave.count && i < wave.monsters.Length; i++)
            {
                _activeEnemies.Add(CombatUnit.FromMonster(wave.monsters[i]));
            }
        }

        private void HandleEnemyKill(CombatUnit enemy)
        {
            float gold = Random.Range(
                _currentStage.lootTable.goldMin,
                _currentStage.lootTable.goldMax);

            CurrencyManager.Instance?.Add(CurrencyType.Gold, (long)gold);

            ItemInstance? drop = TryRollItemDrop();
            EventBus.Publish(new WaveClearedEvent
            {
                waveIndex    = _currentWaveIndex,
                goldDropped  = gold,
                itemDropped  = drop
            });
        }

        private void HandleWaveCleared()
        {
            _currentWaveIndex++;
            _stageTimer = 0f;

            if (_currentWaveIndex >= _currentStage.waves.Length)
            {
                HandleStageCleared();
                return;
            }

            SpawnWave(_currentWaveIndex);
            EventBus.Publish(new WaveStartedEvent
            {
                waveIndex  = _currentWaveIndex,
                totalWaves = _currentStage.waves.Length
            });
        }

        private void HandleStageCleared()
        {
            _isRunning = false;
            EventBus.Publish(new StageCompletedEvent
            {
                actNumber       = _currentStage.actNumber,
                stageNumber     = _currentStage.stageNumber,
                clearTimeSeconds = _stageTimer,
                goldEarned      = (long)(_currentStage.idleGoldMultiplier * 100f)
            });
        }

        private void HandlePartyWipe()
        {
            _isRunning = false;
            Debug.Log("[AutoBattle] Party wiped — stalling at current stage.");
            DeclareStall();
        }

        private void DeclareStall()
        {
            _isStalled = true;
            _isRunning = false;
            Debug.Log("[AutoBattle] Stall declared — party needs upgrades to advance.");
        }

        // ─── Targeting ────────────────────────────────────────────────────────────

        private CombatUnit GetPrimaryEnemyTarget()
        {
            // Target lowest HP enemy (melts enemies quickly for chain kills)
            CombatUnit best = null;
            float lowestHp  = float.MaxValue;
            foreach (var e in _activeEnemies)
            {
                if (e.IsAlive && e.CurrentHealth < lowestHp)
                {
                    lowestHp = e.CurrentHealth;
                    best     = e;
                }
            }
            return best;
        }

        private CombatUnit GetPartyTarget()
        {
            // Enemies prefer front row; fallback to back row
            foreach (var h in _party)
            {
                if (h.IsAlive && h.IsFrontRow) return h;
            }
            foreach (var h in _party)
            {
                if (h.IsAlive) return h;
            }
            return null;
        }

        private bool AreEnemiesDead()
        {
            if (_activeEnemies == null) return true;
            foreach (var e in _activeEnemies)
                if (e.IsAlive) return false;
            return true;
        }

        private bool IsPartyWiped()
        {
            foreach (var h in _party)
                if (h.IsAlive) return false;
            return true;
        }

        private ItemInstance? TryRollItemDrop()
        {
            if (Random.value > _currentStage.lootTable.dropChancePerKill)
                return null;

            return new ItemInstance
            {
                instanceId        = ItemInstance.GenerateInstanceId(),
                baseItemId        = "sword_base",
                rarity            = ItemRarity.Normal,
                acquiredTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        private float GetResistance(CombatUnit unit, DamageType dmgType)
        {
            if (unit.Stats.resistances == null) return 0f;
            int idx = (int)dmgType;
            return idx < unit.Stats.resistances.Length ? unit.Stats.resistances[idx] : 0f;
        }
    }

    // ─── Combat Unit ──────────────────────────────────────────────────────────────

    /// <summary>Runtime combat state for a single hero or monster during battle.</summary>
    public class CombatUnit
    {
        public string              Id;
        public BaseStats           Stats;
        public float               CurrentHealth;
        public float               AttackCooldown;
        public bool                IsFrontRow;
        public DamageType          DamageType;
        public StatusEffectManager Effects = new StatusEffectManager();

        public bool IsAlive => CurrentHealth > 0f;

        public void TakeDamage(float amount)
        {
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        }

        public static CombatUnit FromMonster(MonsterStats m) => new CombatUnit
        {
            Id            = m.monsterId,
            Stats         = new BaseStats
            {
                attack    = m.attack,
                defense   = m.defense,
                maxHealth = m.health,
                speed     = m.speed
            },
            CurrentHealth = m.health,
            IsFrontRow    = true,
            DamageType    = m.primaryDamageType
        };
    }
}
