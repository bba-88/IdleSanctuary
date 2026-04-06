using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Combat
{
    /// <summary>
    /// Pure static class — no Unity dependencies, unit-testable.
    /// All damage math lives here.
    /// </summary>
    public static class DamageCalculator
    {
        private const float BaseDefenseReduction = 0.5f; // defense reduces at 50% efficiency
        private const float MaxResistance        = 0.85f; // hard cap at 85% resist

        // ─── Main Entry Point ─────────────────────────────────────────────────────

        /// <summary>
        /// Computes final damage after crit, defense, and resistance.
        /// Returns the final damage value and whether it was a critical hit.
        /// </summary>
        public static (float damage, bool isCrit) ComputeHit(
            float      attackerAttack,
            float      attackerCritChance,
            float      attackerCritMultiplier,
            float      targetDefense,
            float      targetResistance,      // 0.0–1.0 for this damage type
            DamageType damageType,
            float      flatDamageBonus = 0f)
        {
            float raw  = attackerAttack + flatDamageBonus;
            bool  crit = Random.value < attackerCritChance;

            if (crit) raw *= attackerCritMultiplier;

            float mitigated = ApplyDefense(raw, targetDefense);
            float resisted  = ApplyResistance(mitigated, targetResistance);

            return (Mathf.Max(1f, resisted), crit); // always deal at least 1 damage
        }

        /// <summary>
        /// Fast DPS estimate used by the stall-check system (no RNG — uses expected values).
        /// </summary>
        public static float EstimateDps(
            float attackerAttack,
            float attackerCritChance,
            float attackerCritMultiplier,
            float attackerSpeed,          // attacks per second
            float targetDefense,
            float targetResistance)
        {
            float expectedMultiplier = 1f + attackerCritChance * (attackerCritMultiplier - 1f);
            float raw      = attackerAttack * expectedMultiplier;
            float mitigated = ApplyDefense(raw, targetDefense);
            float resisted  = ApplyResistance(mitigated, targetResistance);
            return Mathf.Max(0.1f, resisted) * attackerSpeed;
        }

        // ─── Mitigation Helpers ───────────────────────────────────────────────────

        private static float ApplyDefense(float damage, float defense)
        {
            // defense lowers damage multiplicatively: damage * (1 - def/(def+200))
            // 200 is the "defense constant" — tune for balance
            float reduction = defense / (defense + 200f);
            return damage * (1f - reduction * BaseDefenseReduction);
        }

        private static float ApplyResistance(float damage, float resistance)
        {
            float clamped = Mathf.Clamp(resistance, 0f, MaxResistance);
            return damage * (1f - clamped);
        }

        // ─── Status Effect Damage ─────────────────────────────────────────────────

        /// <summary>Burn: 20% of attacker ATK per second, 3s duration.</summary>
        public static float BurnDamagePerTick(float attackerAttack) => attackerAttack * 0.20f;

        /// <summary>Poison: 10% of attacker ATK per second, 6s duration.</summary>
        public static float PoisonDamagePerTick(float attackerAttack) => attackerAttack * 0.10f;

        // ─── Resistance from Gear ─────────────────────────────────────────────────

        /// <summary>Combines a base resistance with a flat bonus from gear (both in 0–100 range).</summary>
        public static float CombineResistances(float baseResist, float bonusResist)
        {
            float combined = (baseResist + bonusResist) / 100f;
            return Mathf.Clamp(combined, 0f, MaxResistance);
        }

        // ─── Time-to-Kill Estimate ────────────────────────────────────────────────

        public static float EstimateTimeToKill(float dps, float targetHealth)
        {
            return dps > 0f ? targetHealth / dps : float.MaxValue;
        }

        public static bool CanSurviveBoss(
            float partyTotalDps,
            float bossHealth,
            float partyTotalHealth,
            float bossDps,
            float bossEnrageMultiplier,
            float enrageThresholdHp)  // boss HP when enrage triggers
        {
            // Can party kill the boss in normal phase?
            float normalPhaseTtk = EstimateTimeToKill(partyTotalDps, bossHealth - enrageThresholdHp);
            float partyTtk       = EstimateTimeToKill(bossDps, partyTotalHealth);
            if (partyTtk < normalPhaseTtk) return false;

            // Can party survive enrage?
            float enrageDps      = bossDps * bossEnrageMultiplier;
            float enragePartyTtk = EstimateTimeToKill(enrageDps, partyTotalHealth);
            float enrageBossTtk  = EstimateTimeToKill(partyTotalDps, enrageThresholdHp);
            return enragePartyTtk >= enrageBossTtk;
        }
    }
}
