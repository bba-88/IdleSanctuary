using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Items
{
    /// <summary>
    /// Manages Runeword crafting: inserting runes into socketed items and
    /// checking if a valid runeword combination is formed.
    /// </summary>
    public class RunewordSystem : MonoBehaviour
    {
        public static RunewordSystem Instance { get; private set; }

        [SerializeField] private RunewordDatabase _database;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Socket Rune ──────────────────────────────────────────────────────────

        /// <summary>
        /// Inserts a rune into an item's next open socket.
        /// Does not complete a runeword — call CheckRuneword afterward.
        /// </summary>
        public bool InsertRune(ItemInstance item, string runeId)
        {
            if (item == null) throw new System.ArgumentNullException(nameof(item));
            if (item.insertedRuneIds == null) item.insertedRuneIds = new List<string>();
            if (item.insertedRuneIds.Count >= item.socketCount)
            {
                Debug.LogWarning($"[RunewordSystem] Item has no open sockets.");
                return false;
            }

            item.insertedRuneIds.Add(runeId);
            return true;
        }

        /// <summary>
        /// Checks if the runes currently in an item form a valid runeword.
        /// If yes, the item's rarity is upgraded to Runeword and affixes are applied.
        /// Returns the runeword name or null.
        /// </summary>
        public string TryCompleteRuneword(ItemInstance item, ItemType itemType)
        {
            if (_database == null) return null;
            if (item.insertedRuneIds == null || item.insertedRuneIds.Count == 0) return null;

            foreach (var rw in _database.runewords)
            {
                if (!RunewordMatchesItem(rw, item, itemType)) continue;
                if (!RuneSequenceMatches(rw, item.insertedRuneIds)) continue;

                ApplyRuneword(item, rw);
                return rw.displayName;
            }
            return null;
        }

        // ─── Query ────────────────────────────────────────────────────────────────

        /// <summary>Returns all runeword recipes available in the database.</summary>
        public IReadOnlyList<RunewordDefinition> GetAllRunewords() => _database?.runewords;

        /// <summary>Returns runewords completable with the given rune collection.</summary>
        public List<RunewordDefinition> GetCompletableRunewords(
            IEnumerable<string> ownedRuneIds,
            ItemType            targetItemType)
        {
            var owned    = new HashSet<string>(ownedRuneIds);
            var possible = new List<RunewordDefinition>();

            if (_database == null) return possible;
            foreach (var rw in _database.runewords)
            {
                bool typeOk = false;
                foreach (var t in rw.allowedBaseTypes)
                    if (t == targetItemType) { typeOk = true; break; }
                if (!typeOk) continue;

                bool hasAll = true;
                foreach (var runeId in rw.requiredRuneIds)
                    if (!owned.Contains(runeId)) { hasAll = false; break; }
                if (hasAll) possible.Add(rw);
            }
            return possible;
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private static bool RunewordMatchesItem(
            RunewordDefinition rw, ItemInstance item, ItemType itemType)
        {
            if (rw.requiredRuneIds.Length != item.socketCount) return false;
            foreach (var t in rw.allowedBaseTypes)
                if (t == itemType) return true;
            return false;
        }

        private static bool RuneSequenceMatches(
            RunewordDefinition rw, IReadOnlyList<string> insertedRunes)
        {
            if (rw.requiredRuneIds.Length != insertedRunes.Count) return false;
            for (int i = 0; i < rw.requiredRuneIds.Length; i++)
                if (rw.requiredRuneIds[i] != insertedRunes[i]) return false;
            return true;
        }

        private static void ApplyRuneword(ItemInstance item, RunewordDefinition rw)
        {
            item.rarity  = ItemRarity.Runeword;
            item.affixes ??= new List<Affix>();
            foreach (var affix in rw.grantedAffixes)
                item.affixes.Add(affix);

            Debug.Log($"[RunewordSystem] Runeword formed: {rw.displayName}");
        }
    }

    // ─── Runeword Database SO ─────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "RunewordDatabase", menuName = "IdleSanctuary/Runeword Database")]
    public class RunewordDatabase : ScriptableObject
    {
        public RunewordDefinition[] runewords;
    }
}
