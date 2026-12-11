using System;
using System.Collections.Generic;

namespace MonsterTCG.Core
{
    // An effect is just code that runs against a context. Card scripts compose them with the
    // helpers in Effects.cs (E.Damage, E.Buff, ...), or write a lambda for one-offs.
    public delegate void Effect(Ctx c);

    // Picks the entities an effect applies to. See Selectors.cs (S.Target, S.EnemyMonsters, ...).
    public delegate IEnumerable<Entity> Selector(Ctx c);

    // Everything an effect needs to know about why it is running.
    public sealed class Ctx
    {
        public Game Game;

        // The card that owns the ability or spell (a monster, a gear piece or a spell).
        public Card Source;

        // The player the effect works for.
        public Player Controller;

        // The monster the effect is "about": the monster itself, or the wearer if Source is gear.
        public Card Host;

        // A target chosen by the player while playing the card or using a Tamer skill.
        public Entity Target;

        // Event data (see the comments on When).
        public Entity Subject;
        public Entity Other;
        public int Amount;

        public Player Opponent => Game.OpponentOf(Controller);

        public Ctx Clone() => (Ctx)MemberwiseClone();
    }

    public sealed class Ability
    {
        public When When;
        public Func<Ctx, bool> Condition;
        public Effect Effect;

        // 0 means unlimited.
        public int MaxPerTurn;

        public Ability(When when, Effect effect, Func<Ctx, bool> condition = null, int maxPerTurn = 0)
        {
            When = when;
            Effect = effect;
            Condition = condition;
            MaxPerTurn = maxPerTurn;
        }
    }

    // A continuous stat/keyword bonus. For a monster, Host is the monster; for gear, Host is the
    // wearer. Applies(host, candidate) decides which monsters receive the bonus.
    public sealed class Aura
    {
        public Func<Card, Card, bool> Applies;
        public int Attack;
        public int Health;
        public Keyword[] Keywords = Array.Empty<Keyword>();
    }

    // A continuous cost change for cards in the owner's hand while the source is in play.
    public sealed class CostAura
    {
        public Func<Card, Card, bool> Applies; // (source, cardInHand)
        public int Delta;
    }

    // Which entities may be chosen as the target of a card or Tamer skill.
    public sealed class TargetRule
    {
        public string Prompt;
        public Func<Player, Entity, bool> Allow; // (chooser, candidate)

        public TargetRule(string prompt, Func<Player, Entity, bool> allow)
        {
            Prompt = prompt;
            Allow = allow;
        }

        public TargetRule Where(Func<Entity, bool> extra, string prompt = null) =>
            new TargetRule(prompt ?? Prompt, (p, e) => Allow(p, e) && extra(e));

        public static readonly TargetRule AnyCharacter = new TargetRule(
            "Choose a character",
            (p, e) => true
        );
        public static readonly TargetRule EnemyCharacter = new TargetRule(
            "Choose an enemy",
            (p, e) => e.Owner != p
        );
        public static readonly TargetRule FriendlyCharacter = new TargetRule(
            "Choose a friendly character",
            (p, e) => e.Owner == p
        );
        public static readonly TargetRule AnyMonster = new TargetRule(
            "Choose a monster",
            (p, e) => e is Card
        );
        public static readonly TargetRule EnemyMonster = new TargetRule(
            "Choose an enemy monster",
            (p, e) => e is Card && e.Owner != p
        );
        public static readonly TargetRule FriendlyMonster = new TargetRule(
            "Choose a friendly monster",
            (p, e) => e is Card && e.Owner == p
        );
    }

    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public string Text = "";
        public CardType Type;
        public Rarity Rarity = Rarity.Common;
        public int Cost;
        public bool Collectible = true;

        // Monster stats. For equipment: the bonus given to the wearer.
        public int Attack;
        public int Health;
        public Tribe Tribe = Tribe.None;
        public List<Keyword> Keywords = new List<Keyword>();

        // Monster: which gear slots it has. Default: all three.
        public List<EquipSlot> Slots = new List<EquipSlot>
        {
            EquipSlot.Weapon,
            EquipSlot.Armor,
            EquipSlot.Trinket,
        };

        // Equipment only.
        public EquipSlot Slot;
        public int Durability; // 0 = never wears out.
        public bool SavesWearer; // The first time the wearer would die, it survives at 1 Health and this breaks.

        // Spells: the effect. Monsters use Abilities (When.Arrival) instead.
        public Effect SpellEffect;

        // Spells: required target (null = untargeted).
        // Monsters: optional Arrival target (skipped if nothing is valid).
        // Equipment: an extra filter on which friendly monster may wear it.
        public TargetRule Target;
        public AiHint AiHint = AiHint.Auto;
        public Func<Game, Player, bool> PlayCondition; // Extra requirement to play, e.g. "needs a weapon".

        public List<Ability> Abilities = new List<Ability>();
        public List<Aura> Auras = new List<Aura>();
        public List<CostAura> CostAuras = new List<CostAura>();

        // Optional image name, loaded from Resources/MonsterTCG/Art/<ArtKey>. Defaults to Id.
        public string ArtKey;

        public bool IsMonster => Type == CardType.Monster;
        public bool IsSpell => Type == CardType.Spell;
        public bool IsEquipment => Type == CardType.Equipment;

        public bool HasAbility(When when)
        {
            foreach (Ability a in Abilities)
                if (a.When == when)
                    return true;
            return false;
        }

        public override string ToString() => Name;
    }

    public sealed class TamerSkillDef
    {
        public string Name;
        public string Text;
        public int Cost = 2;
        public TargetRule Target; // null = untargeted
        public AiHint AiHint = AiHint.Auto;
        public Effect Effect;
        public Func<Game, Player, bool> CanUse; // extra requirement (e.g. board not full)
    }

    // The player's hero. "Tamer" is a placeholder name.
    public sealed class TamerDef
    {
        public string Id;
        public string Name;
        public string Text;
        public int Health = 30;
        public TamerSkillDef Skill;
        public string ArtKey;
    }
}
