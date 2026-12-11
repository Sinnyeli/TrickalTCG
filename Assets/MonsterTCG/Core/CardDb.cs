using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    // Display names and reminder text. Rename keywords here; card logic uses the enum.
    public static class KeywordInfo
    {
        public static string Name(Keyword k)
        {
            switch (k)
            {
                case Keyword.FirstStrike:
                    return "First Strike";
                default:
                    return k.ToString();
            }
        }

        public static string Reminder(Keyword k)
        {
            switch (k)
            {
                case Keyword.Guard:
                    return "Enemies must attack this monster first.";
                case Keyword.Haste:
                    return "Can attack the turn it is played.";
                case Keyword.Rush:
                    return "Can attack monsters the turn it is played.";
                case Keyword.Ward:
                    return "The first time this would take damage, prevent it.";
                case Keyword.Frenzy:
                    return "Can attack twice each turn.";
                case Keyword.Venom:
                    return "Destroys any monster it damages.";
                case Keyword.Drain:
                    return "Damage this deals also heals your hero.";
                case Keyword.Stealth:
                    return "Can't be attacked or targeted by enemies until it attacks.";
                case Keyword.Elusive:
                    return "Can't be targeted by spells, Tamer skills or Arrival effects.";
                case Keyword.Tough:
                    return "Takes 1 less damage from every source.";
                case Keyword.FirstStrike:
                    return "When attacking, deals its damage first. No retaliation if the defender dies.";
                case Keyword.Flank:
                    return "Can ignore Guard.";
                case Keyword.Pierce:
                    return "Excess damage from its attacks hits the enemy hero.";
                default:
                    return "";
            }
        }

        // Glossary entries for triggered abilities, shown in tooltips.
        public static readonly (string name, string text)[] Triggers =
        {
            ("Arrival", "Does something when you play it from your hand."),
            ("Last Breath", "Does something when it dies."),
            ("Weapon", "Adds Attack. Loses 1 Durability each time the wearer attacks."),
            ("Armor", "Its Durability is Plating: it soaks damage before the wearer's Health."),
            ("Trinket", "Never wears out."),
            ("Pick", "Choose one of three cards to add to your hand."),
        };

        public static string SlotText(EquipSlot slot)
        {
            foreach (var t in Triggers)
                if (t.name == slot.ToString())
                    return t.text;
            return "";
        }
    }

    // Registry of every card definition. Sample cards register themselves on first use.
    public static class CardDb
    {
        private static readonly Dictionary<string, CardDef> byId = new Dictionary<string, CardDef>();
        private static readonly List<CardDef> ordered = new List<CardDef>();
        private static readonly Dictionary<string, TamerDef> tamers = new Dictionary<string, TamerDef>();
        private static readonly List<TamerDef> tamerList = new List<TamerDef>();
        private static bool loaded;

        public static void EnsureLoaded()
        {
            if (loaded)
                return;
            loaded = true;
            SampleCards.Register();
            SampleTamers.Register();
        }

        public static void Register(CardDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id))
                throw new ArgumentException("A card needs an Id.");
            if (byId.ContainsKey(def.Id))
                throw new ArgumentException($"Duplicate card id {def.Id}.");
            byId[def.Id] = def;
            ordered.Add(def);
        }

        public static void Register(TamerDef def)
        {
            tamers[def.Id] = def;
            tamerList.Add(def);
        }

        public static CardDef Find(string id)
        {
            EnsureLoaded();
            return id != null && byId.TryGetValue(id, out CardDef d) ? d : null;
        }

        public static CardDef Get(string id) =>
            Find(id) ?? throw new KeyNotFoundException($"No card with id '{id}'.");

        public static IReadOnlyList<CardDef> All
        {
            get
            {
                EnsureLoaded();
                return ordered;
            }
        }

        public static IEnumerable<CardDef> Collectible => All.Where(d => d.Collectible);

        public static IReadOnlyList<TamerDef> Tamers
        {
            get
            {
                EnsureLoaded();
                return tamerList;
            }
        }

        public static TamerDef Tamer(string id)
        {
            EnsureLoaded();
            return tamers.TryGetValue(id, out TamerDef t) ? t : null;
        }

        public const int DeckSize = 30;

        public static int CopyLimit(CardDef def) => def.Rarity == Rarity.Legendary ? 1 : 2;

        // Returns null if the deck is legal, otherwise the reason.
        public static string ValidateDeck(IEnumerable<CardDef> deck)
        {
            var list = deck.ToList();
            if (list.Count != DeckSize)
                return $"A deck needs exactly {DeckSize} cards (has {list.Count}).";
            foreach (var g in list.GroupBy(d => d))
            {
                if (!g.Key.Collectible)
                    return $"{g.Key.Name} can't be put in a deck.";
                if (g.Count() > CopyLimit(g.Key))
                    return $"Too many copies of {g.Key.Name}.";
            }
            return null;
        }

        // Builds a legal deck by taking cards in priority order (2 copies each, 1 for legendaries),
        // then filling with random collectibles.
        public static List<CardDef> BuildDeck(IEnumerable<string> priorityIds, int seed)
        {
            EnsureLoaded();
            var rng = new Random(seed);
            var deck = new List<CardDef>();
            void AddUpTo(CardDef d)
            {
                while (deck.Count < DeckSize && deck.Count(x => x == d) < CopyLimit(d))
                    deck.Add(d);
            }
            foreach (string id in priorityIds)
            {
                CardDef d = Find(id);
                if (d != null && d.Collectible)
                    AddUpTo(d);
            }
            var rest = Collectible.Where(d => !deck.Contains(d)).OrderBy(_ => rng.Next()).ToList();
            foreach (CardDef d in rest)
            {
                if (deck.Count >= DeckSize)
                    break;
                AddUpTo(d);
            }
            return deck;
        }
    }

    // Fluent helpers for writing card definitions in code. Call .Add() to register.
    public static class Cards
    {
        public static CardBuilder Monster(string id, string name, int cost, int attack, int health, Tribe tribe = Tribe.None) =>
            new CardBuilder(new CardDef
            {
                Id = id,
                Name = name,
                Type = CardType.Monster,
                Cost = cost,
                Attack = attack,
                Health = health,
                Tribe = tribe,
            });

        public static CardBuilder Spell(string id, string name, int cost) =>
            new CardBuilder(new CardDef { Id = id, Name = name, Type = CardType.Spell, Cost = cost });

        // durability: Weapon = uses, Armor = Plating, 0 = never wears out (Trinkets).
        public static CardBuilder Gear(string id, string name, int cost, EquipSlot slot, int attack, int health, int durability = 0) =>
            new CardBuilder(new CardDef
            {
                Id = id,
                Name = name,
                Type = CardType.Equipment,
                Cost = cost,
                Slot = slot,
                Attack = attack,
                Health = health,
                Durability = durability,
            });
    }

    public sealed class CardBuilder
    {
        public readonly CardDef Def;

        public CardBuilder(CardDef def) => Def = def;

        public CardBuilder Text(string text)
        {
            Def.Text = text;
            return this;
        }

        public CardBuilder Rarity(Rarity rarity)
        {
            Def.Rarity = rarity;
            return this;
        }

        public CardBuilder Token()
        {
            Def.Collectible = false;
            return this;
        }

        public CardBuilder Kw(params Keyword[] keywords)
        {
            Def.Keywords.AddRange(keywords);
            return this;
        }

        public CardBuilder Slots(params EquipSlot[] slots)
        {
            Def.Slots = slots.ToList();
            return this;
        }

        public CardBuilder On(When when, Effect effect, Func<Ctx, bool> condition = null, int maxPerTurn = 0)
        {
            Def.Abilities.Add(new Ability(when, effect, condition, maxPerTurn));
            return this;
        }

        public CardBuilder Arrival(Effect effect, TargetRule target = null, Func<Ctx, bool> condition = null)
        {
            if (target != null)
                Def.Target = target;
            return On(When.Arrival, effect, condition);
        }

        public CardBuilder LastBreath(Effect effect) => On(When.LastBreath, effect);

        public CardBuilder Cast(Effect effect, TargetRule target = null)
        {
            Def.SpellEffect = effect;
            Def.Target = target;
            return this;
        }

        public CardBuilder Target(TargetRule rule)
        {
            Def.Target = rule;
            return this;
        }

        public CardBuilder Aura(Func<Card, Card, bool> applies, int attack, int health, params Keyword[] keywords)
        {
            Def.Auras.Add(new Aura { Applies = applies, Attack = attack, Health = health, Keywords = keywords });
            return this;
        }

        public CardBuilder CostAura(Func<Card, Card, bool> applies, int delta)
        {
            Def.CostAuras.Add(new CostAura { Applies = applies, Delta = delta });
            return this;
        }

        public CardBuilder Hint(AiHint hint)
        {
            Def.AiHint = hint;
            return this;
        }

        public CardBuilder Requires(Func<Game, Player, bool> condition)
        {
            Def.PlayCondition = condition;
            return this;
        }

        public CardBuilder SavesWearer()
        {
            Def.SavesWearer = true;
            return this;
        }

        public CardBuilder Art(string key)
        {
            Def.ArtKey = key;
            return this;
        }

        public CardDef Add()
        {
            CardDb.Register(Def);
            return Def;
        }
    }
}
