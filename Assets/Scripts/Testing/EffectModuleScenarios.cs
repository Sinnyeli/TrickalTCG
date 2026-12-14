#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Scenarios for the effect modules (MOD-xx) and for real monster cards assembled from them (CARD-xx).
/// See Design/MonsterEffects/README.md for the module catalog and the per-card breakdown.
/// </summary>
public static partial class BattleScenarios
{
    private const PlayerSide Me = PlayerSide.Player;
    private const PlayerSide Foe = PlayerSide.Opponent;

    private static void Set(object target, string field, object value) =>
        BattleSandbox.SetField(target, field, value);

    private static BuffEffect Buff(
        BattleSandbox s,
        EffectTargetType targetType,
        int attack,
        int health
    )
    {
        var buff = s.Effect<BuffEffect>(targetType);
        Set(buff, "attackAmount", attack);
        Set(buff, "healthAmount", health);
        return buff;
    }

    private static void ExpectStats(RuntimeCard unit, int attack, int health, string who)
    {
        BattleSandbox.ExpectEqual(attack, unit.GetAttack(), who + " Attack");
        BattleSandbox.ExpectEqual(health, unit.CurrentHealth, who + " Health");
    }

    // =========================================
    // MODULES
    // =========================================

    [BattleScenario("MOD-01", "Aura: buffs matching units on its side, skips itself, debuffs the enemy side")]
    public static void AuraModule(BattleSandbox s)
    {
        var allyAura = s.Effect<AuraEffect>();
        Set(allyAura, "targetFilter", EffectTargetFilter.CardRace);
        Set(allyAura, "cardRace", CardRace.Beastfolk);
        Set(allyAura, "excludeSource", true);
        Set(allyAura, "attackAmount", 1);
        Set(allyAura, "healthAmount", 0);

        var enemyAura = s.Effect<AuraEffect>();
        Set(enemyAura, "side", AuraEffect.Side.Enemy);
        Set(enemyAura, "attackAmount", -1);
        Set(enemyAura, "healthAmount", -1);

        MonsterData sourceData = s.MonsterData(2, 2, CardRace.Beastfolk);
        Set(sourceData, "passive", allyAura);
        Set(sourceData, "additionalPassives", new List<CardEffect> { enemyAura });

        RuntimeCard source = s.Summon(sourceData, Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);
        RuntimeCard sprite = s.Summon(s.MonsterData(1, 1, CardRace.Sprite), Me);
        RuntimeCard enemy = s.Summon(3, 3, Foe);
        s.RefreshPassives();

        ExpectStats(source, 2, 2, "aura source (excluded)");
        ExpectStats(beast, 2, 1, "allied Beastfolk");
        ExpectStats(sprite, 1, 1, "allied Sprite");
        ExpectStats(enemy, 2, 2, "enemy unit");

        s.RefreshPassives();
        ExpectStats(beast, 2, 1, "allied Beastfolk after a second refresh (no stacking)");
    }

    [BattleScenario("MOD-02", "Counter: EveryN fires on every Nth resolve, OnceAtN fires only once")]
    public static void CounterModule(BattleSandbox s)
    {
        RuntimeCard source = s.Summon(1, 1, Me);

        ScenarioProbeEffect everyProbe = s.Probe();
        var every = s.Effect<CounterEffect>();
        Set(every, "threshold", 3);
        Set(every, "mode", CounterEffect.Mode.EveryN);
        Set(every, "effects", new List<CardEffect> { everyProbe });

        ScenarioProbeEffect onceProbe = s.Probe();
        var once = s.Effect<CounterEffect>();
        Set(once, "threshold", 3);
        Set(once, "mode", CounterEffect.Mode.OnceAtN);
        Set(once, "effects", new List<CardEffect> { onceProbe });

        for (int i = 0; i < 7; i++)
        {
            every.Resolve(source, new List<RuntimeCard>());
            once.Resolve(source, new List<RuntimeCard>());
        }

        BattleSandbox.ExpectEqual(2, everyProbe.TimesResolved, "EveryN(3) fires after 7 counts");
        BattleSandbox.ExpectEqual(1, onceProbe.TimesResolved, "OnceAtN(3) fires after 7 counts");
    }

