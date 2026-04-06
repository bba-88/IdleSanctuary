using NUnit.Framework;
using IdleSanctuary.Economy;
using IdleSanctuary.Data;
using System.Collections.Generic;

namespace IdleSanctuary.Tests.EditMode
{
    public class IdleCalculatorTests
    {
        // ─── Gold Per Second ──────────────────────────────────────────────────────

        [Test]
        public void ComputeGoldPerSecond_BasicCase_ReturnsExpectedRate()
        {
            float result = IdleCalculator.ComputeGoldPerSecond(
                baseRate: 10f,
                heroPowerCoefficient: 2f,
                actMultiplier: 1f,
                prestigeBonus: 0f,
                idleGoldAffixBonus: 0f
            );
            Assert.AreEqual(20f, result, 0.001f);
        }

        [Test]
        public void ComputeGoldPerSecond_WithPrestigeBonus_MultipliesCorrectly()
        {
            float result = IdleCalculator.ComputeGoldPerSecond(
                baseRate: 10f,
                heroPowerCoefficient: 1f,
                actMultiplier: 1f,
                prestigeBonus: 0.5f,  // 50% bonus
                idleGoldAffixBonus: 0f
            );
            Assert.AreEqual(15f, result, 0.001f);
        }

        [Test]
        public void BaseGoldRateForAct_Act1_ReturnsOne()
        {
            Assert.AreEqual(1f, IdleCalculator.BaseGoldRateForAct(1), 0.001f);
        }

        [Test]
        public void BaseGoldRateForAct_Act2_ReturnsEight()
        {
            Assert.AreEqual(8f, IdleCalculator.BaseGoldRateForAct(2), 0.001f);
        }

        [Test]
        public void BaseGoldRateForAct_Act5_Returns4096()
        {
            Assert.AreEqual(4096f, IdleCalculator.BaseGoldRateForAct(5), 0.01f);
        }

        // ─── Offline Reward Calculation ───────────────────────────────────────────

        [Test]
        public void Calculate_ExactSeconds_GoldMatchesRate()
        {
            var emptyLoot = new LootTable { entries = new LootTableEntry[0] };
            var result = IdleCalculator.Calculate(
                offlineSeconds: 3600,
                goldPerSecond: 10f,
                xpPerSecond: 4f,
                essencePerHour: 5f,
                dropChancePerMinute: 0f,
                lootTable: emptyLoot
            );

            Assert.AreEqual(36_000L, result.goldEarned);
        }

        [Test]
        public void Calculate_XpIsFortyPercentOfGold()
        {
            var emptyLoot = new LootTable { entries = new LootTableEntry[0] };
            var result = IdleCalculator.Calculate(
                offlineSeconds: 1000,
                goldPerSecond: 100f,
                xpPerSecond: 40f,   // 40% of gold rate
                essencePerHour: 0f,
                dropChancePerMinute: 0f,
                lootTable: emptyLoot
            );

            Assert.AreEqual(100_000L, result.goldEarned);
            Assert.AreEqual(40_000L,  result.xpEarned);
        }

        [Test]
        public void Calculate_OfflineTimeCappedAt12Hours()
        {
            var emptyLoot = new LootTable { entries = new LootTableEntry[0] };
            long over12h = 50_000L; // 13.8 hours

            var result = IdleCalculator.Calculate(
                offlineSeconds: over12h,
                goldPerSecond: 1f,
                xpPerSecond: 0.4f,
                essencePerHour: 0f,
                dropChancePerMinute: 0f,
                lootTable: emptyLoot
            );

            // Should cap at 43200 (12h)
            Assert.AreEqual(43_200L, result.goldEarned);
            Assert.AreEqual(43_200L, result.offlineSeconds);
        }

        [Test]
        public void Calculate_ZeroOfflineTime_ReturnsZeroRewards()
        {
            var emptyLoot = new LootTable { entries = new LootTableEntry[0] };
            var result = IdleCalculator.Calculate(
                offlineSeconds: 0L,
                goldPerSecond: 1000f,
                xpPerSecond: 400f,
                essencePerHour: 10f,
                dropChancePerMinute: 1f,
                lootTable: emptyLoot
            );

            Assert.AreEqual(0L, result.goldEarned);
            Assert.AreEqual(0L, result.xpEarned);
        }

        // ─── Level Up Costs ───────────────────────────────────────────────────────

        [Test]
        public void HeroLevelUpCost_Level1_IsPositive()
        {
            long cost = IdleCalculator.HeroLevelUpCost(1);
            Assert.Greater(cost, 0L);
        }

        [Test]
        public void HeroLevelUpCost_HigherLevelCostsMore()
        {
            long cost10  = IdleCalculator.HeroLevelUpCost(10);
            long cost50  = IdleCalculator.HeroLevelUpCost(50);
            long cost99  = IdleCalculator.HeroLevelUpCost(99);
            Assert.Greater(cost50, cost10);
            Assert.Greater(cost99, cost50);
        }

        [Test]
        public void TotalLevelUpCost_Level1_IsZero()
        {
            Assert.AreEqual(0L, IdleCalculator.TotalLevelUpCost(1));
        }

        [Test]
        public void XpRequiredForLevel_IncreasesWithLevel()
        {
            long xp1  = IdleCalculator.XpRequiredForLevel(1);
            long xp50 = IdleCalculator.XpRequiredForLevel(50);
            Assert.Greater(xp50, xp1);
        }

        // ─── Hero Power Coefficient ───────────────────────────────────────────────

        [Test]
        public void ComputeHeroPowerCoefficient_SingleLevel1Star1_ReturnsLowValue()
        {
            float coeff = IdleCalculator.ComputeHeroPowerCoefficient(
                new[] { 1 }, new[] { 1 });
            Assert.Greater(coeff, 0f);
            Assert.Less(coeff, 1f);
        }

        [Test]
        public void ComputeHeroPowerCoefficient_FullPartyMaxLevel_ReturnsHighValue()
        {
            float coeff = IdleCalculator.ComputeHeroPowerCoefficient(
                new[] { 100, 100, 100, 100, 100 },
                new[] { 6,   6,   6,   6,   6   });
            Assert.Greater(coeff, 10f);
        }
    }
}
