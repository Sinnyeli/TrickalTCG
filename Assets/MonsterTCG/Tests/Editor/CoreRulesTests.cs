using System;
using System.Collections.Generic;
using System.Linq;
using MonsterTCG.Core;
using NUnit.Framework;

namespace MonsterTCG.Tests
{
    public class CoreRulesTests
    {
        private Game g;
        private Player p0, p1;

        private static CardDef Def(string id) => CardDb.Get(id);

        [SetUp]
        public void SetUp()
        {
            CardDb.EnsureLoaded();
            var filler = Enumerable.Repeat(Def("M_MOSS_PUP"), 30).ToList();
            g = new Game(CardDb.Tamer("T_WARDEN"), filler, CardDb.Tamer("T_WARDEN"), filler, seed: 1, firstPlayer: 0);
            g.Start();
            g.CheatSkipMulligan();
            p0 = g.Players[0];
            p1 = g.Players[1];
            g.CheatSetMana(p0, 10, 10);
        }

        private Card Ready(string id, Player p)
        {
            Card c = g.Summon(Def(id), p);
            g.CheatReady(c);
            return c;
        }

        private Card Hand(string id, Player p) => g.AddToHand(p, Def(id));

        [Test]
        public void OpeningHandsAndBonusCard()
        {
            Assert.AreEqual(Phase.Main, g.Phase);
            Assert.AreEqual(p0, g.Current);
            Assert.AreEqual(4, p0.Hand.Count, "3 cards + turn draw");
            Assert.AreEqual(5, p1.Hand.Count, "4 cards + Spark");
            Assert.IsTrue(p1.Hand.Any(c => c.Def.Id == Game.SecondPlayerBonusCardId));
            Assert.AreEqual(1, g.TurnNumber);
        }

        [Test]
        public void ManaGrowsEachTurn()
        {
            g.EndTurn(p0);
            Assert.AreEqual(1, p1.MaxMana);
            g.EndTurn(p1);
            Assert.AreEqual(10, p0.MaxMana, "capped at 10");
            g.EndTurn(p0);
            Assert.AreEqual(2, p1.MaxMana);
            Assert.AreEqual(2, p1.Mana);
        }

        [Test]
        public void GuardBlocksAttacksUnlessFlank()
        {
            Card a = Ready("M_THORNBACK_BOAR", p0);
            Ready("M_SHELLBACK", p1);
            Assert.IsFalse(g.CanAttackTarget(a, p1.Hero));
            Card flanker = Ready("M_GALE_ROC", p0);
            Assert.IsTrue(g.CanAttackTarget(flanker, p1.Hero));
        }

        [Test]
        public void WardPreventsFirstDamage()
        {
            Card beetle = Ready("M_CLOCKWORK_BEETLE", p1);
            Assert.IsTrue(beetle.HasWard);
            g.DealDamage(null, beetle, 5);
            Assert.IsFalse(beetle.HasWard);
            Assert.AreEqual(1, beetle.Health);
        }

        [Test]
        public void VenomDestroys()
        {
            Card spider = Ready("M_VENOMFANG", p0);
            Card golem = Ready("M_SIEGE_GOLEM", p1);
            Assert.IsTrue(g.Attack(spider, golem));
            Assert.AreEqual(Zone.Graveyard, golem.Zone);
        }

        [Test]
        public void WeaponLosesDurabilityAndBreaks()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Card sword = Hand("G_RUSTY_SWORD", p0);
            Assert.IsTrue(g.Play(sword, -1, boar));
            Assert.AreEqual(4, boar.Attack);
            Assert.IsTrue(g.Attack(boar, p1.Hero));
            Assert.AreEqual(1, sword.Durability);
            g.CheatReady(boar);
            Assert.IsTrue(g.Attack(boar, p1.Hero));
            Assert.AreEqual(Zone.Graveyard, sword.Zone);
            Assert.AreEqual(2, boar.Attack);
            Assert.AreEqual(30 - 8, p1.Hero.Health);
        }

