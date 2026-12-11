using System.Linq;
using static MonsterTCG.Core.Keyword;

namespace MonsterTCG.Core
{
    // Placeholder cards that exercise every mechanic in the engine. Names, numbers and text are
    // meant to be replaced: delete what you don't want and add your own the same way.
    //
    // Pattern:
    //   Cards.Monster(id, name, cost, attack, health, tribe)
    //       .Text("Rules text shown on the card")
    //       .Kw(Guard, Ward)                                  // keywords
    //       .Arrival(E.Damage(1, S.Target), TargetRule.AnyCharacter)
    //       .On(When.TurnEnd, E.Buff(1, 1, S.Self))
    //       .Add();
    public static class SampleCards
    {
        // Aura helpers.
        private static bool OtherFriendly(Card host, Card m) => m != host && m.Owner == host.Owner;

        public static void Register()
        {
            Tokens();
            Monsters();
            Equipment();
            Spells();
        }

        private static void Tokens()
        {
            Cards.Spell("TOKEN_SPARK", "Spark", 0).Token()
                .Text("Gain 1 Mana this turn.")
                .Cast(E.GainMana(1)).Add();
            Cards.Monster("TOKEN_PUP", "Pup", 1, 1, 1, Tribe.Beast).Token().Add();
            Cards.Monster("TOKEN_SKELETON", "Skeleton", 1, 1, 1, Tribe.Undead).Token().Add();
            Cards.Monster("TOKEN_OOZELING", "Oozeling", 1, 1, 1, Tribe.Aquatic).Token().Add();
            Cards.Gear("TOKEN_SCRAP_BLADE", "Scrap Blade", 1, EquipSlot.Weapon, 1, 0, 2).Token().Add();
        }

