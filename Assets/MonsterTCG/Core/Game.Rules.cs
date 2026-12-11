using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTCG.Core
{
    public sealed partial class Game
    {
        private const int MaxTriggerDepth = 40;
        private bool resolvingDeaths;
        private bool refreshingStats;

        // ================================================================ triggers

        internal Ctx MakeCtx(Card source, Card host) =>
            new Ctx { Game = this, Source = source, Controller = source.Owner, Host = host };

        // Run one card's own abilities for a trigger (no gear).
        internal void FireOwn(Card card, When when, Ctx ctx)
        {
            IEnumerable<Ability> abilities = card.IsEquipment ? card.Def.Abilities : card.ActiveAbilities;
            foreach (Ability a in abilities.Where(a => a.When == when).ToList())
            {
                Ctx c = ctx.Clone();
                c.Source = card;
                c.Controller = card.Owner;
                RunAbility(card, a, c);
                if (IsOver)
                    return;
            }
        }

        // A "self" trigger on a monster: its own abilities, then each of its gear's.
        internal void FireSelf(Card monster, When when, Entity subject = null, Entity other = null, int amount = 0)
        {
            if (monster == null || IsOver)
                return;
            var ctx = new Ctx
            {
                Game = this,
                Host = monster,
                Subject = subject ?? monster,
                Other = other,
                Amount = amount,
            };
            FireOwn(monster, when, ctx);
            foreach (Card g in monster.EquippedGear.ToList())
            {
                if (when == When.GearAttached && other == g)
                    continue; // A new piece doesn't react to itself being attached.
                FireOwn(g, when, ctx);
            }
        }

        // A game-wide trigger: every live monster (and its gear) that cares about it.
        internal void FireGlobal(When when, Entity subject, Entity other, int amount)
        {
            if (IsOver)
                return;
            List<Card> listeners = Players
                .SelectMany(p => p.Board)
                .Where(m => m.IsAlive)
                .OrderBy(m => m.playOrder)
                .ToList();
            foreach (Card m in listeners)
            {
                if (!m.IsAlive || !Relevant(when, m, subject))
                    continue;
                var ctx = new Ctx
                {
                    Game = this,
                    Host = m,
                    Subject = subject,
                    Other = other,
                    Amount = amount,
                };
                FireOwn(m, when, ctx);
                foreach (Card g in m.EquippedGear.ToList())
                    FireOwn(g, when, ctx);
                if (IsOver)
                    return;
            }
        }

        private bool Relevant(When when, Card host, Entity subject)
        {
            switch (when)
            {
                case When.TurnStart:
                case When.TurnEnd:
                    return host.Owner == Current;
                case When.AllySummoned:
                case When.AllyDies:
                    return subject != null && subject.Owner == host.Owner && subject != host;
                case When.EnemyDies:
                    return subject != null && subject.Owner != host.Owner;
                case When.SpellCast:
                case When.AllyEquipped:
                case When.HeroDamaged:
                    return subject != null && subject.Owner == host.Owner;
                default:
                    return false;
            }
        }

        private void RunAbility(Card source, Ability a, Ctx ctx)
        {
            if (a.Effect == null || triggerDepth >= MaxTriggerDepth)
                return;
            if (a.MaxPerTurn > 0)
            {
                source.usesThisTurn.TryGetValue(a, out int used);
                if (used >= a.MaxPerTurn)
                    return;
            }
            if (a.Condition != null && !a.Condition(ctx))
                return;
            if (a.MaxPerTurn > 0)
            {
                source.usesThisTurn.TryGetValue(a, out int used);
                source.usesThisTurn[a] = used + 1;
            }
            Emit(EventKind.Triggered, source.Owner, source, text: a.When.ToString());
            triggerDepth++;
            try
            {
                a.Effect(ctx);
            }
            finally
            {
                triggerDepth--;
            }
        }

        // ================================================================ auras & stats

        private IEnumerable<(Card host, Aura aura)> LiveAuras()
        {
            foreach (Player p in Players)
                foreach (Card m in p.Board)
                {
                    if (m.pendingDestroy || m.currentHealth <= 0)
                        continue;
                    foreach (Aura a in m.ActiveAuras)
                        yield return (m, a);
                    foreach (Card g in m.EquippedGear)
                        foreach (Aura a in g.Def.Auras)
                            yield return (m, a);
                }
        }

        // Aura Applies() functions must only look at identity, owner and tribe, never at
        // Attack/Health/Has(): those read auras and would recurse.
        internal int AuraAttack(Card m)
        {
            int total = 0;
            foreach (var (host, aura) in LiveAuras())
                if (aura.Attack != 0 && aura.Applies(host, m))
                    total += aura.Attack;
            return total;
        }

        internal int AuraHealth(Card m)
        {
            int total = 0;
            foreach (var (host, aura) in LiveAuras())
                if (aura.Health != 0 && aura.Applies(host, m))
                    total += aura.Health;
            return total;
        }

        internal bool AuraHasKeyword(Card m, Keyword k)
        {
            foreach (var (host, aura) in LiveAuras())
                if (aura.Keywords.Contains(k) && aura.Applies(host, m))
                    return true;
            return false;
        }

        // Keeps current Health in step with Max Health. Gaining max Health also heals by the same
        // amount; losing it only lowers current Health if it is now above the max (so losing an
        // aura or a piece of gear never kills a monster by itself).
        public void RefreshStats()
        {
            if (refreshingStats)
                return;
            refreshingStats = true;
            try
            {
                foreach (Player p in Players)
                    foreach (Card m in p.Board)
                    {
                        int max = m.MaxHealth;
                        int diff = max - m.lastMaxHealth;
                        if (diff > 0)
                            m.currentHealth += diff;
                        else if (m.currentHealth > max)
                            m.currentHealth = max;
                        m.lastMaxHealth = max;
                    }
            }
            finally
            {
                refreshingStats = false;
            }
        }

        // ================================================================ board

        internal void PlaceOnBoard(Card c, Player p, int index)
        {
            if (index < 0 || index > p.Board.Count)
                index = p.Board.Count;
            c.Owner = p;
            c.Zone = Zone.Board;
            p.Board.Insert(index, c);
            c.playOrder = nextOrder++;
            c.summonedOnTurn = TurnNumber;
            c.AttacksThisTurn = 0;
            c.pendingDestroy = false;
            c.killer = null;
            c.Frozen = false;
            c.currentHealth = c.MaxHealth;
            c.lastMaxHealth = c.currentHealth;
            c.HasWard = c.Has(Keyword.Ward);
            c.InStealth = c.Has(Keyword.Stealth);
            Emit(EventKind.Summoned, p, c);
            RefreshStats();
        }

        // Summon a monster that wasn't played from hand (no Arrival).
        public Card Summon(CardDef def, Player p, int index = -1)
        {
            if (def == null || !def.IsMonster || p.BoardFull || IsOver)
                return null;
            Card c = NewCard(def, p);
            PlaceOnBoard(c, p, index);
            Log($"{p.Name} summons {c.Name}.");
            FireGlobal(When.AllySummoned, c, null, 0);
            return c;
        }

        // Board index just to the right of a monster (or where it stood before it died).
        public int IndexRightOf(Card host)
        {
            if (host == null)
                return -1;
            int i = host.Owner.Board.IndexOf(host);
            return i >= 0 ? i + 1 : Math.Min(host.lastBoardIndex, host.Owner.Board.Count);
        }

        public IEnumerable<Card> Adjacent(Card m)
        {
            if (m == null || !m.OnBoard)
                yield break;
            List<Card> b = m.Owner.Board;
            int i = b.IndexOf(m);
            if (i > 0 && b[i - 1].IsAlive)
                yield return b[i - 1];
            if (i < b.Count - 1 && b[i + 1].IsAlive)
                yield return b[i + 1];
        }

        // ================================================================ damage & healing

        // Deals damage and returns how much was actually dealt (including damage soaked by Plating).
        public int DealDamage(Entity source, Entity target, int amount, bool combat = false)
        {
            if (amount <= 0 || target == null || IsOver)
                return 0;
            Card src = source as Card;
            Card srcMonster = src == null ? null : src.IsEquipment ? src.Wearer : src.IsMonster ? src : null;
            bool venom = SourceHas(src, Keyword.Venom);
            bool drain = SourceHas(src, Keyword.Drain);
            int total;

            if (target is Hero h)
            {
                if (h.IsDead)
                    return 0;
                int absorbed = Math.Min(h.Armor, amount);
                h.Armor -= absorbed;
                if (absorbed > 0)
                    Emit(EventKind.ArmorAbsorbed, h.Owner, h, amount: absorbed);
                h.health -= amount - absorbed;
                total = amount;
                Emit(EventKind.Damaged, h.Owner, h, source, amount);
                Log($"{h.Name} takes {amount} damage{From(source)}.");
                FireGlobal(When.HeroDamaged, h, source, amount);
            }
            else if (target is Card m && m.IsMonster && m.OnBoard)
            {
                if (m.HasWard)
                {
                    m.HasWard = false;
                    Emit(EventKind.WardBroken, m.Owner, m);
                    Log($"{m.Name}'s Ward absorbs the hit.");
                    return 0;
                }
                if (m.Has(Keyword.Tough))
                    amount -= 1;
                if (amount <= 0)
                    return 0;

                var toBreak = new List<Card>();
                int plated = 0;
                Card plate = m.GearIn(EquipSlot.Armor);
                if (plate != null && plate.Def.Durability > 0 && plate.Durability > 0)
                {
                    plated = Math.Min(plate.Durability, amount);
                    plate.Durability -= plated;
                    amount -= plated;
                    Emit(EventKind.Plated, m.Owner, m, plate, plated);
                    if (plate.Durability <= 0)
                        toBreak.Add(plate);
                }

                if (amount > 0)
                {
                    Card saver = m.currentHealth - amount <= 0
                        ? m.EquippedGear.FirstOrDefault(g => g.Def.SavesWearer && !toBreak.Contains(g))
                        : null;
                    if (saver != null)
                    {
                        amount = Math.Max(0, m.currentHealth - 1);
                        m.currentHealth = 1;
                        toBreak.Add(saver);
                        Log($"{saver.Name} saves {m.Name}!");
                    }
                    else
                    {
                        m.currentHealth -= amount;
                        if (venom && srcMonster != m)
                            m.pendingDestroy = true;
                    }
                    if (amount > 0)
                        Emit(EventKind.Damaged, m.Owner, m, source, amount);
                }
                total = plated + amount;
                if (total > 0)
                    Log($"{m.Name} takes {total} damage{From(source)}.");
                if (m.IsDead && m.killer == null)
                    m.killer = (Entity)srcMonster ?? src;
                foreach (Card g in toBreak)
                    DestroyGear(g, true);
                if (total > 0)
                    FireSelf(m, When.Damaged, m, source, total);
            }
            else
            {
                return 0;
            }

            if (total > 0 && drain && src != null)
                Heal(src.Owner.Hero, total, src);
            if (total > 0 && srcMonster != null && srcMonster.OnBoard)
                FireSelf(srcMonster, When.DealtDamage, target, null, total);
            CheckGameOver();
            return total;
        }

        private static bool SourceHas(Card src, Keyword k)
        {
            if (src == null)
                return false;
            if (src.IsMonster)
                return src.Has(k);
            return src.Def.Keywords.Contains(k);
        }

        private static string From(Entity source) => source == null ? "" : $" from {source.Name}";

        public int Heal(Entity target, int amount, Entity source = null)
        {
            if (amount <= 0 || target == null || IsOver)
                return 0;
            int healed;
            if (target is Hero h)
            {
                healed = Math.Min(amount, h.maxHealth - h.health);
                h.health += healed;
            }
            else if (target is Card m && m.IsAlive)
            {
                healed = Math.Min(amount, m.MaxHealth - m.currentHealth);
                m.currentHealth += healed;
            }
            else
            {
                return 0;
            }
            if (healed > 0)
            {
                Emit(EventKind.Healed, target.Owner, target, source, healed);
                Log($"{target.Name} recovers {healed} Health.");
            }
            return healed;
        }

        public void GainArmor(Player p, int amount)
        {
            if (amount <= 0)
                return;
            p.Hero.Armor += amount;
            Emit(EventKind.ArmorGained, p, p.Hero, amount: amount);
            Log($"{p.Name} gains {amount} Armor.");
        }

        // ================================================================ combat

        private void ResolveCombat(Card a, Entity d)
        {
            a.InStealth = false;
            a.AttacksThisTurn++;
            Emit(EventKind.Attacked, a.Owner, a, d);
            Log($"{a.Name} attacks {d.Name}.");

            FireSelf(a, When.Attacks, a, d);
            ResolveDeaths();
            if (IsOver || !a.IsAlive || (d is Card dc && !dc.IsAlive) || (d is Hero h && h.IsDead))
                return;

            int attack = a.Attack;
            if (d is Card defender)
            {
                int retaliation = defender.Attack;
                if (a.Has(Keyword.FirstStrike))
                {
                    DealDamage(a, defender, attack, true);
                    if (defender.IsAlive)
                        DealDamage(defender, a, retaliation, true);
                }
                else
                {
                    DealDamage(a, defender, attack, true);
                    DealDamage(defender, a, retaliation, true);
                }
                if (a.Has(Keyword.Pierce) && defender.OnBoard && defender.currentHealth < 0)
                    DealDamage(a, OpponentOf(a.Owner).Hero, -defender.currentHealth, true);
            }
            else
            {
                DealDamage(a, d, attack, true);
            }

            Card weapon = a.GearIn(EquipSlot.Weapon);
            if (weapon != null && weapon.Def.Durability > 0 && weapon.Zone == Zone.Equipped)
            {
                weapon.Durability--;
                if (weapon.Durability <= 0)
                    DestroyGear(weapon, true);
            }

            if (a.IsAlive)
                FireSelf(a, When.AfterAttack, a, d);
        }

        // Make one monster attack another outside of the normal attack rules (e.g. spell effects).
        public void ForceAttack(Card a, Entity d)
        {
            if (a == null || d == null || !a.IsAlive || a == d)
                return;
            if (d is Card dc && !dc.IsAlive)
                return;
            int before = a.AttacksThisTurn;
            ResolveCombat(a, d);
            a.AttacksThisTurn = before; // forced attacks don't use up the monster's own attack
        }

        // ================================================================ deaths

        public void ResolveDeaths()
        {
            if (resolvingDeaths)
                return;
            resolvingDeaths = true;
            try
            {
                for (int guard = 0; guard < 50 && !IsOver; guard++)
                {
                    RefreshStats();
                    List<Card> dead = Players
                        .SelectMany(p => p.Board)
                        .Where(m => m.IsDead)
                        .OrderBy(m => m.playOrder)
                        .ToList();
                    CheckGameOver();
                    if (dead.Count == 0 || IsOver)
                        break;

                    var fallenGear = new Dictionary<Card, List<Card>>();
                    foreach (Card m in dead)
                    {
                        Player p = m.Owner;
                        m.lastBoardIndex = p.Board.IndexOf(m);
                        p.Board.Remove(m);
                        m.Zone = Zone.Graveyard;
                        p.Graveyard.Add(m);
                        var gearList = m.EquippedGear.ToList();
                        foreach (Card g in gearList)
                        {
                            g.Zone = Zone.Graveyard;
                            g.Owner.Graveyard.Add(g);
                        }
                        m.gear.Clear();
                        fallenGear[m] = gearList;
                        Emit(EventKind.Died, p, m);
                        Log($"{m.Name} dies.");
                    }
                    RefreshStats();

                    foreach (Card m in dead)
                    {
                        var ctx = new Ctx { Game = this, Host = m, Subject = m, Other = m.killer };
                        FireOwn(m, When.LastBreath, ctx);
                        foreach (Card g in fallenGear[m])
                            FireOwn(g, When.LastBreath, ctx);
                        FireGlobal(When.AllyDies, m, m.killer, 0);
                        FireGlobal(When.EnemyDies, m, m.killer, 0);
                        if (m.killer is Card k && k.IsAlive)
                            FireSelf(k, When.Kills, m, null, 0);
                        if (IsOver)
                            break;
                    }
                }
                CheckGameOver();
            }
            finally
            {
                resolvingDeaths = false;
            }
        }

        public void Destroy(Entity e)
        {
            if (e is Card c)
            {
                if (c.IsMonster && c.OnBoard)
                {
                    c.pendingDestroy = true;
                    Log($"{c.Name} is destroyed.");
                }
                else if (c.IsEquipment && c.Zone == Zone.Equipped)
                {
                    DestroyGear(c);
                }
            }
        }

        // ================================================================ equipment

        public bool Equip(Card gear, Card wearer)
        {
            if (gear == null || wearer == null || !wearer.IsAlive || !CanWear(gear.Def, wearer))
                return false;
            Card old = wearer.GearIn(gear.Def.Slot);
            if (old != null)
            {
                Log($"{old.Name} is replaced.");
                DestroyGear(old);
            }
            if (!wearer.IsAlive)
                return false;
            gear.Owner = wearer.Owner;
            gear.Zone = Zone.Equipped;
            gear.Wearer = wearer;
            gear.Durability = gear.Def.Durability;
            gear.playOrder = nextOrder++;
            wearer.gear[gear.Def.Slot] = gear;
            if (gear.Def.Keywords.Contains(Keyword.Ward))
                wearer.HasWard = true;
            if (gear.Def.Keywords.Contains(Keyword.Stealth))
                wearer.InStealth = true;
            Emit(EventKind.Equipped, wearer.Owner, gear, wearer);
            RefreshStats();

            var ctx = new Ctx { Game = this, Host = wearer, Subject = wearer, Other = gear };
            FireOwn(gear, When.OnEquip, ctx);
            if (gear.Zone == Zone.Equipped && wearer.IsAlive)
                FireSelf(wearer, When.GearAttached, wearer, gear);
            FireGlobal(When.AllyEquipped, wearer, gear, 0);
            return true;
        }

        public Card EquipNew(CardDef def, Card wearer)
        {
            if (def == null || wearer == null || !wearer.IsAlive || !CanWear(def, wearer))
                return null;
            Card g = NewCard(def, wearer.Owner);
            Log($"{wearer.Name} is equipped with {g.Name}.");
            return Equip(g, wearer) ? g : null;
        }

        public void DestroyGear(Card gear, bool wornOut = false)
        {
            if (gear == null || gear.Zone != Zone.Equipped)
                return;
            Card wearer = gear.Wearer;
            if (wearer != null)
                wearer.gear.Remove(gear.Def.Slot);
            gear.Zone = Zone.Graveyard;
            gear.Owner.Graveyard.Add(gear);
            Emit(EventKind.GearBroken, gear.Owner, gear, wearer);
            Log(wornOut ? $"{gear.Name} breaks." : $"{gear.Name} is destroyed.");
            RefreshStats();
            FireOwn(gear, When.Breaks, new Ctx { Game = this, Host = wearer, Subject = wearer });
        }

        public void ChangeDurability(Card gear, int delta)
        {
            if (gear == null || gear.Zone != Zone.Equipped || gear.Def.Durability <= 0 || delta == 0)
                return;
            gear.Durability += delta;
            Emit(EventKind.Buffed, gear.Owner, gear, amount: 0, amount2: delta);
            if (gear.Durability <= 0)
                DestroyGear(gear, true);
        }

        // ================================================================ status effects

        public void Buff(Entity target, int attack, int health, bool untilEndOfTurn = false,
            string source = null, params Keyword[] keywords)
        {
            if (target is Hero h)
            {
                if (health > 0)
                {
                    h.maxHealth += health;
                    h.health += health;
                    Emit(EventKind.Buffed, h.Owner, h, amount: 0, amount2: health);
                }
                return;
            }
            if (!(target is Card c))
                return;
            if (c.IsMonster && c.OnBoard && !c.IsAlive)
                return;
            var e = new Enchantment
            {
                Attack = attack,
                Health = health,
                UntilEndOfTurn = untilEndOfTurn,
                Source = source,
            };
            e.Keywords.AddRange(keywords ?? Array.Empty<Keyword>());
            c.enchantments.Add(e);
            if (c.IsMonster && c.OnBoard)
            {
                if (e.Keywords.Contains(Keyword.Ward))
                    c.HasWard = true;
                if (e.Keywords.Contains(Keyword.Stealth))
                    c.InStealth = true;
            }
            if (c.IsEquipment && c.Wearer != null && e.Keywords.Contains(Keyword.Ward))
                c.Wearer.HasWard = true;
            RefreshStats();
            Emit(EventKind.Buffed, c.Owner, c, amount: attack, amount2: health);
            if (attack != 0 || health != 0)
                Log($"{c.Name} gets {Signed(attack)}/{Signed(health)}{(untilEndOfTurn ? " this turn" : "")}.");
            foreach (Keyword k in e.Keywords)
                Log($"{c.Name} gains {KeywordInfo.Name(k)}.");
        }

        public void MarkDestroyAtEndOfTurn(Card c)
        {
            if (c == null || !c.OnBoard)
                return;
            c.enchantments.Add(new Enchantment { DestroyAtEndOfTurn = true });
        }

        private static string Signed(int v) => v >= 0 ? "+" + v : v.ToString();

        public void SetStats(Card c, int attack, int health)
        {
            if (c == null || !c.IsMonster)
                return;
            foreach (Enchantment e in c.enchantments)
            {
                e.Attack = 0;
                e.Health = 0;
            }
            c.baseAttack = attack;
            c.baseHealth = health;
            if (c.OnBoard)
            {
                c.currentHealth = c.MaxHealth;
                c.lastMaxHealth = c.currentHealth;
            }
            Emit(EventKind.Buffed, c.Owner, c);
            Log($"{c.Name} becomes {c.Attack}/{c.Health}.");
        }

        public void Silence(Card c)
        {
            if (c == null || !c.IsMonster || !c.OnBoard)
                return;
            c.Silenced = true;
            c.enchantments.Clear();
            c.HasWard = false;
            c.InStealth = false;
            c.Frozen = false;
            RefreshStats();
            Emit(EventKind.Silenced, c.Owner, c);
            Log($"{c.Name} is silenced.");
        }

        public void Freeze(Entity e)
        {
            if (e is Card c && c.IsAlive)
            {
                c.Frozen = true;
                c.frozenOnTurn = TurnNumber;
                Emit(EventKind.Frozen, c.Owner, c);
                Log($"{c.Name} is frozen.");
            }
        }

        public void ReturnToHand(Card c, int costChange = 0)
        {
            if (c == null || !c.IsMonster || !c.OnBoard)
                return;
            Player p = c.Owner;
            p.Board.Remove(c);
            foreach (Card g in c.EquippedGear.ToList())
            {
                c.gear.Remove(g.Def.Slot);
                g.Zone = Zone.Graveyard;
                g.Owner.Graveyard.Add(g);
                Emit(EventKind.GearBroken, g.Owner, g, c);
            }
            c.ResetToDefinition();
            c.CostModifier = 0;
            if (p.Hand.Count >= MaxHand)
            {
                c.Zone = Zone.Graveyard;
                p.Graveyard.Add(c);
                Emit(EventKind.Burned, p, c);
                Log($"{c.Name} can't return: hand is full.");
            }
            else
            {
                c.Zone = Zone.Hand;
                c.CostModifier = costChange;
                p.Hand.Add(c);
                Emit(EventKind.Returned, p, c);
                Log($"{c.Name} returns to {p.Name}'s hand.");
            }
            RefreshStats();
        }

        public void Transform(Card c, CardDef into)
        {
            if (c == null || into == null || !c.OnBoard)
                return;
            string before = c.Name;
            foreach (Card g in c.EquippedGear.ToList())
                if (!into.Slots.Contains(g.Def.Slot))
                    DestroyGear(g);
            c.Def = into;
            c.ResetToDefinition();
            c.currentHealth = c.MaxHealth;
            c.lastMaxHealth = c.currentHealth;
            c.HasWard = c.Has(Keyword.Ward);
            c.InStealth = c.Has(Keyword.Stealth);
            Emit(EventKind.Transformed, c.Owner, c);
            Log($"{before} transforms into {c.Name}.");
            RefreshStats();
        }

        public Card AddToHand(Player p, CardDef def)
        {
            if (def == null)
                return null;
            if (p.Hand.Count >= MaxHand)
            {
                Log($"{p.Name}'s hand is full. {def.Name} is lost.");
                return null;
            }
            Card c = NewCard(def, p);
            c.Zone = Zone.Hand;
            p.Hand.Add(c);
            Emit(EventKind.CardCreated, p, c);
            Log($"{p.Name} gets {def.Name}.");
            return c;
        }

        public void ShuffleIntoDeck(Player p, CardDef def)
        {
            Card c = NewCard(def, p);
            c.Zone = Zone.Deck;
            p.Deck.Insert(Rng.Next(p.Deck.Count + 1), c);
            Log($"{def.Name} is shuffled into {p.Name}'s deck.");
        }

        public void GainMana(Player p, int amount)
        {
            p.Mana = Math.Min(MaxManaCap, p.Mana + amount);
            Emit(EventKind.Buffed, p, p.Hero);
        }

        public void GainManaCrystal(Player p, int amount, bool filled)
        {
            int before = p.MaxMana;
            p.MaxMana = Math.Min(MaxManaCap, p.MaxMana + amount);
            if (filled)
                p.Mana = Math.Min(MaxManaCap, p.Mana + (p.MaxMana - before));
            Emit(EventKind.Buffed, p, p.Hero);
        }

        public void ChangeCost(Card c, int delta)
        {
            if (c == null)
                return;
            c.CostModifier += delta;
            Emit(EventKind.Buffed, c.Owner, c);
        }

        public void SetNextSpellDiscount(Player p, int amount)
        {
            p.NextSpellDiscount += amount;
        }
    }
}
