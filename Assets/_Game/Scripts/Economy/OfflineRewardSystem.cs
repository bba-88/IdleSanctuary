using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;

namespace IdleSanctuary.Economy
{
    /// <summary>
    /// Computes and applies offline idle rewards when the player returns to the app.
    /// Raises IdleRewardsCollectedEvent for the Return Screen UI to consume.
    /// </summary>
    public class OfflineRewardSystem : MonoBehaviour
    {
        public static OfflineRewardSystem Instance { get; private set; }

        [Header("Balance Tuning")]
        [SerializeField] private float _essencePerHour       = 5f;
        [SerializeField] private float _dropChancePerMinute  = 0.25f; // 1 item per 4 min

        public IdleRewardResult? LastRewards { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Called by GameManager once TimeManager has computed the offline delta.
        /// Computes rewards, applies them to save data, and publishes the event.
        /// </summary>
        public void ProcessOfflineTime(long offlineSeconds)
        {
            if (offlineSeconds <= 0L) return;

            var save = SaveSystem.Instance?.CurrentSave;
            if (save == null) return;

            float gps  = ComputeCurrentGoldPerSecond(save);
            float xps  = IdleCalculator.ComputeXpPerSecond(gps);
            var   loot = GetCurrentLootTable(save);

            IdleRewardResult rewards = IdleCalculator.Calculate(
                offlineSeconds,
                gps,
                xps,
                _essencePerHour,
                _dropChancePerMinute,
                loot
            );

            ApplyRewards(save, rewards);
            LastRewards = rewards;
            SaveSystem.Instance.Save();

            EventBus.Publish(new IdleRewardsCollectedEvent
            {
                goldAmount     = rewards.goldEarned,
                xpAmount       = rewards.xpEarned,
                offlineSeconds = rewards.offlineSeconds,
                itemCount      = rewards.itemsDropped?.Count ?? 0
            });

            Debug.Log($"[OfflineReward] Applied: {rewards.goldEarned:N0}g, " +
                      $"{rewards.xpEarned:N0}xp, {rewards.itemsDropped?.Count} items " +
                      $"({TimeManager.FormatOfflineTime(rewards.offlineSeconds)} offline)");
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private void ApplyRewards(PlayerSaveData save, IdleRewardResult rewards)
        {
            save.currencies.gold    += rewards.goldEarned;
            save.currencies.essence += rewards.essenceEarned;

            // Distribute XP across party heroes evenly
            if (save.heroes != null && save.heroes.Count > 0)
            {
                long xpPerHero = rewards.xpEarned / save.heroes.Count;
                foreach (var hero in save.heroes)
                {
                    if (!hero.isInParty) continue;
                    hero.currentXp += xpPerHero;
                    ProcessHeroLevelUps(hero);
                }
            }

            // Add items to inventory (capped at 200 total)
            if (rewards.itemsDropped != null)
            {
                const int maxInventorySize = 200;
                foreach (var item in rewards.itemsDropped)
                {
                    if (save.inventory.Count >= maxInventorySize) break;
                    save.inventory.Add(item);
                }
            }

            // Advance stage progress
            save.worldProgress.highestStageReached += rewards.stagesCleared;
            save.totalPlaytimeSeconds += rewards.offlineSeconds;
        }

        private void ProcessHeroLevelUps(HeroSaveData hero)
        {
            const int maxLevel = 100;
            while (hero.level < maxLevel && hero.currentXp >= hero.xpToNextLevel)
            {
                hero.currentXp    -= hero.xpToNextLevel;
                hero.level        += 1;
                hero.xpToNextLevel = IdleCalculator.XpRequiredForLevel(hero.level);

                EventBus.Publish(new HeroLeveledUpEvent
                {
                    heroId   = hero.heroId,
                    newLevel = hero.level
                });
            }
        }

        private float ComputeCurrentGoldPerSecond(PlayerSaveData save)
        {
            int actNumber = save.worldProgress.highestActReached;
            float baseRate = IdleCalculator.BaseGoldRateForAct(actNumber);

            // Build hero level/star arrays for coefficient
            var levels = new List<int>();
            var stars  = new List<int>();
            foreach (var h in save.heroes)
            {
                if (!h.isInParty) continue;
                levels.Add(h.level);
                stars.Add(h.starRank);
            }

            float coeff = IdleCalculator.ComputeHeroPowerCoefficient(
                levels.ToArray(), stars.ToArray());

            float actMult     = IdleCalculator.BaseGoldRateForAct(actNumber);
            float prestigeBonus = save.prestigeData.accumulatedBonuses.idleGoldMultiplier;

            return IdleCalculator.ComputeGoldPerSecond(baseRate, coeff, 1f, prestigeBonus, 0f);
        }

        private LootTable GetCurrentLootTable(PlayerSaveData save)
        {
            // Return a basic loot table based on current act
            // In the full game this reads from ActData ScriptableObjects
            return new LootTable
            {
                goldMin           = 10f,
                goldMax           = 100f,
                dropChancePerKill = 0.15f,
                entries = new LootTableEntry[]
                {
                    new LootTableEntry
                    {
                        itemBaseId = "sword_base",
                        dropWeight = 30f,
                        minRarity  = ItemRarity.Normal,
                        maxRarity  = ItemRarity.Magic
                    },
                    new LootTableEntry
                    {
                        itemBaseId = "armor_base",
                        dropWeight = 25f,
                        minRarity  = ItemRarity.Normal,
                        maxRarity  = ItemRarity.Magic
                    },
                    new LootTableEntry
                    {
                        itemBaseId = "helm_base",
                        dropWeight = 20f,
                        minRarity  = ItemRarity.Normal,
                        maxRarity  = ItemRarity.Rare
                    },
                    new LootTableEntry
                    {
                        itemBaseId = "ring_base",
                        dropWeight = 15f,
                        minRarity  = ItemRarity.Magic,
                        maxRarity  = ItemRarity.Rare
                    },
                    new LootTableEntry
                    {
                        itemBaseId = "amulet_base",
                        dropWeight = 10f,
                        minRarity  = ItemRarity.Magic,
                        maxRarity  = ItemRarity.Unique
                    }
                }
            };
        }
    }
}
