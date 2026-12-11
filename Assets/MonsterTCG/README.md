# Monster TCG prototype

A self-contained card battle system: monsters, equipment and spells, played against an AI
opponent. It lives entirely in `Assets/MonsterTCG` and doesn't touch any TrickalTCG scripts,
scenes or assets. All cards, names and numbers are placeholders.

## Running it

1. Open **Tools > Monster TCG > Open Battle Scene** (or `Assets/MonsterTCG/Scenes/MonsterBattle.unity`).
2. Press Play, pick a Tamer, choose cards to replace, and play.

If the scene ever breaks, **Tools > Monster TCG > Rebuild Battle Scene** regenerates it. The scene
holds only a camera and one `MonsterBattleBootstrap` component, which builds the rest in code.
The bootstrap's inspector lets you fix the Tamers, the random seed, the turn timer, and toggle the
debug panel.

Controls:

- **Play a card:** drag it up onto the board. Monsters drop where you release them.
- **Choose a target:** targeted spells, Equipment and Arrival effects show an arrow.
- **Attack:** drag from your monster to an enemy, or click your monster and then its target.
- **Cancel:** right-click or press Esc.
- **Inspect:** hover a monster to see its card, its gear and keyword explanations.
- **Tamer skill:** click the round button next to your hero.
- **F2** opens the sandbox: add any card to either hand, summon, set mana, ready monsters and more.

The scene isn't in Build Settings. Add it there if you want it in a player build.

## Rules

| | |
|---|---|
| Heroes ("Tamers") | 30 Health, Armor absorbs damage first, one skill per turn (2 mana). |
| Mana | Starts at 1, +1 per turn, max 10, refills each turn. |
| Decks | 30 cards, max 2 copies (1 for Legendary). Empty deck = growing fatigue damage. |
| Hand | 3 cards going first, 4 + a *Spark* (gain 1 mana once) going second. Mulligan at the start. Max 10; extra draws burn. |
| Board | Up to 7 monsters per side. Monsters can't attack the turn they arrive. |
| Combat | Attacker and defender deal damage to each other at the same time. Heroes don't attack. |
| Card types | Monster, Spell, Equipment. |

### Equipment

Every monster has gear slots, **Weapon**, **Armor** and **Trinket**, with at most one piece per slot.
The card decides which slots a monster has (a Blood Bat only has a Trinket slot, for example).
Equipping a slot that's already used destroys the old piece.

- **Weapon**: adds Attack. Durability = number of attacks; loses 1 each time the wearer attacks.
- **Armor**: Durability is **Plating**. It soaks damage before the wearer's Health, and breaks at 0.
- **Trinket**: never wears out.

Gear can grant keywords, auras and triggered abilities. Silence turns off a monster's own text but
not its gear. Losing a Health bonus (gear broken, aura gone) never kills a monster by itself.

### Keywords

The game shows them under their Korean names (see Card data below). Reminder text is in `KeywordInfo` in `Core/CardDb.cs`.

| Keyword | Effect |
|---|---|
| Guard | Enemies must attack it first. |
| Haste | Can attack immediately. |
| Rush | Can attack monsters immediately. |
| Ward | Prevents the first damage it would take. |
| Frenzy | Two attacks per turn. |
| Venom | Destroys any monster it damages. |
| Drain | Damage it deals heals your hero. |
| Stealth | Can't be attacked or targeted by enemies until it attacks. |
| Elusive | Can't be targeted by spells, skills or Arrival effects. |
| Tough | Takes 1 less damage from every source. |
| First Strike | Hits first when attacking; no retaliation if the defender dies. |
| Flank | Ignores Guard. |
| Pierce | Excess attack damage hits the enemy hero. |

### Triggers (`When` in `Core/Enums.cs`)

- **Arrival**: played from hand.
- **Last Breath**: dies.
- **Combat:** Attacks / AfterAttack, Damaged / DealtDamage, Kills.
- **Turn:** Turn Start / Turn End.
- **Gear:** OnEquip, GearAttached, Breaks.
- **Hand:** Drawn.
- **Board-wide:** AllySummoned, AllyDies, EnemyDies, SpellCast, AllyEquipped, HeroDamaged.

Gear reacts to its wearer's self triggers ("whenever the wearer attacks...").

Also supported:

- **Status changes:** Freeze, Silence, return to hand, transform, set/swap stats.
- **Lasting effects:** auras (continuous stat or keyword bonuses), cost auras.
- **Cards:** "Pick one of three" choices, generated cards, shuffle into deck, discard.
- **Mana:** temporary mana and extra mana crystals.
- **Equipment:** equip from deck, repair or destroy gear.

## Code layout

```
Core/      Pure C# rules engine (no UnityEngine). Unit tested outside Unity.
  Game.cs, Game.Rules.cs   turn flow, actions, combat, damage, deaths, triggers, auras
  Entities.cs              Player, Hero, Card (runtime monster/gear/spell state)
  Definitions.cs           CardDef, Ability, Aura, TargetRule, TamerDef
  Effects.cs               S.* target selectors, E.* effects, Cond.* conditions
  CardDb.cs                card registry, deck rules, fluent card builder, keyword text
  Cards/SampleCards.cs     placeholder cards, Tamers and starter decks
  AI/SimpleAI.cs           rule-based opponent
Unity/     Battle screen built in code (uGUI + TextMeshPro, procedural sprites).
  BattleController*.cs     layout, input, event playback/animation, overlays
  Views.cs                 card, monster, hero, skill and mana visuals
  UiKit.cs                 palette, sprite generator, UI helpers, tweens
Editor/    Tools menu.
Tests/     EditMode tests for the rules (Window > General > Test Runner).
```

