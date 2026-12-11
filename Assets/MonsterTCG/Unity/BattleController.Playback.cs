using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MonsterTCG.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTCG.UnityUI
{
    public sealed partial class BattleController
    {
        private readonly Queue<GameEvent> queue = new Queue<GameEvent>();
        private readonly Dictionary<int, Vector2> spawnHints = new Dictionary<int, Vector2>();
        private bool playing;
        private bool aiRunning;
        private float lastProgress;

        // Collects new events from the game and animates them in order.
        public void Pump()
        {
            if (Game == null)
                return;
            foreach (GameEvent e in Game.TakeEvents())
                queue.Enqueue(e);
            if (!playing)
                StartCoroutine(PlaybackLoop());
        }

        private IEnumerator PlaybackLoop()
        {
            playing = true;
            lastProgress = Time.time;
            while (queue.Count > 0)
            {
                GameEvent e = queue.Dequeue();
                lastProgress = Time.time;
                IEnumerator step = null;
                try
                {
                    step = Animate(e);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
                if (step != null)
                    yield return Safe(step);
            }
            playing = false;
            ReconcileAll();
            RefreshAll();
            AfterPlayback();
        }

        // Runs an animation step but never lets an exception stall the queue.
        private static IEnumerator Safe(IEnumerator inner)
        {
            while (true)
            {
                object current;
                try
                {
                    if (!inner.MoveNext())
                        yield break;
                    current = inner.Current;
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    yield break;
                }
                yield return current;
            }
        }

        // If something goes badly wrong, don't leave the player stuck.
        private void UpdateWatchdog()
        {
            if (playing && Time.time - lastProgress > 8f)
            {
                Debug.LogWarning("MonsterTCG: animation queue stalled; resyncing.");
                StopAllCoroutines();
                queue.Clear();
                playing = false;
                aiRunning = false;
                aiArrowActive = false;
                foreach (MonsterView v in monsterViews.Values)
                    if (v != null)
                        v.FollowTarget = true;
                ReconcileAll();
                RefreshAll();
                AfterPlayback();
            }
        }

        private void AfterPlayback()
        {
            if (Game == null)
                return;
            if (Game.IsOver)
            {
                if (!overlayOpen)
                    ShowGameOver();
                return;
            }
            if (Game.PendingChoiceFor(Me) != null && !overlayOpen)
            {
                ShowChoice();
                return;
            }
            if (Game.Current == Foe && Game.Phase == Phase.Main && !aiRunning)
                StartCoroutine(AiTurn());
        }

        private static WaitForSeconds Wait(float s) => new WaitForSeconds(s);

        private IEnumerator Animate(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Log:
                    AddLog(e.Text);
                    yield break;

                case EventKind.TurnStarted:
                    RefreshAll();
                    if (e.Player == Me)
                        turnTimer = TurnSeconds;
                    yield return TurnBanner(e.Player == Me);
                    break;

                case EventKind.Drew:
                case EventKind.CardCreated:
                {
                    var c = (Card)e.A;
                    if (c.Zone != Zone.Hand)
                        yield break;
                    Vector2 from = e.Kind == EventKind.Drew ? DeckPos(c.Owner) : new Vector2(0, c.Owner == Me ? -120 : 200);
                    EnsureHandView(c, from);
                    RefreshAll();
                    yield return Wait(c.Owner == Me ? 0.16f : 0.08f);
                    break;
                }

                case EventKind.Burned:
                {
                    var c = (Card)e.A;
                    RemoveHandView(c, true);
                    yield return ShowCardBriefly(c.Def, DeckPos(c.Owner) + new Vector2(-220, 0), "Burned!", 0.7f);
                    break;
                }

                case EventKind.Fatigue:
                    FloatText(PosOf(e.Player.Hero) + new Vector2(0, 110), $"Fatigue {e.Amount}", Palette.Damaged);
                    yield return Wait(0.3f);
                    break;

                case EventKind.CardPlayed:
                {
                    var c = (Card)e.A;
                    if (e.Player == Foe)
                    {
                        Vector2 from = PosOf(c);
                        RemoveHandView(c);
                        yield return ShowCardBriefly(c.Def, new Vector2(-560, 150), null, 1.0f, from);
                    }
                    else
                    {
                        RemoveHandView(c, true);
                    }
                    break;
                }

                case EventKind.Summoned:
                {
                    var c = (Card)e.A;
                    if (!c.OnBoard)
                        yield break;
                    MonsterView v = EnsureMonsterView(c);
                    v.Rt.localScale = Vector3.one * 0.3f;
                    StartCoroutine(Tween.Scale(v.Rt, 1f, 0.28f, Ease.OutBack));
                    yield return Wait(0.2f);
                    break;
                }

                case EventKind.Attacked:
                {
                    var a = (Card)e.A;
                    if (!monsterViews.TryGetValue(a.Id, out MonsterView v) || v == null)
                        yield break;
                    StartCoroutine(Lunge(v, PosOf(e.B)));
                    yield return Wait(0.2f);
                    break;
                }

                case EventKind.Damaged:
                {
                    Vector2 pos = PosOf(e.A);
                    Popup(pos, "-" + e.Amount, Palette.HealthBadge);
                    RectTransform rt = RectOf(e.A);
                    if (rt != null)
                        StartCoroutine(Tween.Shake(rt, 8f + e.Amount, 0.25f));
                    RefreshAll();
                    yield return Wait(0.14f);
                    break;
                }

                case EventKind.WardBroken:
                    FloatText(PosOf(e.A) + new Vector2(0, 50), "Ward!", Palette.Gold);
                    RefreshAll();
                    yield return Wait(0.18f);
                    break;

                case EventKind.Plated:
                    Popup(PosOf(e.A) + new Vector2(0, 60), "-" + e.Amount, Palette.Armor, 70f);
                    RefreshAll();
                    yield return Wait(0.12f);
                    break;

                case EventKind.ArmorAbsorbed:
                    Popup(PosOf(e.A) + new Vector2(60, 30), "-" + e.Amount, Palette.Armor, 70f);
                    RefreshAll();
                    break;

                case EventKind.Healed:
                    Popup(PosOf(e.A), "+" + e.Amount, Palette.Hex("3DBA5A"));
                    RefreshAll();
                    yield return Wait(0.14f);
                    break;

                case EventKind.Died:
                    RemoveMonsterView((Card)e.A, true);
                    yield return Wait(0.18f);
                    break;

                case EventKind.Equipped:
                {
                    var wearer = (Card)e.B;
                    RefreshAll();
                    if (monsterViews.TryGetValue(wearer.Id, out MonsterView v) && v != null)
                    {
                        v.Flash(Palette.Slot(((Card)e.A).Def.Slot));
                        StartCoroutine(Tween.Punch(v.SlotRect(((Card)e.A).Def.Slot), 0.6f, 0.3f));
                        StartCoroutine(Tween.Punch(v.Rt, 0.12f, 0.25f));
                    }
                    FloatText(PosOf(wearer) + new Vector2(0, 100), ((Card)e.A).Name, Palette.TextLight, 24);
                    yield return Wait(0.3f);
                    break;
                }

                case EventKind.GearBroken:
                {
                    var gear = (Card)e.A;
                    var wearer = e.B as Card;
                    if (wearer != null && monsterViews.ContainsKey(wearer.Id))
                        FloatText(PosOf(wearer) + new Vector2(0, 90), gear.Name + " breaks", Palette.Armor, 22);
                    RefreshAll();
                    yield return Wait(0.18f);
                    break;
                }

                case EventKind.Buffed:
                {
                    RefreshAll();
                    if ((e.Amount > 0 || e.Amount2 > 0) && e.A is Card c && monsterViews.TryGetValue(c.Id, out MonsterView v) && v != null)
                    {
                        StartCoroutine(Tween.Punch(v.Rt, 0.15f, 0.25f));
                        v.Flash(Palette.Buffed);
                        yield return Wait(0.12f);
                    }
                    break;
                }

                case EventKind.Frozen:
                case EventKind.Silenced:
                case EventKind.Transformed:
                {
                    var c = (Card)e.A;
                    if (e.Kind == EventKind.Transformed)
                        RemoveMonsterView(c, false);
                    RefreshAll();
                    if (c.OnBoard)
                    {
                        MonsterView v = EnsureMonsterView(c);
                        v.Flash(e.Kind == EventKind.Frozen ? Palette.Frozen : Palette.Hex("C04A3A"));
                        StartCoroutine(Tween.Punch(v.Rt, 0.15f, 0.25f));
                    }
                    yield return Wait(0.18f);
                    break;
                }

                case EventKind.Returned:
                {
                    var c = (Card)e.A;
                    Vector2 from = PosOf(c);
                    RemoveMonsterView(c, false);
                    EnsureHandView(c, from);
                    RefreshAll();
                    yield return Wait(0.25f);
                    break;
                }

                case EventKind.SkillUsed:
                {
                    SkillView s = skillViews[e.Player.Index];
                    if (s != null)
                        StartCoroutine(Tween.Punch(s.Rt, 0.25f, 0.3f));
                    if (e.Player == Foe)
                        FloatText(s != null ? s.Rt.anchoredPosition + new Vector2(0, -80) : Vector2.zero, e.Player.Tamer.Skill.Name,
                            Palette.TextLight, 24);
                    RefreshAll();
                    yield return Wait(0.3f);
                    break;
                }

                case EventKind.ArmorGained:
                    Popup(PosOf(e.A) + new Vector2(60, 30), "+" + e.Amount, Palette.Armor, 70f);
                    RefreshAll();
                    yield return Wait(0.15f);
                    break;

                case EventKind.Triggered:
                {
                    var c = e.A as Card;
                    Card host = c == null ? null : c.IsEquipment ? c.Wearer : c;
                    if (host != null && monsterViews.TryGetValue(host.Id, out MonsterView v) && v != null)
                    {
                        v.Flash(Palette.Gold);
                        yield return Wait(0.12f);
                    }
                    break;
                }

                default:
                    RefreshAll();
                    break;
            }
        }

        private IEnumerator Lunge(MonsterView v, Vector2 target)
        {
            v.FollowTarget = false;
            Vector2 home = v.Rt.anchoredPosition;
            Vector2 hit = Vector2.Lerp(home, target, 0.78f);
            v.transform.SetAsLastSibling();
            yield return Tween.Move(v.Rt, hit, 0.18f, Ease.InCubic);
            yield return Wait(0.06f);
            yield return Tween.Move(v.Rt, v.TargetPos, 0.25f, Ease.OutCubic);
            if (v != null)
                v.FollowTarget = true;
        }

        private IEnumerator TurnBanner(bool mine)
        {
            RectTransform root = UiKit.Rect("TurnBanner", fxLayer, new Vector2(1920, 150), new Vector2(0, 20));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            UiKit.Img("Band", root, new Vector2(1920, 130), Vector2.zero, SpriteFactory.SoftGlow, new Color(0, 0, 0, 0.75f));
            UiKit.Txt("Text", root, new Vector2(1200, 120), Vector2.zero, mine ? "YOUR TURN" : "ENEMY TURN", mine ? 78 : 56,
                mine ? Palette.Gold : Palette.TextLight, TextAlignmentOptions.Center, true);
            root.localScale = new Vector3(1f, 0.2f, 1f);
            yield return Tween.Run(0.2f, k => root.localScale = new Vector3(1f, Mathf.Lerp(0.2f, 1f, k), 1f), Ease.OutBack);
            yield return Wait(mine ? 0.7f : 0.35f);
            yield return Tween.Fade(group, 0f, 0.25f);
            Destroy(root.gameObject);
        }

        // Shows a card face for a moment (opponent plays, burned cards).
        private IEnumerator ShowCardBriefly(CardDef def, Vector2 at, string caption, float hold, Vector2? from = null)
        {
            CardView v = CardView.Create(fxLayer, def, null, false, this);
            v.FollowTarget = false;
            v.Group.blocksRaycasts = false;
            v.Rt.anchoredPosition = from ?? at;
            v.Rt.localScale = Vector3.one * 0.5f;
            if (caption != null)
                UiKit.Txt("Caption", v.Rt, new Vector2(240, 40), new Vector2(0, CardView.H / 2 + 22), caption, 26, Palette.Damaged,
                    TextAlignmentOptions.Center, true);
            StartCoroutine(Tween.Scale(v.Rt, 1.35f, 0.25f, Ease.OutBack));
            yield return Tween.Move(v.Rt, at, 0.25f, Ease.OutCubic);
            yield return Wait(hold);
            yield return Tween.Fade(v.Group, 0f, 0.2f);
            if (v != null)
                Destroy(v.gameObject);
        }

        // ================================================================ opponent

        private IEnumerator AiTurn()
        {
            aiRunning = true;
            yield return Wait(0.5f);
            int guard = 0;
            while (Game != null && !Game.IsOver && Game.Current == Foe && guard++ < 80)
            {
                while (playing)
                    yield return null;
                if (Game == null || Game.IsOver || Game.Current != Foe)
                    break;
                AiAction act = SimpleAI.Next(Game, Foe);
                if (act.Kind == AiActionKind.EndTurn)
                    break;

                // Show what the opponent is aiming at before it happens.
                if (act.Target != null && act.Kind != AiActionKind.Choose)
                {
                    aiArrowFrom = act.Kind == AiActionKind.Attack ? PosOf(act.Card)
                        : act.Kind == AiActionKind.Skill ? skillViews[Foe.Index].Rt.anchoredPosition
                        : new Vector2(0, 430);
                    aiArrowTo = PosOf(act.Target);
                    aiArrowActive = true;
                    yield return Wait(0.55f);
                    aiArrowActive = false;
                }

                bool ok = SimpleAI.Apply(Game, Foe, act);
                Pump();
                if (!ok)
                    break;
                while (playing)
                    yield return null;
                yield return Wait(0.35f);
            }
            aiArrowActive = false;
            if (Game != null && !Game.IsOver && Game.Current == Foe)
            {
                Game.EndTurn(Foe);
                Pump();
            }
            aiRunning = false;
        }
    }
}
