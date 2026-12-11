namespace MonsterTCG.Core
{
    public enum EventKind
    {
        GameStarted,
        TurnStarted, // Player
        Drew, // Player, A = card
        Burned, // Player, A = card (hand full)
        Fatigue, // Player, Amount
        CardPlayed, // Player, A = card
        Summoned, // Player, A = monster
        Attacked, // A = attacker, B = defender
        Damaged, // A = target, B = source, Amount
        WardBroken, // A = monster
        Plated, // A = monster, B = armor gear, Amount absorbed
        ArmorAbsorbed, // A = hero, Amount
        Healed, // A = target, Amount
        Died, // A = monster
        Equipped, // A = gear, B = wearer
        GearBroken, // A = gear, B = former wearer
        Buffed, // A = target, Amount = attack, Amount2 = health
        Frozen, // A = target
        Silenced, // A = target
        Returned, // A = card back to hand
        Transformed, // A = card
        SkillUsed, // Player
        ArmorGained, // A = hero, Amount
        CardCreated, // Player, A = card put in hand
        ChoiceOffered, // Player
        Triggered, // A = source card, Text = trigger name (for a small flash in the UI)
        GameOver, // Player = winner (null = draw)
        Log, // Text
    }

    public sealed class GameEvent
    {
        public EventKind Kind;
        public Player Player;
        public Entity A;
        public Entity B;
        public int Amount;
        public int Amount2;
        public string Text;

        public override string ToString() =>
            $"{Kind} {Player} {A} {B} {Amount} {Amount2} {Text}".Trim();
    }
}