        private static void Monsters()
        {
            // ---------------- 1 mana
            Cards.Monster("M_MOSS_PUP", "Moss Pup", 1, 1, 2, Tribe.Beast).Add();

            Cards.Monster("M_CINDER_IMP", "Cinder Imp", 1, 1, 1, Tribe.Elemental)
                .Text("Arrival: Deal 1 damage.")
                .Arrival(E.Damage(1, S.Target), TargetRule.AnyCharacter)
                .Hint(AiHint.Harmful).Add();

            Cards.Monster("M_SPARK_WISP", "Spark Wisp", 1, 1, 1, Tribe.Fae)
                .Text("Haste").Kw(Haste).Add();

            Cards.Monster("M_BONE_RATTLER", "Bone Rattler", 1, 1, 1, Tribe.Undead)
                .Text("Last Breath: Summon a 1/1 Skeleton.")
                .LastBreath(E.Summon("TOKEN_SKELETON")).Add();

            Cards.Monster("M_CLOCKWORK_BEETLE", "Clockwork Beetle", 1, 1, 1, Tribe.Construct)
                .Text("Ward").Kw(Ward).Add();

            Cards.Monster("M_TINKER_GREMLIN", "Tinker Gremlin", 1, 1, 2, Tribe.Construct)
                .Text("Arrival: Give a friendly monster's gear +1 Durability.")
                .Arrival(E.Repair(1, S.Target), TargetRule.FriendlyMonster.Where(e => ((Card)e).EquippedGear.Any(g => g.Def.Durability > 0)))
                .Add();

            // ---------------- 2 mana
            Cards.Monster("M_THORNBACK_BOAR", "Thornback Boar", 2, 2, 3, Tribe.Beast).Add();

            Cards.Monster("M_VENOMFANG", "Venomfang Spider", 2, 1, 2, Tribe.Beast)
                .Text("Venom").Kw(Venom).Add();

            Cards.Monster("M_BLOOD_BAT", "Blood Bat", 2, 2, 1, Tribe.Beast)
                .Text("Rush. Drain").Kw(Rush, Drain).Slots(EquipSlot.Trinket).Add();

            Cards.Monster("M_FROST_SPRITE", "Frost Sprite", 2, 2, 2, Tribe.Elemental)
                .Text("Arrival: Freeze an enemy monster.")
                .Arrival(E.Freeze(S.Target), TargetRule.EnemyMonster).Add();

            Cards.Monster("M_SPROUTLING", "Sproutling", 2, 1, 3, Tribe.Plant)
                .Text("Turn End: If this didn't attack this turn, gain +1/+1.")
                .On(When.TurnEnd, E.Buff(1, 1, S.Self), Cond.HostDidNotAttack).Add();

            Cards.Monster("M_ARMORY_SQUIRE", "Armory Squire", 2, 2, 2)
                .Text("Arrival: Draw an Equipment card.")
                .Arrival(E.DrawWhere(c => c.IsEquipment)).Add();

            Cards.Monster("M_CARRION_GHOUL", "Carrion Ghoul", 2, 2, 2, Tribe.Undead)
                .Text("Whenever another friendly monster dies, gain +1 Attack.")
                .On(When.AllyDies, E.Buff(1, 0, S.Self)).Add();

            Cards.Monster("M_SHELLBACK", "Shellback Turtle", 2, 1, 4, Tribe.Aquatic)
                .Text("Guard").Kw(Guard).Slots(EquipSlot.Armor, EquipSlot.Trinket).Add();

            // ---------------- 3 mana
            Cards.Monster("M_PACK_ALPHA", "Pack Alpha", 3, 3, 3, Tribe.Beast)
                .Text("Your other Beasts have +1 Attack.")
                .Aura((h, m) => OtherFriendly(h, m) && m.Tribe == Tribe.Beast, 1, 0).Add();

            Cards.Monster("M_STONEHIDE_GOLEM", "Stonehide Golem", 3, 2, 5, Tribe.Construct)
                .Text("Guard. Tough").Kw(Guard, Tough).Add();

            Cards.Monster("M_TWINBLADE_MANTIS", "Twinblade Mantis", 3, 2, 3, Tribe.Beast)
                .Text("Frenzy").Kw(Frenzy).Slots(EquipSlot.Weapon, EquipSlot.Trinket).Add();

            Cards.Monster("M_SHADOW_LYNX", "Shadow Lynx", 3, 3, 2, Tribe.Beast)
                .Text("Stealth").Kw(Stealth).Add();

            Cards.Monster("M_LUMEN_MOTH", "Lumen Moth", 3, 2, 3, Tribe.Fae)
                .Text("Arrival: Give a friendly monster Ward.")
                .Arrival(E.Give(Ward, S.Target), TargetRule.FriendlyMonster).Add();

            Cards.Monster("M_FORGE_HOUND", "Forge Hound", 3, 3, 2, Tribe.Construct)
                .Text("Whenever this gets Equipment, gain +1/+1.")
                .On(When.GearAttached, E.Buff(1, 1, S.Self)).Add();

            Cards.Monster("M_SPLITTING_OOZE", "Splitting Ooze", 3, 3, 2, Tribe.Aquatic)
                .Text("Last Breath: Summon two 1/1 Oozelings.")
                .LastBreath(E.Summon("TOKEN_OOZELING", 2)).Add();

            Cards.Monster("M_DRILL_INSTRUCTOR", "Drill Instructor", 3, 2, 3)
                .Text("Arrival: Give a friendly monster +1/+1.")
                .Arrival(E.Buff(1, 1, S.Target), TargetRule.FriendlyMonster).Add();

            Cards.Monster("M_MIRE_SERPENT", "Mire Serpent", 3, 3, 3, Tribe.Aquatic)
                .Text("Elusive").Kw(Elusive).Add();

            Cards.Monster("M_BLAST_BEETLE", "Blast Beetle", 3, 2, 2, Tribe.Construct)
                .Text("Last Breath: Deal 1 damage to all monsters.")
                .LastBreath(E.Damage(1, S.AllMonsters)).Add();

            Cards.Monster("M_ECHO_KIT", "Echo Kit", 3, 2, 2, Tribe.Fae)
                .Text("Arrival: Summon a copy of this.")
                .Arrival(E.SummonCopy(S.Self)).Add();

            // ---------------- 4 mana
            Cards.Monster("M_STAMPEDE_RHINO", "Stampede Rhino", 4, 4, 3, Tribe.Beast)
                .Text("Rush. Pierce").Kw(Rush, Pierce).Add();

            Cards.Monster("M_BONE_KNIGHT", "Bone Knight", 4, 4, 3, Tribe.Undead)
                .Text("Last Breath: Add a random Equipment card to your hand.")
                .LastBreath(E.AddRandomToHand(d => d.IsEquipment)).Add();

            Cards.Monster("M_SQUALL_ELEMENTAL", "Squall Elemental", 4, 3, 4, Tribe.Elemental)
                .Text("Turn Start: Deal 1 damage to a random enemy.")
                .On(When.TurnStart, E.Damage(1, S.RandomEnemy)).Add();

            Cards.Monster("M_BRAMBLE_GUARDIAN", "Bramble Guardian", 4, 2, 5, Tribe.Plant)
                .Text("Guard. Whenever this takes damage from a monster, deal 1 damage to it.")
                .Kw(Guard)
                .On(When.Damaged, E.Damage(1, S.Other), Cond.OtherIsMonster).Add();

            Cards.Monster("M_QUARTERMASTER", "Quartermaster", 4, 3, 4)
                .Text("Your Equipment cards cost 1 less.")
                .CostAura((src, card) => card.IsEquipment, -1).Add();

            Cards.Monster("M_IRONCLAD_BOAR", "Ironclad Boar", 4, 3, 4, Tribe.Beast)
                .Text("Arrival: If you control another Beast, gain +1/+1 and Guard.")
                .Arrival(E.Buff(1, 1, S.Self, false, Guard), null, Cond.ControlsTribe(Tribe.Beast)).Add();

            // ---------------- 5+ mana
            Cards.Monster("M_EMBER_DRAKE", "Ember Drake", 5, 4, 4, Tribe.Dragon)
                .Text("Arrival: Deal 2 damage to all enemy monsters.")
                .Arrival(E.Damage(2, S.EnemyMonsters)).Add();

            Cards.Monster("M_SIEGE_GOLEM", "Siege Golem", 5, 4, 6, Tribe.Construct)
                .Text("Guard").Kw(Guard).Add();

            Cards.Monster("M_ELDER_TREANT", "Elder Treant", 5, 4, 6, Tribe.Plant)
                .Text("Turn End: Restore 2 Health to all friendly monsters.")
                .On(When.TurnEnd, E.Heal(2, S.FriendlyMonsters)).Add();

            Cards.Monster("M_WEAPONMASTER", "Weaponmaster", 5, 3, 5)
                .Text("Arrival: Equip a random Weapon from your deck to this.")
                .Arrival(E.EquipFromDeck(d => d.Slot == EquipSlot.Weapon, S.Self)).Add();

            Cards.Monster("M_PACK_MATRIARCH", "Pack Matriarch", 5, 4, 5, Tribe.Beast)
                .Rarity(Rarity.Epic)
                .Text("Whenever you summon another Beast, give it +1/+1 and Rush.")
                .On(When.AllySummoned, E.Buff(1, 1, S.Subject, false, Rush), Cond.SubjectIsTribe(Tribe.Beast)).Add();

            Cards.Monster("M_HOARD_TITAN", "Hoard Titan", 6, 5, 5, Tribe.Dragon)
                .Rarity(Rarity.Legendary)
                .Text("Arrival: Equip a random Equipment from your deck to each other friendly monster.")
                .Arrival(E.EquipFromDeck(_ => true, S.OtherFriendlyMonsters)).Add();

            Cards.Monster("M_GALE_ROC", "Gale Roc", 6, 5, 4, Tribe.Beast)
                .Text("Haste. Flank").Kw(Haste, Flank).Add();

            Cards.Monster("M_ELDER_WYRM", "Elder Wyrm", 7, 6, 7, Tribe.Dragon)
                .Rarity(Rarity.Legendary)
                .Text("First Strike. Whenever this attacks, gain +2 Attack.")
                .Kw(FirstStrike)
                .On(When.Attacks, E.Buff(2, 0, S.Self)).Add();

            Cards.Monster("M_BONE_MONARCH", "Bone Monarch", 8, 5, 5, Tribe.Undead)
                .Rarity(Rarity.Legendary)
                .Text("Last Breath: Summon every other friendly Undead that died this game.")
                .LastBreath(c =>
                {
                    var fallen = c.Controller.Graveyard
                        .Where(g => g.IsMonster && g.Tribe == Tribe.Undead && g != c.Host)
                        .Select(g => g.Def)
                        .ToList();
                    foreach (CardDef d in fallen)
                        c.Game.Summon(d, c.Controller);
                }).Add();

            Cards.Monster("M_ABYSS_LEVIATHAN", "Abyss Leviathan", 8, 8, 8, Tribe.Aquatic)
                .Rarity(Rarity.Epic)
                .Text("Guard. Arrival: Destroy all enemy Equipment.")
                .Kw(Guard)
                .Arrival(E.DestroyGear(S.EnemyMonsters)).Add();
        }

