using System;

/// <summary>
/// Passive rules an artifact gives the unit wearing it. Amounts from several artifacts add up.
/// For on/off rules use amount 1. Append new values only (serialized by value).
/// </summary>
public enum ArtifactRule
{
    None = 0,

    // The wearer loses 속공 (Rush).
    RemovesRush = 1,

    // While the wearer attacks a unit / the enemy hero, its Attack is higher by the amount.
    AttackBonusVsUnits = 2,
    AttackBonusVsHero = 3,

    // While the wearer attacks, half of its maximum Health is added to its Attack.
    AttackBonusHalfHealth = 4,

    // The wearer may attack any enemy unit even when the enemy has 도발 (Taunt).
    IgnoreTaunt = 5,

    // Damage the wearer deals while attacking ignores the defender's 참기 (Endure).
    IgnoreEndureWhenAttacking = 6,

    // Combat damage the wearer takes is reduced by the amount.
    CombatDamageReduction = 7,

    // The first damage the wearer takes each turn is reduced by the amount.
    FirstDamageEachTurnReduction = 8,

    // The first lethal damage leaves the wearer at 1 Health; then the artifact breaks.
    SurviveLethalOnce = 9,

    // The first Freeze or Silence on the wearer is ignored; then the artifact breaks.
    NegateFreezeOrSilenceOnce = 10,

    // Damage from the wearer's effects (not combat) is higher by the amount.
    EffectDamageBonus = 11,
    EffectDamageBonusVsEnemies = 12,
    HeroEffectDamageBonus = 13,

    // When the wearer gains stats, it gains this much more Attack (does not chain).
    StatGainBonusAttack = 14,

    // When the wearer gains stats, the higher of the gained stats grows by the amount.
    StatGainBonusHigherStat = 15,

    // This artifact is equipped to an enemy unit instead of a friendly one.
    EquipsEnemyUnits = 16,
}

[Serializable]
public struct ArtifactRuleEntry
{
    public ArtifactRule rule;
    public int amount;
}
