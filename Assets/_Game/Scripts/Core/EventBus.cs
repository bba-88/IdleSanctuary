using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleSanctuary.Core
{
    /// <summary>
    /// Decoupled pub/sub event system. Systems communicate through events
    /// rather than direct references, keeping coupling minimal.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers
            = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_subscribers.ContainsKey(type))
                _subscribers[type] = new List<Delegate>();
            _subscribers[type].Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (_subscribers.TryGetValue(type, out var handlers))
                handlers.Remove(handler);
        }

        public static void Publish<T>(T evt)
        {
            var type = typeof(T);
            if (!_subscribers.TryGetValue(type, out var handlers))
                return;

            // Iterate a copy so handlers can safely unsub during publish
            var snapshot = new List<Delegate>(handlers);
            foreach (var handler in snapshot)
            {
                try
                {
                    ((Action<T>)handler)(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Exception in handler for {type.Name}: {ex}");
                }
            }
        }

        public static void Clear()
        {
            _subscribers.Clear();
        }
    }

    // ─── Event Definitions ──────────────────────────────────────────────────────

    public struct CurrencyChangedEvent
    {
        public IdleSanctuary.Data.CurrencyType type;
        public long oldAmount;
        public long newAmount;
        public long delta;
    }

    public struct HeroLeveledUpEvent
    {
        public string heroId;
        public int newLevel;
    }

    public struct ItemEquippedEvent
    {
        public string heroId;
        public IdleSanctuary.Data.ItemInstance item;
        public IdleSanctuary.Data.ItemType slot;
    }

    public struct StageCompletedEvent
    {
        public int actNumber;
        public int stageNumber;
        public float clearTimeSeconds;
        public long goldEarned;
    }

    public struct BossDefeatedEvent
    {
        public int actNumber;
        public string bossId;
        public IdleSanctuary.Data.Difficulty difficulty;
    }

    public struct IdleRewardsCollectedEvent
    {
        public long goldAmount;
        public long xpAmount;
        public long offlineSeconds;
        public int itemCount;
    }

    public struct PrestigeAscensionEvent
    {
        public int newPrestigeLevel;
        public IdleSanctuary.Data.PrestigeMode newMode;
    }

    public struct SkillUnlockedEvent
    {
        public string heroId;
        public string skillId;
    }

    public struct PartyChangedEvent
    {
        public IdleSanctuary.Data.PartySlot slot;
        public string heroId; // null if slot was cleared
    }

    public struct DailyQuestCompletedEvent
    {
        public string questId;
        public long essenceReward;
    }

    public struct WaveStartedEvent
    {
        public int waveIndex;
        public int totalWaves;
    }

    public struct WaveClearedEvent
    {
        public int waveIndex;
        public float goldDropped;
        public IdleSanctuary.Data.ItemInstance? itemDropped;
    }
}