        private static void Equipment()
        {
            // ---------------- Weapons (Durability = attacks before it breaks)
            Cards.Gear("G_RUSTY_SWORD", "Rusty Shortsword", 1, EquipSlot.Weapon, 2, 0, 2).Add();

            Cards.Gear("G_EMBER_BRAND", "Ember Brand", 3, EquipSlot.Weapon, 2, 0, 2)
                .Text("Whenever the wearer attacks, deal 1 damage to its target first.")
                .On(When.Attacks, E.Damage(1, S.Other)).Add();

            Cards.Gear("G_FROSTBITE_AXE", "Frostbite Axe", 3, EquipSlot.Weapon, 2, 0, 3)
                .Text("Whenever the wearer damages a monster, Freeze it.")
                .On(When.DealtDamage, E.Freeze(S.Subject.Monsters())).Add();

            Cards.Gear("G_LEECH_FANG", "Leech Fang", 2, EquipSlot.Weapon, 1, 0, 3)
                .Text("Drain").Kw(Drain).Add();

            Cards.Gear("G_TWIN_DAGGERS", "Twin Daggers", 4, EquipSlot.Weapon, 1, 0, 4)
                .Text("Frenzy").Kw(Frenzy).Add();

            Cards.Gear("G_VENOM_SPIKE", "Venom Spike", 3, EquipSlot.Weapon, 1, 0, 2)
                .Text("Venom").Kw(Venom).Add();

            Cards.Gear("G_HUNTERS_BOW", "Hunter's Bow", 2, EquipSlot.Weapon, 1, 0, 3)
                .Text("Whenever the wearer attacks, deal 1 damage to the enemy hero.")
                .On(When.Attacks, E.Damage(1, S.EnemyHero)).Add();

            Cards.Gear("G_SOUL_SICKLE", "Soul Sickle", 4, EquipSlot.Weapon, 2, 0, 2)
                .Rarity(Rarity.Rare)
                .Text("Whenever the wearer kills a monster, add a 1/1 copy of it to your hand.")
                .On(When.Kills, E.CopyToHand(S.Subject, 1, 1)).Add();

            Cards.Gear("G_SPIKED_FLAIL", "Spiked Flail", 3, EquipSlot.Weapon, 3, 0, 1)
                .Text("Pierce").Kw(Pierce).Add();

            Cards.Gear("G_IRON_GREATAXE", "Iron Greataxe", 4, EquipSlot.Weapon, 4, 0, 2).Add();

            // ---------------- Armor (Durability = Plating that soaks damage)
            Cards.Gear("G_LEATHER_JERKIN", "Leather Jerkin", 1, EquipSlot.Armor, 0, 0, 3).Add();

            Cards.Gear("G_IRON_PLATE", "Iron Plate", 3, EquipSlot.Armor, 0, 1, 4).Add();

            Cards.Gear("G_BULWARK", "Bulwark Shield", 3, EquipSlot.Armor, 0, 0, 3)
                .Text("Guard").Kw(Guard).Add();

            Cards.Gear("G_THORN_MAIL", "Thorn Mail", 3, EquipSlot.Armor, 0, 0, 3)
                .Text("Whenever the wearer takes damage from a monster, deal 1 damage to it.")
                .On(When.Damaged, E.Damage(1, S.Other), Cond.OtherIsMonster).Add();

            Cards.Gear("G_JELLY_VEST", "Jelly Vest", 2, EquipSlot.Armor, 0, 0, 1)
                .Text("Tough").Kw(Tough).Add();

            Cards.Gear("G_EMBER_MANTLE", "Ember Mantle", 4, EquipSlot.Armor, 0, 1, 2)
                .Rarity(Rarity.Rare)
                .Text("Last Breath: Return the wearer to your hand.")
                .LastBreath(c => c.Game.AddToHand(c.Controller, c.Host.Def)).Add();

            // ---------------- Trinkets (never wear out)
            Cards.Gear("G_LUCKY_CHARM", "Lucky Charm", 2, EquipSlot.Trinket, 1, 1)
                .Text("Turn Start: Give the wearer +1 Attack or +1 Health at random.")
                .On(When.TurnStart, c =>
                {
                    if (c.Game.Rng.Next(2) == 0)
                        c.Game.Buff(c.Host, 1, 0, false, c.Source.Name);
                    else
                        c.Game.Buff(c.Host, 0, 1, false, c.Source.Name);
                }).Add();

            Cards.Gear("G_LIFESTONE", "Lifestone", 3, EquipSlot.Trinket, 0, 4).Add();

            Cards.Gear("G_WAR_BANNER", "War Banner", 3, EquipSlot.Trinket, 1, 1)
                .Rarity(Rarity.Rare)
                .Text("Your other monsters have +1 Attack.")
                .Aura(OtherFriendly, 1, 0).Add();

            Cards.Gear("G_LAST_STAND_TOTEM", "Last-Stand Totem", 3, EquipSlot.Trinket, 0, 1)
                .Text("The first time the wearer would die, it survives with 1 Health and this breaks.")
                .SavesWearer().Add();

            Cards.Gear("G_TRAINING_MANUAL", "Training Manual", 2, EquipSlot.Trinket, 0, 0)
                .Text("Turn End: Give the wearer +1/+1.")
                .On(When.TurnEnd, E.Buff(1, 1, S.Self)).Add();

            Cards.Gear("G_PLUNDER_RING", "Ring of Plunder", 3, EquipSlot.Trinket, 1, 0)
                .Text("Whenever the wearer kills a monster, draw a card. (Once per turn.)")
                .On(When.Kills, E.Draw(1), null, 1).Add();

            Cards.Gear("G_SHADOW_CLOAK", "Shadow Cloak", 1, EquipSlot.Trinket, 0, 0)
                .Text("The wearer gains Stealth.")
                .On(When.OnEquip, E.Give(Stealth, S.Self)).Add();

            Cards.Gear("G_HEALING_LANTERN", "Healing Lantern", 2, EquipSlot.Trinket, 0, 2)
                .Text("Turn End: Restore 2 Health to the wearer.")
                .On(When.TurnEnd, E.Heal(2, S.Self)).Add();
        }