    [BattleScenario("MOD-03", "Dynamic Damage: amount comes from the target's Attack or the source's damage taken")]
    public static void DynamicDamageModule(BattleSandbox s)
    {
        RuntimeCard source = s.Summon(1, 5, Me);
        RuntimeCard strong = s.Summon(3, 5, Foe);
        RuntimeCard harmless = s.Summon(0, 2, Foe);

        var byTargetAttack = s.Effect<DynamicDamageEffect>(EffectTargetType.AllEnemyUnits);
        Set(byTargetAttack, "amountSource", DynamicDamageEffect.AmountSource.TargetAttack);
        s.Game.EffectManager.ResolveCardEffect(source, byTargetAttack);

        ExpectStats(strong, 3, 2, "3/5 hit by its own Attack");
        ExpectStats(harmless, 0, 2, "0-Attack unit (0 damage)");

        source.TakeDamage(1);
        var byDamageTaken = s.Effect<DynamicDamageEffect>(EffectTargetType.AllEnemyUnits);
        Set(byDamageTaken, "amountSource", DynamicDamageEffect.AmountSource.SourceDamageTaken);
        s.Game.EffectManager.ResolveCardEffect(source, byDamageTaken);

        ExpectStats(strong, 3, 1, "3/5 hit by the source's damage taken (1)");
        ExpectStats(harmless, 0, 1, "0/2 hit by the source's damage taken (1)");
    }

    [BattleScenario("MOD-04", "Target Branch: matching targets get one effect, the rest another")]
    public static void TargetBranchModule(BattleSandbox s)
    {
        MonsterData specialData = s.MonsterData(1, 1);
        var branch = s.Effect<TargetBranchEffect>(EffectTargetType.AllFriendlyUnits);
        Set(branch, "excludeSource", true);
        Set(branch, "branchFilter", EffectTargetFilter.SpecificCard);
        Set(branch, "branchCard", specialData);
        Set(branch, "ifMatch", new List<CardEffect> { Buff(s, EffectTargetType.None, 2, 2) });
        Set(branch, "otherwise", new List<CardEffect> { Buff(s, EffectTargetType.None, 1, 1) });

        RuntimeCard source = s.Summon(1, 1, Me);
        RuntimeCard special = s.Summon(specialData, Me);
        RuntimeCard other = s.Summon(1, 1, Me);
        s.Game.EffectManager.ResolveCardEffect(source, branch);

        ExpectStats(source, 1, 1, "source (excluded)");
        ExpectStats(special, 3, 3, "matching target");
        ExpectStats(other, 2, 2, "other target");
    }

    [BattleScenario("MOD-05", "Source State condition: Conditional only runs when every check passes")]
    public static void SourceStateConditionModule(BattleSandbox s)
    {
        var condition = s.Asset<SourceStateCondition>();
        Set(
            condition,
            "checks",
            new List<SourceStateCondition.Check>
            {
                SourceStateCondition.Check.DidNotAttackThisTurn,
                SourceStateCondition.Check.IsOwnersTurn,
            }
        );
        var conditional = s.Effect<ConditionalEffect>();
        Set(conditional, "condition", condition);
        Set(conditional, "effects", new List<CardEffect> { Buff(s, EffectTargetType.Self, 1, 1) });

        RuntimeCard unit = s.Summon(1, 1, Me);
        s.Game.EffectManager.ResolveCardEffect(unit, conditional);
        ExpectStats(unit, 2, 2, "unit on its own turn");

        s.BeginTurn(Foe, 10);
        s.Game.EffectManager.ResolveCardEffect(unit, conditional);
        ExpectStats(unit, 2, 2, "unit on the opponent's turn (no buff)");
    }

