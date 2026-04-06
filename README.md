# Idle Sanctuary

An idle mobile RPG set in the dark fantasy world of Sanctuary, inspired by Diablo 2's
classes, itemization, and lore — reimagined with idle mechanics for casual-first play.

## Platform
- iOS (Unity 2022 LTS)
- Android (Unity 2022 LTS)

## Classes
| Class | Idle Special |
|-------|-------------|
| Barbarian | War Cry auto-triggers, party-wide ATK buff |
| Sorceress | Elemental cycle rotates fire/ice/lightning automatically |
| Necromancer | Skeleton army fights autonomously; Corpse Explosion on death chains |
| Paladin | Auras always active passively (one offensive + one defensive) |
| Warlock | Soul Shards from kills auto-spent on burst damage |

## Core Loop
```
IDLE (offline) → gold + XP + loot accumulate for up to 12h
SESSION (5–10 min) → collect rewards → upgrade heroes → push to next stage
```

## Architecture

```
Assets/_Game/Scripts/
├── Core/         GameManager, SaveSystem, TimeManager, EventBus
├── Economy/      CurrencyManager, IdleCalculator, OfflineRewardSystem
├── Combat/       AutoBattleController, DamageCalculator, SkillSystem, StatusEffectManager
├── Heroes/       HeroData (SO), HeroManager, PartyManager
├── Items/        ItemGenerator, ItemDatabase (SO), RunewordSystem, Inventory
└── World/        ActManager, StageData (SO), BossEncounter
```

## Setup

1. Install Unity 2022 LTS
2. Clone this repository
3. Open the project in Unity Hub
4. Install required packages:
   - Firebase SDK (Auth + Firestore)
   - Unity IAP
   - Unity Ads
5. Open `Assets/_Game/Scenes/Boot.unity` and press Play

## Testing

Tests live in `Assets/Tests/EditMode/`. Run them via **Window → General → Test Runner** in Unity.

Categories:
- `IdleCalculatorTests` — idle math, gold rates, level costs
- `DamageCalculatorTests` — combat damage, resistances, DPS
- `StatusEffectManagerTests` — DoT, crowd control, stacking

## Monetization (Ethical / Non-P2W)
- Cosmetic hero skins
- Seasonal Battle Pass (cosmetics + QoL loot slots)
- Remove Ads (one-time)
- Idle income doubler (6h boost, convenience only)
- Never sold: power, damage, act skips, P2W