        private static void Spells()
        {
            Cards.Spell("S_FIREBOLT", "Firebolt", 1)
                .Text("Deal 2 damage.")
                .Cast(E.Damage(2, S.Target), TargetRule.AnyCharacter).Hint(AiHint.Harmful).Add();

            Cards.Spell("S_SEARING_LANCE", "Searing Lance", 4)
                .Text("Deal 6 damage to a monster.")
                .Cast(E.Damage(6, S.Target), TargetRule.AnyMonster).Hint(AiHint.Harmful).Add();

            Cards.Spell("S_MEND_WOUNDS", "Mend Wounds", 2)
                .Text("Restore 5 Health.")
                .Cast(E.Heal(5, S.Target), TargetRule.AnyCharacter).Hint(AiHint.Helpful).Add();

            Cards.Spell("S_RALLYING_CRY", "Rallying Cry", 2)
                .Text("Give a friendly monster +2/+2.")
                .Cast(E.Buff(2, 2, S.Target), TargetRule.FriendlyMonster).Add();

            Cards.Spell("S_ADRENALINE", "Adrenaline", 1)
                .Text("Give a friendly monster +3 Attack this turn.")
                .Cast(E.Buff(3, 0, S.Target, true), TargetRule.FriendlyMonster).Add();

            Cards.Spell("S_INSIGHT", "Scholar's Insight", 3)
                .Text("Draw 2 cards.")
                .Cast(E.Draw(2)).Add();

            Cards.Spell("S_HUSH", "Hush", 1)
                .Text("Silence a monster.")
                .Cast(E.Silence(S.Target), TargetRule.AnyMonster).Hint(AiHint.Harmful).Add();

            Cards.Spell("S_DEEP_FREEZE", "Deep Freeze", 2)
                .Text("Freeze an enemy monster and its neighbors.")
                .Cast(E.Freeze(S.TargetAndAdjacent), TargetRule.EnemyMonster).Add();

            Cards.Spell("S_FALL_BACK", "Fall Back", 1)
                .Text("Return a friendly monster to your hand. It costs 1 less.")
                .Cast(E.ReturnToHand(S.Target, -1), TargetRule.FriendlyMonster).Add();

            Cards.Spell("S_CULL", "Cull the Weak", 2)
                .Text("Destroy a monster with 3 or less Attack.")
                .Cast(E.Destroy(S.Target), TargetRule.AnyMonster.Where(e => e.Attack <= 3, "Choose a monster with 3 or less Attack"))
                .Hint(AiHint.Harmful).Add();

            Cards.Spell("S_WILDFIRE", "Wildfire", 4)
                .Text("Deal 2 damage to all monsters.")
                .Cast(E.Damage(2, S.AllMonsters)).Add();

            Cards.Spell("S_GEAR_UP", "Gear Up", 1)
                .Text("Pick an Equipment card.")
                .Cast(E.Pick("Pick an Equipment card", d => d.IsEquipment)).Add();

            Cards.Spell("S_REPAIR_KIT", "Repair Kit", 1)
                .Text("Give all gear on your monsters +1 Durability. Draw a card.")
                .Cast(E.Seq(E.Repair(1, S.FriendlyMonsters), E.Draw(1))).Add();

            Cards.Spell("S_SUPPLY_DROP", "Supply Drop", 3)
                .Text("Equip a random Equipment from your deck to a friendly monster. Draw a card.")
                .Cast(E.Seq(E.EquipFromDeck(_ => true, S.Target), E.Draw(1)), TargetRule.FriendlyMonster).Add();

            Cards.Spell("S_DISARM", "Disarm", 2)
                .Text("Destroy all Equipment on an enemy monster, then deal 1 damage to it.")
                .Cast(E.Seq(E.DestroyGear(S.Target), E.Damage(1, S.Target)), TargetRule.EnemyMonster).Add();

            Cards.Spell("S_FINAL_PUSH", "Final Push", 2)
                .Text("Give a friendly monster +4/+4 and Rush. Destroy it at the end of the turn.")
                .Cast(E.Seq(E.Buff(4, 4, S.Target, false, Rush), E.DestroyAtEndOfTurn(S.Target)), TargetRule.FriendlyMonster).Add();

            Cards.Spell("S_TOPSY_TURVY", "Topsy-Turvy", 1)
                .Text("Swap a monster's Attack and Health.")
                .Cast(E.SwapStats(S.Target), TargetRule.AnyMonster).Hint(AiHint.Helpful).Add();

            Cards.Spell("S_BATTLE_ORDERS", "Battle Orders", 5)
                .Text("Each friendly monster attacks a random enemy monster.")
                .Cast(E.ForceAttackRandomEnemy(S.FriendlyMonsters)).Add();

            Cards.Spell("S_WELLSPRING", "Wellspring", 2)
                .Text("Gain an empty Mana Crystal. Draw a card.")
                .Cast(E.Seq(E.GainManaCrystal(1), E.Draw(1))).Add();

            Cards.Spell("S_BRACE", "Brace", 3)
                .Text("Give your monsters Tough.")
                .Cast(E.Give(Tough, S.FriendlyMonsters)).Add();

            Cards.Spell("S_QUICKFORGE", "Quickforge", 1)
                .Text("Equipment cards in your hand cost 1 less. Draw a card.")
                .Cast(E.Seq(E.Draw(1), E.ReduceCostInHand(1, c => c.IsEquipment))).Add();

            Cards.Spell("S_SHARPEN", "Sharpen", 1)
                .Text("Give a friendly monster's Weapon +2 Attack and +1 Durability.")
                .Cast(E.Seq(E.BuffGear(EquipSlot.Weapon, 2, 0, S.Target), E.Repair(1, S.Target, EquipSlot.Weapon)),
                    TargetRule.FriendlyMonster.Where(e => ((Card)e).GearIn(EquipSlot.Weapon) != null, "Choose a friendly monster with a Weapon"))
                .Add();
        }
    }

