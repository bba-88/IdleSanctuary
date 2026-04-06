using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;
using IdleSanctuary.Economy;

namespace IdleSanctuary.Heroes
{
    /// <summary>
    /// Manages all hero instances owned by the player.
    /// Wraps save data access and publishes events on hero changes.
    /// </summary>
    public class HeroManager : MonoBehaviour
    {
        public static HeroManager Instance { get; private set; }

        [SerializeField] private HeroData[] _heroCatalog; // all HeroData SOs, assigned in inspector

        private Dictionary<string, HeroData>     _heroDataMap;
        private Dictionary<string, HeroSaveData> _heroSaveMap;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildDataMap();
        }

        private void Start()
        {
            BuildSaveMap();
        }

        // ─── Public Read ──────────────────────────────────────────────────────────

        public HeroData GetData(string heroId)
        {
            if (_heroDataMap.TryGetValue(heroId, out var data)) return data;
            throw new System.ArgumentException($"Unknown heroId: {heroId}");
        }

        public HeroSaveData GetSave(string heroId)
        {
            if (_heroSaveMap.TryGetValue(heroId, out var save)) return save;
            throw new System.ArgumentException($"Hero not owned: {heroId}");
        }

        public bool IsOwned(string heroId) => _heroSaveMap.ContainsKey(heroId);

        public IReadOnlyList<HeroSaveData> GetAllOwnedHeroes()
        {
            var list = new List<HeroSaveData>(_heroSaveMap.Values);
            return list;
        }

        /// <summary>Returns computed stats for a hero (base + level growth + gear).</summary>
        public BaseStats GetEffectiveStats(string heroId)
        {
            var data  = GetData(heroId);
            var save  = GetSave(heroId);
            var stats = data.StatsAtLevel(save.level);

            // Add gear bonuses (stubbed — full implementation in ItemManager)
            // stats = ItemManager.Instance.ApplyGearBonuses(stats, save.equippedItemIds);
            return stats;
        }

        // ─── Level Up ─────────────────────────────────────────────────────────────

        public bool TryLevelUp(string heroId)
        {
            var save = GetSave(heroId);
            if (save.level >= 100) return false;

            long cost = IdleCalculator.HeroLevelUpCost(save.level);
            if (!CurrencyManager.Instance.TrySpend(CurrencyType.Gold, cost))
                return false;

            save.level         += 1;
            save.xpToNextLevel  = IdleCalculator.XpRequiredForLevel(save.level);

            EventBus.Publish(new HeroLeveledUpEvent { heroId = heroId, newLevel = save.level });
            SaveSystem.Instance?.RequestSave();
            return true;
        }

        /// <summary>Levels up a hero N times if gold allows.</summary>
        public int BulkLevelUp(string heroId, int count)
        {
            int leveled = 0;
            for (int i = 0; i < count; i++)
            {
                if (!TryLevelUp(heroId)) break;
                leveled++;
            }
            return leveled;
        }

        // ─── Star Rank ────────────────────────────────────────────────────────────

        public bool TryStarUp(string heroId)
        {
            var save = GetSave(heroId);
            if (save.starRank >= 6) return false;

            // Each star rank requires star shards: rank × 50
            long cost = save.starRank * 50L;
            if (!CurrencyManager.Instance.TrySpend(CurrencyType.StarShards, cost))
                return false;

            save.starRank += 1;
            SaveSystem.Instance?.RequestSave();
            return true;
        }

        // ─── Skill Unlock ─────────────────────────────────────────────────────────

        public bool TryUnlockSkill(string heroId, string skillId)
        {
            var data = GetData(heroId);
            var save = GetSave(heroId);

            if (save.unlockedSkillIds.Contains(skillId)) return false;

            // Unlock costs Essence
            long cost = 100L * (save.unlockedSkillIds.Count + 1);
            if (!CurrencyManager.Instance.TrySpend(CurrencyType.Essence, cost))
                return false;

            save.unlockedSkillIds.Add(skillId);
            EventBus.Publish(new SkillUnlockedEvent { heroId = heroId, skillId = skillId });
            SaveSystem.Instance?.RequestSave();
            return true;
        }

        // ─── Unlock Hero ──────────────────────────────────────────────────────────

        public void UnlockHero(string heroId)
        {
            if (IsOwned(heroId)) return;

            var data = GetData(heroId);
            var save = new HeroSaveData
            {
                heroId         = heroId,
                level          = 1,
                starRank       = 1,
                currentXp      = 0L,
                xpToNextLevel  = IdleCalculator.XpRequiredForLevel(1),
                equippedItemIds = new string[data.gearSlots.Length]
            };

            _heroSaveMap[heroId] = save;
            SaveSystem.Instance?.CurrentSave?.heroes?.Add(save);
            SaveSystem.Instance?.RequestSave();
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private void BuildDataMap()
        {
            _heroDataMap = new Dictionary<string, HeroData>();
            if (_heroCatalog == null) return;
            foreach (var h in _heroCatalog)
            {
                if (h != null) _heroDataMap[h.heroId] = h;
            }
        }

        private void BuildSaveMap()
        {
            _heroSaveMap = new Dictionary<string, HeroSaveData>();
            var heroes = SaveSystem.Instance?.CurrentSave?.heroes;
            if (heroes == null) return;
            foreach (var h in heroes)
                _heroSaveMap[h.heroId] = h;
        }

        private void RequestSave() => SaveSystem.Instance?.Save();
    }
}
