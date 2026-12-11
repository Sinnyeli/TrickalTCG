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
        private enum InputMode
        {
            Idle,
            DragCard, // dragging a card out of the hand
            TargetCard, // choosing a target for the dragged card
            AttackDrag, // dragging from a monster to attack
            AttackClick, // clicked a monster, now click a target
            SkillTarget, // choosing a target for the Tamer skill
        }

        private const float PlayZoneY = -285f;
        private static readonly Vector2 StagePos = new Vector2(-330f, -300f);

        private InputMode mode = InputMode.Idle;
        private CardView dragCard;
        private CardView hoverCard;
        private MonsterView attacker;
        private Entity hovered;
        private LayoutView hoveredView;
        private float hoverStart;
        private readonly HashSet<Entity> valid = new HashSet<Entity>();
        private Vector2 arrowFrom;
        private int insertIndex = -1;
        private int pendingIndex = -1;
        private Vector2 placementPos;
        private bool targetFromDrag;
        private int modeFrame;
        private float ignoreClicksUntil;

        // AI target preview
        private bool aiArrowActive;
        private Vector2 aiArrowFrom, aiArrowTo;

        // ================================================================ hover

        public void OnHandHover(CardView v, bool on)
        {
            if (on)
                hoverCard = v;
            else if (hoverCard == v)
                hoverCard = null;
        }

        public void OnEntityHover(Entity e, LayoutView v, bool on)
        {
            if (on)
            {
                hovered = e;
                hoveredView = v;
                hoverStart = Time.time;
            }
            else if (hovered == e)
            {
                hovered = null;
                hoveredView = null;
            }
        }

        // ================================================================ playing cards

        public bool BeginCardDrag(CardView v)
        {
            if (mode != InputMode.Idle || v.Card == null || v.Card.Owner != Me || Game == null)
                return false;
            if (!MyTurn)
            {
                Toast("It's not your turn.");
                return false;
            }
            if (Busy)
                return false;
            if (!Game.CanPlay(v.Card, out string why))
            {
                Toast(why);
                return false;
            }
            mode = InputMode.DragCard;
            dragCard = v;
            hoverCard = null;
            ClearTooltip();
            v.FollowTarget = false;
            v.Group.blocksRaycasts = false;
            v.transform.SetAsLastSibling();
            v.Rt.localRotation = Quaternion.identity;
            v.Rt.localScale = Vector3.one;
            return true;
        }

        public void CardDrag(CardView v)
        {
            if (mode != InputMode.DragCard || v != dragCard)
                return;
            Vector2 p = PointerLocal();
            v.Rt.anchoredPosition = p;
            Card c = v.Card;
            bool inZone = p.y > PlayZoneY;
            if (c.IsMonster)
            {
                insertIndex = inZone && !Me.BoardFull ? InsertIndexAt(p.x) : -1;
                v.Rt.localScale = Vector3.one * (inZone ? 0.75f : 1f);
            }
            else if (inZone && Game.NeedsTarget(c))
            {
                BeginTargeting(InputMode.TargetCard, Game.ValidTargets(c), true);
                v.FollowTarget = true;
                v.TargetPos = StagePos;
                v.TargetScale = 0.9f;
                v.TargetRotation = 0f;
                arrowFrom = StagePos;
            }
        }

        public void EndCardDrag(CardView v)
        {
            if (v != dragCard)
                return;
            if (mode == InputMode.DragCard)
            {
                Vector2 p = PointerLocal();
                Card c = v.Card;
                if (p.y > PlayZoneY)
                {
                    if (c.IsMonster)
                    {
                        int index = insertIndex < 0 ? Me.Board.Count : insertIndex;
                        if (Game.NeedsTarget(c))
                        {
                            // Place it, then ask for the Arrival target.
                            pendingIndex = index;
                            insertIndex = index;
                            BeginTargeting(InputMode.TargetCard, Game.ValidTargets(c), false);
                            v.FollowTarget = true;
                            LayoutBoards();
                            v.TargetPos = placementPos;
                            v.TargetScale = 0.62f;
                            v.TargetRotation = 0f;
                            arrowFrom = placementPos;
                            Toast(Game.TargetPrompt(c));
                            return;
                        }
                        TryPlay(c, index, null);
                        return;
                    }
                    if (c.IsSpell && !Game.NeedsTarget(c))
                    {
                        TryPlay(c, -1, null);
                        return;
                    }
                }
                ReturnDragCard();
            }
            else if (mode == InputMode.TargetCard && targetFromDrag)
            {
                if (hovered != null && valid.Contains(hovered))
                    TryPlay(v.Card, -1, hovered);
                else
                    ReturnDragCard();
            }
        }

        public void CardClicked(CardView v)
        {
            if (mode == InputMode.Idle && MyTurn && !Busy)
                Toast("Drag a card up onto the board to play it.");
        }

        private int InsertIndexAt(float x)
        {
            int index = 0;
            foreach (Card m in Me.Board)
                if (monsterViews.TryGetValue(m.Id, out MonsterView mv) && mv.Rt.anchoredPosition.x < x)
                    index++;
            return index;
        }

        private void TryPlay(Card c, int index, Entity target)
        {
            CardView v = dragCard;
            Vector2 from = v != null ? v.Rt.anchoredPosition : Vector2.zero;
            if (!Game.Play(c, index, target, out string why))
            {
                Toast(why);
                ReturnDragCard();
                return;
            }
            handViews.Remove(c.Id);
            dragCard = null;
            FinishInput();
            if (v != null)
            {
                if (c.IsMonster)
                {
                    spawnHints[c.Id] = from;
                    Destroy(v.gameObject);
                }
                else
                {
                    StartCoroutine(PlayedCardFlourish(v, target));
                }
            }
            Pump();
        }

        private IEnumerator PlayedCardFlourish(CardView v, Entity target)
        {
            v.FollowTarget = false;
            v.Group.blocksRaycasts = false;
            Vector2 to = target != null ? PosOf(target) : new Vector2(0, 20);
            StartCoroutine(Tween.Scale(v.Rt, 0.4f, 0.3f, Ease.InCubic));
            yield return Tween.Move(v.Rt, to, 0.3f, Ease.InCubic);
            yield return Tween.Fade(v.Group, 0f, 0.15f);
            if (v != null)
                Destroy(v.gameObject);
        }

        private void ReturnDragCard()
        {
            if (dragCard != null)
            {
                dragCard.FollowTarget = true;
                dragCard.Group.blocksRaycasts = true;
                if (!handViews.ContainsValue(dragCard))
                    Destroy(dragCard.gameObject);
            }
            dragCard = null;
            FinishInput();
        }

        // ================================================================ attacking

        public bool BeginAttackDrag(MonsterView v)
        {
            if (!StartAttack(v))
                return false;
            mode = InputMode.AttackDrag;
            targetFromDrag = true;
            return true;
        }

        public void EndAttackDrag(MonsterView v)
        {
            if (mode != InputMode.AttackDrag || attacker != v)
                return;
            ResolveOrCancel();
        }

        public void MonsterClicked(MonsterView v)
        {
            if (Time.time < ignoreClicksUntil || mode != InputMode.Idle || v.Card.Owner != Me)
                return;
            if (StartAttack(v))
            {
                mode = InputMode.AttackClick;
                targetFromDrag = false;
                modeFrame = Time.frameCount;
            }
        }

        private bool StartAttack(MonsterView v)
        {
            if (mode != InputMode.Idle || Game == null || v.Card.Owner != Me)
                return false;
            if (!MyTurn)
            {
                Toast("It's not your turn.");
                return false;
            }
            if (Busy)
                return false;
            if (!Game.CanAttack(v.Card, out string why))
            {
                Toast(why);
                return false;
            }
            attacker = v;
            BeginTargeting(InputMode.AttackDrag, Game.AttackTargets(v.Card), true);
            arrowFrom = v.Rt.anchoredPosition;
            return true;
        }

        // ================================================================ Tamer skill

        public void SkillClicked(SkillView v)
        {
            if (Time.time < ignoreClicksUntil || Game == null || v.Player != Me || mode != InputMode.Idle)
                return;
            if (!MyTurn)
            {
                Toast("It's not your turn.");
                return;
            }
            if (Busy)
                return;
            if (!Game.CanUseSkill(Me, out string why))
            {
                Toast(why);
                return;
            }
            if (Me.Tamer.Skill.Target == null)
            {
                Game.UseSkill(Me);
                Pump();
                return;
            }
            BeginTargeting(InputMode.SkillTarget, Game.SkillTargets(Me), false);
            arrowFrom = v.Rt.anchoredPosition;
            modeFrame = Time.frameCount;
            Toast(Me.Tamer.Skill.Target.Prompt);
        }

        // ================================================================ targeting core

        private void BeginTargeting(InputMode m, IEnumerable<Entity> targets, bool fromDrag)
        {
            mode = m;
            targetFromDrag = fromDrag;
            modeFrame = Time.frameCount;
            valid.Clear();
            foreach (Entity e in targets)
                valid.Add(e);
            ClearTooltip();
        }

        private void UpdateInput()
        {
            if (mode == InputMode.Idle || mode == InputMode.DragCard)
            {
                if (aiArrowActive)
                    arrow.Show(aiArrowFrom, aiArrowTo, true);
                else
                    arrow.Hide();
                return;
            }
            if (InputShim.RightPressed)
            {
                CancelInput();
                return;
            }
            if (attacker != null)
                arrowFrom = attacker.Rt.anchoredPosition;
            else if (dragCard != null)
                arrowFrom = dragCard.Rt.anchoredPosition;
            bool onValid = hovered != null && valid.Contains(hovered);
            arrow.Show(arrowFrom, onValid ? PosOf(hovered) : PointerLocal(), onValid);

            if (!targetFromDrag && Time.frameCount > modeFrame && InputShim.LeftPressed)
                ResolveOrCancel();
        }

        private void ResolveOrCancel()
        {
            Entity target = hovered;
            if (target == null || !valid.Contains(target))
            {
                if (target != null && attacker != null && Game.CanAttack(attacker.Card))
                {
                    Game.CanAttackTarget(attacker.Card, target, out string why);
                    Toast(why);
                }
                CancelInput();
                return;
            }
            switch (mode)
            {
                case InputMode.TargetCard:
                    if (dragCard != null)
                        TryPlay(dragCard.Card, dragCard.Card.IsMonster ? pendingIndex : -1, target);
                    break;
                case InputMode.AttackDrag:
                case InputMode.AttackClick:
                    Card a = attacker.Card;
                    FinishInput();
                    if (!Game.Attack(a, target, out string why))
                        Toast(why);
                    Pump();
                    break;
                case InputMode.SkillTarget:
                    FinishInput();
                    Game.UseSkill(Me, target);
                    Pump();
                    break;
            }
        }

        public void CancelInput()
        {
            if (dragCard != null)
                ReturnDragCard();
            FinishInput();
        }

        private void FinishInput()
        {
            mode = InputMode.Idle;
            attacker = null;
            valid.Clear();
            insertIndex = -1;
            pendingIndex = -1;
            arrow?.Hide();
            ignoreClicksUntil = Time.time + 0.2f;
        }

        // ================================================================ highlights

        private void UpdateHighlights()
        {
            bool targeting = mode != InputMode.Idle && mode != InputMode.DragCard;
            bool idleMine = mode == InputMode.Idle && MyTurn && !Busy;
            foreach (MonsterView v in monsterViews.Values)
            {
                if (v == null)
                    continue;
                Color c = Color.clear;
                if (targeting)
                {
                    if (valid.Contains(v.Card))
                        c = hovered == v.Card ? Palette.Hostile : Palette.WithAlpha(Palette.Targetable, 0.8f);
                    else if (attacker == v)
                        c = Palette.Playable;
                }
                else if (idleMine && v.Card.Owner == Me && Game.CanAttack(v.Card))
                {
                    c = Palette.WithAlpha(Palette.Playable, 0.85f);
                }
                v.SetGlow(c);
            }
            foreach (HeroView h in heroViews)
            {
                if (h == null)
                    continue;
                h.SetGlow(targeting && valid.Contains(h.Player.Hero)
                    ? hovered == h.Player.Hero ? Palette.Hostile : Palette.WithAlpha(Palette.Targetable, 0.8f)
                    : Color.clear);
            }
            bool canPlayAny = (mode == InputMode.Idle || mode == InputMode.DragCard) && MyTurn && !Busy;
            foreach (CardView v in handViews.Values)
                v.SetGlow(canPlayAny && Game.CanPlay(v.Card) ? Palette.WithAlpha(Palette.Playable, 0.9f) : Color.clear);
            if (skillViews[Me.Index] != null)
                skillViews[Me.Index].SetGlow(mode == InputMode.Idle && MyTurn && !Busy && Game.CanUseSkill(Me)
                    ? Palette.WithAlpha(Palette.Playable, 0.85f)
                    : Color.clear);
            RefreshEndTurn();
        }

        // ================================================================ tooltips

        private GameObject tooltip;
        private object tooltipFor;

        private void ClearTooltip()
        {
            if (tooltip != null)
                Destroy(tooltip);
            tooltip = null;
            tooltipFor = null;
        }

        private void UpdateTooltip()
        {
            if (mode == InputMode.DragCard || overlayOpen)
            {
                ClearTooltip();
                return;
            }
            if (hoverCard != null && mode == InputMode.Idle && hoverCard.Card != null)
            {
                if (tooltipFor != (object)hoverCard)
                {
                    ClearTooltip();
                    tooltipFor = hoverCard;
                    tooltip = UiKit.Rect("HandTooltip", tooltipLayer, Vector2.zero).gameObject;
                    float x = hoverCard.TargetPos.x + CardView.W * 0.75f + 135f;
                    if (x > 760)
                        x = hoverCard.TargetPos.x - CardView.W * 0.75f - 135f;
                    BuildGlossary(tooltip.transform, Glossary(hoverCard.Def, hoverCard.Card), new Vector2(x, -200f), false);
                }
                return;
            }
            if (hovered is Card m && hoveredView is MonsterView mv && mv != null && Time.time - hoverStart > 0.35f
                && mode != InputMode.AttackDrag)
            {
                if (tooltipFor != (object)m)
                {
                    ClearTooltip();
                    tooltipFor = m;
                    tooltip = BuildMonsterTooltip(m, mv.Rt.anchoredPosition);
                }
                return;
            }
            if (tooltipFor is Card || tooltipFor is CardView)
                ClearTooltip();
        }

        private GameObject BuildMonsterTooltip(Card m, Vector2 at)
        {
            RectTransform root = UiKit.Rect("MonsterTooltip", tooltipLayer, Vector2.zero);
            float side = at.x < 300 ? 1f : -1f;
            float y = Mathf.Clamp(at.y, -170f, 190f);
            var zoomPos = new Vector2(at.x + side * 200f, y);
            CardView zoom = CardView.Create(root, m.Def, m, false, this);
            zoom.FollowTarget = false;
            zoom.Group.blocksRaycasts = false;
            zoom.Rt.anchoredPosition = zoomPos;
            zoom.Rt.localScale = Vector3.one * 1.2f;
            zoom.Refresh(Game);

            // Equipped gear as small cards next to the zoomed card.
            int i = 0;
            foreach (Card g in m.EquippedGear)
            {
                CardView gv = CardView.Create(root, g.Def, g, false, this);
                gv.FollowTarget = false;
                gv.Group.blocksRaycasts = false;
                gv.Rt.anchoredPosition = zoomPos + new Vector2(side * (175f + i * 118f), -60f);
                gv.Rt.localScale = Vector3.one * 0.66f;
                gv.Refresh(Game);
                i++;
            }
            float glossX = zoomPos.x + side * (i > 0 ? 175f + i * 118f + 40f : 245f);
            if (glossX > 820 || glossX < -820)
                glossX = zoomPos.x - side * 245f;
            BuildGlossary(root, Glossary(m.Def, m), new Vector2(glossX, y + 130f), true);
            return root.gameObject;
        }

        private List<(string title, string text)> Glossary(CardDef def, Card card)
        {
            var list = new List<(string, string)>();
            var seen = new HashSet<string>();
            void Add(string title, string text)
            {
                if (!string.IsNullOrEmpty(text) && seen.Add(title))
                    list.Add((title, text));
            }
            IEnumerable<Keyword> kws = card != null && card.IsMonster && card.OnBoard ? card.AllKeywords() : def.Keywords;
            foreach (Keyword k in kws)
                Add(KeywordInfo.Name(k), KeywordInfo.Reminder(k));
            string text = def.Text ?? "";
            foreach (var t in KeywordInfo.Triggers)
                if (text.Contains(t.name) && t.name != "Weapon" && t.name != "Armor" && t.name != "Trinket")
                    Add(t.name, t.text);
            if (text.Contains("Freeze"))
                Add("Freeze", "Frozen monsters can't attack during their owner's next turn.");
            if (text.Contains("Silence"))
                Add("Silence", "Removes a monster's text, keywords and buffs. Its gear stays.");
            if (def.IsEquipment)
                Add(def.Slot.ToString(), KeywordInfo.SlotText(def.Slot) + " A monster holds one piece per slot; equipping another replaces it.");
            if (card != null && card.IsMonster && card.OnBoard)
            {
                if (card.Frozen)
                    Add("Frozen", "Can't attack this turn.");
                if (card.Silenced)
                    Add("Silenced", "Its card text no longer works.");
                foreach (Enchantment e in card.Enchantments.Where(e => e.Attack != 0 || e.Health != 0))
                    Add("Buff: " + (e.Source ?? "?") + (e.UntilEndOfTurn ? " (this turn)" : ""),
                        $"{(e.Attack >= 0 ? "+" : "")}{e.Attack}/{(e.Health >= 0 ? "+" : "")}{e.Health}");
                Add("Gear slots", string.Join(", ", def.Slots) + ".");
            }
            return list;
        }

        private void BuildGlossary(Transform parent, List<(string title, string text)> entries, Vector2 topCenter, bool fromTop)
        {
            float y = topCenter.y;
            foreach (var (title, text) in entries.Take(7))
            {
                float h = 30f + Mathf.Ceil(text.Length / 30f) * 20f;
                Image box = UiKit.Img("Entry", parent, new Vector2(250, h), new Vector2(topCenter.x, y - h / 2f), SpriteFactory.RoundedSmall,
                    new Color(0.08f, 0.06f, 0.05f, 0.94f));
                UiKit.Txt("Title", box.transform, new Vector2(234, 24), new Vector2(0, h / 2f - 16f), title, 17, Palette.Gold,
                    TextAlignmentOptions.Left);
                UiKit.Txt("Text", box.transform, new Vector2(234, h - 30), new Vector2(0, -12f), text, 14, Palette.TextLight,
                    TextAlignmentOptions.TopLeft);
                y -= h + 6f;
            }
        }

        public void ShowSkillTooltip(SkillView v, bool on)
        {
            if (!on)
            {
                if (tooltipFor == (object)v)
                    ClearTooltip();
                return;
            }
            if (mode != InputMode.Idle || overlayOpen)
                return;
            ClearTooltip();
            tooltipFor = v;
            TamerSkillDef s = v.Player.Tamer.Skill;
            if (s == null)
                return;
            RectTransform root = UiKit.Rect("SkillTooltip", tooltipLayer, Vector2.zero);
            float y = v.Player == Me ? -200f : 250f;
            BuildGlossary(root, new List<(string, string)> { ($"{s.Name} ({s.Cost} mana)", s.Text + " Once per turn.") },
                new Vector2(v.Rt.anchoredPosition.x + 210f, y + 40f), true);
            tooltip = root.gameObject;
        }
    }
}
