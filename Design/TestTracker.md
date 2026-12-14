# Test Tracker

Every known bug and core rule has an ID. Each ID has one or more **battle scenarios**
that run automatically as EditMode tests, so a fix can't quietly break again.

## Running the tests

1. In Unity, open **Window › General › Test Runner** and pick the **EditMode** tab.
2. Expand `Trickal.Battle.EditModeTests › BattleScenarioTests › Run`. Each scenario is listed as
   `<ID> <Method>`, for example `BUG-02 ShockTradeKillsBothUnits`.
3. Click **Run All**, or right-click one test to run it alone. A failure message says what was
   expected and what happened instead.

The **Regression**, **Rules**, **Modules**, **Cards**, **Artifacts** and **Decks** categories in the Test Runner's category filter show one group at a time.

## How it fits together

| File | Role |
| --- | --- |
| `Assets/Scripts/Testing/BattleSandbox.cs` | Builds a headless battle: the real managers, wired up with no scene, prefabs or UI. It also has helpers to create cards, summon units, attack and play cards. |
| `Assets/Scripts/Testing/BattleScenarios.cs` | The scenarios. Each one is a `[BattleScenario("ID", "summary")]` method. |
| `Assets/Scripts/Testing/ScenarioProbeEffect.cs` | A test effect that counts how often it fires (for deathrattles, on-draw effects and so on). |
| `Assets/Tests/Battle/Editor/BattleScenarioTests.cs` | Finds every scenario and runs it as its own test. |
| `Assets/Tests/Multiplayer/Editor/BattleActionTests.cs` | Older multiplayer action and deck validation tests. |

Everything under `Assets/Scripts/Testing` is wrapped in `#if UNITY_EDITOR`, so none of it ships in builds.

## Adding a scenario

1. Add the issue below with the next free ID (`BUG-xx` for a bug, `RULE-xx` for a game rule you want to protect).
2. In `BattleScenarios.cs`, add a method:

   ```csharp
   [BattleScenario("BUG-09", "Frozen units cannot attack")]
   public static void FrozenUnitsCannotAttack(BattleSandbox s)
   {
       RuntimeCard unit = s.Summon(2, 2, PlayerSide.Opponent);
       unit.ApplyFreeze();
       s.BeginTurn(PlayerSide.Opponent, 10);
       BattleSandbox.Expect(!s.Attack(unit, s.Summon(1, 1, PlayerSide.Player)), "A frozen unit attacked.");
   }
   ```

3. Run it in the Test Runner. It should fail before the fix and pass after.

Tip: test refused attacks from the **Opponent** seat. When the Player seat is refused, the game shows an
on-screen notice, which needs the battle UI.

## Bugs

| ID | Issue | Fix | Scenarios | Status |
| --- | --- | --- | --- | --- |
| BUG-01 | `GameManager.EndPlayerTurn` called itself forever (stack overflow) | `GameManager.cs`: forwards to `TurnManager.EndPlayerTurn` | `EndPlayerTurnPassesTheTurn` | Fixed |
| BUG-02 | A unit destroyed by Shock or `Kill()` came back to life when another unit died first in the same trade | `RuntimeCard.Kill` records lethal damage | `ShockTradeKillsBothUnits`, `KilledUnitIsNotRevivedByRecalculation` | Fixed |
| BUG-03 | Units paid mana after their Battlecry, so mana restored by a Battlecry was lost | `HandManager.PayAndPlayUnit` pays first and refunds if the play fails | `UnitPaysManaBeforeBattlecry`, `FailedUnitPlayKeepsMana` | Fixed |
| BUG-04 | `InitializeCombatStats` had an `else` attached to the wrong `if` (Rush/Stealth) | `RuntimeCard.InitializeCombatStats` rewritten | `SummonedUnitAttackReadiness` | Fixed |
| BUG-05 | Artifacts on a dead unit stayed in the Field zone | `BattlefieldManager.RemoveCard` unequips them after their deathrattles fire | `ArtifactsGoToGraveyardWithTheirUnit` | Fixed |
| BUG-06 | The two commanders were set up in a different order | `GameManager.SetUpCommander` used for both sides | `CommandersAreSetUpConsistently` | Fixed |
| BUG-07 | On-draw effects must fire even for cards burnt from a full hand | Already worked; now documented and tested | `BurntCardStillFiresOnDraw` | Protected |
| BUG-08 | Jubee's unlimited copies relied on the card name | `DeckRules.GetCopyLimit` checks card ID `A_JUBEE` | `JubeeLimitUsesCardID` | Fixed |
| BUG-09 | Pressing Play crashed Unity: `GameAudio.Awake` started music, which called `Get()` before the instance was registered and created another `GameAudio`, forever | `GameAudio.Awake` registers the instance first; empty clips return before `Get()` | Manual: press Play in any scene (play-mode only, so no EditMode scenario) | Fixed |

## Core rules

| ID | Rule | Scenarios |
| --- | --- | --- |
| RULE-01 | Taunt must be attacked before other units | `TauntBlocksOtherTargets` |
| RULE-02 | First Strike kills the defender before it can hit back | `FirstStrikeAvoidsRetaliation` |
| RULE-03 | Endure reduces each instance of damage by 1 | `EndureReducesDamage` |
| RULE-04 | A unit attacks once per turn | `UnitAttacksOncePerTurn` |
| RULE-05 | A played commander that is bounced goes to the normal hand | `PlayedCommanderReturnsToNormalHand` |
| RULE-06 | A played commander that dies stays dead | `PlayedCommanderDiesNormally` |
| RULE-07 | 2회 공격 (DoubleAttack): two attacks per turn, reset next turn | `DoubleAttackTwicePerTurn` |
| RULE-08 | A skipped turn passes straight back to the other side, once | `SkippedTurnPassesBack` |

