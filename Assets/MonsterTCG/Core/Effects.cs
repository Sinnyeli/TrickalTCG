using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    // Target selectors used by effects. Combine them with .Where(...) and S.Random(...).
    public static class S
    {
        private static IEnumerable<Entity> One(Entity e)
        {
            if (e != null)
                yield return e;
        }

        private static IEnumerable<Entity> Live(Player p) => p.Board.Where(m => m.IsAlive);

        // The target the player chose while playing the card.
        public static Selector Target => c => One(c.Target);

        // The monster this ability belongs to (or the wearer, for gear).
        public static Selector Self => c => One(c.Host);

        // The entity the triggering event was about (see When).
        public static Selector Subject => c => One(c.Subject);

        // The other entity in the triggering event (attack defender, damage source...).
        public static Selector Other => c => One(c.Other);

        public static Selector FriendlyHero => c => One(c.Controller.Hero);
        public static Selector EnemyHero => c => One(c.Opponent.Hero);
        public static Selector FriendlyMonsters => c => Live(c.Controller);
        public static Selector OtherFriendlyMonsters => c => Live(c.Controller).Where(m => m != c.Host);
        public static Selector EnemyMonsters => c => Live(c.Opponent);
        public static Selector AllMonsters => c => Live(c.Game.Players[0]).Concat(Live(c.Game.Players[1]));
        public static Selector AllOtherMonsters => c => AllMonsters(c).Where(m => m != c.Host);
        public static Selector Enemies => c => One(c.Opponent.Hero).Concat(Live(c.Opponent));
        public static Selector AllCharacters => c => c.Game.AllEntities().Where(e => !(e is Card m) || m.IsAlive);
        public static Selector Adjacent => c => c.Game.Adjacent(c.Host);
        public static Selector TargetAdjacent => c => c.Target is Card t ? c.Game.Adjacent(t) : Enumerable.Empty<Entity>();
        public static Selector TargetAndAdjacent => c => Target(c).Concat(TargetAdjacent(c));
        public static Selector LeftmostFriendly => c => Live(c.Controller).Take(1);
        public static Selector RightmostFriendly => c => Live(c.Controller).Reverse().Take(1);

        public static Selector RandomEnemyMonster => Random(EnemyMonsters);
        public static Selector RandomFriendlyMonster => Random(FriendlyMonsters);
        public static Selector RandomOtherFriendlyMonster => Random(OtherFriendlyMonsters);
        public static Selector RandomEnemy => Random(Enemies);

        // Up to `count` distinct random picks from another selector.
        public static Selector Random(Selector pool, int count = 1) =>
            c =>
            {
                List<Entity> all = pool(c).ToList();
                c.Game.Shuffle(all);
                return all.Take(count).ToList();
            };

        public static Selector Where(this Selector s, Func<Entity, bool> filter) => c => s(c).Where(filter);

        public static Selector OfTribe(this Selector s, Tribe tribe) =>
            s.Where(e => e is Card m && m.Tribe == tribe);

        public static Selector Monsters(this Selector s) => s.Where(e => e is Card);
    }

    // Reusable conditions for abilities.
    public static class Cond
    {
        public static Func<Ctx, bool> ControlsTribe(Tribe t, bool otherThanHost = true) =>
            c => c.Controller.Board.Any(m => m.IsAlive && m.Tribe == t && (!otherThanHost || m != c.Host));

        public static Func<Ctx, bool> HostIsDamaged => c => c.Host != null && c.Host.IsDamaged;

        public static Func<Ctx, bool> HostDidNotAttack => c => c.Host != null && !c.Host.DidAttackThisTurn;

        public static Func<Ctx, bool> SubjectIsTribe(Tribe t) => c => c.Subject is Card m && m.Tribe == t;

        public static Func<Ctx, bool> OtherIsMonster => c => c.Other is Card m && m.IsMonster;

        public static Func<Ctx, bool> OtherIsHero => c => c.Other is Hero;

        public static Func<Ctx, bool> SubjectIsEnemyMonster =>
            c => c.Subject is Card m && m.IsMonster && m.Owner != c.Controller;

        public static Func<Ctx, bool> HostHasGear(EquipSlot slot) => c => c.Host?.GearIn(slot) != null;

        public static Func<Ctx, bool> HostGearCount(int atLeast) =>
            c => c.Host != null && c.Host.EquippedGear.Count() >= atLeast;
    }

    // Effect building blocks. Each returns an Effect delegate.
    public static class E
    {
        public static Effect Seq(params Effect[] effects) =>
            c =>
            {
                foreach (Effect e in effects)
                {
                    if (c.Game.IsOver)
                        return;
                    e?.Invoke(c);
                }
            };

        public static Effect If(Func<Ctx, bool> condition, Effect then, Effect otherwise = null) =>
            c =>
            {
                if (condition(c))
                    then?.Invoke(c);
                else
                    otherwise?.Invoke(c);
            };

        public static Effect Repeat(int times, Effect effect) =>
            c =>
            {
                for (int i = 0; i < times && !c.Game.IsOver; i++)
                    effect(c);
            };

        public static Effect ForEach(Selector s, Action<Ctx, Entity> act) =>
            c =>
            {
                foreach (Entity e in s(c).ToList())
                {
                    if (c.Game.IsOver)
                        return;
                    act(c, e);
                }
            };

        // ---------- damage & healing ----------
        public static Effect Damage(int amount, Selector s) => Damage(_ => amount, s);

        public static Effect Damage(Func<Ctx, int> amount, Selector s) =>
            ForEach(s, (c, e) => c.Game.DealDamage(c.Source, e, amount(c)));

        public static Effect Heal(int amount, Selector s) =>
            ForEach(s, (c, e) => c.Game.Heal(e, amount, c.Source));

        public static Effect HealFully(Selector s) =>
            ForEach(s, (c, e) => c.Game.Heal(e, e.MaxHealth, c.Source));

        public static Effect Armor(int amount) => c => c.Game.GainArmor(c.Controller, amount);

        // ---------- stats & keywords ----------
        public static Effect Buff(int attack, int health, Selector s, bool thisTurn = false, params Keyword[] keywords) =>
            ForEach(s, (c, e) => c.Game.Buff(e, attack, health, thisTurn, c.Source?.Name, keywords));

        public static Effect Give(Keyword keyword, Selector s, bool thisTurn = false) =>
            Buff(0, 0, s, thisTurn, keyword);

        public static Effect SetStats(int attack, int health, Selector s) =>
            ForEach(s, (c, e) => c.Game.SetStats(e as Card, attack, health));

        public static Effect SwapStats(Selector s) =>
            ForEach(s, (c, e) =>
            {
                if (e is Card m)
                    c.Game.SetStats(m, m.Health, m.Attack);
            });

        public static Effect Silence(Selector s) => ForEach(s, (c, e) => c.Game.Silence(e as Card));

        public static Effect Freeze(Selector s) => ForEach(s, (c, e) => c.Game.Freeze(e));

        public static Effect Destroy(Selector s) => ForEach(s, (c, e) => c.Game.Destroy(e));

        public static Effect DestroyAtEndOfTurn(Selector s) =>
            ForEach(s, (c, e) => c.Game.MarkDestroyAtEndOfTurn(e as Card));

        public static Effect ReturnToHand(Selector s, int costChange = 0) =>
            ForEach(s, (c, e) => c.Game.ReturnToHand(e as Card, costChange));

        public static Effect Transform(string cardId, Selector s) =>
            ForEach(s, (c, e) => c.Game.Transform(e as Card, CardDb.Get(cardId)));

        // Make each selected monster attack a random valid enemy monster.
        public static Effect ForceAttackRandomEnemy(Selector attackers) =>
            ForEach(attackers, (c, e) =>
            {
                if (!(e is Card a) || !a.IsAlive)
                    return;
                var foes = c.Game.OpponentOf(a.Owner).Board.Where(m => m.IsAlive).ToList();
                if (foes.Count > 0)
                    c.Game.ForceAttack(a, foes[c.Game.Rng.Next(foes.Count)]);
            });

        // ---------- cards ----------
        public static Effect Draw(int count = 1) => Repeat(count, c => c.Game.Draw(c.Controller));

        public static Effect DrawWhere(Func<Card, bool> match, int count = 1) =>
            Repeat(count, c => c.Game.DrawWhere(c.Controller, match));

        public static Effect AddToHand(string cardId, int count = 1) =>
            Repeat(count, c => c.Game.AddToHand(c.Controller, CardDb.Get(cardId)));

        public static Effect AddRandomToHand(Func<CardDef, bool> pool, int count = 1) =>
            Repeat(count, c =>
            {
                var options = CardDb.Collectible.Where(pool).ToList();
                if (options.Count > 0)
                    c.Game.AddToHand(c.Controller, options[c.Game.Rng.Next(options.Count)]);
            });

        // Offer 3 random cards matching the pool; the chosen one goes to hand.
        public static Effect Pick(string prompt, Func<CardDef, bool> pool, int options = 3) =>
            c =>
            {
                var all = CardDb.Collectible.Where(pool).ToList();
                c.Game.Shuffle(all);
                var offered = all.Take(options).ToList();
                Player p = c.Controller;
                c.Game.OfferChoice(p, prompt, offered, def => c.Game.AddToHand(p, def));
            };

        // Put a copy of each selected monster into your hand, optionally with new base stats.
        public static Effect CopyToHand(Selector s, int attack = -1, int health = -1) =>
            ForEach(s, (c, e) =>
            {
                if (!(e is Card m))
                    return;
                Card copy = c.Game.AddToHand(c.Controller, m.Def);
                if (copy != null && attack >= 0)
                    c.Game.SetStats(copy, attack, health < 0 ? m.Def.Health : health);
            });

        public static Effect ShuffleIntoDeck(string cardId, int count = 1) =>
            Repeat(count, c => c.Game.ShuffleIntoDeck(c.Controller, CardDb.Get(cardId)));

        public static Effect DiscardRandom(int count = 1) =>
            Repeat(count, c =>
            {
                List<Card> hand = c.Controller.Hand;
                if (hand.Count == 0)
                    return;
                Card gone = hand[c.Game.Rng.Next(hand.Count)];
                hand.Remove(gone);
                gone.Zone = Zone.Graveyard;
                c.Controller.Graveyard.Add(gone);
                c.Game.Emit(EventKind.Burned, c.Controller, gone);
                c.Game.Log($"{c.Controller.Name} discards {gone.Name}.");
            });

        public static Effect ReduceCostInHand(int amount, Func<Card, bool> match, bool allMatching = true) =>
            c =>
            {
                var cards = c.Controller.Hand.Where(match).ToList();
                if (!allMatching && cards.Count > 0)
                    cards = new List<Card> { cards[c.Game.Rng.Next(cards.Count)] };
                foreach (Card card in cards)
                    c.Game.ChangeCost(card, -amount);
            };

        public static Effect NextSpellDiscount(int amount) => c => c.Game.SetNextSpellDiscount(c.Controller, amount);

        // ---------- summoning ----------
        // Summons to the right of the host monster (or at the right end if there is none).
        public static Effect Summon(string cardId, int count = 1, bool forOpponent = false) =>
            Repeat(count, c =>
            {
                Player p = forOpponent ? c.Opponent : c.Controller;
                int index = !forOpponent && c.Host != null && c.Host.Owner == p ? c.Game.IndexRightOf(c.Host) : -1;
                c.Game.Summon(CardDb.Get(cardId), p, index);
            });

        public static Effect SummonCopy(Selector s, int attack = -1, int health = -1) =>
            ForEach(s, (c, e) =>
            {
                if (!(e is Card m))
                    return;
                Card copy = c.Game.Summon(m.Def, c.Controller, c.Game.IndexRightOf(m.Owner == c.Controller ? m : null));
                if (copy != null && attack >= 0)
                    c.Game.SetStats(copy, attack, health < 0 ? attack : health);
            });

        // ---------- mana ----------
        public static Effect GainMana(int amount) => c => c.Game.GainMana(c.Controller, amount);

        public static Effect GainManaCrystal(int amount, bool filled = false) =>
            c => c.Game.GainManaCrystal(c.Controller, amount, filled);

        // ---------- equipment ----------
        public static Effect Equip(string gearId, Selector wearers) =>
            ForEach(wearers, (c, e) => c.Game.EquipNew(CardDb.Get(gearId), e as Card));

        // Equip a random matching equipment card from your deck onto each selected monster.
        public static Effect EquipFromDeck(Func<CardDef, bool> match, Selector wearers) =>
            ForEach(wearers, (c, e) =>
            {
                if (!(e is Card m) || !m.IsAlive)
                    return;
                var pool = c.Controller.Deck.Where(d => d.IsEquipment && match(d.Def) && m.HasSlot(d.Def.Slot)).ToList();
                if (pool.Count == 0)
                    return;
                Card gear = pool[c.Game.Rng.Next(pool.Count)];
                c.Controller.Deck.Remove(gear);
                c.Game.Log($"{m.Name} is equipped with {gear.Name} from the deck.");
                c.Game.Equip(gear, m);
            });

        // Give gear on the selected monsters more Durability (only gear that wears out).
        public static Effect Repair(int amount, Selector wearers, EquipSlot? slot = null) =>
            ForEach(wearers, (c, e) =>
            {
                if (!(e is Card m))
                    return;
                foreach (Card g in m.EquippedGear.ToList())
                    if (slot == null || g.Def.Slot == slot)
                        c.Game.ChangeDurability(g, amount);
            });

        public static Effect DestroyGear(Selector wearers, EquipSlot? slot = null) =>
            ForEach(wearers, (c, e) =>
            {
                if (!(e is Card m))
                    return;
                foreach (Card g in m.EquippedGear.ToList())
                    if (slot == null || g.Def.Slot == slot)
                        c.Game.DestroyGear(g);
            });

        // Buff a piece of gear itself (it then passes the bonus to its wearer).
        public static Effect BuffGear(EquipSlot slot, int attack, int health, Selector wearers) =>
            ForEach(wearers, (c, e) =>
            {
                if (e is Card m && m.GearIn(slot) is Card g)
                    c.Game.Buff(g, attack, health, false, c.Source?.Name);
            });
    }
}