    public static class SampleTamers
    {
        public static void Register()
        {
            CardDb.Register(new TamerDef
            {
                Id = "T_BEASTKEEPER",
                Name = "Beastkeeper",
                Text = "Builds a wide board of Beasts.",
                Skill = new TamerSkillDef
                {
                    Name = "Call the Pack",
                    Text = "Summon a 1/1 Pup.",
                    Effect = E.Summon("TOKEN_PUP"),
                    CanUse = (g, p) => !p.BoardFull,
                },
            });

            CardDb.Register(new TamerDef
            {
                Id = "T_ARMSMITH",
                Name = "Armsmith",
                Text = "Arms monsters and keeps their gear in shape.",
                Skill = new TamerSkillDef
                {
                    Name = "Forge",
                    Text = "Equip a Scrap Blade (+1 Attack, 2 Durability) to a friendly monster. If it has a Weapon, give that +1 Durability instead.",
                    Target = TargetRule.FriendlyMonster.Where(e => ((Card)e).HasSlot(EquipSlot.Weapon), "Choose a friendly monster that can hold a Weapon"),
                    AiHint = AiHint.Helpful,
                    Effect = E.If(
                        c => c.Target is Card m && m.GearIn(EquipSlot.Weapon) != null,
                        E.Repair(1, S.Target, EquipSlot.Weapon),
                        E.Equip("TOKEN_SCRAP_BLADE", S.Target)),
                },
            });

            CardDb.Register(new TamerDef
            {
                Id = "T_WARDEN",
                Name = "Warden",
                Text = "Outlasts the opponent.",
                Skill = new TamerSkillDef
                {
                    Name = "Mend",
                    Text = "Restore 2 Health.",
                    Target = TargetRule.AnyCharacter,
                    AiHint = AiHint.Helpful,
                    Effect = E.Heal(2, S.Target),
                },
            });

            CardDb.Register(new TamerDef
            {
                Id = "T_PYROMANCER",
                Name = "Pyromancer",
                Text = "Burns everything in the way.",
                Skill = new TamerSkillDef
                {
                    Name = "Singe",
                    Text = "Deal 1 damage.",
                    Target = TargetRule.AnyCharacter,
                    AiHint = AiHint.Harmful,
                    Effect = E.Damage(1, S.Target),
                },
            });
        }