    [BattleScenario("MOD-06", "\"Other\" option: an effect can exclude its own source from group targets")]
    public static void ExcludeSourceOption(BattleSandbox s)
    {
        BuffEffect buff = Buff(s, EffectTargetType.AllFriendlyUnits, 1, 1);
        Set(buff, "excludeSource", true);

        RuntimeCard source = s.Summon(1, 1, Me);
        RuntimeCard ally = s.Summon(1, 1, Me);
        s.Game.EffectManager.ResolveCardEffect(source, buff);

        ExpectStats(source, 1, 1, "source");
        ExpectStats(ally, 2, 2, "ally");
        BattleSandbox.Expect(!buff.CanTarget(source, source), "Source can still be targeted.");
    }

    [BattleScenario("MOD-07", "Triggered (StatsGained): reacts only to matching allies gaining stats")]
    public static void StatsGainedTrigger(BattleSandbox s)
    {
        s.EnableTriggers();

        var otherFriendly = s.Asset<EventCardTriggerCondition>();
        Set(otherFriendly, "relation", EventCardTriggerCondition.Relation.OtherFriendly);
        var beastfolk = s.Asset<RaceTriggerCondition>();
        Set(beastfolk, "requiredRace", CardRace.Beastfolk);

        var trigger = s.Effect<TriggeredEffect>(EffectTargetType.Self);
        Set(trigger, "triggerType", CardTriggerType.StatsGained);
        Set(trigger, "conditions", new List<TriggerCondition> { otherFriendly, beastfolk });
        Set(trigger, "effects", new List<CardEffect> { Buff(s, EffectTargetType.Self, 1, 0) });

        MonsterData watcherData = s.MonsterData(1, 3, CardRace.Beastfolk);
        Set(watcherData, "passive", trigger);
        RuntimeCard watcher = s.Summon(watcherData, Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);
        RuntimeCard sprite = s.Summon(1, 1, Me);
        RuntimeCard enemyBeast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Foe);

        beast.AddModifier(new RuntimeModifier(1, 1, true, beast));
        BattleSandbox.ExpectEqual(2, watcher.GetAttack(), "watcher Attack after an allied Beastfolk buff");

