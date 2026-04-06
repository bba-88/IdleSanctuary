using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Items
{
    /// <summary>
    /// Procedurally generates ItemInstance objects by rolling affixes from an AffixPool.
    /// Core loot engine — all randomness lives here.
    /// </summary>
    public static class ItemGenerator
    {
        private static readonly AffixPool DefaultPool = BuildDefaultPool();

        // ─── Main Entry Point ─────────────────────────────────────────────────────

        /// <summary>
        /// Generates a new item instance from a base item definition.
        /// Rolls rarity, affixes, and socket count.
        /// </summary>
        public static ItemInstance Generate(
            string     baseItemId,
            ItemType   itemType,
            ItemRarity rarity,
            int        itemLevel,
            float      magicFindBonus = 0f)    // 0.0+ bonus toward higher rarity
        {
            ItemRarity finalRarity = ApplyMagicFind(rarity, magicFindBonus);

            var item = new ItemInstance
            {
                instanceId        = ItemInstance.GenerateInstanceId(),
                baseItemId        = baseItemId,
                rarity            = finalRarity,
                itemLevel         = itemLevel,
                acquiredTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            int affixCount = GetAffixCount(finalRarity);
            item.affixes   = RollAffixes(affixCount, itemType, itemLevel, DefaultPool);
            item.socketCount = RollSocketCount(finalRarity, itemType);

            return item;
        }

        /// <summary>Upgrades rarity of an existing item (e.g. Horadric Cube recipe).</summary>
        public static ItemInstance UpgradeRarity(ItemInstance source, ItemType itemType)
        {
            if (source.rarity >= ItemRarity.Unique)
                throw new System.InvalidOperationException("Cannot upgrade Unique items");

            var upgraded = new ItemInstance
            {
                instanceId        = ItemInstance.GenerateInstanceId(),
                baseItemId        = source.baseItemId,
                rarity            = source.rarity + 1,
                itemLevel         = source.itemLevel,
                acquiredTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            int affixCount = GetAffixCount(upgraded.rarity);
            upgraded.affixes = RollAffixes(affixCount, itemType, source.itemLevel, DefaultPool);
            upgraded.socketCount = source.socketCount;
            return upgraded;
        }

        // ─── Affix Rolling ────────────────────────────────────────────────────────

        private static List<Affix> RollAffixes(
            int       count,
            ItemType  itemType,
            int       itemLevel,
            AffixPool pool)
        {
            var result    = new List<Affix>();
            var available = FilterAffixesForItem(pool.entries, itemType, itemLevel);

            // No duplicates — remove chosen affixes from candidate pool
            var candidates = new List<AffixPoolEntry>(available);

            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                var entry = WeightedPick(candidates);
                candidates.RemoveAll(e => e.type == entry.type); // no duplicate types

                result.Add(new Affix
                {
                    type = entry.type,
                    value = Random.Range(entry.valueRange.min, entry.valueRange.max)
                });
            }
            return result;
        }

        private static IReadOnlyList<AffixPoolEntry> FilterAffixesForItem(
            AffixPoolEntry[] all, ItemType itemType, int itemLevel)
        {
            var valid = new List<AffixPoolEntry>();
            foreach (var e in all)
            {
                if (itemLevel < e.minItemLevel) continue;
                if (e.allowedTypes != null && e.allowedTypes.Length > 0)
                {
                    bool typeAllowed = false;
                    foreach (var t in e.allowedTypes)
                        if (t == itemType) { typeAllowed = true; break; }
                    if (!typeAllowed) continue;
                }
                valid.Add(e);
            }
            return valid;
        }

        private static AffixPoolEntry WeightedPick(List<AffixPoolEntry> pool)
        {
            float total = 0f;
            foreach (var e in pool) total += e.weight;

            float roll   = Random.Range(0f, total);
            float cursor = 0f;
            foreach (var e in pool)
            {
                cursor += e.weight;
                if (roll <= cursor) return e;
            }
            return pool[pool.Count - 1];
        }

        // ─── Rarity Helpers ───────────────────────────────────────────────────────

        private static ItemRarity ApplyMagicFind(ItemRarity baseRarity, float magicFindBonus)
        {
            if (baseRarity >= ItemRarity.Unique) return baseRarity;

            // Each 100% magic find = +5% chance to roll one rarity tier higher
            float upgradeChance = Mathf.Clamp01(magicFindBonus / 100f * 0.05f);
            if (Random.value < upgradeChance && baseRarity < ItemRarity.Unique)
                return baseRarity + 1;

            return baseRarity;
        }

        private static int GetAffixCount(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Normal  => 0,
            ItemRarity.Magic   => Random.Range(1, 3),   // 1–2
            ItemRarity.Rare    => Random.Range(3, 7),   // 3–6
            ItemRarity.Set     => Random.Range(2, 5),   // 2–4 (plus set bonus)
            ItemRarity.Unique  => 4,                    // fixed 4 affixes
            _                  => 0
        };

        private static int RollSocketCount(ItemRarity rarity, ItemType type)
        {
            if (type == ItemType.Ring || type == ItemType.Amulet || type == ItemType.Gem)
                return 0;

            int maxSockets = rarity >= ItemRarity.Rare ? 3 : rarity == ItemRarity.Magic ? 2 : 1;
            return Random.Range(0, maxSockets + 1);
        }

        // ─── Default Affix Pool ───────────────────────────────────────────────────

        private static AffixPool BuildDefaultPool() => new AffixPool
        {
            entries = new AffixPoolEntry[]
            {
                new AffixPoolEntry(AffixType.FlatAttack,      new StatRange{min=5,max=50},     weight:25, minLevel:1,  null),
                new AffixPoolEntry(AffixType.PercentAttack,   new StatRange{min=5,max=30},     weight:20, minLevel:5,  null),
                new AffixPoolEntry(AffixType.FlatDefense,     new StatRange{min=5,max=50},     weight:25, minLevel:1,  new[]{ItemType.Armor,ItemType.Helm,ItemType.Belt,ItemType.Gloves,ItemType.Boots}),
                new AffixPoolEntry(AffixType.FlatHealth,      new StatRange{min=10,max=100},   weight:20, minLevel:1,  null),
                new AffixPoolEntry(AffixType.CriticalChance,  new StatRange{min=1,max=10},     weight:15, minLevel:5,  null),
                new AffixPoolEntry(AffixType.CriticalDamage,  new StatRange{min=10,max=50},    weight:12, minLevel:10, null),
                new AffixPoolEntry(AffixType.GoldFind,        new StatRange{min=10,max=80},    weight:10, minLevel:1,  null),
                new AffixPoolEntry(AffixType.MagicFind,       new StatRange{min=5,max=50},     weight:10, minLevel:1,  null),
                new AffixPoolEntry(AffixType.IdleGoldRate,    new StatRange{min=3,max=20},     weight:8,  minLevel:10, null),
                new AffixPoolEntry(AffixType.LifeSteal,       new StatRange{min=1,max=8},      weight:8,  minLevel:15, new[]{ItemType.Weapon}),
                new AffixPoolEntry(AffixType.AllResist,       new StatRange{min=5,max=30},     weight:12, minLevel:10, null),
                new AffixPoolEntry(AffixType.SkillBonus,      new StatRange{min=1,max=3},      weight:6,  minLevel:20, null),
            }
        };
    }

    // ─── Affix Pool Definitions ───────────────────────────────────────────────────

    [System.Serializable]
    public class AffixPool
    {
        public AffixPoolEntry[] entries;
    }

    [System.Serializable]
    public struct AffixPoolEntry
    {
        public AffixType   type;
        public StatRange   valueRange;
        public float       weight;
        public int         minItemLevel;
        public ItemType[]  allowedTypes;  // null = all types

        public AffixPoolEntry(AffixType type, StatRange range, float weight,
                              int minLevel, ItemType[] allowed)
        {
            this.type         = type;
            this.valueRange   = range;
            this.weight       = weight;
            this.minItemLevel = minLevel;
            this.allowedTypes = allowed;
        }
    }
}
