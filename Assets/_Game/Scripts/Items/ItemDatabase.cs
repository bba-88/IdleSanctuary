using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Items
{
    /// <summary>
    /// ScriptableObject registry of all item base types.
    /// Maps baseItemId strings to their ItemType and display data.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "IdleSanctuary/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        // Singleton-style accessor set in Awake of the DatabaseLoader MonoBehaviour
        public static ItemDatabase Instance { get; set; }

        [SerializeField] private ItemBaseDefinition[] _items;

        private Dictionary<string, ItemBaseDefinition> _map;

        private void OnEnable()
        {
            BuildMap();
        }

        public ItemType GetBaseType(string baseItemId)
        {
            BuildMap();
            return _map.TryGetValue(baseItemId, out var def) ? def.itemType : ItemType.Weapon;
        }

        public ItemBaseDefinition GetDefinition(string baseItemId)
        {
            BuildMap();
            if (_map.TryGetValue(baseItemId, out var def)) return def;
            throw new System.ArgumentException($"Unknown item base: {baseItemId}");
        }

        public IReadOnlyList<ItemBaseDefinition> GetAll() => _items;

        private void BuildMap()
        {
            if (_map != null && _map.Count == _items.Length) return;
            _map = new Dictionary<string, ItemBaseDefinition>();
            foreach (var item in _items)
                _map[item.baseItemId] = item;
        }
    }

    [System.Serializable]
    public struct ItemBaseDefinition
    {
        public string   baseItemId;
        public string   displayName;
        public ItemType itemType;
        public Sprite   icon;
        public string   description;
        public int      minLevel;        // minimum item level this base can drop
        public int      maxLevel;        // maximum item level
        public StatRange baseAttack;     // for weapons
        public StatRange baseDefense;    // for armor pieces
        public int      maxSockets;
    }
}
