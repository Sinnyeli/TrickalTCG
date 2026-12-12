// Preserve the existing serialized enum values; append new events only.
public enum CardTriggerType
{
    EnterBattlefield = 0,
    LeaveBattlefield = 1,
    StatsGained = 2,
    UnitSummoned = 3,
    UnitDied = 4,
    UnitKilled = 5,
    DamageDealt = 6,
    DamageTaken = 7,
    AttackStarted = 8,
    SpellCast = 9,

    // Actor = attacker, Subject = defending unit (null when the hero was attacked). After combat.
    AttackEnded = 10,

    // Actor = attacker. After a unit's attack on the enemy hero dealt its damage.
    HeroAttacked = 11,

    // Actor = artifact, Subject = the unit it is being equipped to (before it is added).
    ArtifactEquipped = 12,
}
