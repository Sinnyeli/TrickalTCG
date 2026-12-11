using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    public sealed class PendingChoice
    {
        public Player Player;
        public string Prompt;
        public List<CardDef> Options;
        public Action<CardDef> OnPick;
    }

    // The rules engine. Pure C#: no Unity types, so it can be unit tested and simulated
    // outside the editor. The UI reads state from it and plays back Events.
    public sealed partial class Game
    {
        public const int MaxBoard = 7;
        public const int MaxHand = 10;
        public const int MaxManaCap = 10;
        public const int FirstHandSize = 3;
        public const int SecondHandSize = 4;
        public const string SecondPlayerBonusCardId = "TOKEN_SPARK";

        public readonly Player[] Players = new Player[2];
        public Player Current { get; private set; }
        public Player First { get; private set; }
        public int TurnNumber { get; private set; }
        public Phase Phase { get; private set; } = Phase.Mulligan;
        public Player Winner { get; private set; }
        public bool IsDraw { get; private set; }
        public bool IsOver => Phase == Phase.GameOver;
        public readonly Random Rng;

        private readonly List<GameEvent> events = new List<GameEvent>();
        private readonly List<PendingChoice> choices = new List<PendingChoice>();
        private int nextId = 1;
        private long nextOrder = 1;
        private int triggerDepth;

        // Every log line ever produced, for the history panel and debugging.
        public readonly List<string> History = new List<string>();

        public Game(
            TamerDef tamer0,
            IEnumerable<CardDef> deck0,
            TamerDef tamer1,
            IEnumerable<CardDef> deck1,
            int seed,
            int firstPlayer = -1
        )
        {
            Rng = new Random(seed);
            Players[0] = CreatePlayer(0, tamer0, deck0);
            Players[1] = CreatePlayer(1, tamer1, deck1);
            First = Players[firstPlayer < 0 ? Rng.Next(2) : firstPlayer & 1];
            Current = First;
        }

        private Player CreatePlayer(int index, TamerDef tamer, IEnumerable<CardDef> deck)
        {
            var p = new Player(index, tamer);
            p.Hero = new Hero(tamer) { Id = nextId++, Owner = p };
            foreach (CardDef def in deck)
            {
                Card c = NewCard(def, p);
                c.Zone = Zone.Deck;
                p.Deck.Add(c);
            }
            return p;
        }

        internal Card NewCard(CardDef def, Player owner) =>
            new Card(def, owner, this) { Id = nextId++ };

        public Player OpponentOf(Player p) => Players[1 - p.Index];

        public PendingChoice PendingChoiceFor(Player p) =>
            choices.FirstOrDefault(c => c.Player == p);

        public bool HasPendingChoice => choices.Count > 0;

        public IEnumerable<Entity> AllEntities()
        {
            foreach (Player p in Players)
            {
                yield return p.Hero;
                foreach (Card c in p.Board)
                    yield return c;
            }
        }

        public Entity FindEntity(int id)
        {
            foreach (Player p in Players)
            {
                if (p.Hero.Id == id)
                    return p.Hero;
                foreach (var list in new[] { p.Board, p.Hand, p.Deck, p.Graveyard })
                    foreach (Card c in list)
                    {
                        if (c.Id == id)
                            return c;
                        foreach (Card g in c.EquippedGear)
                            if (g.Id == id)
                                return g;
                    }
            }
            return null;
        }

        // ---------------------------------------------------------------- events

        // Returns and clears the events produced since the last call.
        public List<GameEvent> TakeEvents()
        {
            var list = new List<GameEvent>(events);
            events.Clear();
            return list;
        }

        internal void Emit(EventKind kind, Player player = null, Entity a = null, Entity b = null,
            int amount = 0, int amount2 = 0, string text = null)
        {
            events.Add(new GameEvent
            {
                Kind = kind,
                Player = player,
                A = a,
                B = b,
                Amount = amount,
                Amount2 = amount2,
                Text = text,
            });
        }

        public void Log(string line)
        {
            History.Add(line);
            Emit(EventKind.Log, text: line);
        }

        // ---------------------------------------------------------------- setup

        public void Start()
        {
            foreach (Player p in Players)
                Shuffle(p.Deck);
            Emit(EventKind.GameStarted, First);
            for (int i = 0; i < FirstHandSize; i++)
                DrawRaw(First);
            for (int i = 0; i < SecondHandSize; i++)
                DrawRaw(OpponentOf(First));
            Log($"{First.Name} goes first.");
        }

        // Replace the chosen starting cards. Call once per player; the game begins once both have.
        public bool Mulligan(Player p, IEnumerable<Card> replace)
        {
            if (Phase != Phase.Mulligan || p.MulliganDone)
                return false;
            List<Card> back = (replace ?? Enumerable.Empty<Card>())
                .Where(c => c != null && p.Hand.Contains(c))
                .Distinct()
                .ToList();
            foreach (Card c in back)
                p.Hand.Remove(c);
            for (int i = 0; i < back.Count; i++)
                DrawRaw(p);
            foreach (Card c in back)
            {
                c.Zone = Zone.Deck;
                p.Deck.Insert(Rng.Next(p.Deck.Count + 1), c);
            }
            p.MulliganDone = true;
            if (back.Count > 0)
                Log($"{p.Name} replaced {back.Count} card(s).");
            if (Players.All(x => x.MulliganDone))
                BeginGame();
            return true;
        }

        private void BeginGame()
        {
            Phase = Phase.Main;
            Player second = OpponentOf(First);
            CardDef bonus = CardDb.Find(SecondPlayerBonusCardId);
            if (bonus != null)
                AddToHand(second, bonus);
            Current = First;
            BeginTurn();
        }

        private void DrawRaw(Player p)
        {
            if (p.Deck.Count == 0 || p.Hand.Count >= MaxHand)
                return;
            Card c = p.Deck[0];
            p.Deck.RemoveAt(0);
            c.Zone = Zone.Hand;
            p.Hand.Add(c);
            Emit(EventKind.Drew, p, c);
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ---------------------------------------------------------------- turns

        private void BeginTurn()
        {
            if (IsOver)
                return;
            TurnNumber++;
            Player p = Current;
            p.MaxMana = Math.Min(MaxManaCap, p.MaxMana + 1);
            p.Mana = p.MaxMana;
            p.SkillUsedThisTurn = false;
            p.SpellsCastThisTurn = 0;
            p.CardsPlayedThisTurn = 0;
            p.NextSpellDiscount = 0;
            foreach (Player each in Players)
                foreach (Card m in each.Board)
                {
                    m.usesThisTurn.Clear();
                    foreach (Card g in m.EquippedGear)
                        g.usesThisTurn.Clear();
                    if (each == p)
                        m.AttacksThisTurn = 0;
                }
            Emit(EventKind.TurnStarted, p);
            Log($"--- Turn {TurnNumber}: {p.Name} ---");
            FireGlobal(When.TurnStart, null, null, 0);
            ResolveDeaths();
            if (IsOver)
                return;
            Draw(p);
            ResolveDeaths();
        }

        public bool EndTurn(Player p)
        {
            if (Phase != Phase.Main || p != Current)
                return false;
            // A pending choice is resolved with its first option so the game can't stall.
            PendingChoice pending = PendingChoiceFor(p);
            while (pending != null)
            {
                ResolveChoice(p, 0);
                pending = PendingChoiceFor(p);
            }

            FireGlobal(When.TurnEnd, null, null, 0);
            ResolveDeaths();
            if (IsOver)
                return true;

            foreach (Player each in Players)
                foreach (Card m in each.Board.ToList())
                {
                    ExpireEndOfTurn(m);
                    foreach (Card g in m.EquippedGear.ToList())
                        ExpireEndOfTurn(g);
                    if (each == p && m.Frozen && m.frozenOnTurn < TurnNumber)
                        m.Frozen = false;
                }
            foreach (Player each in Players)
                foreach (Card c in each.Hand)
                    ExpireEndOfTurn(c);
            RefreshStats();
            ResolveDeaths();
            if (IsOver)
                return true;

            Current = OpponentOf(p);
            BeginTurn();
            return true;
        }

        private void ExpireEndOfTurn(Card c)
        {
            foreach (Enchantment e in c.enchantments.ToList())
            {
                if (e.DestroyAtEndOfTurn && c.OnBoard)
                    c.pendingDestroy = true;
                if (e.UntilEndOfTurn)
                    c.enchantments.Remove(e);
            }
        }

        public void Concede(Player p)
        {
            if (IsOver)
                return;
            p.Hero.health = 0;
            CheckGameOver();
        }

        // ---------------------------------------------------------------- drawing

        public Card Draw(Player p)
        {
            if (IsOver)
                return null;
            if (p.Deck.Count == 0)
            {
                p.Fatigue++;
                Emit(EventKind.Fatigue, p, p.Hero, amount: p.Fatigue);
                Log($"{p.Name} is out of cards and takes {p.Fatigue} fatigue damage.");
                DealDamage(null, p.Hero, p.Fatigue);
                CheckGameOver();
                return null;
            }
            Card c = p.Deck[0];
            p.Deck.RemoveAt(0);
            if (p.Hand.Count >= MaxHand)
            {
                c.Zone = Zone.Graveyard;
                p.Graveyard.Add(c);
                Emit(EventKind.Burned, p, c);
                Log($"{p.Name}'s hand is full. {c.Name} burns.");
                return null;
            }
            c.Zone = Zone.Hand;
            p.Hand.Add(c);
            Emit(EventKind.Drew, p, c);
            FireOwn(c, When.Drawn, MakeCtx(c, null));
            return c;
        }

        public Card DrawWhere(Player p, Func<Card, bool> match)
        {
            List<Card> pool = p.Deck.Where(match).ToList();
            if (pool.Count == 0)
                return null;
            Card pick = pool[Rng.Next(pool.Count)];
            p.Deck.Remove(pick);
            p.Deck.Insert(0, pick);
            return Draw(p);
        }

        // ---------------------------------------------------------------- costs

        public int CostOf(Card c)
        {
            int cost = c.Def.Cost + c.CostModifier;
            if (c.Zone == Zone.Hand)
            {
                foreach (Card m in c.Owner.Board)
                {
                    if (!m.IsAlive)
                        continue;
                    foreach (CostAura a in m.ActiveCostAuras)
                        if (a.Applies(m, c))
                            cost += a.Delta;
                    foreach (Card g in m.EquippedGear)
                        foreach (CostAura a in g.Def.CostAuras)
                            if (a.Applies(g, c))
                                cost += a.Delta;
                }
                if (c.IsSpell)
                    cost -= c.Owner.NextSpellDiscount;
            }
            return Math.Max(0, cost);
        }

        // ---------------------------------------------------------------- playing cards

        public bool CanPlay(Card card) => CanPlay(card, out _);

        public bool CanPlay(Card card, out string why)
        {
            why = null;
            if (card == null)
                return Fail("No card.", out why);
            Player p = card.Owner;
            if (Phase != Phase.Main)
                return Fail("The game has not started.", out why);
            if (p != Current)
                return Fail("It's not your turn.", out why);
            if (card.Zone != Zone.Hand)
                return Fail("That card is not in your hand.", out why);
            if (PendingChoiceFor(p) != null)
                return Fail("Finish your choice first.", out why);
            if (CostOf(card) > p.Mana)
                return Fail("Not enough mana.", out why);
            if (card.Def.PlayCondition != null && !card.Def.PlayCondition(this, p))
                return Fail("You can't play that right now.", out why);
            switch (card.Def.Type)
            {
                case CardType.Monster:
                    if (p.BoardFull)
                        return Fail("Your board is full.", out why);
                    break;
                case CardType.Spell:
                    if (card.Def.Target != null && !ValidTargets(card).Any())
                        return Fail("There's no valid target.", out why);
                    break;
                case CardType.Equipment:
                    if (!ValidTargets(card).Any())
                        return Fail("No friendly monster can wear that.", out why);
                    break;
            }
            return true;
        }

        private static bool Fail(string reason, out string why)
        {
            why = reason;
            return false;
        }

        // Does playing this card require choosing a target right now?
        public bool NeedsTarget(Card card)
        {
            switch (card.Def.Type)
            {
                case CardType.Spell:
                    return card.Def.Target != null;
                case CardType.Equipment:
                    return true;
                default:
                    return card.Def.Target != null && ValidTargets(card).Any();
            }
        }

        public string TargetPrompt(Card card)
        {
            if (card.IsEquipment)
                return $"Choose a monster to equip ({card.Def.Slot})";
            return card.Def.Target?.Prompt ?? "Choose a target";
        }

        public IEnumerable<Entity> ValidTargets(Card card)
        {
            Player p = card.Owner;
            if (card.IsEquipment)
            {
                foreach (Card m in p.Board)
                    if (m.IsAlive && CanWear(card.Def, m) && (card.Def.Target == null || card.Def.Target.Allow(p, m)))
                        yield return m;
                yield break;
            }
            if (card.Def.Target == null)
                yield break;
            foreach (Entity e in AllEntities())
                if (IsTargetable(p, e, true) && card.Def.Target.Allow(p, e))
                    yield return e;
        }

        public bool CanWear(CardDef gear, Card monster) =>
            gear.IsEquipment && monster.IsMonster && monster.HasSlot(gear.Slot);

        // Basic targeting rules shared by cards and Tamer skills.
        public bool IsTargetable(Player chooser, Entity e, bool byAbility)
        {
            if (e is Hero h)
                return !h.IsDead;
            if (!(e is Card c) || !c.IsAlive)
                return false;
            if (c.Owner != chooser && c.InStealth)
                return false;
            if (byAbility && c.Has(Keyword.Elusive))
                return false;
            return true;
        }

        // Play a card from hand. boardIndex positions a monster (-1 = rightmost).
        // target is required when NeedsTarget(card) is true.
        public bool Play(Card card, int boardIndex = -1, Entity target = null) =>
            Play(card, boardIndex, target, out _);

        public bool Play(Card card, int boardIndex, Entity target, out string why)
        {
            if (!CanPlay(card, out why))
                return false;
            Player p = card.Owner;
            bool needsTarget = NeedsTarget(card);
            if (needsTarget)
            {
                if (target == null || !ValidTargets(card).Contains(target))
                    return Fail("Choose a valid target.", out why);
            }
            else
            {
                target = null;
            }

            int cost = CostOf(card);
            p.Mana -= cost;
            if (card.IsSpell)
                p.NextSpellDiscount = 0;
            p.Hand.Remove(card);
            p.CardsPlayedThisTurn++;
            card.Zone = Zone.None;
            Emit(EventKind.CardPlayed, p, card, target);

            switch (card.Def.Type)
            {
                case CardType.Monster:
                    Log(target != null ? $"{p.Name} plays {card.Name} targeting {target.Name}." : $"{p.Name} plays {card.Name}.");
                    PlaceOnBoard(card, p, boardIndex);
                    Ctx arrival = MakeCtx(card, card);
                    arrival.Target = target;
                    FireOwn(card, When.Arrival, arrival);
                    FireGlobal(When.AllySummoned, card, null, 0);
                    break;

                case CardType.Spell:
                    Log(target != null ? $"{p.Name} casts {card.Name} on {target.Name}." : $"{p.Name} casts {card.Name}.");
                    Ctx ctx = MakeCtx(card, null);
                    ctx.Target = target;
                    card.Def.SpellEffect?.Invoke(ctx);
                    card.Zone = Zone.Graveyard;
                    p.Graveyard.Add(card);
                    p.SpellsCastThisTurn++;
                    FireGlobal(When.SpellCast, card, null, 0);
                    break;

                case CardType.Equipment:
                    Log($"{p.Name} equips {card.Name} to {target.Name}.");
                    Equip(card, (Card)target);
                    break;
            }
            ResolveDeaths();
            return true;
        }

        // ---------------------------------------------------------------- Tamer skill

        public bool CanUseSkill(Player p) => CanUseSkill(p, out _);

        public bool CanUseSkill(Player p, out string why)
        {
            TamerSkillDef s = p.Tamer.Skill;
            why = null;
            if (s == null)
                return Fail("No skill.", out why);
            if (Phase != Phase.Main || p != Current)
                return Fail("It's not your turn.", out why);
            if (PendingChoiceFor(p) != null)
                return Fail("Finish your choice first.", out why);
            if (p.SkillUsedThisTurn)
                return Fail("Already used this turn.", out why);
            if (p.Mana < s.Cost)
                return Fail("Not enough mana.", out why);
            if (s.CanUse != null && !s.CanUse(this, p))
                return Fail("You can't use that right now.", out why);
            if (s.Target != null && !SkillTargets(p).Any())
                return Fail("There's no valid target.", out why);
            return true;
        }

        public IEnumerable<Entity> SkillTargets(Player p)
        {
            TargetRule rule = p.Tamer.Skill?.Target;
            if (rule == null)
                yield break;
            foreach (Entity e in AllEntities())
                if (IsTargetable(p, e, true) && rule.Allow(p, e))
                    yield return e;
        }

        public bool UseSkill(Player p, Entity target = null)
        {
            if (!CanUseSkill(p))
                return false;
            TamerSkillDef s = p.Tamer.Skill;
            if (s.Target != null && (target == null || !SkillTargets(p).Contains(target)))
                return false;
            p.Mana -= s.Cost;
            p.SkillUsedThisTurn = true;
            Emit(EventKind.SkillUsed, p, p.Hero, target);
            Log(target != null ? $"{p.Name} uses {s.Name} on {target.Name}." : $"{p.Name} uses {s.Name}.");
            var ctx = new Ctx { Game = this, Controller = p, Target = s.Target != null ? target : null };
            s.Effect?.Invoke(ctx);
            ResolveDeaths();
            return true;
        }

        // ---------------------------------------------------------------- choices

        public void OfferChoice(Player p, string prompt, List<CardDef> options, Action<CardDef> onPick)
        {
            if (options == null || options.Count == 0)
                return;
            choices.Add(new PendingChoice { Player = p, Prompt = prompt, Options = options, OnPick = onPick });
            Emit(EventKind.ChoiceOffered, p);
        }

        public bool ResolveChoice(Player p, int index)
        {
            PendingChoice c = PendingChoiceFor(p);
            if (c == null || index < 0 || index >= c.Options.Count)
                return false;
            choices.Remove(c);
            c.OnPick?.Invoke(c.Options[index]);
            ResolveDeaths();
            return true;
        }

        // ---------------------------------------------------------------- attacking

        public bool CanAttack(Card attacker) => CanAttack(attacker, out _);

        public bool CanAttack(Card a, out string why)
        {
            why = null;
            if (Phase != Phase.Main)
                return Fail("The game has not started.", out why);
            if (a == null || !a.IsAlive || !a.IsMonster)
                return Fail("That can't attack.", out why);
            if (a.Owner != Current)
                return Fail("It's not your turn.", out why);
            if (PendingChoiceFor(a.Owner) != null)
                return Fail("Finish your choice first.", out why);
            if (a.Frozen)
                return Fail("It's frozen.", out why);
            if (a.Attack <= 0)
                return Fail("It has no Attack.", out why);
            if (a.AttacksThisTurn >= a.MaxAttacksPerTurn)
                return Fail("It already attacked this turn.", out why);
            if (a.IsSummoningSick && !a.Has(Keyword.Haste) && !a.Has(Keyword.Rush))
                return Fail("It needs a turn to get ready.", out why);
            return true;
        }

        public bool CanAttackTarget(Card a, Entity d) => CanAttackTarget(a, d, out _);

        public bool CanAttackTarget(Card a, Entity d, out string why)
        {
            if (!CanAttack(a, out why))
                return false;
            if (d == null || d.Owner == a.Owner)
                return Fail("Attack an enemy.", out why);
            if (d is Card dc)
            {
                if (!dc.IsAlive)
                    return Fail("That target is gone.", out why);
                if (dc.InStealth)
                    return Fail("You can't see that monster.", out why);
            }
            else if (d is Hero h)
            {
                if (h.IsDead)
                    return Fail("That target is gone.", out why);
                if (a.IsSummoningSick && !a.Has(Keyword.Haste))
                    return Fail("Rush monsters can't attack heroes the turn they arrive.", out why);
            }
            if (!a.Has(Keyword.Flank) && !(d is Card g && g.Has(Keyword.Guard)) && HasGuard(OpponentOf(a.Owner)))
                return Fail("A monster with Guard is in the way.", out why);
            return true;
        }

        public bool HasGuard(Player p) => p.Board.Any(m => m.IsAlive && !m.InStealth && m.Has(Keyword.Guard));

        public IEnumerable<Entity> AttackTargets(Card a)
        {
            Player foe = OpponentOf(a.Owner);
            if (CanAttackTarget(a, foe.Hero))
                yield return foe.Hero;
            foreach (Card m in foe.Board.ToList())
                if (CanAttackTarget(a, m))
                    yield return m;
        }

        public bool Attack(Card a, Entity d) => Attack(a, d, out _);

        public bool Attack(Card a, Entity d, out string why)
        {
            if (!CanAttackTarget(a, d, out why))
                return false;
            ResolveCombat(a, d);
            ResolveDeaths();
            return true;
        }

        // ---------------------------------------------------------------- sandbox helpers
        // Used by tests and the in-game debug panel. Not part of normal play.

        public void CheatSetMana(Player p, int mana, int maxMana)
        {
            p.MaxMana = Math.Max(0, Math.Min(MaxManaCap, maxMana));
            p.Mana = Math.Max(0, mana);
            Emit(EventKind.Buffed, p, p.Hero);
        }

        // Lets a monster attack right away (clears summoning sickness, freeze and used attacks).
        public void CheatReady(Card m)
        {
            if (m == null || !m.OnBoard)
                return;
            m.summonedOnTurn = -1;
            m.AttacksThisTurn = 0;
            m.Frozen = false;
            Emit(EventKind.Buffed, m.Owner, m);
        }

        public void CheatSetHeroHealth(Player p, int health)
        {
            p.Hero.health = Math.Max(1, health);
            p.Hero.maxHealth = Math.Max(p.Hero.maxHealth, p.Hero.health);
            Emit(EventKind.Buffed, p, p.Hero);
        }

        public void CheatSkipMulligan()
        {
            foreach (Player p in Players)
                if (!p.MulliganDone)
                    Mulligan(p, null);
        }

        // ---------------------------------------------------------------- end of game

        internal void CheckGameOver()
        {
            if (IsOver)
                return;
            bool dead0 = Players[0].Hero.IsDead,
                dead1 = Players[1].Hero.IsDead;
            if (!dead0 && !dead1)
                return;
            Phase = Phase.GameOver;
            choices.Clear();
            if (dead0 && dead1)
            {
                IsDraw = true;
                Log("Both heroes fall. It's a draw!");
            }
            else
            {
                Winner = dead0 ? Players[1] : Players[0];
                Log($"{Winner.Name} wins!");
            }
            Emit(EventKind.GameOver, Winner);
        }
    }
}
