namespace IdleSanctuary.Data
{
    public enum HeroClass
    {
        Barbarian,
        Sorceress,
        Necromancer,
        Paladin,
        Warlock
    }

    public enum ItemType
    {
        Weapon,
        Armor,
        Helm,
        Belt,
        Gloves,
        Boots,
        Amulet,
        Ring,
        Rune,
        Gem
    }

    public enum ItemRarity
    {
        Normal,
        Magic,
        Rare,
        Set,
        Unique,
        Runeword
    }

    public enum GemType
    {
        Ruby,
        Sapphire,
        Emerald,
        Topaz,
        Amethyst,
        Diamond,
        Skull
    }

    public enum GemQuality
    {
        Chipped,
        Flawed,
        Normal,
        Flawless,
        Perfect
    }

    public enum StatusEffectType
    {
        Burn,
        Freeze,
        Poison,
        Stun,
        Curse,
        Blessed,
        Convicted,  // Paladin Conviction aura
        Amplified   // Necromancer Amplify Damage
    }

    public enum DamageType
    {
        Physical,
        Fire,
        Cold,
        Lightning,
        Poison,
        Magic,
        Holy,
        Dark
    }

    public enum SkillBranch
    {
        BranchA,
        BranchB,
        BranchC
    }

    public enum Difficulty
    {
        Normal,
        Nightmare,
        Hell
    }

    public enum BossModifier
    {
        None,
        ExtraStrong,
        ExtraFast,
        Cursed,
        LightningEnchanted,
        FireEnchanted,
        SpectralHit,
        ManaBurn,
        StoneSkin,
        MagicResistant
    }

    public enum CurrencyType
    {
        Gold,
        Essence,
        RuneFragments,
        Gems,
        StarShards,
        PrestigePoints
    }

    public enum AffixType
    {
        AttackSpeed,
        CriticalChance,
        CriticalDamage,
        GoldFind,
        MagicFind,
        SkillBonus,
        AllResist,
        FireResist,
        ColdResist,
        LightningResist,
        LifeSteal,
        IdleGoldRate,
        FlatAttack,
        FlatDefense,
        FlatHealth,
        PercentAttack,
        PercentDefense,
        PercentHealth,
        SocketCount,
        ClassSkillBonus
    }

    public enum PartySlot
    {
        FrontLeft,
        FrontCenter,
        FrontRight,
        BackLeft,
        BackRight
    }

    public enum PrestigeMode
    {
        Normal,
        Nightmare,
        Hell,
        Ascended
    }
}
