using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;

namespace IdleSanctuary.Economy
{
    /// <summary>
    /// Single source of truth for all currency balances.
    /// Raises CurrencyChangedEvent on every transaction.
    /// </summary>
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; private set; }

        private CurrencyData _data;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            var save = Core.SaveSystem.Instance?.CurrentSave;
            _data = save?.currencies ?? new CurrencyData();
        }

        // ─── Read ─────────────────────────────────────────────────────────────────

        public long Get(CurrencyType type) => type switch
        {
            CurrencyType.Gold           => _data.gold,
            CurrencyType.Essence        => _data.essence,
            CurrencyType.RuneFragments  => _data.runeFragments,
            CurrencyType.Gems           => _data.gems,
            CurrencyType.StarShards     => _data.starShards,
            CurrencyType.PrestigePoints => _data.prestigePoints,
            _                           => throw new System.ArgumentOutOfRangeException()
        };

        public bool CanAfford(CurrencyType type, long amount) => Get(type) >= amount;

        // ─── Write ────────────────────────────────────────────────────────────────

        /// <summary>Add currency. Amount must be positive.</summary>
        public void Add(CurrencyType type, long amount)
        {
            if (amount <= 0) throw new System.ArgumentException("Amount must be positive");
            long old = Get(type);
            SetRaw(type, old + amount);
            PublishChange(type, old, Get(type));
        }

        /// <summary>Spend currency. Throws if insufficient funds.</summary>
        public void Spend(CurrencyType type, long amount)
        {
            if (amount <= 0) throw new System.ArgumentException("Amount must be positive");
            long old = Get(type);
            if (old < amount)
                throw new System.InvalidOperationException(
                    $"Insufficient {type}: have {old}, need {amount}");
            SetRaw(type, old - amount);
            PublishChange(type, old, Get(type));
        }

        /// <summary>Attempt to spend, returns false if insufficient.</summary>
        public bool TrySpend(CurrencyType type, long amount)
        {
            if (!CanAfford(type, amount)) return false;
            Spend(type, amount);
            return true;
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private void SetRaw(CurrencyType type, long value)
        {
            switch (type)
            {
                case CurrencyType.Gold:           _data.gold           = value; break;
                case CurrencyType.Essence:        _data.essence        = value; break;
                case CurrencyType.RuneFragments:  _data.runeFragments  = value; break;
                case CurrencyType.Gems:           _data.gems           = value; break;
                case CurrencyType.StarShards:     _data.starShards     = value; break;
                case CurrencyType.PrestigePoints: _data.prestigePoints = value; break;
            }
        }

        private void PublishChange(CurrencyType type, long old, long newVal)
        {
            EventBus.Publish(new CurrencyChangedEvent
            {
                type      = type,
                oldAmount = old,
                newAmount = newVal,
                delta     = newVal - old
            });
        }
    }
}
