using System;
using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Data
{
    // ─── Stat Blocks ───────────────────────────────────────────────────────────

    [Serializable]
    public struct BaseStats
    {
        public float attack;
        public float defense;
        public float maxHealth;
        public float speed;
        public float critChance;    // 0.0–1.0
        public float critMultiplier; // 1.5 = 150% damage on crit
        public float[] resistances; // indexed by DamageType (length = 8)

        public static BaseStats operator +(BaseStats a, BaseStats b) => new BaseStats
        {
            attack       = a.attack       + b.attack,
            defense      = a.defense      + b.defense,
            maxHealth    = a.maxHealth    + b.maxHealth,
            speed        = a.speed        + b.speed,
            critChance   = a.critChance   + b.critChance,
            critMultiplier = a.critMultiplier + b.critMultiplier,
            resistances  = MergeResists(a.resistances, b.resistances)
        };

        private static float[] MergeResists(float[] a, float[] b)
        {
            var r = new float[8];
            for (int i = 0; i < 8; i++)
                r[i] = (a != null && i < a.Length ? a[i] : 0f) +
                       (b != null && i < b.Length ? b[i] : 0f);
            return r;
        }
    }

    [Serializable]
    public struct StatRange
    {
        public float min;
        public float max;

        public float Roll() => UnityEngine.Random.Range(min, max);
    }

    // ─── Affix ──────────────────────────────────────────────────────────────────

    [Serializable]
    public struct Affix
    {
        public AffixType type;
        public float value;
        public HeroClass classRestriction; // only relevant for ClassSkillBonus
        public bool hasClassRestriction;

        public string GetDisplayString()
        {
            return type switch
            {
                AffixType.FlatAttack       => $"+{value:0} Attack",
                AffixType.PercentAttack    => $"+{value:0}% Attack",
                AffixType.FlatDefense      => $"+{value:0} Defense",
                AffixType.FlatHealth       => $"+{value:0} Life",
                AffixType.CriticalChance   => $"+{value:0.0}% Critical Chance",
                AffixType.CriticalDamage   => $"+{value:0}% Critical Damage",
                AffixType.GoldFind         => $"+{value:0}% Gold Find",
                AffixType.MagicFind        => $"+{value:0}% Magic Find",
                AffixType.IdleGoldRate     => $"+{value:0}% Idle Gold Rate",
                AffixType.LifeSteal        => $"{value:0.0}% Life Stolen per Hit",
                AffixType.AllResist        => $"+{value:0} All Resistances",
                AffixType.SkillBonus       => $"+{value:0} to All Skills",
                AffixType.ClassSkillBonus  => $"+{value:0} to {classRestriction} Skills",
                _                          => $"{type}: +{value}"
            };
        }
    }

    // ─── Loot & Drops ──────────────────────────────────────────────────────────

    [Serializable]
    public struct LootTableEntry
    {
        public string itemBaseId;
        public float dropWeight;
        public ItemRarity minRarity;
        public ItemRarity maxRarity;
        public bool isGuaranteed;
    }

    [Serializable]
    public struct LootTable
    {
        public LootTableEntry[] entries;
        public float goldMin;
        public float goldMax;
        public float dropChancePerKill; // 0.0–1.0
    }

    // ─── Monster Data ──────────────────────────────────────────────────────────

    [Serializable]
    public struct MonsterStats
    {
        public string monsterId;
        public string displayName;
        public float health;
        public float attack;
        public float defense;
        public float speed;
        public DamageType primaryDamageType;
        public BossModifier modifier;
        public Sprite portrait;
    }

    [Serializable]
    public struct MonsterWave
    {
        public MonsterStats[] monsters;
        public int count;
        public float spawnIntervalSeconds;
    }

    // ─── Boss Phase ─────────────────────────────────────────────────────────────

    [Serializable]
    public struct BossPhase
    {
        public float healthThreshold;   // 0.0–1.0, triggers when HP falls below this
        public string phaseDescription;
        public StatusEffectType appliesEffect;
        public float damageMultiplier;
        public float defenseMultiplier;
        public bool isEnragePhase;
    }

    // ─── Rune ───────────────────────────────────────────────────────────────────

    [Serializable]
    public struct RuneDefinition
    {
        public string runeId;
        public string displayName;
        public int tier;              // 1 = El, 33 = Zod equivalent
        public Affix weaponAffix;
        public Affix armorAffix;
        public Sprite icon;
    }

    [Serializable]
    public struct RunewordDefinition
    {
        public string runewordId;
        public string displayName;
        public string[] requiredRuneIds;  // in order
        public ItemType[] allowedBaseTypes;
        public Affix[] grantedAffixes;
        public string flavorText;
    }

    // ─── Set Item ───────────────────────────────────────────────────────────────

    [Serializable]
    public struct SetBonus
    {
        public int piecesRequired;
        public Affix[] bonuses;
        public string bonusDescription;
    }

    // ─── Skill ──────────────────────────────────────────────────────────────────

    [Serializable]
    public struct SkillDefinition
    {
        public string skillId;
        public string displayName;
        public string description;
        public HeroClass heroClass;
        public SkillBranch branch;
        public int branchPosition;       // 0–19
        public int prerequisitePosition; // -1 if none
        public DamageType damageType;
        public float baseDamageMultiplier;
        public float cooldownSeconds;
        public StatusEffectType appliesEffect;
        public float effectChance;       // 0.0–1.0
        public bool isPassive;
        public bool isIdleSkill;         // always-on idle effect
        public Sprite icon;
    }

    // ─── Stage Progress ─────────────────────────────────────────────────────────

    [Serializable]
    public struct StageProgress
    {
        public int actNumber;
        public int stageNumber;
        public bool isCleared;
        public float bestClearTimeSeconds;
    }

    // ─── Prestige Bonuses ───────────────────────────────────────────────────────

    [Serializable]
    public struct PrestigeBonuses
    {
        public float idleGoldMultiplier;    // additive per prestige level
        public float idleXpMultiplier;
        public float damageMultiplier;
        public float defenseMultiplier;
        public float dropRateBonus;

        public static PrestigeBonuses PerLevel => new PrestigeBonuses
        {
            idleGoldMultiplier = 0.10f,
            idleXpMultiplier   = 0.08f,
            damageMultiplier   = 0.05f,
            defenseMultiplier  = 0.03f,
            dropRateBonus      = 0.02f
        };
    }

    // ─── Combat Result ──────────────────────────────────────────────────────────

    public struct CombatTickResult
    {
        public float damageDealt;
        public float damageReceived;
        public bool isCritical;
        public StatusEffectType? appliedEffect;
        public bool enemyKilled;
        public bool waveCleared;
        public bool stageCleared;
        public float goldEarned;
        public ItemInstance? itemDropped;
    }

    // ─── Idle Reward ────────────────────────────────────────────────────────────

    public struct IdleRewardResult
    {
        public long goldEarned;
        public long xpEarned;
        public long essenceEarned;
        public long offlineSeconds;
        public int stagesCleared;
        public List<ItemInstance> itemsDropped;

        public IdleRewardResult(long gold, long xp, long essence, long seconds,
                                int stages, List<ItemInstance> items)
        {
            goldEarned    = gold;
            xpEarned      = xp;
            essenceEarned = essence;
            offlineSeconds = seconds;
            stagesCleared = stages;
            itemsDropped  = items;
        }
    }
}
