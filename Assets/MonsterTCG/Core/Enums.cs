namespace MonsterTCG.Core
{
    public enum CardType
    {
        Monster,
        Spell,
        Equipment,
    }

    public enum Rarity
    {
        Common,
        Rare,
        Epic,
        Legendary,
    }

    // Placeholder tribes. Rename or extend freely; nothing depends on specific values
    // except the sample cards in Cards/.
    public enum Tribe
    {
        None,
        Beast,
        Dragon,
        Elemental,
        Construct,
        Undead,
        Plant,
        Fae,
        Aquatic,
    }

    // Every monster has up to one piece of gear per slot.
    // Weapon: adds Attack, loses 1 Durability each time the wearer attacks.
    // Armor: its Durability is Plating that soaks damage before the wearer's Health.
    // Trinket: never wears out.
    public enum EquipSlot
    {
        Weapon,
        Armor,
        Trinket,
    }

    public enum Keyword
    {
        Guard, // Enemies must attack this first.
        Haste, // Can attack the turn it is played.
        Rush, // Can attack monsters the turn it is played.
        Ward, // The first damage it would take is prevented.
        Frenzy, // Can attack twice each turn.
        Venom, // Destroys any monster it damages.
        Drain, // Damage it deals also heals your hero.
        Stealth, // Can't be attacked or targeted by enemies until it attacks.
        Elusive, // Can't be targeted by spells, Tamer skills or Arrival effects.
        Tough, // Takes 1 less damage from every source.
        FirstStrike, // When attacking, strikes first; no retaliation if the defender dies.
        Flank, // Can ignore Guard.
        Pierce, // Excess combat damage hits the enemy hero.
    }

    public enum Zone
    {
        None,
        Deck,
        Hand,
        Board,
        Equipped,
        Graveyard,
        Removed,
    }

    // When an Ability fires. "Self" triggers fire for the monster itself, or for gear when
    // its wearer is the subject. Other triggers listen to the whole game.
    public enum When
    {
        Arrival, // Self: played from hand (monsters).
        LastBreath, // Self: this monster dies (gear: its wearer dies).
        Attacks, // Self: this attacks, before damage. Other = defender.
        AfterAttack, // Self: after this attacked and survived. Other = defender.
        Damaged, // Self: this took damage. Other = damage source, Amount = damage.
        DealtDamage, // Self: this dealt damage. Subject = damaged entity, Amount = damage.
        Kills, // Self: this destroyed a monster with damage. Subject = victim.
        OnEquip, // Gear only: this gear was just equipped. Subject = wearer.
        GearAttached, // Self: this (or the wearer) received a different gear. Other = gear.
        Breaks, // Gear only: this gear broke or was destroyed. Subject = former wearer.
        Drawn, // Self: this card was drawn.
        TurnStart, // Global: start of the owner's turn.
        TurnEnd, // Global: end of the owner's turn.
        AllySummoned, // Global: another friendly monster entered the board. Subject = it.
        AllyDies, // Global: another friendly monster died. Subject = it.
        EnemyDies, // Global: an enemy monster died. Subject = it.
        SpellCast, // Global: its owner cast a spell. Subject = spell.
        AllyEquipped, // Global: its owner equipped gear to any monster. Subject = wearer, Other = gear.
        HeroDamaged, // Global: its owner's hero took damage. Amount = damage.
    }

    public enum Phase
    {
        Mulligan,
        Main,
        GameOver,
    }

    // A hint so the simple AI knows whether to aim a targeted card at friends or foes.
    public enum AiHint
    {
        Auto,
        Harmful,
        Helpful,
    }
}
