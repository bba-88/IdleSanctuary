using System;
using System.Collections.Generic;
using IdleSanctuary.Data;

namespace IdleSanctuary.Data
{
    [Serializable]
    public class PlayerSaveData
    {
        public string playerId;
        public string playerName;
        public long lastSessionTimestamp;   // Unix milliseconds
        public long totalPlaytimeSeconds;

        public CurrencyData currencies = new CurrencyData();
        public List<HeroSaveData> heroes = new List<HeroSaveData>();
        public List<ItemInstance> inventory = new List<ItemInstance>();
        public WorldProgressData worldProgress = new WorldProgressData();
        public PrestigeData prestigeData = new PrestigeData();
        public DailyData dailyData = new DailyData();
        public SettingsData settings = new SettingsData();
    }

    [Serializable]
    public class CurrencyData
    {
        public long gold;
        public long essence;
        public long runeFragments;
        public long gems;
        public long starShards;
        public long prestigePoints;
    }

    [Serializable]
    public class HeroSaveData
    {
        public string heroId;
        public int level;               // 1–100
        public int starRank;            // 1–6
        public long currentXp;
        public long xpToNextLevel;
        public List<string> unlockedSkillIds = new List<string>();
        public string[] equippedItemIds = new string[9]; // indexed by GearSlot
        public bool isInParty;
        public PartySlot partySlot;
    }

    [Serializable]
    public class ItemInstance
    {
        public string instanceId;       // GUID, unique per drop
        public string baseItemId;       // references ItemData SO
        public ItemRarity rarity;
        public int itemLevel;
        public List<Affix> affixes = new List<Affix>();
        public int socketCount;
        public List<string> insertedRuneIds = new List<string>();
        public List<string> insertedGemIds = new List<string>();
        public bool isEquipped;
        public string equippedByHeroId;
        public long acquiredTimestamp;

        public static string GenerateInstanceId() => Guid.NewGuid().ToString("N");
    }

    [Serializable]
    public class WorldProgressData
    {
        public Difficulty currentDifficulty;
        public int highestActReached;
        public int highestStageReached;
        public List<StageProgress> clearedStages = new List<StageProgress>();
        public bool[] actBossDefeated = new bool[5]; // Acts 1–5
    }

    [Serializable]
    public class PrestigeData
    {
        public int prestigeLevel;
        public PrestigeMode currentMode;
        public PrestigeBonuses accumulatedBonuses;
        public long totalPrestigeCount;
        public List<string> ownedRuneIds = new List<string>(); // persists across prestige
    }

    [Serializable]
    public class DailyData
    {
        public long lastDailyResetTimestamp;
        public int dailyQuestsCompleted;
        public bool chaosRiftCompletedToday;
        public long lastWeeklyResetTimestamp;
        public bool bossRushCompletedThisWeek;
    }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public bool pushNotificationsEnabled = true;
        public bool cloudSyncEnabled = true;
        public bool adsRemoved = false;
        public bool battlePassOwned = false;
    }
}
