using System.Collections.Generic;
using UnityEngine;
using IdleSanctuary.Data;

namespace IdleSanctuary.Combat
{
    /// <summary>
    /// Manages active status effects on a single combat unit (hero or monster).
    /// Tick-based: call Tick(deltaTime) each combat step.
    /// </summary>
    public class StatusEffectManager
    {
        private readonly List<ActiveEffect> _effects = new List<ActiveEffect>();

        private struct ActiveEffect
        {
            public StatusEffectType type;
            public float            remainingSeconds;
            public float            tickDamage;        // for DoT effects
            public float            magnitude;         // for stat modifiers
        }

        // ─── Apply ────────────────────────────────────────────────────────────────

        public void Apply(StatusEffectType type, float duration, float tickDamage = 0f, float magnitude = 1f)
        {
            // Refresh duration if already active (no stacking, only refresh)
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].type == type)
                {
                    var existing = _effects[i];
                    existing.remainingSeconds = Mathf.Max(existing.remainingSeconds, duration);
                    existing.tickDamage       = Mathf.Max(existing.tickDamage, tickDamage);
                    _effects[i] = existing;
                    return;
                }
            }

            _effects.Add(new ActiveEffect
            {
                type             = type,
                remainingSeconds = duration,
                tickDamage       = tickDamage,
                magnitude        = magnitude
            });
        }

        public bool Has(StatusEffectType type)
        {
            foreach (var e in _effects)
                if (e.type == type) return true;
            return false;
        }

        public void Remove(StatusEffectType type)
        {
            _effects.RemoveAll(e => e.type == type);
        }

        public void Clear()
        {
            _effects.Clear();
        }

        // ─── Tick ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Advances all effects by deltaTime. Returns total DoT damage dealt this tick.
        /// </summary>
        public float Tick(float deltaTime)
        {
            float totalDoT = 0f;

            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.remainingSeconds -= deltaTime;

                if (effect.remainingSeconds <= 0f)
                {
                    _effects.RemoveAt(i);
                    continue;
                }

                // DoT effects deal damage per tick
                if (IsDoT(effect.type))
                    totalDoT += effect.tickDamage * deltaTime;

                _effects[i] = effect;
            }

            return totalDoT;
        }

        // ─── Stat Modifiers ───────────────────────────────────────────────────────

        /// <summary>Attack speed multiplier from status effects (Freeze = 0, Stun = 0).</summary>
        public float GetAttackSpeedMultiplier()
        {
            if (Has(StatusEffectType.Stun) || Has(StatusEffectType.Freeze))
                return 0f;
            return 1f;
        }

        /// <summary>Incoming damage multiplier from status effects (Amplified = 1.5).</summary>
        public float GetIncomingDamageMultiplier()
        {
            float mult = 1f;
            if (Has(StatusEffectType.Amplified))  mult *= 1.5f;
            if (Has(StatusEffectType.Convicted))  mult *= 1.25f;
            if (Has(StatusEffectType.Blessed))    mult *= 0.75f;
            return mult;
        }

        /// <summary>Defense multiplier (Curse = 0.5× defense).</summary>
        public float GetDefenseMultiplier()
        {
            return Has(StatusEffectType.Curse) ? 0.5f : 1f;
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private static bool IsDoT(StatusEffectType type) =>
            type == StatusEffectType.Burn || type == StatusEffectType.Poison;

        public IReadOnlyList<(StatusEffectType type, float remaining)> GetActiveEffects()
        {
            var result = new List<(StatusEffectType, float)>();
            foreach (var e in _effects)
                result.Add((e.type, e.remainingSeconds));
            return result;
        }
    }
}