        [Test]
        public void ArmorPlatingSoaksDamageThenBreaks()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Card jerkin = Hand("G_LEATHER_JERKIN", p0);
            g.Play(jerkin, -1, boar);
            g.DealDamage(null, boar, 2);
            Assert.AreEqual(3, boar.Health);
            Assert.AreEqual(1, jerkin.Durability);
            g.DealDamage(null, boar, 2);
            Assert.AreEqual(2, boar.Health);
            Assert.AreEqual(Zone.Graveyard, jerkin.Zone);
        }

        [Test]
        public void EquippingSameSlotReplacesOldGear()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Card first = Hand("G_RUSTY_SWORD", p0);
            Card second = Hand("G_IRON_GREATAXE", p0);
            g.Play(first, -1, boar);
            g.Play(second, -1, boar);
            Assert.AreEqual(Zone.Graveyard, first.Zone);
            Assert.AreEqual(second, boar.GearIn(EquipSlot.Weapon));
            Assert.AreEqual(6, boar.Attack);
        }

        [Test]
        public void MonstersOnlyWearSlotsTheyHave()
        {
            Card bat = Ready("M_BLOOD_BAT", p0); // trinket only
            Card sword = Hand("G_RUSTY_SWORD", p0);
            Assert.IsFalse(g.CanPlay(sword), "no monster can hold the weapon");
            Card charm = Hand("G_LUCKY_CHARM", p0);
            Assert.IsTrue(g.ValidTargets(charm).Contains(bat));
        }

        [Test]
        public void AurasApplyAndGoAway()
        {
            Card pup = Ready("M_MOSS_PUP", p0);
            Card alpha = Ready("M_PACK_ALPHA", p0);
            Assert.AreEqual(2, pup.Attack);
            Assert.AreEqual(3, alpha.Attack, "aura doesn't affect itself");
            g.Destroy(alpha);
            g.ResolveDeaths();
            Assert.AreEqual(1, pup.Attack);
        }

        [Test]
        public void LosingHealthBonusNeverKills()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Card stone = Hand("G_LIFESTONE", p0);
            g.Play(stone, -1, boar);
            Assert.AreEqual(7, boar.Health);
            g.DealDamage(null, boar, 6);
            g.DestroyGear(stone);
            g.ResolveDeaths();
            Assert.IsTrue(boar.IsAlive);
            Assert.AreEqual(1, boar.Health);
        }

        [Test]
        public void LastBreathSummons()
        {
            Card rattler = Ready("M_BONE_RATTLER", p0);
            g.DealDamage(null, rattler, 1);
            g.ResolveDeaths();
            Assert.AreEqual(1, p0.Board.Count);
            Assert.AreEqual("TOKEN_SKELETON", p0.Board[0].Def.Id);
        }

        [Test]
        public void FatigueGrows()
        {
            p0.Deck.Clear();
            int hp = p0.Hero.Health;
            g.Draw(p0);
            g.Draw(p0);
            Assert.AreEqual(hp - 3, p0.Hero.Health);
        }

        [Test]
        public void OverdrawBurns()
        {
            while (p0.Hand.Count < Game.MaxHand)
                Hand("M_MOSS_PUP", p0);
            int deck = p0.Deck.Count;
            g.Draw(p0);
            Assert.AreEqual(Game.MaxHand, p0.Hand.Count);
            Assert.AreEqual(deck - 1, p0.Deck.Count);
        }

        [Test]
        public void RushHitsMonstersOnlyHasteHitsAnything()
        {
            Ready("M_MOSS_PUP", p1);
            Card rhino = Hand("M_STAMPEDE_RHINO", p0);
            g.Play(rhino);
            Assert.IsFalse(g.CanAttackTarget(rhino, p1.Hero));
            Assert.IsTrue(g.CanAttackTarget(rhino, p1.Board[0]));
            Card wisp = Hand("M_SPARK_WISP", p0);
            g.Play(wisp);
            Assert.IsTrue(g.CanAttackTarget(wisp, p1.Hero));
        }

        [Test]
        public void FrenzyAttacksTwice()
        {
            Card mantis = Ready("M_TWINBLADE_MANTIS", p0);
            Assert.IsTrue(g.Attack(mantis, p1.Hero));
            Assert.IsTrue(g.Attack(mantis, p1.Hero));
            Assert.IsFalse(g.CanAttack(mantis));
        }

        [Test]
        public void FirstStrikeAvoidsRetaliationWhenItKills()
        {
            Card wyrm = Ready("M_ELDER_WYRM", p0);
            Card golem = Ready("M_SIEGE_GOLEM", p1);
            g.Attack(wyrm, golem);
            Assert.AreEqual(Zone.Graveyard, golem.Zone);
            Assert.AreEqual(7, wyrm.Health);
            Assert.AreEqual(8, wyrm.Attack, "gained +2 on attack");
        }

        [Test]
        public void PierceSendsExcessToHero()
        {
            Card rhino = Ready("M_STAMPEDE_RHINO", p0);
            Card pup = Ready("M_MOSS_PUP", p1);
            g.Attack(rhino, pup);
            Assert.AreEqual(30 - 2, p1.Hero.Health);
        }

        [Test]
        public void FreezeLastsThroughOwnersNextTurn()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p1);
            g.Freeze(boar);
            g.EndTurn(p0);
            Assert.IsFalse(g.CanAttack(boar), "frozen during its owner's turn");
            g.EndTurn(p1);
            Assert.IsFalse(boar.Frozen, "thaws at the end of that turn");
        }

        [Test]
        public void TotemSavesWearerOnce()
        {
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Card totem = Hand("G_LAST_STAND_TOTEM", p0);
            g.Play(totem, -1, boar);
            g.DealDamage(null, boar, 10);
            g.ResolveDeaths();
            Assert.IsTrue(boar.IsAlive);
            Assert.AreEqual(1, boar.Health);
            Assert.AreEqual(Zone.Graveyard, totem.Zone);
        }

        [Test]
        public void SilenceRemovesTextButNotGear()
        {
            Card golem = Ready("M_STONEHIDE_GOLEM", p0);
            Card sword = Hand("G_RUSTY_SWORD", p0);
            g.Play(sword, -1, golem);
            g.Buff(golem, 2, 2);
            g.Silence(golem);
            Assert.IsFalse(golem.Has(Keyword.Guard));
            Assert.AreEqual(4, golem.Attack, "base 2 + sword 2");
            Assert.AreEqual(sword, golem.GearIn(EquipSlot.Weapon));
        }

        [Test]
        public void ElusiveCantBeTargetedByAbilities()
        {
            Card serpent = Ready("M_MIRE_SERPENT", p1);
            Card bolt = Hand("S_FIREBOLT", p0);
            Assert.IsFalse(g.ValidTargets(bolt).Contains(serpent));
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Assert.IsTrue(g.CanAttackTarget(boar, serpent), "still attackable");
        }

        [Test]
        public void StealthBlocksEnemyTargetingUntilItAttacks()
        {
            Card lynx = Ready("M_SHADOW_LYNX", p1);
            Card boar = Ready("M_THORNBACK_BOAR", p0);
            Assert.IsFalse(g.CanAttackTarget(boar, lynx));
            Assert.IsFalse(g.ValidTargets(Hand("S_FIREBOLT", p0)).Contains(lynx));
        }

        [Test]
        public void PickOffersChoiceAndAddsCard()
        {
            Card gearUp = Hand("S_GEAR_UP", p0);
            int before = p0.Hand.Count;
            g.Play(gearUp);
            PendingChoice c = g.PendingChoiceFor(p0);
            Assert.IsNotNull(c);
            Assert.IsTrue(c.Options.All(o => o.IsEquipment));
            g.ResolveChoice(p0, 0);
            Assert.AreEqual(before, p0.Hand.Count, "-1 spell +1 picked card");
        }

        [Test]
        public void TamerSkillOncePerTurn()
        {
            g.DealDamage(null, p0.Hero, 5);
            Assert.IsTrue(g.UseSkill(p0, p0.Hero));
            Assert.AreEqual(27, p0.Hero.Health);
            Assert.IsFalse(g.CanUseSkill(p0));
        }

        [Test]
        public void HeroDeathEndsGame()
        {
            g.DealDamage(null, p1.Hero, 100);
            Assert.IsTrue(g.IsOver);
            Assert.AreEqual(p0, g.Winner);
        }

        [Test]
        public void EquipFromDeckPullsGear()
        {
            var weaponCard = g.AddToHand(p0, Def("G_RUSTY_SWORD"));
            p0.Hand.Remove(weaponCard);
            p0.Deck.Add(weaponCard);
            Card master = Hand("M_WEAPONMASTER", p0);
            g.Play(master);
            Assert.AreEqual(weaponCard, master.GearIn(EquipSlot.Weapon));
            Assert.AreEqual(5, master.Attack);
        }

        [Test]
        public void AllSampleCardsAreWellFormed()
        {
            foreach (CardDef d in CardDb.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(d.Name), d.Id);
                if (d.IsSpell)
                    Assert.IsNotNull(d.SpellEffect, d.Id);
                if (d.IsMonster)
                    Assert.Greater(d.Health, 0, d.Id);
            }
            foreach (TamerDef t in CardDb.Tamers)
            {
                var deck = CardDb.BuildDeck(SampleTamers.StarterPriority(t.Id), 1);
                Assert.IsNull(CardDb.ValidateDeck(deck), t.Id);
            }
        }

        [Test]
        public void AiGamesFinishWithoutErrors()
        {
            var tamers = CardDb.Tamers;
            for (int seed = 0; seed < 150; seed++)
            {
                TamerDef t0 = tamers[seed % tamers.Count], t1 = tamers[(seed / tamers.Count) % tamers.Count];
                var game = new Game(
                    t0, CardDb.BuildDeck(SampleTamers.StarterPriority(t0.Id), seed),
                    t1, CardDb.BuildDeck(SampleTamers.StarterPriority(t1.Id), seed + 7),
                    seed);
                game.Start();
                foreach (Player p in game.Players)
                    game.Mulligan(p, SimpleAI.ChooseMulligan(p));
                int turns = 0;
                while (!game.IsOver && turns++ < 200)
                    SimpleAI.PlayTurn(game, game.Current);
                Assert.IsTrue(game.IsOver, $"seed {seed} did not finish");
                game.TakeEvents();
            }
        }
    }

    public class CardTableTests
    {
        // Finds a file under the project by walking up from the working directory (the project root
        // in Unity) and from the test assembly's folder.
        private static string FindProjectFile(string relative)
        {
            foreach (string start in new[] { System.IO.Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new System.IO.DirectoryInfo(start);
                while (dir != null)
                {
                    string path = System.IO.Path.Combine(dir.FullName, relative);
                    if (System.IO.File.Exists(path))
                        return path;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        private static string ReadCsv(string name)
        {
            string path = FindProjectFile(System.IO.Path.Combine("Assets", "MonsterTCG", "Resources", "MonsterTCG", name));
            if (path == null)
                Assert.Ignore(name + " not found from the working directory.");
            return System.IO.File.ReadAllText(path, System.Text.Encoding.UTF8);
        }

        [Test]
        public void ParserHandlesQuotesCommasAndNewlines()
        {
            var rows = CardTable.Parse("\uFEFFa,b,c\r\n1,\"x, \"\"y\"\"\",3\r\n\r\n\"multi\nline\",,\n");
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("a", rows[0][0]);
            Assert.AreEqual("x, \"y\"", rows[1][1]);
            Assert.AreEqual("multi\nline", rows[2][0]);
            Assert.AreEqual(3, rows[2].Count);
        }

        [Test]
        public void ShippedCardCsvCoversEveryCardWithoutWarnings()
        {
            List<string> warnings = CardTable.ApplyCards(ReadCsv("MonsterTCG_Cards.csv"));
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            foreach (CardDef d in CardDb.All)
                Assert.IsFalse(string.IsNullOrEmpty(d.Name), d.Id);
            Assert.AreEqual("이끼 강아지", CardDb.Get("M_MOSS_PUP").Name);
        }

        [Test]
        public void ShippedTamerCsvAppliesWithoutWarnings()
        {
            List<string> warnings = CardTable.ApplyTamers(ReadCsv("MonsterTCG_Tamers.csv"));
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            Assert.AreEqual("야수지기", CardDb.Tamer("T_BEASTKEEPER").Name);
        }

        [Test]
        public void BadRowsAreReportedAndSkipped()
        {
            CardDef pup = CardDb.Get("M_MOSS_PUP");
            int cost = pup.Cost;
            string csv = "Type,ID,Name,Description,Cost\nMonster,NOT_A_CARD,X,,1\nSpell,M_MOSS_PUP,X,,9\n";
            List<string> warnings = CardTable.ApplyCards(csv);
            Assert.IsTrue(warnings.Any(w => w.Contains("NOT_A_CARD")));
            Assert.IsTrue(warnings.Any(w => w.Contains("M_MOSS_PUP") && w.Contains("Type")));
            Assert.AreEqual(cost, pup.Cost);
        }
    }
}
