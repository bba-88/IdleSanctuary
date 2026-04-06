using NUnit.Framework;
using IdleSanctuary.Combat;
using IdleSanctuary.Data;

namespace IdleSanctuary.Tests.EditMode
{
    public class StatusEffectManagerTests
    {
        [Test]
        public void Apply_HasEffect_ReturnsTrue()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Burn, 3f, tickDamage: 10f);
            Assert.IsTrue(mgr.Has(StatusEffectType.Burn));
        }

        [Test]
        public void Apply_DuplicateEffect_RefreshesDuration()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Poison, 5f, tickDamage: 5f);
            mgr.Apply(StatusEffectType.Poison, 10f, tickDamage: 5f); // longer duration

            // Tick 6 seconds — if duration wasn't refreshed, it would expire
            mgr.Tick(6f);
            Assert.IsTrue(mgr.Has(StatusEffectType.Poison));
        }

        [Test]
        public void Tick_ExpiresEffectAfterDuration()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Stun, 2f);
            mgr.Tick(2.1f); // past duration
            Assert.IsFalse(mgr.Has(StatusEffectType.Stun));
        }

        [Test]
        public void Tick_DoT_ReturnsDamageAmount()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Burn, 5f, tickDamage: 20f);
            float dot = mgr.Tick(1f); // 1 second of burn at 20/sec
            Assert.AreEqual(20f, dot, 0.001f);
        }

        [Test]
        public void GetAttackSpeedMultiplier_Stunned_ReturnsZero()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Stun, 2f);
            Assert.AreEqual(0f, mgr.GetAttackSpeedMultiplier(), 0.001f);
        }

        [Test]
        public void GetAttackSpeedMultiplier_NoEffect_ReturnsOne()
        {
            var mgr = new StatusEffectManager();
            Assert.AreEqual(1f, mgr.GetAttackSpeedMultiplier(), 0.001f);
        }

        [Test]
        public void GetIncomingDamageMultiplier_Amplified_Returns1Point5()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Amplified, 5f);
            Assert.AreEqual(1.5f, mgr.GetIncomingDamageMultiplier(), 0.001f);
        }

        [Test]
        public void GetDefenseMultiplier_Cursed_Returns0Point5()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Curse, 5f);
            Assert.AreEqual(0.5f, mgr.GetDefenseMultiplier(), 0.001f);
        }

        [Test]
        public void Remove_RemovesEffect()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Freeze, 5f);
            mgr.Remove(StatusEffectType.Freeze);
            Assert.IsFalse(mgr.Has(StatusEffectType.Freeze));
        }

        [Test]
        public void Clear_RemovesAllEffects()
        {
            var mgr = new StatusEffectManager();
            mgr.Apply(StatusEffectType.Burn,   5f, tickDamage: 10f);
            mgr.Apply(StatusEffectType.Freeze,  3f);
            mgr.Apply(StatusEffectType.Stun,    2f);
            mgr.Clear();

            Assert.IsFalse(mgr.Has(StatusEffectType.Burn));
            Assert.IsFalse(mgr.Has(StatusEffectType.Freeze));
            Assert.IsFalse(mgr.Has(StatusEffectType.Stun));
        }
    }
}