The UI never changes game state directly. It calls `Game` actions (`Play`, `Attack`, `UseSkill`,
`EndTurn`...), then animates the `GameEvent`s the game produced. A networked or different front
end can reuse `Core` as is.

## Card data (CSV)

Names, descriptions and numbers live in two CSV files, in Korean only (no English text):

- `Resources/MonsterTCG/MonsterTCG_Cards.csv`: every card, including tokens.
- `Resources/MonsterTCG/MonsterTCG_Tamers.csv`: Tamers and their skills.

When the battle scene starts, `CardData.LoadFromResources()` applies them over the definitions in
code (`Core/CardTable.cs`). Problems such as an unknown ID, a type that doesn't match the code, or a
bad number appear as warnings in the Console, and that value keeps its code default.

| Column | Meaning |
|---|---|
| Type | `Monster`, `Spell` or `Equipment`. Must match the code. |
| ID | Card id, matching the code. |
| Name, Description | Shown on the card. Write the description to match the effect in code. |
| Cost, Attack, Health | For Equipment, Attack/Health are the bonus given to the wearer. Spells leave them blank. |
| Durability | Equipment only. 0 = never wears out. |
| Tribe | Monsters: `Beast`, `Dragon`, `Elemental`, `Construct`, `Undead`, `Plant`, `Fae`, `Aquatic` or blank. |
| Rarity | `Common`, `Rare`, `Epic`, `Legendary` (Legendary = 1 copy per deck). |
| Slots | Monsters: their gear slots (`Weapon Armor Trinket`, space separated). Equipment: its one slot. |
| Keywords | Enum names, space separated: `Guard Haste Rush Ward Frenzy Venom Drain Stealth Elusive Tough FirstStrike Flank Pierce`. |
| Collectible | `true`/`false`. Tokens are `false`. |

The files are UTF-8 with a byte order mark, so Excel opens the Korean correctly. Effects aren't in
the CSV: what a card *does* is still code.

Card text highlights these keyword names, and hovering shows their meaning. Keywords that TrickalTCG
also has use its Korean terms:

| Keyword | Term | | Keyword | Term |
|---|---|---|---|---|
| Guard | 도발 | | Haste | 신속 |
| Rush | 속공 | | Ward | 결계 |
| Flank | 우회 | | Frenzy | 연격 |
| Stealth | 은신 | | Drain | 흡혈 |
| Tough | 참기 | | Elusive | 회피 |
| Venom | 감전 | | Pierce | 관통 |
| First Strike | 선빵 | | Pick | 탐색 |
| Arrival | 등장: | | Turn Start / End | 턴 시작: / 턴 종료: |
| Last Breath | 퇴장: | | Freeze / Silence | 빙결 / 침묵 |

The right-hand column has no TrickalTCG equivalent. The terms are defined in `KeywordInfo`
(`Core/CardDb.cs`). If you rename one there, rename it in the CSV descriptions too.

The default TMP font (ONE Mobile POP) has a fixed set of 2,350 common Hangul syllables. Rare
syllables outside that set won't display; use more common wording or add a fallback font such as
Noto Sans KR.

## Adding cards

1. Add the card in code (`Core/Cards/SampleCards.cs`, or a new file whose `Register` is called from
   `CardDb.EnsureLoaded`). The name and text you give it there are only defaults:

```csharp
Cards.Monster("M_EXAMPLE", "Example Drake", 4, 3, 4, Tribe.Dragon)
    .Kw(Keyword.Guard)
    .Arrival(E.Damage(2, S.Target), TargetRule.EnemyMonster)
    .Add();

Cards.Gear("G_EXAMPLE", "Example Spear", 2, EquipSlot.Weapon, attack: 2, health: 0, durability: 3)
    .On(When.Kills, E.Draw(1))
    .Add();

Cards.Spell("S_EXAMPLE", "Example Bolt", 2)
    .Cast(E.Seq(E.Damage(3, S.Target), E.Draw(1)), TargetRule.AnyCharacter)
    .Hint(AiHint.Harmful)
    .Add();
```

2. Add a row with the same ID to `MonsterTCG_Cards.csv`, e.g.
   `Monster,M_EXAMPLE,예시 드레이크,"수호. 등장: 적 몬스터 하나에게 피해를 2 줍니다.",4,3,4,,Dragon,Common,Weapon Armor Trinket,Guard,true`

Anything the building blocks don't cover can be a lambda: `.On(When.TurnEnd, c => { /* use c.Game, c.Host, c.Controller */ })`.
Aura `Applies` functions must only look at owner/tribe/identity, not at Attack/Health/keywords.

Tamers and starter deck lists are in `SampleTamers` in the same file.

## Art

Cards use the crayon frame in `Resources/MonsterTCG/CardFrame/`: `CardFrame.png` (name bar, art
window, text box, type tag) and the stat circles `StatMana`, `StatAttack`, `StatHealth` and
`StatDurability`. Replace those files to restyle every card. Layout positions are in `CardView.Build`
(`Unity/Views.cs`), in the frame's 200x300 design space.

There's no card art yet; the art window shows the card's initials. To add art, put a sprite or texture at
`Assets/MonsterTCG/Resources/MonsterTCG/Art/<CardId>.png` (or set `.Art("key")` on the card); Tamer
portraits use the Tamer id. Colours are all in `Palette` in `Unity/UiKit.cs`.

## Status

- The rules engine is covered by `Tests/Editor/CoreRulesTests.cs` (33 tests, including 150 full
  AI-vs-AI games and a check that both CSVs apply without warnings).
- Card text, card names and tooltips are Korean. Menus, buttons and the battle log are still English.
- The UI code was compiled against Unity 2022.3 reference assemblies. It has not been run in the
  Unity editor yet, so expect some layout tuning on first play.
