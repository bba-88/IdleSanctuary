using NUnit.Framework;
using IdleSanctuary.Combat;
using IdleSanctuary.Data;

namespace IdleSanctuary.Tests.EditMode
{
    public class DamageCalculatorTests
    {
        [Test]
        public void ComputeHit_ZeroDefense_DamageEqualsAttack()
        {
            var (damage, _) = DamageCalculator.ComputeHit(
                attackerAttack: 100f,
                attackerCritChance: 0f,
                attackerCritMultiplier: 1.5f,
                targetDefense: 0f,
                targetResistance: 0f,
                damageType: DamageType.Physical
            );
            // With 0 defense reduction factor = 1.0 but mitigation is 0/(0+200)*0.5 = 0
            Assert.AreEqual(100f, damage, 0.001f);
        }

        [Test]
        public void ComputeHit_AlwaysDealsAtLeast1Damage()
        {
            var (damage, _) = DamageCalculator.ComputeHit(
                attackerAttack: 1f,
                attackerCritChance: 0f,
                attackerCritMultiplier: 1.5f,
                targetDefense: 10_000f,   // absurdly high defense
                targetResistance: 0.84f,  // near max resistance
                damageType: DamageType.Physical
            );
            Assert.GreaterOrEqual(damage, 1f);
        }

        [Test]
        public void EstimateDps_IsPositive()
        {
            float dps = DamageCalculator.EstimateDps(
                attackerAttack: 100f,
                attackerCritChance: 0.1f,
                attackerCritMultiplier: 2f,
                attackerSpeed: 1.5f,
                targetDefense: 50f,
                targetResistance: 0.2f
            );
            Assert.Greater(dps, 0f);
        }

        [Test]
        public void CombineResistances_CapsAt85Percent()
        {
            float result = DamageCalculator.CombineResistances(70f, 60f); // 130 total
            Assert.AreEqual(0.85f, result, 0.001f);
        }

        [Test]
        public void CombineResistances_NormalCase()
        {
            float result = DamageCalculator.CombineResistances(30f, 20f);
            Assert.AreEqual(0.50f, result, 0.001f);
        }

        [Test]
        public void EstimateTimeToKill_DividesHealthByDps()
        {
            float ttk = DamageCalculator.EstimateTimeToKill(dps: 100f, targetHealth: 1000f);
            Assert.AreEqual(10f, ttk, 0.001f);
        }

        [Test]
        public void BurnDamage_Is20PercentOfAttack()
        {
            float burn = DamageCalculator.BurnDamagePerTick(200f);
            Assert.AreEqual(40f, burn, 0.001f);
        }

        [Test]
        public void PoisonDamage_Is10PercentOfAttack()
        {
            float poison = DamageCalculator.PoisonDamagePerTick(200f);
            Assert.AreEqual(20f, poison, 0.001f);
        }
    }
}
