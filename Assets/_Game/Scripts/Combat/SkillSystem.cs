using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Combat
{
    /// <summary>
    /// Manages skill activation for a hero during combat.
    /// Skills can be active (cooldown-based) or passive (always-on idle effects).
    /// </summary>
    public class SkillSystem
    {
        private readonly List<SkillDefinition> _unlockedSkills;
        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();

        public SkillSystem(IEnumerable<SkillDefinition> unlockedSkills)
        {
            _unlockedSkills = new List<SkillDefinition>(unlockedSkills);
        }

        // ─── Idle / Passive Skills ────────────────────────────────────────────────

        /// <summary>Aggregates all passive stat bonuses from unlocked skills.</summary>
        public BaseStats GetPassiveStatBonuses()
        {
            var bonus = new BaseStats();
            foreach (var skill in _unlockedSkills)
            {
                if (!skill.isPassive && !skill.isIdleSkill) continue;
                bonus = ApplyPassiveSkill(bonus, skill);
            }
            return bonus;
        }

        /// <summary>Computes the idle gold bonus multiplier from idle-type skills.</summary>
        public float GetIdleGoldMultiplier()
        {
            float mult = 1f;
            foreach (var skill in _unlockedSkills)
            {
                if (!skill.isIdleSkill) continue;
                // e.g. Barbarian War Cry grants +10% gold per level per unlock
                mult += skill.baseDamageMultiplier * 0.10f;
            }
            return mult;
        }

        // ─── Active Skills ────────────────────────────────────────────────────────

        /// <summary>Ticks all cooldowns. Call once per combat tick with deltaTime.</summary>
        public void TickCooldowns(float deltaTime)
        {
            var keys = new List<string>(_cooldowns.Keys);
            foreach (var key in keys)
            {
                _cooldowns[key] -= deltaTime;
                if (_cooldowns[key] <= 0f)
                    _cooldowns.Remove(key);
            }
        }

        /// <summary>
        /// Attempts to activate the best available skill against a target.
        /// Returns the skill result, or null if no skill is ready.
        /// </summary>
        public SkillActivationResult? TryActivateSkill(
            CombatUnit attacker,
            CombatUnit primaryTarget,
            IReadOnlyList<CombatUnit> allEnemies)
        {
            foreach (var skill in _unlockedSkills)
            {
                if (skill.isPassive || skill.isIdleSkill) continue;
                if (_cooldowns.ContainsKey(skill.skillId)) continue;

                var result = ActivateSkill(skill, attacker, primaryTarget, allEnemies);
                if (result.HasValue)
                {
                    _cooldowns[skill.skillId] = skill.cooldownSeconds;
                    return result;
                }
            }
            return null;
        }

        // ─── Class-Specific Idle Effects ─────────────────────────────────────────

        /// <summary>
        /// Applies class-specific idle logic.
        /// Returns any bonus DPS multiplier granted by the class idle skill.
        /// </summary>
        public static float GetClassIdleDpsBonus(HeroClass heroClass, int totalSkillLevels)
        {
            return heroClass switch
            {
                // Barbarian: War Cry passively buffs party DPS
                HeroClass.Barbarian  => 1f + totalSkillLevels * 0.005f,
                // Sorceress: Elemental cycle — bonus damage vs elemental weaknesses
                HeroClass.Sorceress  => 1f + totalSkillLevels * 0.007f,
                // Necromancer: Skeleton count bonus (scales with summon skills unlocked)
                HeroClass.Necromancer => 1f + totalSkillLevels * 0.008f,
                // Paladin: Aura multiplier — party-wide constant buff
                HeroClass.Paladin    => 1f + totalSkillLevels * 0.006f,
                // Warlock: Soul Shard burst bonus every N kills
                HeroClass.Warlock    => 1f + totalSkillLevels * 0.009f,
                _                    => 1f
            };
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private static SkillActivationResult? ActivateSkill(
            SkillDefinition          skill,
            CombatUnit               attacker,
            CombatUnit               primaryTarget,
            IReadOnlyList<CombatUnit> allEnemies)
        {
            float baseDmg = attacker.Stats.attack * skill.baseDamageMultiplier;

            // Single target
            float damage = baseDmg;

            // Apply status effect on proc
            StatusEffectType? effect = null;
            if (skill.appliesEffect != StatusEffectType.Blessed &&
                Random.value < skill.effectChance)
            {
                effect = skill.appliesEffect;
                float duration = GetEffectDuration(skill.appliesEffect);
                primaryTarget.Effects.Apply(skill.appliesEffect, duration,
                    tickDamage: baseDmg * 0.15f);
            }

            primaryTarget.TakeDamage(damage);

            return new SkillActivationResult
            {
                skillId      = skill.skillId,
                damageDealt  = damage,
                targetId     = primaryTarget.Id,
                effectApplied = effect
            };
        }

        private static float GetEffectDuration(StatusEffectType type) => type switch
        {
            StatusEffectType.Burn    => 3f,
            StatusEffectType.Freeze  => 2f,
            StatusEffectType.Poison  => 6f,
            StatusEffectType.Stun    => 1.5f,
            StatusEffectType.Curse   => 8f,
            StatusEffectType.Convicted => 10f,
            StatusEffectType.Amplified => 8f,
            _                        => 4f
        };

        private static BaseStats ApplyPassiveSkill(BaseStats current, SkillDefinition skill)
        {
            // Each passive skill adds a flat % bonus based on its multiplier value
            float bonus = skill.baseDamageMultiplier;
            current.attack    += bonus * 5f;
            current.maxHealth += bonus * 10f;
            return current;
        }
    }

    public struct SkillActivationResult
    {
        public string              skillId;
        public float               damageDealt;
        public string              targetId;
        public StatusEffectType?   effectApplied;
    }
}
