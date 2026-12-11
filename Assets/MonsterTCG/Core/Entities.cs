using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    // Anything that can be targeted or damaged: a hero or a card.
    public abstract class Entity
    {
        public int Id { get; internal set; }
        public Player Owner { get; internal set; }
        public abstract string Name { get; }
        public abstract int Attack { get; }
        public abstract int Health { get; }
        public abstract int MaxHealth { get; }
        public bool IsDamaged => Health < MaxHealth;
        public override string ToString() => Name;
    }

    public sealed class Hero : Entity
    {
        public TamerDef Def { get; }
        internal int health;
        internal int maxHealth;
        public int Armor { get; internal set; }

        internal Hero(TamerDef def)
        {
            Def = def;
            health = maxHealth = def.Health;
        }

        public override string Name => Def.Name;
        public override int Attack => 0;
        public override int Health => health;
        public override int MaxHealth => maxHealth;
        public bool IsDead => health <= 0;
    }

    // A stat or keyword change applied to a monster or a gear piece.
    public sealed class Enchantment
    {
        public int Attack;
        public int Health;
        public List<Keyword> Keywords = new List<Keyword>();
        public bool UntilEndOfTurn;
        public bool DestroyAtEndOfTurn;
        public string Source;
    }

    public sealed class Card : Entity
    {
        public CardDef Def { get; internal set; }
        public Zone Zone { get; internal set; }
        internal Game game;

        // Monotonic order of entering play; triggers resolve in this order.
        internal long playOrder;

        // ---------- cost ----------
        public int CostModifier { get; internal set; }

        // ---------- monster state ----------
        internal int baseAttack;
        internal int baseHealth;
        internal int currentHealth;
        internal int lastMaxHealth;
        internal readonly List<Enchantment> enchantments = new List<Enchantment>();
        internal readonly Dictionary<EquipSlot, Card> gear = new Dictionary<EquipSlot, Card>();
        public bool Silenced { get; internal set; }
        public bool Frozen { get; internal set; }
        internal int frozenOnTurn;
        public bool HasWard { get; internal set; }
        public bool InStealth { get; internal set; }
        public int AttacksThisTurn { get; internal set; }
        internal int summonedOnTurn;
        internal bool pendingDestroy;
        internal Entity killer;
        internal int lastBoardIndex;
        internal readonly Dictionary<Ability, int> usesThisTurn = new Dictionary<Ability, int>();

        // ---------- gear state ----------
        public Card Wearer { get; internal set; }
        public int Durability { get; internal set; }
        internal int gearBonusAttack;
        internal int gearBonusHealth;

        internal Card(CardDef def, Player owner, Game game)
        {
            Def = def;
            Owner = owner;
            this.game = game;
            ResetToDefinition();
        }

        internal void ResetToDefinition()
        {
            baseAttack = Def.Attack;
            baseHealth = Def.Health;
            currentHealth = baseHealth;
            lastMaxHealth = baseHealth;
            enchantments.Clear();
            Silenced = false;
            Frozen = false;
            HasWard = false;
            InStealth = false;
            AttacksThisTurn = 0;
            pendingDestroy = false;
            killer = null;
            Durability = Def.Durability;
            gearBonusAttack = 0;
            gearBonusHealth = 0;
            usesThisTurn.Clear();
        }

        public override string Name => Def.Name;
        public bool IsMonster => Def.IsMonster;
        public bool IsSpell => Def.IsSpell;
        public bool IsEquipment => Def.IsEquipment;
        public bool OnBoard => Zone == Zone.Board;
        public bool IsDead => OnBoard && (currentHealth <= 0 || pendingDestroy);
        public bool IsAlive => OnBoard && !IsDead;
        public Tribe Tribe => Def.Tribe;
        public int Cost => game.CostOf(this);
        public IEnumerable<Enchantment> Enchantments => enchantments;

        public IReadOnlyDictionary<EquipSlot, Card> Gear => gear;
        public IEnumerable<Card> EquippedGear => Slots().Where(gear.ContainsKey).Select(s => gear[s]);

        public IEnumerable<EquipSlot> Slots() => Def.Slots;

        public bool HasSlot(EquipSlot slot) => Def.Slots.Contains(slot);

        public Card GearIn(EquipSlot slot) => gear.TryGetValue(slot, out Card g) ? g : null;

        // ---------- computed stats ----------
        public override int Attack
        {
            get
            {
                if (IsEquipment)
                    return Math.Max(0, Def.Attack + gearBonusAttack + EnchantAttack());
                if (!IsMonster)
                    return 0;
                int a = baseAttack + EnchantAttack();
                foreach (Card g in EquippedGear)
                    a += g.Attack;
                if (OnBoard)
                    a += game.AuraAttack(this);
                return Math.Max(0, a);
            }
        }

        public override int MaxHealth
        {
            get
            {
                if (IsEquipment)
                    return Def.Health + gearBonusHealth + EnchantHealth();
                if (!IsMonster)
                    return 0;
                int h = baseHealth + EnchantHealth();
                foreach (Card g in EquippedGear)
                    h += g.MaxHealth;
                if (OnBoard)
                    h += game.AuraHealth(this);
                return Math.Max(1, h);
            }
        }

        public override int Health => IsMonster ? (OnBoard ? currentHealth : MaxHealth) : MaxHealth;

        public int BaseAttack => baseAttack;
        public int BaseHealth => baseHealth;

        private int EnchantAttack()
        {
            int a = 0;
            foreach (Enchantment e in enchantments)
                a += e.Attack;
            return a;
        }

        private int EnchantHealth()
        {
            int h = 0;
            foreach (Enchantment e in enchantments)
                h += e.Health;
            return h;
        }

        public bool Has(Keyword k)
        {
            if (!IsMonster)
                return !Silenced && Def.Keywords.Contains(k);
            if (!Silenced && Def.Keywords.Contains(k))
                return true;
            foreach (Enchantment e in enchantments)
                if (e.Keywords.Contains(k))
                    return true;
            foreach (Card g in EquippedGear)
                if (g.Def.Keywords.Contains(k) || g.enchantments.Any(e => e.Keywords.Contains(k)))
                    return true;
            return OnBoard && game.AuraHasKeyword(this, k);
        }

        public IEnumerable<Keyword> AllKeywords()
        {
            foreach (Keyword k in Enum.GetValues(typeof(Keyword)))
                if (Has(k))
                    yield return k;
        }

        public bool IsSummoningSick => OnBoard && summonedOnTurn == game.TurnNumber;

        public int MaxAttacksPerTurn => Has(Keyword.Frenzy) ? 2 : 1;

        public bool DidAttackThisTurn => AttacksThisTurn > 0;

        // Abilities that are currently live (silence switches off a monster's own text).
        internal IEnumerable<Ability> ActiveAbilities => Silenced ? Enumerable.Empty<Ability>() : Def.Abilities;
        internal IEnumerable<Aura> ActiveAuras => Silenced ? Enumerable.Empty<Aura>() : Def.Auras;
        internal IEnumerable<CostAura> ActiveCostAuras => Silenced ? Enumerable.Empty<CostAura>() : Def.CostAuras;
    }

    public sealed class Player
    {
        public int Index { get; }
        public string Name { get; internal set; }
        public Hero Hero { get; internal set; }
        public TamerDef Tamer { get; }
        public readonly List<Card> Deck = new List<Card>();
        public readonly List<Card> Hand = new List<Card>();
        public readonly List<Card> Board = new List<Card>();
        public readonly List<Card> Graveyard = new List<Card>();

        public int Mana { get; internal set; }
        public int MaxMana { get; internal set; }
        public int Fatigue { get; internal set; }
        public bool SkillUsedThisTurn { get; internal set; }
        public bool MulliganDone { get; internal set; }
        public int SpellsCastThisTurn { get; internal set; }
        public int CardsPlayedThisTurn { get; internal set; }

        // One-shot discount for the next spell played this turn (e.g. "Your next spell costs 2 less").
        public int NextSpellDiscount { get; internal set; }

        internal Player(int index, TamerDef tamer)
        {
            Index = index;
            Tamer = tamer;
            Name = tamer.Name;
        }

        public IEnumerable<Card> LiveMonsters => Board.Where(c => c.IsAlive);

        public bool BoardFull => Board.Count >= Game.MaxBoard;

        public override string ToString() => $"P{Index + 1} ({Name})";
    }
}
