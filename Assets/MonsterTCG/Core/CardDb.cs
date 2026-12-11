using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    // Display names and reminder text, in Korean to match the card CSV. Keywords that TrickalTCG also
    // has use its terms (도발, 속공, 우회, 은신, 참기, 감전, 선빵, 등장, 퇴장, 빙결, 침묵). Card logic uses
    // the enums; the card face highlights these names, so keep them in step with the CSV descriptions.
    public static class KeywordInfo
    {
        public static string Name(Keyword k)
        {
            switch (k)
            {
                case Keyword.Guard: return "도발";
                case Keyword.Haste: return "신속";
                case Keyword.Rush: return "속공";
                case Keyword.Ward: return "결계";
                case Keyword.Frenzy: return "연격";
                case Keyword.Venom: return "감전";
                case Keyword.Drain: return "흡혈";
                case Keyword.Stealth: return "은신";
                case Keyword.Elusive: return "회피";
                case Keyword.Tough: return "참기";
                case Keyword.FirstStrike: return "선빵";
                case Keyword.Flank: return "우회";
                case Keyword.Pierce: return "관통";
                default: return k.ToString();
            }
        }

        public static string Reminder(Keyword k)
        {
            switch (k)
            {
                case Keyword.Guard: return "적은 이 몬스터를 먼저 공격해야 합니다.";
                case Keyword.Haste: return "낸 턴에 바로 공격할 수 있습니다.";
                case Keyword.Rush: return "낸 턴에 바로 몬스터를 공격할 수 있습니다.";
                case Keyword.Ward: return "처음으로 받는 피해를 막습니다.";
                case Keyword.Frenzy: return "매 턴 두 번 공격할 수 있습니다.";
                case Keyword.Venom: return "이 몬스터에게 피해를 받은 몬스터는 파괴됩니다.";
                case Keyword.Drain: return "이 몬스터가 주는 피해만큼 자신의 영웅이 체력을 회복합니다.";
                case Keyword.Stealth: return "공격하기 전까지 적이 공격하거나 대상으로 지정할 수 없습니다.";
                case Keyword.Elusive: return "주문, 테이머 기술, 등장 효과의 대상이 되지 않습니다.";
                case Keyword.Tough: return "모든 피해를 1 덜 받습니다.";
                case Keyword.FirstStrike: return "공격할 때 먼저 피해를 줍니다. 방어자가 죽으면 반격을 받지 않습니다.";
                case Keyword.Flank: return "도발을 무시하고 공격할 수 있습니다.";
                case Keyword.Pierce: return "공격으로 남은 피해가 적 영웅에게 들어갑니다.";
                default: return "";
            }
        }

        // Glossary entries for terms found in card descriptions, shown in tooltips.
        public static readonly (string name, string text)[] Triggers =
        {
            ("등장", "손에서 낼 때 효과가 발동합니다."),
            ("퇴장", "죽을 때 효과가 발동합니다."),
            ("턴 시작", "자신의 턴이 시작될 때 효과가 발동합니다."),
            ("턴 종료", "자신의 턴이 끝날 때 효과가 발동합니다."),
            ("탐색", "카드 3장 중 1장을 골라 손으로 가져옵니다."),
            ("빙결", "빙결된 몬스터는 주인의 다음 턴에 공격할 수 없습니다."),
            ("침묵", "몬스터의 카드 효과, 키워드, 강화 효과를 없앱니다. 장비는 남습니다."),
        };

        public static string SlotName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "무기";
                case EquipSlot.Armor: return "방어구";
                default: return "장신구";
            }
        }

        public static string SlotText(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "공격력을 올려 줍니다. 착용자가 공격할 때마다 내구도가 1 줄어듭니다.";
                case EquipSlot.Armor: return "내구도만큼 착용자의 체력보다 먼저 피해를 막아 줍니다.";
                default: return "닳지 않습니다.";
            }
        }

        public static string TribeName(Tribe tribe)
        {
            switch (tribe)
            {
                case Tribe.Beast: return "야수";
                case Tribe.Dragon: return "용";
                case Tribe.Elemental: return "정령";
                case Tribe.Construct: return "기계";
                case Tribe.Undead: return "언데드";
                case Tribe.Plant: return "식물";
                case Tribe.Fae: return "요정";
                case Tribe.Aquatic: return "수생";
                default: return "몬스터";
            }
        }

        // The type line on a card: tribe for monsters, "주문" for spells, the slot for equipment.
        public static string TypeLine(CardDef d) =>
            d.IsMonster ? TribeName(d.Tribe) : d.IsSpell ? "주문" : SlotName(d.Slot);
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
