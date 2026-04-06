using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Core;
using IdleSanctuary.Data;

namespace IdleSanctuary.Heroes
{
    /// <summary>
    /// Manages the 5-slot party formation.
    /// Front row (3 slots): tank/melee — draws aggro, higher DEF bonus.
    /// Back row (2 slots): ranged/caster — higher ATK bonus.
    /// </summary>
    public class PartyManager : MonoBehaviour
    {
        private const int TotalSlots    = 5;
        private const float FrontDefBonus = 0.20f; // front row gets +20% DEF
        private const float BackAtkBonus  = 0.15f; // back row gets +15% ATK

        public static PartyManager Instance { get; private set; }

        // Slot layout: FrontLeft=0, FrontCenter=1, FrontRight=2, BackLeft=3, BackRight=4
        private string[] _partySlots = new string[TotalSlots];

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            LoadFromSave();
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        public string GetHeroInSlot(PartySlot slot) => _partySlots[(int)slot];

        public bool IsSlotOccupied(PartySlot slot) => !string.IsNullOrEmpty(_partySlots[(int)slot]);

        public bool IsHeroInParty(string heroId)
        {
            foreach (var slot in _partySlots)
                if (slot == heroId) return true;
            return false;
        }

        public PartySlot? FindHeroSlot(string heroId)
        {
            for (int i = 0; i < TotalSlots; i++)
                if (_partySlots[i] == heroId) return (PartySlot)i;
            return null;
        }

        /// <summary>Assign a hero to a slot. If hero is already in party, swaps positions.</summary>
        public bool AssignHero(string heroId, PartySlot targetSlot)
        {
            if (!HeroManager.Instance.IsOwned(heroId)) return false;

            // If hero is already in a different slot, clear that slot
            var existingSlot = FindHeroSlot(heroId);
            if (existingSlot.HasValue && existingSlot.Value != targetSlot)
                _partySlots[(int)existingSlot.Value] = null;

            // If target slot has someone else, remove them from party
            string displaced = _partySlots[(int)targetSlot];
            if (!string.IsNullOrEmpty(displaced) && displaced != heroId)
            {
                var displacedsave = HeroManager.Instance.GetSave(displaced);
                displacedsave.isInParty = false;
            }

            _partySlots[(int)targetSlot] = heroId;

            var save = HeroManager.Instance.GetSave(heroId);
            save.isInParty = true;
            save.partySlot = targetSlot;

            EventBus.Publish(new PartyChangedEvent { slot = targetSlot, heroId = heroId });
            PersistToSave();
            return true;
        }

        public void RemoveHero(PartySlot slot)
        {
            string heroId = _partySlots[(int)slot];
            if (string.IsNullOrEmpty(heroId)) return;

            var save = HeroManager.Instance.GetSave(heroId);
            save.isInParty = false;

            _partySlots[(int)slot] = null;
            EventBus.Publish(new PartyChangedEvent { slot = slot, heroId = null });
            PersistToSave();
        }

        // ─── Combat Unit Builder ──────────────────────────────────────────────────

        /// <summary>
        /// Builds CombatUnit array from current party for AutoBattleController.
        /// Applies front/back row bonuses to stats.
        /// </summary>
        public Combat.CombatUnit[] BuildCombatParty()
        {
            var units = new List<Combat.CombatUnit>();

            for (int i = 0; i < TotalSlots; i++)
            {
                var heroId = _partySlots[i];
                if (string.IsNullOrEmpty(heroId)) continue;

                var slot  = (PartySlot)i;
                var stats = HeroManager.Instance.GetEffectiveStats(heroId);
                ApplyFormationBonus(ref stats, slot);

                var save = HeroManager.Instance.GetSave(heroId);
                var data = HeroManager.Instance.GetData(heroId);

                units.Add(new Combat.CombatUnit
                {
                    Id            = heroId,
                    Stats         = stats,
                    CurrentHealth = stats.maxHealth,
                    IsFrontRow    = IsFrontRow(slot),
                    DamageType    = GetClassDamageType(data.heroClass)
                });
            }
            return units.ToArray();
        }

        // ─── Idle DPS Estimate ────────────────────────────────────────────────────

        /// <summary>Returns the party's estimated total DPS for stall-check logic.</summary>
        public float EstimateTotalDps()
        {
            float total = 0f;
            for (int i = 0; i < TotalSlots; i++)
            {
                var heroId = _partySlots[i];
                if (string.IsNullOrEmpty(heroId)) continue;

                var stats = HeroManager.Instance.GetEffectiveStats(heroId);
                ApplyFormationBonus(ref stats, (PartySlot)i);

                total += DamageCalculator.EstimateDps(
                    stats.attack,
                    stats.critChance,
                    stats.critMultiplier,
                    stats.speed,
                    0f, 0f); // ignore target stats for raw DPS
            }
            return total;
        }

        public float GetTotalPartyHealth()
        {
            float total = 0f;
            for (int i = 0; i < TotalSlots; i++)
            {
                var heroId = _partySlots[i];
                if (string.IsNullOrEmpty(heroId)) continue;
                total += HeroManager.Instance.GetEffectiveStats(heroId).maxHealth;
            }
            return total;
        }

        // ─── Private ──────────────────────────────────────────────────────────────

        private static void ApplyFormationBonus(ref BaseStats stats, PartySlot slot)
        {
            if (IsFrontRow(slot))
                stats.defense   *= 1f + FrontDefBonus;
            else
                stats.attack    *= 1f + BackAtkBonus;
        }

        private static bool IsFrontRow(PartySlot slot) =>
            slot == PartySlot.FrontLeft ||
            slot == PartySlot.FrontCenter ||
            slot == PartySlot.FrontRight;

        private static DamageType GetClassDamageType(HeroClass heroClass) => heroClass switch
        {
            HeroClass.Barbarian   => DamageType.Physical,
            HeroClass.Sorceress   => DamageType.Fire,
            HeroClass.Necromancer => DamageType.Poison,
            HeroClass.Paladin     => DamageType.Holy,
            HeroClass.Warlock     => DamageType.Dark,
            _                     => DamageType.Physical
        };

        private void LoadFromSave()
        {
            var heroes = SaveSystem.Instance?.CurrentSave?.heroes;
            if (heroes == null) return;
            foreach (var h in heroes)
            {
                if (h.isInParty)
                    _partySlots[(int)h.partySlot] = h.heroId;
            }
        }

        private void PersistToSave()
        {
            SaveSystem.Instance?.Save();
        }
    }
}
