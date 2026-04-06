using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;
using IdleSanctuary.Economy;

namespace IdleSanctuary.Items
{
    /// <summary>
    /// Runtime inventory management: equip, unequip, sort, sell, filter.
    /// Wraps save data and keeps it consistent.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        private const int MaxInventorySize   = 200;
        private const float SellValuePercent = 0.25f; // sell for 25% of estimated gold value

        public static Inventory Instance { get; private set; }

        private List<ItemInstance> _items;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            _items = SaveSystem.Instance?.CurrentSave?.inventory ?? new List<ItemInstance>();
        }

        // ─── Read ─────────────────────────────────────────────────────────────────

        public IReadOnlyList<ItemInstance> GetAll() => _items;

        public int Count => _items.Count;

        public bool IsFull => _items.Count >= MaxInventorySize;

        public ItemInstance FindById(string instanceId) =>
            _items.FirstOrDefault(i => i.instanceId == instanceId);

        public IEnumerable<ItemInstance> FilterByRarity(ItemRarity rarity) =>
            _items.Where(i => i.rarity == rarity);

        public IEnumerable<ItemInstance> FilterByType(ItemType type, ItemDatabase db) =>
            _items.Where(i => db.GetBaseType(i.baseItemId) == type);

        // ─── Add / Remove ─────────────────────────────────────────────────────────

        public bool AddItem(ItemInstance item)
        {
            if (item == null) throw new System.ArgumentNullException(nameof(item));
            if (IsFull)
            {
                Debug.LogWarning("[Inventory] Full — item dropped.");
                return false;
            }

            _items.Add(item);
            return true;
        }

        public bool RemoveItem(string instanceId)
        {
            int idx = _items.FindIndex(i => i.instanceId == instanceId);
            if (idx < 0) return false;

            if (_items[idx].isEquipped)
            {
                Debug.LogWarning("[Inventory] Cannot remove an equipped item directly. Unequip first.");
                return false;
            }
            _items.RemoveAt(idx);
            return true;
        }

        // ─── Equip / Unequip ──────────────────────────────────────────────────────

        /// <summary>
        /// Equips an item to a hero's appropriate gear slot.
        /// Automatically unequips whatever was in that slot before.
        /// </summary>
        public bool Equip(string instanceId, string heroId, Heroes.HeroManager heroManager)
        {
            var item = FindById(instanceId);
            if (item == null) return false;
            if (!heroManager.IsOwned(heroId)) return false;

            var save     = heroManager.GetSave(heroId);
            var data     = heroManager.GetData(heroId);
            var itemType = ItemDatabase.Instance?.GetBaseType(item.baseItemId) ?? ItemType.Weapon;
            int slotIdx  = GetGearSlotIndex(data.gearSlots, itemType);

            if (slotIdx < 0)
            {
                Debug.LogWarning($"[Inventory] Hero {heroId} cannot equip item type {itemType}");
                return false;
            }

            // Unequip existing
            string oldId = save.equippedItemIds[slotIdx];
            if (!string.IsNullOrEmpty(oldId))
                Unequip(oldId);

            item.isEquipped       = true;
            item.equippedByHeroId = heroId;
            save.equippedItemIds[slotIdx] = instanceId;

            EventBus.Publish(new ItemEquippedEvent
            {
                heroId = heroId,
                item   = item,
                slot   = itemType
            });

            SaveSystem.Instance?.Save();
            return true;
        }

        public bool Unequip(string instanceId)
        {
            var item = FindById(instanceId);
            if (item == null || !item.isEquipped) return false;

            item.isEquipped       = false;
            item.equippedByHeroId = null;
            SaveSystem.Instance?.Save();
            return true;
        }

        // ─── Sell ─────────────────────────────────────────────────────────────────

        public long SellItem(string instanceId)
        {
            var item = FindById(instanceId);
            if (item == null || item.isEquipped) return 0L;

            long value = EstimateSellValue(item);
            RemoveItem(instanceId);
            CurrencyManager.Instance?.Add(CurrencyType.Gold, value);
            return value;
        }

        public long SellAllByRarity(ItemRarity rarity)
        {
            var toSell = _items
                .Where(i => i.rarity == rarity && !i.isEquipped)
                .Select(i => i.instanceId)
                .ToList();

            long total = 0L;
            foreach (var id in toSell)
                total += SellItem(id);

            return total;
        }

        // ─── Sort ─────────────────────────────────────────────────────────────────

        public void SortByRarity()
        {
            _items.Sort((a, b) => b.rarity.CompareTo(a.rarity));
        }

        public void SortByLevel()
        {
            _items.Sort((a, b) => b.itemLevel.CompareTo(a.itemLevel));
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private static int GetGearSlotIndex(ItemType[] slots, ItemType targetType)
        {
            // For rings, return the first empty ring slot or slot 7
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == targetType) return i;
            return -1;
        }

        private static long EstimateSellValue(ItemInstance item)
        {
            float baseValue = item.rarity switch
            {
                ItemRarity.Normal  => 50f,
                ItemRarity.Magic   => 200f,
                ItemRarity.Rare    => 800f,
                ItemRarity.Set     => 2000f,
                ItemRarity.Unique  => 5000f,
                ItemRarity.Runeword => 8000f,
                _                  => 50f
            };

            return (long)(baseValue * item.itemLevel * SellValuePercent);
        }
    }
}
