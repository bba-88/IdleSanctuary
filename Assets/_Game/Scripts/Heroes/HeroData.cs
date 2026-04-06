using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Heroes
{
    /// <summary>
    /// ScriptableObject defining the static data for a hero class variant.
    /// One asset per hero (e.g. Barbarian.asset, Sorceress.asset).
    /// Runtime mutable state lives in HeroSaveData.
    /// </summary>
    [CreateAssetMenu(fileName = "NewHero", menuName = "IdleSanctuary/Hero Data")]
    public class HeroData : ScriptableObject
    {
        [Header("Identity")]
        public string   heroId;
        public string   displayName;
        public HeroClass heroClass;

        [TextArea(2, 4)]
        public string   flavorText;

        [Header("Visuals")]
        public Sprite   portrait;
        public Sprite   portraitFull;
        public Color    classColor = Color.white;

        [Header("Base Stats at Level 1")]
        public BaseStats baseStats;

        [Header("Stat Growth per Level")]
        public BaseStats statsPerLevel;  // added per level up

        [Header("Skill Branches")]
        public SkillBranchData branchA;
        public SkillBranchData branchB;
        public SkillBranchData branchC;

        [Header("Gear Slots")]
        public ItemType[] gearSlots = new ItemType[]
        {
            ItemType.Weapon, ItemType.Armor, ItemType.Helm,
            ItemType.Belt,   ItemType.Gloves, ItemType.Boots,
            ItemType.Amulet, ItemType.Ring,   ItemType.Ring
        };

        [Header("Class Idle Description")]
        [TextArea(2, 4)]
        public string idleAbilityDescription;

        // ─── Computed ─────────────────────────────────────────────────────────────

        /// <summary>Stats at a given level (level is 1-based).</summary>
        public BaseStats StatsAtLevel(int level)
        {
            return baseStats + statsPerLevel * (level - 1);
        }

        /// <summary>Gold cost to upgrade this hero from currentLevel to currentLevel+1.</summary>
        public long LevelUpCost(int currentLevel) =>
            IdleSanctuary.Economy.IdleCalculator.HeroLevelUpCost(currentLevel);

        public SkillDefinition GetSkill(string skillId)
        {
            foreach (var s in branchA.skills)
                if (s.skillId == skillId) return s;
            foreach (var s in branchB.skills)
                if (s.skillId == skillId) return s;
            foreach (var s in branchC.skills)
                if (s.skillId == skillId) return s;
            throw new System.ArgumentException($"Skill not found: {skillId}");
        }
    }

    [System.Serializable]
    public struct SkillBranchData
    {
        public string          branchName;
        public SkillDefinition[] skills; // ordered list, position = unlock order
    }
}
