using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.World
{
    /// <summary>
    /// ScriptableObject defining a single stage within an act.
    /// Contains enemy waves, loot table, and gold multiplier.
    /// </summary>
    [CreateAssetMenu(fileName = "NewStage", menuName = "IdleSanctuary/Stage Data")]
    public class StageData : ScriptableObject
    {
        [Header("Identity")]
        public int    actNumber;
        public int    stageNumber;
        public string displayName;

        [Header("Visuals")]
        public Sprite backgroundSprite;

        [Header("Combat")]
        public MonsterWave[] waves;
        public float         idleGoldMultiplier = 1f;
        public LootTable     lootTable;

        [Header("Boss Stage")]
        public bool           isBossStage;
        public BossData       boss;

        [Header("Unlock Requirements")]
        public int requiredPlayerLevel;
        public int requiredPreviousStage; // 0 = none
    }

    [System.Serializable]
    public class BossData
    {
        public string      bossId;
        public string      displayName;
        public Sprite      portrait;
        public MonsterStats stats;
        public BossPhase[] phases;
        public LootTable   guaranteedLoot;
        public BossModifier[] modifiers;
        public string      defeatDialogue;
    }
}