        sprite.AddModifier(new RuntimeModifier(1, 1, true, sprite));
        enemyBeast.AddModifier(new RuntimeModifier(1, 1, true, enemyBeast));
        BattleSandbox.ExpectEqual(2, watcher.GetAttack(), "watcher Attack after non-matching buffs");
    }

    // =========================================
    // REAL CARDS (assembled from modules)
    // =========================================

    [BattleScenario("CARD-00", "Every monster asset and its effects reference only loadable assets and scripts")]
    public static void MonsterEffectReferencesAreIntact(BattleSandbox s)
    {
        var problems = new List<string>();
        var visited = new HashSet<Object>();

        foreach (string guid in AssetDatabase.FindAssets("t:MonsterData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<MonsterData>(path);
            if (data != null)
                CheckReferences(data, data.CardID, visited, problems);
        }

        BattleSandbox.Expect(
            problems.Count == 0,
            "Broken effect references:\n" + string.Join("\n", problems)
        );
    }

    private static void CheckReferences(
        Object asset,
        string owner,
        HashSet<Object> visited,
        List<string> problems
    )
    {
        if (!visited.Add(asset))
            return;

        var serialized = new SerializedObject(asset);
        SerializedProperty property = serialized.GetIterator();
        while (property.Next(true))
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
                continue;

            Object value = property.objectReferenceValue;
            if (value == null)
            {
                if (property.objectReferenceInstanceIDValue != 0)
                    problems.Add($"{owner}: {asset.name}.{property.propertyPath} points at a missing asset or script");
                continue;
            }

            if (value is CardEffect || value is TriggerCondition || value is CardEffectCondition)
                CheckReferences(value, owner, visited, problems);
        }
    }

    [BattleScenario("CARD-01", "마고: other allied Beastfolk get +1 Attack")]
    public static void MargoAura(BattleSandbox s)
    {
        MonsterData margoData = BattleSandbox.LoadMonster("A_MARGO");
        RuntimeCard margo = s.Summon(margoData, Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);
        RuntimeCard sprite = s.Summon(s.MonsterData(1, 1, CardRace.Sprite), Me);
        s.RefreshPassives();

        BattleSandbox.ExpectEqual(margoData.attack, margo.GetAttack(), "Margo's own Attack");
        BattleSandbox.ExpectEqual(2, beast.GetAttack(), "allied Beastfolk Attack");
        BattleSandbox.ExpectEqual(1, sprite.GetAttack(), "allied Sprite Attack");
    }

    [BattleScenario("CARD-02", "우로스: enemy monsters get -1/-1, allied Beastfolk get +1/+1")]
    public static void OurosAuras(BattleSandbox s)
    {
        s.Summon(BattleSandbox.LoadMonster("A_OUROS"), Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);
        RuntimeCard enemy = s.Summon(2, 2, Foe);
        s.RefreshPassives();

        ExpectStats(beast, 2, 2, "allied Beastfolk");
        ExpectStats(enemy, 1, 1, "enemy monster");
    }

    [BattleScenario("CARD-03", "디아나: gains +1 Attack when another allied Beastfolk gains stats")]
    public static void DianaReactsToBeastfolkBuffs(BattleSandbox s)
    {
        s.EnableTriggers();
        MonsterData dianaData = BattleSandbox.LoadMonster("A_DIANA");
        RuntimeCard diana = s.Summon(dianaData, Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);

        beast.AddModifier(new RuntimeModifier(1, 1, true, beast));
        BattleSandbox.ExpectEqual(dianaData.attack + 1, diana.GetAttack(), "Diana's Attack");
    }

    [BattleScenario("CARD-04", "코미: +1/+1 at the end of your turn only if it did not attack")]
    public static void KomiTurnEnd(BattleSandbox s)
    {
        MonsterData komiData = BattleSandbox.LoadMonster("A_KOMI");
        RuntimeCard komi = s.Summon(komiData, Me);

        s.Game.EffectManager.TriggerTurnEnd(Me);
        ExpectStats(komi, komiData.attack + 1, komiData.health + 1, "Komi after an idle turn");

        s.BeginTurn(Foe, 10);
        s.Game.EffectManager.TriggerTurnEnd(Me);
        ExpectStats(komi, komiData.attack + 1, komiData.health + 1, "Komi on the opponent's turn");
    }

    [BattleScenario("CARD-05", "아멜리아: with Elena on your field, Elena gets +2/+2 and Taunt")]
    public static void AmeliaBuffsElena(BattleSandbox s)
    {
        MonsterData elenaData = BattleSandbox.LoadMonster("A_ELENA");
        RuntimeCard amelia = s.Summon(BattleSandbox.LoadMonster("A_AMELIA"), Me);

        s.Game.EffectManager.ResolveBattlecry(amelia); // no Elena: nothing happens

        RuntimeCard elena = s.Summon(elenaData, Me);
        s.Game.EffectManager.ResolveBattlecry(amelia);

        ExpectStats(elena, elenaData.attack + 2, elenaData.health + 2, "Elena");
        BattleSandbox.Expect(elena.HasKeyword(CardKeyword.Taunt), "Elena did not gain Taunt.");
    }

    [BattleScenario("CARD-06", "수인 광전사: +1 Attack while damaged")]
    public static void BerserkerWhileDamaged(BattleSandbox s)
    {
        MonsterData data = BattleSandbox.LoadMonster("M_BEASTFOLK_BERSERKER");
        BattleSandbox.Expect(data.health > 1, "Berserker needs more than 1 Health for this test.");
        RuntimeCard berserker = s.Summon(data, Me);

        BattleSandbox.ExpectEqual(data.attack, berserker.GetAttack(), "Attack while undamaged");
        berserker.TakeDamage(1);
        BattleSandbox.ExpectEqual(data.attack + 1, berserker.GetAttack(), "Attack while damaged");
    }

    [BattleScenario("CARD-07", "아일라: on leaving, deals damage equal to the damage she took")]
    public static void AylaDeathrattle(BattleSandbox s)
    {
        RuntimeCard ayla = s.Summon(BattleSandbox.LoadMonster("A_AYLA"), Me);
        RuntimeCard enemy = s.Summon(1, 5, Foe);

        // Give her room to survive 2 damage, then remove her so the deathrattle runs as in a real death.
        ayla.AddModifier(new RuntimeModifier(0, 4, true, ayla));
        ayla.TakeDamage(2);
        BattleSandbox.ExpectEqual(2, ayla.DamageTaken, "damage Ayla took");
        s.Game.GetBattlefield(Me).RemoveCard(ayla);

        BattleSandbox.ExpectEqual(3, enemy.CurrentHealth, "enemy Health after Ayla's 2 damage");
    }

    [BattleScenario("CARD-08", "이드: '안녕, 나타' is created at the 3rd turn end, once per Ed")]
    public static void EdCreatesFarewellOnce(BattleSandbox s)
    {
        s.Summon(BattleSandbox.LoadMonster("A_ED"), Me);

        for (int i = 0; i < 2; i++)
            s.Game.EffectManager.TriggerTurnEnd(Me);
        BattleSandbox.ExpectEqual(0, s.HandCount(Me, "S_FAREWELL_NATA"), "farewells after 2 turn ends");

        for (int i = 0; i < 4; i++)
            s.Game.EffectManager.TriggerTurnEnd(Me);
        BattleSandbox.ExpectEqual(1, s.HandCount(Me, "S_FAREWELL_NATA"), "farewells after 6 turn ends");
    }

    [BattleScenario("CARD-09", "하이디·블랑셰: other-unit targeting and damage equal to the target's Attack")]
    public static void HeidiAndBlanche(BattleSandbox s)
    {
        RuntimeCard heidi = s.Summon(BattleSandbox.LoadMonster("A_HEIDI"), Me);
        RuntimeCard ally = s.Summon(1, 1, Me);
        CardEffect heidiBattlecry = ((MonsterData)heidi.Data).Battlecry;

        BattleSandbox.Expect(!heidiBattlecry.CanTarget(heidi, heidi), "Heidi can target herself.");
        heidiBattlecry.Resolve(heidi, new List<RuntimeCard> { ally });
        ExpectStats(ally, 3, 1, "ally after Heidi");

        RuntimeCard blanche = s.Summon(BattleSandbox.LoadMonster("A_BLANCHE"), Me);
        RuntimeCard enemy = s.Summon(3, 5, Foe);
        ((MonsterData)blanche.Data).Battlecry.Resolve(blanche, new List<RuntimeCard> { enemy });
        ExpectStats(enemy, 3, 2, "enemy after Blanche");
    }

    [BattleScenario("CARD-10", "루포: another allied Beastfolk gets +1/+1, or +2/+2 if it is Tig")]
    public static void LupoBranchesOnTig(BattleSandbox s)
    {
        RuntimeCard lupo = s.Summon(BattleSandbox.LoadMonster("A_LUPO"), Me);
        MonsterData tigData = BattleSandbox.LoadMonster("A_TIG");
        RuntimeCard tig = s.Summon(tigData, Me);
        RuntimeCard beast = s.Summon(s.MonsterData(1, 1, CardRace.Beastfolk), Me);
        CardEffect battlecry = ((MonsterData)lupo.Data).Battlecry;

        BattleSandbox.Expect(!battlecry.CanTarget(lupo, lupo), "Lupo can target himself.");
        battlecry.Resolve(lupo, new List<RuntimeCard> { tig });
        battlecry.Resolve(lupo, new List<RuntimeCard> { beast });

        ExpectStats(tig, tigData.attack + 2, tigData.health + 2, "Tig");
        ExpectStats(beast, 2, 2, "other Beastfolk");
    }
    [BattleScenario("RULE-07", "2회 공격: a DoubleAttack unit attacks twice per turn, then is exhausted")]
    public static void DoubleAttackTwicePerTurn(BattleSandbox s)
    {
        // Refused attacks are tested from the opponent's seat (the player's seat shows an on-screen notice).
        s.BeginTurn(Foe, 10);
        RuntimeCard twice = s.Summon(1, 10, Foe, CardKeyword.DoubleAttack);
        RuntimeCard once = s.Summon(1, 10, Foe);
        RuntimeCard a = s.Summon(0, 10, Me);
        RuntimeCard b = s.Summon(0, 10, Me);

        BattleSandbox.Expect(s.Attack(twice, a), "First attack was refused.");
        BattleSandbox.Expect(s.Attack(twice, b), "Second attack was refused.");
        BattleSandbox.Expect(!s.Attack(twice, a), "A third attack was allowed.");

        BattleSandbox.Expect(s.Attack(once, a), "Normal unit's attack was refused.");
        BattleSandbox.Expect(!s.Attack(once, b), "A normal unit attacked twice.");

        twice.ResetForTurn();
        BattleSandbox.Expect(s.Attack(twice, a), "DoubleAttack did not reset on the next turn.");
    }

    [BattleScenario("CARD-11", "티그: attacks twice per turn and gains +1/+1 on each attack")]
    public static void TigAttacksTwice(BattleSandbox s)
    {
        s.BeginTurn(Foe, 10);
        MonsterData tigData = BattleSandbox.LoadMonster("A_TIG");
        RuntimeCard tig = s.Summon(tigData, Foe);
        RuntimeCard a = s.Summon(0, 30, Me);
        RuntimeCard b = s.Summon(0, 30, Me);

        BattleSandbox.Expect(tig.HasKeyword(CardKeyword.DoubleAttack), "Tig has no 2회 공격.");
        BattleSandbox.Expect(s.Attack(tig, a), "Tig's first attack was refused.");
        BattleSandbox.Expect(s.Attack(tig, b), "Tig's second attack was refused.");
        BattleSandbox.Expect(!s.Attack(tig, a), "Tig attacked a third time.");
        BattleSandbox.ExpectEqual(tigData.attack + 2, tig.GetAttack(), "Tig's Attack after two attacks");
    }

    [BattleScenario("CARD-12", "가비아·니콜: 1 damage to every enemy unit (on taking damage / on attack)")]
    public static void GaviaAndNicoleHitAllEnemies(BattleSandbox s)
    {
        RuntimeCard gavia = s.Summon(BattleSandbox.LoadMonster("A_GAVIA"), Me);
        RuntimeCard nicole = s.Summon(BattleSandbox.LoadMonster("A_NICOLE"), Me);
        RuntimeCard e1 = s.Summon(0, 5, Foe);
        RuntimeCard e2 = s.Summon(0, 5, Foe);
        gavia.AddModifier(new RuntimeModifier(0, 5, true, gavia));

        gavia.TakeDamage(1);
        s.Game.EffectManager.ResolveOnDamageTaken(gavia);
        BattleSandbox.ExpectEqual(4, e1.CurrentHealth, "enemy 1 after Gavia");
        BattleSandbox.ExpectEqual(4, e2.CurrentHealth, "enemy 2 after Gavia");

        s.Game.EffectManager.ResolveOnAttack(nicole);
        BattleSandbox.ExpectEqual(3, e1.CurrentHealth, "enemy 1 after Nicole");
        BattleSandbox.ExpectEqual(3, e2.CurrentHealth, "enemy 2 after Nicole");
    }

    [BattleScenario("CARD-13", "유미미·스카프곤: battlecry damage matches the card text")]
    public static void YumimiAndScarfgonMatchText(BattleSandbox s)
    {
        // Hero damage needs the battle UI (PlayerView), so this checks the configured effect.
        var yumimi = (DamageEffect)BattleSandbox.LoadMonster("A_YUMIMI").Battlecry;
        BattleSandbox.ExpectEqual(EffectTargetType.EnemyHero, yumimi.TargetType, "Yumimi target");
        BattleSandbox.ExpectEqual(2, (int)BattleSandbox.GetField(yumimi, "amount"), "Yumimi damage");

        var scarfgon = (DamageEffect)BattleSandbox.LoadMonster("M_SCARFGON").Battlecry;
        BattleSandbox.ExpectEqual(EffectTargetType.AnyTarget, scarfgon.TargetType, "Scarfgon target");
        BattleSandbox.ExpectEqual(1, (int)BattleSandbox.GetField(scarfgon, "amount"), "Scarfgon damage");
    }
    [BattleScenario("RULE-08", "Skipped turn: the turn passes straight back, and only once")]
    public static void SkippedTurnPassesBack(BattleSandbox s)
    {
        s.Turns.SkipNextTurn(Foe);
        BattleSandbox.Expect(s.EndTurn(Me), "Ending the turn was refused.");
        BattleSandbox.ExpectEqual(Me, s.Turns.CurrentSide, "side after the opponent's turn was skipped");
        BattleSandbox.ExpectEqual(2, s.Turns.TurnNumber, "turn number after a full (skipped) round");

        BattleSandbox.Expect(s.EndTurn(Me), "Ending the extra turn was refused.");
        BattleSandbox.ExpectEqual(Foe, s.Turns.CurrentSide, "side once the skip was used up");
    }

    [BattleScenario("CARD-14", "슈로: +2/+2 per kill; the 3rd kill turns it into Ouros and the bonuses stay")]
    public static void ShuroKeepsKillBonuses(BattleSandbox s)
    {
        s.EnableTriggers();
        MonsterData shuroData = BattleSandbox.LoadMonster("A_SHURO");
        MonsterData ourosData = BattleSandbox.LoadMonster("A_OUROS");
        RuntimeCard shuro = s.Summon(shuroData, Me);

        for (int i = 0; i < 2; i++)
            RuntimeCard.PublishTrigger(CardTriggerType.UnitKilled, shuro, s.Summon(1, 1, Foe));
        BattleSandbox.ExpectEqual(shuroData.attack + 4, shuro.GetAttack(), "Shuro's Attack after 2 kills");
        BattleSandbox.ExpectEqual(shuroData.health + 4, shuro.GetMaxHealth(), "Shuro's Health after 2 kills");

        RuntimeCard.PublishTrigger(CardTriggerType.UnitKilled, shuro, s.Summon(1, 1, Foe));
        BattleSandbox.ExpectEqual("A_OUROS", shuro.Data.CardID, "card after the 3rd kill");

        // Ouros is Beastfolk, so its own "allied Beastfolk +1/+1" aura also counts.
        s.RefreshPassives();
        int aura = ourosData.HasRace(CardRace.Beastfolk) ? 1 : 0;
        BattleSandbox.ExpectEqual(ourosData.attack + 6 + aura, shuro.GetAttack(), "Ouros Attack (3 kills kept)");
        BattleSandbox.ExpectEqual(ourosData.health + 6 + aura, shuro.GetMaxHealth(), "Ouros Health (3 kills kept)");
    }

    [BattleScenario("CARD-15", "모모: summons exactly one Momo (summoned units do not run their own 등장)")]
    public static void MomoSummonsOnlyOne(BattleSandbox s)
    {
        s.BeginTurn(Foe, 10);
        MonsterData momoData = BattleSandbox.LoadMonster("A_MOMO");
        RuntimeCard momo = s.GiveToHand(momoData, Foe);

        BattleSandbox.Expect(s.Play(momo), "Momo could not be played.");
        BattleSandbox.ExpectEqual(2, s.Game.GetBattlefield(Foe).Minions.Count, "units on the field");
        foreach (RuntimeCard unit in s.Game.GetBattlefield(Foe).Minions)
            BattleSandbox.ExpectEqual("A_MOMO", unit.Data.CardID, "summoned unit");
    }

    [BattleScenario("CARD-16", "리코타·나이아: bread at turn end; Naia can return any unit")]
    public static void RicotaAndNaia(BattleSandbox s)
    {
        s.Summon(BattleSandbox.LoadMonster("A_RICOTA"), Me);
        s.Game.EffectManager.TriggerTurnEnd(Me);
        BattleSandbox.ExpectEqual(1, s.HandCount(Me, "S_BREAD"), "breads after one turn end");

        RuntimeCard naia = s.Summon(BattleSandbox.LoadMonster("A_NAIA"), Me);
        CardEffect bounce = ((MonsterData)naia.Data).Battlecry;
        BattleSandbox.Expect(bounce.CanTarget(naia, s.Summon(1, 1, Foe)), "Naia cannot target an enemy unit.");
        BattleSandbox.Expect(bounce.CanTarget(naia, s.Summon(1, 1, Me)), "Naia cannot target a friendly unit.");
    }

    [BattleScenario("CARD-17", "레비: graduating creates 레비의 졸업식 (no spell discount), which skips the opponent's next turn")]
    public static void LeviGraduationSkipsTurn(BattleSandbox s)
    {
        s.EnableTriggers();
        RuntimeCard levi = s.Summon(BattleSandbox.LoadMonster("A_LEVI"), Me);
        RuntimeCard spell = s.Card(s.CardData<SpellData>("Test spell"), Me);
        for (int i = 0; i < 5; i++)
            RuntimeCard.PublishTrigger(CardTriggerType.SpellCast, spell, spell);

        BattleSandbox.ExpectEqual("A_LEVI_2", levi.Data.CardID, "Levi after 5 spells");
        BattleSandbox.ExpectEqual(1, s.HandCount(Me, "S_LEVI_GRADUATION"), "레비의 졸업식 in hand");
        BattleSandbox.ExpectEqual(0, s.Game.GetPermanentSpellDiscount(Me), "spell discount (no longer a reward)");

        var ceremonyData = BattleSandbox.LoadCard<SpellData>("S_LEVI_GRADUATION");
        BattleSandbox.ExpectEqual(5, ceremonyData.manaCost, "레비의 졸업식 cost");
        RuntimeCard ceremony = null;
        foreach (RuntimeCard card in s.Game.GetHandManager(Me).Hand)
            if (card.Data.CardID == "S_LEVI_GRADUATION")
                ceremony = card;

        BattleSandbox.Expect(s.Play(ceremony), "레비의 졸업식 could not be cast.");
        BattleSandbox.Expect(s.EndTurn(Me), "Ending the turn was refused.");
        BattleSandbox.ExpectEqual(Me, s.Turns.CurrentSide, "side after casting 레비의 졸업식");
    }
    [BattleScenario("MOD-08", "Summoned units skip their own 등장; played units run it")]
    public static void SummonedUnitsSkipBattlecry(BattleSandbox s)
    {
        ScenarioProbeEffect probe = s.Probe();
        MonsterData data = s.MonsterData(1, 1);
        Set(data, "battlecry", probe);

        RuntimeCard summoned = s.Card(data, Me);
        summoned.ChangeZone(CardZone.Hand);
        BattleSandbox.Expect(s.Game.GetBattlefield(Me).SummonCard(summoned), "SummonCard failed.");
        BattleSandbox.ExpectEqual(0, probe.TimesResolved, "등장 runs after SummonCard");
        BattleSandbox.Expect(!summoned.SuppressSummonBattlecry, "Summon flag was left on.");

        RuntimeCard played = s.Card(data, Me);
        played.ChangeZone(CardZone.Hand);
        BattleSandbox.Expect(s.Game.GetBattlefield(Me).PlayCard(played), "PlayCard failed.");
        BattleSandbox.ExpectEqual(1, probe.TimesResolved, "등장 runs after PlayCard");
    }
    [BattleScenario("CARD-18", "비비: allies deal combat damage equal to their maximum Health, even when damaged")]
    public static void ViviUsesMaximumHealth(BattleSandbox s)
    {
        RuntimeCard vivi = s.Summon(BattleSandbox.LoadMonster("A_VIVI"), Me);
        RuntimeCard wall = s.Summon(1, 6, Me);
        wall.TakeDamage(4);
        BattleSandbox.ExpectEqual(6, wall.GetCombatDamage(), "damaged 1/6 wall's combat damage");
        BattleSandbox.ExpectEqual(vivi.GetMaxHealth(), vivi.GetCombatDamage(), "비비's own combat damage");
    }

    [BattleScenario("CARD-19", "빵: gives +2/+1")]
    public static void BreadGivesTwoOne(BattleSandbox s)
    {
        var bread = BattleSandbox.LoadCard<SpellData>("S_BREAD");
        RuntimeCard unit = s.Summon(1, 1, Me);
        foreach (CardEffect effect in bread.SpellEffects)
            effect.Resolve(s.Card(bread, Me), new List<RuntimeCard> { unit });
        ExpectStats(unit, 3, 2, "unit after 빵");
    }
}
#endif