## Effect modules

Generic effect building blocks (see `Design/MonsterEffects/README.md`). Scenarios are in
`Assets/Scripts/Testing/EffectModuleScenarios.cs`.

| ID | Module | Scenarios |
| --- | --- | --- |
| MOD-01 | `AuraEffect`: side, filter, "other", no stacking | `AuraModule` |
| MOD-02 | `CounterEffect`: EveryN and OnceAtN | `CounterModule` |
| MOD-03 | `DynamicDamageEffect`: target Attack, source damage taken | `DynamicDamageModule` |
| MOD-04 | `TargetBranchEffect`: per-target branch | `TargetBranchModule` |
| MOD-05 | `SourceStateCondition` inside `ConditionalEffect` | `SourceStateConditionModule` |
| MOD-06 | "Other" (`excludeSource`) on group targets and target selection | `ExcludeSourceOption` |
| MOD-07 | `TriggeredEffect` on StatsGained with event-card conditions | `StatsGainedTrigger` |
| MOD-08 | Summoned units skip their own 등장 (`BattlefieldManager.SummonCard`) | `SummonedUnitsSkipBattlecry` |

## Monster cards

Real card assets loaded from the project (by card ID).

| ID | Card | Scenarios |
| --- | --- | --- |
| CARD-00 | Every monster asset and its effects reference only loadable assets and scripts | `MonsterEffectReferencesAreIntact` |
| CARD-01 | 마고 `A_MARGO` | `MargoAura` |
| CARD-02 | 우로스 `A_OUROS` | `OurosAuras` |
| CARD-03 | 디아나 `A_DIANA` | `DianaReactsToBeastfolkBuffs` |
| CARD-04 | 코미 `A_KOMI` | `KomiTurnEnd` |
| CARD-05 | 아멜리아 `A_AMELIA` | `AmeliaBuffsElena` |
| CARD-06 | 수인 광전사 `M_BEASTFOLK_BERSERKER` | `BerserkerWhileDamaged` |
| CARD-07 | 아일라 `A_AYLA` | `AylaDeathrattle` |
| CARD-08 | 이드 `A_ED` | `EdCreatesFarewellOnce` |
| CARD-09 | 하이디 `A_HEIDI`, 블랑셰 `A_BLANCHE` | `HeidiAndBlanche` |
| CARD-10 | 루포 `A_LUPO` | `LupoBranchesOnTig` |
| CARD-11 | 티그 `A_TIG` | `TigAttacksTwice` |
| CARD-12 | 가비아 `A_GAVIA`, 니콜 `A_NICOLE` | `GaviaAndNicoleHitAllEnemies` |
| CARD-13 | 유미미 `A_YUMIMI`, 스카프곤 `M_SCARFGON` | `YumimiAndScarfgonMatchText` |
| CARD-14 | 슈로 `A_SHURO` | `ShuroKeepsKillBonuses` |
| CARD-15 | 모모 `A_MOMO` | `MomoSummonsOnlyOne` |
| CARD-16 | 리코타 `A_RICOTA`, 나이아 `A_NAIA` | `RicotaAndNaia` |
| CARD-17 | 레비 `A_LEVI`, 레비의 졸업식 `S_LEVI_GRADUATION` | `LeviGraduationSkipsTurn` |

## Artifacts

Real artifact assets, equipped through the same action the player uses. Scenarios are in
`Assets/Scripts/Testing/ArtifactScenarios.cs`.

| ID | Artifact | Scenarios |
| --- | --- | --- |
| ART-01 | 치유의 호롱불 (turn end heal) | `LanternHealsAtTurnEnd` |
| ART-02 | 비늘 갑옷, 전투 지침서 (combat rules) | `ScaleArmorAndCombatManual` |
| ART-03 | 긴급 보호 벨트 (survive lethal once) | `EmergencyBeltSavesOnce` |
| ART-04 | 황금 왕관 (aura) | `GoldenCrownAura` |
| ART-05 | 불타는 가지 (extra damage trigger) | `BurningBranchExtraDamage` |
| ART-06 | 네티의 발굴기록서 (artifact equipped trigger) | `NettyRecordReactsToEquip` |
| ART-07 | 날씨는 맑음 카드 (negate freeze once) | `ClearWeatherBlocksFreezeOnce` |
| ART-08 | 부서진 리코더 (equip on enemies) | `BrokenRecorderGoesOnEnemies` |
| ART-09 | 30KG 케틀벨 (no attack the turn it is equipped) | `KettlebellStopsAttackThisTurn` |

## Decks

| ID | Check | Scenarios |
| --- | --- | --- |
| DECK-01 | The sample decks in `Assets/Decks/Samples` are legal | `SampleDecksAreLegal` |

## Open questions

- `Assets/TrickalTCG-CardData-Localized-Import.csv` and `...Import(1).csv` hold different card data
  (Butter's name, Momo's cost and text, Frostnova Fridge stats). Decide which is current and delete the other.
- AI opponents start with 1 card while remote opponents draw the full starting hand (`GameManager.StartGame`).
  Confirm that's intended.
