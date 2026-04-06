using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Economy
{
    /// <summary>
    /// Pure static class — no Unity dependencies, unit-testable.
    /// Computes all idle rewards for a given offline duration.
    /// </summary>
    public static class IdleCalculator
    {
        private const long MaxOfflineSeconds = 43_200L; // 12 hours

        // ─── Gold Per Second ──────────────────────────────────────────────────────

        /// <summary>
        /// Computes the player's current gold-per-second rate.
        /// Formula: base_rate × hero_coefficient × act_multiplier × prestige_bonus
        /// </summary>
        public static float ComputeGoldPerSecond(
            float    baseRate,
            float    heroPowerCoefficient,
            float    actMultiplier,
            float    prestigeBonus,
            float    idleGoldAffixBonus)     // additive % from gear affixes
        {
            float multiplier = heroPowerCoefficient * actMultiplier * (1f + prestigeBonus);
            return baseRate * multiplier * (1f + idleGoldAffixBonus);
        }

        /// <summary>
        /// Base gold rate for a given act (scales exponentially).
        /// Act 1 = 1.0, each act multiplies by 8.
        /// </summary>
        public static float BaseGoldRateForAct(int actNumber)
        {
            return Mathf.Pow(8f, actNumber - 1);
        }

        /// <summary>
        /// Hero power coefficient: aggregate of all party hero levels and gear.
        /// Simple version: sum of (heroLevel * starRank) across all 5 slots.
        /// </summary>
        public static float ComputeHeroPowerCoefficient(int[] heroLevels, int[] heroStarRanks)
        {
            float total = 0f;
            for (int i = 0; i < heroLevels.Length; i++)
                total += heroLevels[i] * heroStarRanks[i];
            return Mathf.Max(total / 100f, 0.01f); // normalize
        }

        // ─── XP Per Second ────────────────────────────────────────────────────────

        public static float ComputeXpPerSecond(float goldPerSecond)
        {
            // XP scales at 0.4× gold rate — heroes level slower than gold accumulates
            return goldPerSecond * 0.4f;
        }

        // ─── Offline Reward Calculation ───────────────────────────────────────────

        /// <param name="offlineSeconds">Raw seconds away — will be capped internally.</param>
        public static IdleRewardResult Calculate(
            long      offlineSeconds,
            float     goldPerSecond,
            float     xpPerSecond,
            float     essencePerHour,
            float     dropChancePerMinute,
            LootTable lootTable)
        {
            long cappedSeconds = System.Math.Min(offlineSeconds, MaxOfflineSeconds);

            long gold    = (long)(goldPerSecond * cappedSeconds);
            long xp      = (long)(xpPerSecond   * cappedSeconds);
            long essence = (long)(essencePerHour * cappedSeconds / 3600f);

            // Estimate stages cleared (1 stage per ~30 seconds of idle at normal pace)
            int stagesCleared = (int)(cappedSeconds / 30);

            List<ItemInstance> items = RollLootDrops(dropChancePerMinute, cappedSeconds, lootTable);

            return new IdleRewardResult(gold, xp, essence, cappedSeconds, stagesCleared, items);
        }

        // ─── Loot Rolling ─────────────────────────────────────────────────────────

        private static List<ItemInstance> RollLootDrops(
            float     dropChancePerMinute,
            long      seconds,
            LootTable lootTable)
        {
            var result   = new List<ItemInstance>();
            const int maxItems = 20; // cap offline loot mailbox

            if (lootTable.entries == null || lootTable.entries.Length == 0)
                return result;

            float minutes    = seconds / 60f;
            float totalDrops = dropChancePerMinute * minutes;
            int   dropCount  = Mathf.Min((int)totalDrops, maxItems);

            for (int i = 0; i < dropCount; i++)
            {
                var entry = WeightedPick(lootTable.entries);
                if (entry.HasValue)
                {
                    result.Add(new ItemInstance
                    {
                        instanceId        = ItemInstance.GenerateInstanceId(),
                        baseItemId        = entry.Value.itemBaseId,
                        rarity            = RollRarity(entry.Value.minRarity, entry.Value.maxRarity),
                        acquiredTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    });
                }
            }
            return result;
        }

        private static LootTableEntry? WeightedPick(LootTableEntry[] entries)
        {
            float totalWeight = 0f;
            foreach (var e in entries) totalWeight += e.dropWeight;

            float roll   = Random.Range(0f, totalWeight);
            float cursor = 0f;
            foreach (var e in entries)
            {
                cursor += e.dropWeight;
                if (roll <= cursor) return e;
            }
            return null;
        }

        private static ItemRarity RollRarity(ItemRarity min, ItemRarity max)
        {
            if (min == max) return min;
            return (ItemRarity)Random.Range((int)min, (int)max + 1);
        }

        // ─── Gold Level-Up Cost ───────────────────────────────────────────────────

        /// <summary>
        /// Gold cost to level a hero from level N to N+1.
        /// Quadratic scaling: cost = 50 * level^1.8
        /// </summary>
        public static long HeroLevelUpCost(int currentLevel)
        {
            return (long)(50f * Mathf.Pow(currentLevel, 1.8f));
        }

        /// <summary>Total gold to level hero from level 1 to targetLevel.</summary>
        public static long TotalLevelUpCost(int targetLevel)
        {
            long total = 0L;
            for (int i = 1; i < targetLevel; i++)
                total += HeroLevelUpCost(i);
            return total;
        }

        // ─── XP Required Per Level ────────────────────────────────────────────────

        /// <summary>XP required to advance from level N to N+1.</summary>
        public static long XpRequiredForLevel(int level)
        {
            return (long)(100f * Mathf.Pow(level, 1.5f));
        }
    }
}
