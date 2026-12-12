#if UNITY_EDITOR
using System.Collections.Generic;

/// <summary>Artifact ability scenarios (ART-xx), using the real artifact assets.</summary>
public static partial class BattleScenarios
{
    // Equips a real artifact through the same action the player uses. True if it was accepted.
    private static bool Equip(BattleSandbox s, string artifactID, RuntimeCard unit, PlayerSide seat)
    {
        RuntimeCard artifact = s.GiveToHand(BattleSandbox.LoadCard<ArtifactData>(artifactID), seat);
        return s.Act(seat, BattleActionKind.EquipArtifact, artifact, unit).accepted;
    }

    [BattleScenario("ART-01", "치유의 호롱불: heals the wearer 1 at the end of your turn")]
    public static void LanternHealsAtTurnEnd(BattleSandbox s)
    {
        RuntimeCard unit = s.Summon(1, 5, Me);
        BattleSandbox.Expect(Equip(s, "AR_HEALING_LANTERN", unit, Me), "Equip was refused.");
        unit.TakeDamage(3);
        int before = unit.CurrentHealth;
        s.Game.EffectManager.TriggerTurnEnd(Me);
        BattleSandbox.ExpectEqual(before + 1, unit.CurrentHealth, "Health after turn end");
    }

    [BattleScenario("ART-02", "비늘 갑옷·전투 지침서: combat damage -1 / +2 Attack when attacking units")]
    public static void ScaleArmorAndCombatManual(BattleSandbox s)
    {
        s.BeginTurn(Foe, 10);
        RuntimeCard attacker = s.Summon(2, 10, Foe);
        RuntimeCard defender = s.Summon(3, 20, Me);
        BattleSandbox.Expect(Equip(s, "AR_COMBAT_MANUAL", attacker, Foe), "Combat Manual refused.");
        s.BeginTurn(Me, 10);
        BattleSandbox.Expect(Equip(s, "AR_SCALE_ARMOR", defender, Me), "Scale Armor refused.");
        s.BeginTurn(Foe, 10);

        int attack = attacker.GetAttack(); // base + manual's stat bonus
        BattleSandbox.Expect(s.Attack(attacker, defender), "Attack was refused.");
        // Defender takes attack + 2 (manual) - 1 (scale armor).
        BattleSandbox.ExpectEqual(attack + 2 - 1, defender.DamageTaken, "damage the armored defender took");
    }

    [BattleScenario("ART-03", "긴급 보호 벨트: survives the first lethal hit at 1 Health, then breaks")]
    public static void EmergencyBeltSavesOnce(BattleSandbox s)
    {
        RuntimeCard unit = s.Summon(1, 3, Me);
        BattleSandbox.Expect(Equip(s, "AR_EMERGENCY_BELT", unit, Me), "Equip was refused.");
        unit.TakeDamage(50);
        BattleSandbox.ExpectEqual(1, unit.CurrentHealth, "Health after the lethal hit");
        BattleSandbox.ExpectEqual(0, unit.EquippedArtifacts.Count, "artifacts left after the belt broke");
        unit.TakeDamage(50);
        BattleSandbox.ExpectEqual(0, unit.CurrentHealth, "Health after the second lethal hit");
    }

    [BattleScenario("ART-04", "황금 왕관: other friendly units +1 Attack while equipped")]
    public static void GoldenCrownAura(BattleSandbox s)
    {
        RuntimeCard wearer = s.Summon(1, 3, Me);
        RuntimeCard ally = s.Summon(1, 1, Me);
        RuntimeCard enemy = s.Summon(1, 1, Foe);
        BattleSandbox.Expect(Equip(s, "AR_GOLDEN_CROWN", wearer, Me), "Equip was refused.");
        BattleSandbox.ExpectEqual(2, ally.GetAttack(), "ally Attack");
        BattleSandbox.ExpectEqual(1, enemy.GetAttack(), "enemy Attack");
    }

    [BattleScenario("ART-05", "불타는 가지: 1 extra damage when the wearer damages an enemy unit")]
    public static void BurningBranchExtraDamage(BattleSandbox s)
    {
        s.EnableTriggers();
        s.BeginTurn(Foe, 10);
        RuntimeCard wearer = s.Summon(1, 10, Foe);
        RuntimeCard target = s.Summon(0, 20, Me);
        BattleSandbox.Expect(Equip(s, "AR_BURNING_BRANCH", wearer, Foe), "Equip was refused.");
        int attack = wearer.GetAttack();
        BattleSandbox.Expect(s.Attack(wearer, target), "Attack was refused.");
        BattleSandbox.ExpectEqual(attack + 1, target.DamageTaken, "damage dealt (attack + 1)");
    }

    [BattleScenario("ART-06", "네티의 발굴기록서: +1/+1 when another artifact is equipped to the wearer")]
    public static void NettyRecordReactsToEquip(BattleSandbox s)
    {
        s.EnableTriggers();
        RuntimeCard unit = s.Summon(1, 5, Me);
        BattleSandbox.Expect(Equip(s, "AR_NETTY_RECORD", unit, Me), "Record refused.");
        int attack = unit.GetAttack();
        BattleSandbox.Expect(Equip(s, "AR_OLD_ARROW", unit, Me), "Arrow refused.");
        var arrow = BattleSandbox.LoadCard<ArtifactData>("AR_OLD_ARROW");
        BattleSandbox.ExpectEqual(attack + arrow.AttackBonus + 1, unit.GetAttack(), "Attack after the 2nd artifact");
    }

    [BattleScenario("ART-07", "날씨는 맑음 카드: the first Freeze is ignored, then the card breaks")]
    public static void ClearWeatherBlocksFreezeOnce(BattleSandbox s)
    {
        RuntimeCard unit = s.Summon(1, 3, Me);
        BattleSandbox.Expect(Equip(s, "AR_CLEAR_WEATHER", unit, Me), "Equip was refused.");
        unit.ApplyFreeze();
        BattleSandbox.Expect(!unit.IsFrozen, "The first Freeze was not ignored.");
        unit.ApplyFreeze();
        BattleSandbox.Expect(unit.IsFrozen, "The second Freeze was ignored too.");
    }

    [BattleScenario("ART-08", "부서진 리코더: can only be equipped to an enemy unit")]
    public static void BrokenRecorderGoesOnEnemies(BattleSandbox s)
    {
        RuntimeCard ally = s.Summon(1, 5, Me);
        RuntimeCard enemy = s.Summon(1, 5, Foe);
        BattleSandbox.Expect(!Equip(s, "AR_BRECORDER", ally, Me), "Recorder went on a friendly unit.");
        BattleSandbox.Expect(Equip(s, "AR_BRECORDER", enemy, Me), "Recorder could not go on an enemy unit.");
        BattleSandbox.ExpectEqual(3, enemy.GetMaxHealth(), "enemy maximum Health");
    }

    [BattleScenario("ART-09", "30KG 케틀벨: the wearer cannot attack the turn it is equipped")]
    public static void KettlebellStopsAttackThisTurn(BattleSandbox s)
    {
        RuntimeCard unit = s.Summon(1, 5, Me);
        BattleSandbox.Expect(unit.CanAttack, "Unit was not ready before equipping.");
        BattleSandbox.Expect(Equip(s, "AR_30KG_KETTLEBELL", unit, Me), "Equip was refused.");
        BattleSandbox.Expect(!unit.CanAttack, "The wearer can still attack this turn.");
        unit.ResetForTurn();
        BattleSandbox.Expect(unit.CanAttack, "The wearer cannot attack next turn.");
    }
}
#endif
