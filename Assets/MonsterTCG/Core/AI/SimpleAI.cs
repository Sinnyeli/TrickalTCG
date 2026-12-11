using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    public enum AiActionKind
    {
        Play,
        Attack,
        Skill,
        Choose,
        EndTurn,
    }

    public sealed class AiAction
    {
        public AiActionKind Kind;
        public Card Card; // card to play, or attacker
        public Entity Target;
        public int Index; // board position or choice index

        public override string ToString() => $"{Kind} {Card} -> {Target} [{Index}]";
    }

    // A greedy rule-based opponent. Good enough to test the system; replace with something
    // smarter later. Call Next() repeatedly and apply each action until it returns EndTurn.
    public static class SimpleAI
    {
        public static List<Card> ChooseMulligan(Player p) => p.Hand.Where(c => c.Def.Cost > 3).ToList();

        public static AiAction Next(Game g, Player me)
        {
            if (g.IsOver || g.Current != me || g.Phase != Phase.Main)
                return new AiAction { Kind = AiActionKind.EndTurn };

            PendingChoice choice = g.PendingChoiceFor(me);
            if (choice != null)
            {
                int best = 0;
                for (int i = 1; i < choice.Options.Count; i++)
                    if (Value(choice.Options[i]) > Value(choice.Options[best]))
                        best = i;
                return new AiAction { Kind = AiActionKind.Choose, Index = best };
            }

            AiAction play = ChoosePlay(g, me);
            if (play != null)
                return play;

            AiAction skill = ChooseSkill(g, me);
            if (skill != null)
                return skill;

            AiAction attack = ChooseAttack(g, me);
            if (attack != null)
                return attack;

            return new AiAction { Kind = AiActionKind.EndTurn };
        }

        // Applies an action to the game. Returns false if the game rejected it.
        public static bool Apply(Game g, Player me, AiAction a)
        {
            switch (a.Kind)
            {
                case AiActionKind.Play:
                    return g.Play(a.Card, a.Index, a.Target);
                case AiActionKind.Attack:
                    return g.Attack(a.Card, a.Target);
                case AiActionKind.Skill:
                    return g.UseSkill(me, a.Target);
                case AiActionKind.Choose:
                    return g.ResolveChoice(me, a.Index);
                default:
                    return g.EndTurn(me);
            }
        }

        // Plays a whole turn instantly (used by tests and simulations).
        public static void PlayTurn(Game g, Player me, int maxActions = 60)
        {
            for (int i = 0; i < maxActions && !g.IsOver && g.Current == me; i++)
            {
                AiAction a = Next(g, me);
                if (a.Kind == AiActionKind.EndTurn || !Apply(g, me, a))
                    break;
            }
            if (!g.IsOver && g.Current == me)
                g.EndTurn(me);
        }

        private static int Value(CardDef d) => d.Cost * 2 + (int)d.Rarity;

        // ---------------------------------------------------------------- cards

        private static AiAction ChoosePlay(Game g, Player me)
        {
            foreach (Card c in me.Hand.OrderByDescending(c => c.Cost).ThenBy(c => c.IsSpell ? 1 : 0).ToList())
            {
                if (!g.CanPlay(c))
                    continue;
                // Keep the bonus mana card until it enables something.
                if (c.Def.Id == Game.SecondPlayerBonusCardId && !me.Hand.Any(o => o != c && o.Cost == me.Mana + 1))
                    continue;
                // Don't waste untargeted board clears on our own board.
                if (c.IsSpell && c.Def.Target == null && HurtsOwnBoardMore(g, me, c))
                    continue;

                Entity target = null;
                if (g.NeedsTarget(c))
                {
                    List<Entity> options = g.ValidTargets(c).ToList();
                    target = BestTarget(g, me, options, HintFor(c.Def.AiHint, c.Def.Target, options, me), c);
                    if (target == null)
                        continue;
                }
                return new AiAction { Kind = AiActionKind.Play, Card = c, Target = target, Index = -1 };
            }
            return null;
        }

        private static bool HurtsOwnBoardMore(Game g, Player me, Card c)
        {
            if (c.Def.Id != "S_WILDFIRE")
                return false;
            int mine = me.Board.Sum(m => m.Attack + m.Health);
            int theirs = g.OpponentOf(me).Board.Sum(m => m.Attack + m.Health);
            return mine >= theirs;
        }

        private static AiHint HintFor(AiHint declared, TargetRule rule, List<Entity> options, Player me)
        {
            if (declared != AiHint.Auto)
                return declared;
            if (rule == TargetRule.FriendlyMonster || rule == TargetRule.FriendlyCharacter)
                return AiHint.Helpful;
            bool anyEnemy = options.Any(o => o.Owner != me);
            bool anyFriend = options.Any(o => o.Owner == me);
            if (anyFriend && !anyEnemy)
                return AiHint.Helpful;
            return AiHint.Harmful;
        }

        private static Entity BestTarget(Game g, Player me, List<Entity> options, AiHint hint, Card card)
        {
            Entity best = null;
            int bestScore = 0;
            foreach (Entity e in options)
            {
                int s = Score(g, me, e, hint, card);
                if (s > bestScore)
                {
                    bestScore = s;
                    best = e;
                }
            }
            return best;
        }

        private static int Score(Game g, Player me, Entity e, AiHint hint, Card card)
        {
            bool mine = e.Owner == me;
            if (hint == AiHint.Harmful)
            {
                if (mine)
                    return 0;
                if (e is Hero)
                    return 4;
                var m = (Card)e;
                return 5 + m.Attack * 2 + m.Health + (m.Has(Keyword.Guard) ? 3 : 0);
            }

            if (!mine)
                return 0;
            if (card != null && card.IsEquipment && e is Card wearer)
            {
                int s = 5 + wearer.Attack + wearer.Health;
                if (wearer.GearIn(card.Def.Slot) != null)
                    s -= 20;
                return s;
            }
            if (e is Hero h)
                return h.IsDamaged ? 3 + (h.MaxHealth - h.Health) : 0;
            var f = (Card)e;
            return 3 + f.Attack + f.Health + (f.IsDamaged ? 3 : 0) + (g.CanAttack(f) ? 2 : 0);
        }

        // ---------------------------------------------------------------- skill

        private static AiAction ChooseSkill(Game g, Player me)
        {
            if (!g.CanUseSkill(me))
                return null;
            TamerSkillDef s = me.Tamer.Skill;
            Entity target = null;
            if (s.Target != null)
            {
                List<Entity> options = g.SkillTargets(me).ToList();
                target = BestTarget(g, me, options, HintFor(s.AiHint, s.Target, options, me), null);
                if (target == null)
                    return null;
            }
            return new AiAction { Kind = AiActionKind.Skill, Target = target };
        }

        // ---------------------------------------------------------------- combat

        private static AiAction ChooseAttack(Game g, Player me)
        {
            Player foe = g.OpponentOf(me);
            List<Card> attackers = me.Board.Where(m => g.CanAttack(m)).ToList();
            if (attackers.Count == 0)
                return null;

            // Lethal check: everything that can hit the hero.
            int faceDamage = attackers
                .Where(a => g.CanAttackTarget(a, foe.Hero))
                .Sum(a => a.Attack * (a.MaxAttacksPerTurn - a.AttacksThisTurn));
            bool lethal = faceDamage >= foe.Hero.Health + foe.Hero.Armor;

            foreach (Card a in attackers.OrderByDescending(a => a.Attack))
            {
                List<Entity> targets = g.AttackTargets(a).ToList();
                if (targets.Count == 0)
                    continue;
                if (lethal && targets.Contains(foe.Hero))
                    return Attack(a, foe.Hero);

                Card bestTrade = null;
                int bestValue = int.MinValue;
                foreach (Card d in targets.OfType<Card>())
                {
                    int v = TradeValue(a, d);
                    if (v > bestValue)
                    {
                        bestValue = v;
                        bestTrade = d;
                    }
                }

                bool heroOpen = targets.Contains(foe.Hero);
                if (bestTrade != null && (bestValue > 0 || !heroOpen))
                    return Attack(a, bestTrade);
                if (heroOpen)
                    return Attack(a, foe.Hero);
            }
            return null;
        }

        private static AiAction Attack(Card a, Entity d) =>
            new AiAction { Kind = AiActionKind.Attack, Card = a, Target = d };

        private static int Worth(Card m) => m.Attack * 2 + m.Health + (m.Has(Keyword.Guard) ? 2 : 0);

        private static int TradeValue(Card a, Card d)
        {
            bool kills = d.HasWard ? false : a.Has(Keyword.Venom) || a.Attack >= d.Health;
            bool dies = !a.HasWard && (d.Has(Keyword.Venom) && d.Attack > 0 || d.Attack >= a.Health);
            if (a.Has(Keyword.FirstStrike) && kills)
                dies = false;
            int v = 0;
            if (kills)
                v += Worth(d) + 2;
            if (dies)
                v -= Worth(a);
            if (!kills && !dies)
                v -= 1;
            if (d.Has(Keyword.Guard))
                v += 1;
            return v;
        }
    }
}