        // Starter decks: listed cards first (2 copies each), then random filler to 30.
        public static string[] StarterPriority(string tamerId)
        {
            switch (tamerId)
            {
                case "T_BEASTKEEPER":
                    return new[]
                    {
                        "M_MOSS_PUP", "M_THORNBACK_BOAR", "M_VENOMFANG", "M_BLOOD_BAT", "M_PACK_ALPHA",
                        "M_SHADOW_LYNX", "M_TWINBLADE_MANTIS", "M_STAMPEDE_RHINO", "M_IRONCLAD_BOAR",
                        "M_PACK_MATRIARCH", "M_GALE_ROC", "S_RALLYING_CRY", "G_RUSTY_SWORD", "G_WAR_BANNER",
                    };
                case "T_ARMSMITH":
                    return new[]
                    {
                        "M_TINKER_GREMLIN", "M_ARMORY_SQUIRE", "M_FORGE_HOUND", "M_QUARTERMASTER", "M_WEAPONMASTER",
                        "M_HOARD_TITAN", "G_RUSTY_SWORD", "G_EMBER_BRAND", "G_LEATHER_JERKIN", "G_IRON_PLATE",
                        "G_LUCKY_CHARM", "G_SOUL_SICKLE", "S_SHARPEN", "S_SUPPLY_DROP",
                    };
                case "T_WARDEN":
                    return new[]
                    {
                        "M_SHELLBACK", "M_SPROUTLING", "M_STONEHIDE_GOLEM", "M_BRAMBLE_GUARDIAN", "M_SIEGE_GOLEM",
                        "M_ELDER_TREANT", "M_LUMEN_MOTH", "M_ABYSS_LEVIATHAN", "S_MEND_WOUNDS", "S_BRACE",
                        "G_BULWARK", "G_HEALING_LANTERN", "G_LAST_STAND_TOTEM", "G_THORN_MAIL",
                    };
                default:
                    return new[]
                    {
                        "M_CINDER_IMP", "M_FROST_SPRITE", "M_SQUALL_ELEMENTAL", "M_EMBER_DRAKE", "M_ELDER_WYRM",
                        "S_FIREBOLT", "S_SEARING_LANCE", "S_WILDFIRE", "S_INSIGHT", "S_DEEP_FREEZE", "S_HUSH",
                        "S_CULL", "G_FROSTBITE_AXE", "M_BLAST_BEETLE",
                    };
            }
        }
    }
}
