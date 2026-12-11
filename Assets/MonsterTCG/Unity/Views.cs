using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MonsterTCG.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterTCG.UnityUI
{
    // Base for anything that eases toward a layout position.
    public abstract class LayoutView : MonoBehaviour
    {
        public RectTransform Rt;
        public CanvasGroup Group;
        public BattleController Ctl;
        public Vector2 TargetPos;
        public float TargetScale = 1f;
        public float TargetRotation;
        public bool FollowTarget = true;
        public float Speed = 14f;

        protected Image glow;
        protected Color glowColor = Color.clear;
        private float glowPhase;

        public void Snap()
        {
            Rt.anchoredPosition = TargetPos;
            Rt.localScale = Vector3.one * TargetScale;
            Rt.localRotation = Quaternion.Euler(0, 0, TargetRotation);
        }

        public void SetGlow(Color c) => glowColor = c;

        protected virtual void Update()
        {
            if (FollowTarget && Rt != null)
            {
                float k = 1f - Mathf.Exp(-Speed * Time.deltaTime);
                Rt.anchoredPosition = Vector2.Lerp(Rt.anchoredPosition, TargetPos, k);
                Rt.localScale = Vector3.Lerp(Rt.localScale, Vector3.one * TargetScale, k);
                Rt.localRotation = Quaternion.Slerp(Rt.localRotation, Quaternion.Euler(0, 0, TargetRotation), k);
            }
            if (glow != null)
            {
                glowPhase += Time.deltaTime * 4f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(glowPhase);
                glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * pulse);
            }
        }
    }

    // ===================================================================== cards

    public sealed class CardView : LayoutView, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
        IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public const float W = 170f, H = 236f;

        public CardDef Def;
        public Card Card; // null for previews (choices, tooltips)
        public bool FaceDown;
        public bool Interactive; // forwards pointer events to the controller
        public System.Action<CardView> Clicked;

        private TextMeshProUGUI cost, attack, health, durability, body;
        private Image costFill;
        private Image mark;

        private static readonly Regex KeywordRx = new Regex(
            @"\b(Guard|Haste|Rush|Ward|Frenzy|Venom|Drain|Stealth|Elusive|Tough|First Strike|Flank|Pierce|Freeze|Silence|Pick|Arrival:|Last Breath:|Turn Start:|Turn End:)",
            RegexOptions.Compiled);

        public static string FormatText(string text) =>
            string.IsNullOrEmpty(text) ? "" : KeywordRx.Replace(text, "<color=#7E2A10>$1</color>");

        public static CardView Create(Transform parent, CardDef def, Card card, bool faceDown, BattleController ctl)
        {
            RectTransform rt = UiKit.Rect(faceDown ? "CardBack" : "Card " + def.Name, parent, new Vector2(W, H));
            var v = rt.gameObject.AddComponent<CardView>();
            v.Rt = rt;
            v.Group = rt.gameObject.AddComponent<CanvasGroup>();
            v.Def = def;
            v.Card = card;
            v.FaceDown = faceDown;
            v.Ctl = ctl;
            v.Build();
            return v;
        }

        private void Build()
        {
            glow = UiKit.Img("Glow", Rt, new Vector2(W + 46, H + 46), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);
            UiKit.Img("Shadow", Rt, new Vector2(W, H), new Vector2(5, -7), SpriteFactory.Rounded, new Color(0, 0, 0, 0.45f));
            // Invisible hit area.
            UiKit.Img("Hit", Rt, new Vector2(W, H), Vector2.zero, null, Color.clear, true);
            if (FaceDown || Def == null)
            {
                BuildBack();
                return;
            }

            bool legendary = Def.Rarity == Rarity.Legendary;
            Color tone = Palette.For(Def);
            UiKit.Img("Border", Rt, new Vector2(W, H), Vector2.zero, SpriteFactory.Rounded, legendary ? Palette.Gold : Palette.Ink);
            Image frame = UiKit.Img("Frame", Rt, new Vector2(W - 8, H - 8), Vector2.zero, SpriteFactory.Rounded, tone);
            UiKit.Img("Shade", frame.transform, new Vector2(W - 8, H - 8), Vector2.zero, SpriteFactory.VerticalGradient,
                new Color(1, 1, 1, 0.16f));

            // Art window
            Image artBg = UiKit.Img("ArtWindow", Rt, new Vector2(W - 26, 100), new Vector2(0, 46), SpriteFactory.RoundedSmall, Palette.Ink);
            Image art = UiKit.Img("Art", artBg.transform, new Vector2(W - 32, 94), Vector2.zero, SpriteFactory.RoundedSmall,
                Palette.Mul(tone, 0.72f));
            Sprite sprite = SpriteFactory.Art(Def.ArtKey ?? Def.Id);
            if (sprite != null)
            {
                art.sprite = sprite;
                art.type = Image.Type.Simple;
                art.preserveAspect = false;
                art.color = Color.white;
            }
            else
            {
                UiKit.Img("Light", art.transform, new Vector2(W - 32, 94), Vector2.zero, SpriteFactory.VerticalGradient, new Color(1, 1, 1, 0.22f));
                UiKit.Txt("Initials", art.transform, new Vector2(W - 32, 94), Vector2.zero, UiKit.Initials(Def.Name), 46,
                    new Color(1, 1, 1, 0.35f));
            }

            // Name banner
            Image banner = UiKit.Img("Banner", Rt, new Vector2(W - 6, 30), new Vector2(0, -12), SpriteFactory.RoundedSmall,
                new Color(0.1f, 0.08f, 0.07f, 0.92f));
            UiKit.AutoTxt("Name", banner.transform, new Vector2(W - 22, 28), new Vector2(0, 1), Def.Name, 12, 19, Palette.TextLight);
            if (Def.Collectible)
            {
                Image gem = UiKit.Img("Rarity", banner.transform, new Vector2(14, 14), new Vector2(0, 15), SpriteFactory.Diamond, Palette.Ink);
                UiKit.Img("Fill", gem.transform, new Vector2(10, 10), Vector2.zero, SpriteFactory.Diamond, Palette.Rarity(Def.Rarity));
            }

            // Rules text
            Image box = UiKit.Img("TextBox", Rt, new Vector2(W - 26, 72), new Vector2(0, -66), SpriteFactory.RoundedSmall,
                new Color(Palette.Parchment.r, Palette.Parchment.g, Palette.Parchment.b, 0.94f));
            body = UiKit.AutoTxt("Text", box.transform, new Vector2(W - 36, 66), Vector2.zero, FormatText(Def.Text), 9, 15.5f, Palette.TextDark);

            // Type line
            string type = Def.IsMonster ? (Def.Tribe == Tribe.None ? "Monster" : Def.Tribe.ToString())
                : Def.IsSpell ? "Spell" : Def.Slot.ToString();
            Image pill = UiKit.Img("Type", Rt, new Vector2(84, 20), new Vector2(0, -108), SpriteFactory.RoundedSmall,
                new Color(0.1f, 0.08f, 0.07f, 0.9f));
            UiKit.Txt("Label", pill.transform, new Vector2(84, 20), new Vector2(0, 1), type, 13, Palette.TextLight);

            // Cost
            cost = UiKit.Badge("Cost", Rt, 48, new Vector2(-W / 2 + 16, H / 2 - 16), SpriteFactory.Circle, Palette.Mana,
                Def.Cost.ToString(), 30);
            costFill = cost.transform.parent.Find("Fill").GetComponent<Image>();

            if (Def.IsMonster)
            {
                attack = UiKit.Badge("Attack", Rt, 46, new Vector2(-W / 2 + 16, -H / 2 + 16), SpriteFactory.Circle,
                    Palette.AttackBadge, Def.Attack.ToString(), 28);
                health = UiKit.Badge("Health", Rt, 46, new Vector2(W / 2 - 16, -H / 2 + 16), SpriteFactory.Shield,
                    Palette.HealthBadge, Def.Health.ToString(), 28);
            }
            else if (Def.IsEquipment)
            {
                if (Def.Attack != 0)
                    attack = UiKit.Badge("Attack", Rt, 46, new Vector2(-W / 2 + 16, -H / 2 + 16), SpriteFactory.Circle,
                        Palette.AttackBadge, Signed(Def.Attack), 22);
                if (Def.Health != 0)
                    health = UiKit.Badge("Health", Rt, 46, new Vector2(W / 2 - 16, -H / 2 + 16), SpriteFactory.Shield,
                        Palette.HealthBadge, Signed(Def.Health), 22);
                if (Def.Durability > 0)
                {
                    durability = UiKit.Badge("Durability", Rt, 42, new Vector2(W / 2 - 16, H / 2 - 16), SpriteFactory.Shield,
                        Palette.DurabilityBadge, Def.Durability.ToString(), 24);
                    UiKit.Txt("Caption", durability.transform.parent, new Vector2(60, 14), new Vector2(0, -27),
                        Def.Slot == EquipSlot.Armor ? "PLATING" : "USES", 10, Palette.TextLight, TextAlignmentOptions.Center, true);
                }
            }
        }

        private void BuildBack()
        {
            UiKit.Img("Border", Rt, new Vector2(W, H), Vector2.zero, SpriteFactory.Rounded, Palette.Ink);
            Image face = UiKit.Img("Face", Rt, new Vector2(W - 8, H - 8), Vector2.zero, SpriteFactory.Rounded, Palette.CardBack);
            UiKit.Img("Inner", face.transform, new Vector2(W - 26, H - 26), Vector2.zero, SpriteFactory.Rounded,
                Palette.Mul(Palette.CardBack, 1.35f));
            for (int y = -2; y <= 2; y++)
                for (int x = -1; x <= 1; x++)
                    UiKit.Img("Pattern", face.transform, new Vector2(24, 24), new Vector2(x * 44, y * 42), SpriteFactory.Diamond,
                        new Color(1, 1, 1, 0.08f));
            Image emblem = UiKit.Img("Emblem", face.transform, new Vector2(70, 70), Vector2.zero, SpriteFactory.Circle, Palette.Gold);
            UiKit.Img("EmblemInner", emblem.transform, new Vector2(56, 56), Vector2.zero, SpriteFactory.Circle, Palette.CardBack);
            UiKit.Img("EmblemGem", emblem.transform, new Vector2(30, 30), Vector2.zero, SpriteFactory.Diamond, Palette.Gold);
        }

        private static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

        // Updates the numbers from the live card (cost changes, buffs in hand).
        public void Refresh(Game game)
        {
            if (FaceDown || Def == null || cost == null)
                return;
            int baseCost = Def.Cost;
            int now = Card != null && game != null ? game.CostOf(Card) : baseCost;
            cost.text = now.ToString();
            cost.color = now < baseCost ? Palette.Buffed : now > baseCost ? Palette.Damaged : Palette.TextLight;
            if (Card != null && Def.IsMonster && attack != null)
            {
                attack.text = Card.Attack.ToString();
                attack.color = Card.Attack > Def.Attack ? Palette.Buffed : Card.Attack < Def.Attack ? Palette.Damaged : Palette.TextLight;
                health.text = Card.Health.ToString();
                health.color = Card.Health < Card.MaxHealth ? Palette.Damaged
                    : Card.MaxHealth > Def.Health ? Palette.Buffed : Palette.TextLight;
            }
            if (Card != null && Def.IsEquipment && durability != null && Card.Zone == Zone.Equipped)
                durability.text = Card.Durability.ToString();
        }

        public void SetMarked(bool marked)
        {
            if (mark == null)
            {
                mark = UiKit.Img("Mark", Rt, new Vector2(W - 8, H - 8), Vector2.zero, SpriteFactory.Rounded, new Color(0.1f, 0, 0, 0.6f));
                UiKit.Txt("X", mark.transform, new Vector2(W, 80), Vector2.zero, "REPLACE", 26, Palette.Damaged,
                    TextAlignmentOptions.Center, true);
            }
            mark.gameObject.SetActive(marked);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (Interactive)
                Ctl?.OnHandHover(this, true);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (Interactive)
                Ctl?.OnHandHover(this, false);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Interactive && Ctl != null && !Ctl.BeginCardDrag(this))
                e.pointerDrag = null;
        }

        public void OnDrag(PointerEventData e)
        {
            if (Interactive)
                Ctl?.CardDrag(this);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (Interactive)
                Ctl?.EndCardDrag(this);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging)
                return;
            if (Clicked != null)
            {
                Clicked(this);
                return;
            }
            if (Interactive && e.button == PointerEventData.InputButton.Left)
                Ctl?.CardClicked(this);
        }
    }

    // ===================================================================== board monsters

    public sealed class MonsterView : LayoutView, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler,
        IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public const float W = 124f, H = 156f;
        public Card Card;

        private Image guardBack, ward, frozen, stealth, silenced, flash;
        private TextMeshProUGUI attack, health, zzz;
        private GameObject triggerIcon;
        private TextMeshProUGUI triggerText;

        private sealed class SlotUi
        {
            public Image Bg;
            public TextMeshProUGUI Label;
            public GameObject DurGo;
            public TextMeshProUGUI Dur;
        }

        private readonly Dictionary<EquipSlot, SlotUi> slots = new Dictionary<EquipSlot, SlotUi>();

        public static MonsterView Create(Transform parent, Card card, BattleController ctl)
        {
            RectTransform rt = UiKit.Rect("Monster " + card.Name, parent, new Vector2(W, H));
            var v = rt.gameObject.AddComponent<MonsterView>();
            v.Rt = rt;
            v.Group = rt.gameObject.AddComponent<CanvasGroup>();
            v.Card = card;
            v.Ctl = ctl;
            v.Build();
            return v;
        }

        private void Build()
        {
            CardDef def = Card.Def;
            Color tone = Palette.Tribe(def.Tribe);
            glow = UiKit.Img("Glow", Rt, new Vector2(W + 50, H + 50), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);
            UiKit.Img("Shadow", Rt, new Vector2(W - 6, H - 6), new Vector2(4, -8), SpriteFactory.Circle, new Color(0, 0, 0, 0.45f));
            guardBack = UiKit.Img("Guard", Rt, new Vector2(W + 12, H + 8), new Vector2(0, -2), SpriteFactory.Shield, Palette.Hex("8D8A82"));
            UiKit.Img("GuardInner", guardBack.transform, new Vector2(W, H - 4), Vector2.zero, SpriteFactory.Shield, Palette.Hex("5E5B55"));
            UiKit.Img("Hit", Rt, new Vector2(W, H), Vector2.zero, null, Color.clear, true);

            Image border = UiKit.Img("Border", Rt, new Vector2(W - 8, H - 12), Vector2.zero, SpriteFactory.Circle,
                def.Rarity == Rarity.Legendary ? Palette.Gold : Palette.Ink);
            Image medal = UiKit.Img("Medallion", border.transform, new Vector2(W - 16, H - 20), Vector2.zero, SpriteFactory.Circle, tone);
            Sprite sprite = SpriteFactory.Art(def.ArtKey ?? def.Id);
            if (sprite != null)
            {
                medal.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                Image art = UiKit.Img("Art", medal.transform, new Vector2(W - 16, H - 20), Vector2.zero, sprite, Color.white);
                art.preserveAspect = false;
            }
            else
            {
                UiKit.Img("Light", medal.transform, new Vector2(W - 30, (H - 20) * 0.55f), new Vector2(0, 22), SpriteFactory.Circle,
                    new Color(1, 1, 1, 0.16f));
                UiKit.AutoTxt("Name", medal.transform, new Vector2(W - 30, 50), new Vector2(0, 4), def.Name, 10, 16,
                    new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Center, true);
            }

            stealth = UiKit.Img("Stealth", Rt, new Vector2(W - 8, H - 12), Vector2.zero, SpriteFactory.Circle, Palette.StealthTint);
            frozen = UiKit.Img("Frozen", Rt, new Vector2(W - 8, H - 12), Vector2.zero, SpriteFactory.Circle, Palette.Frozen);
            ward = UiKit.Img("Ward", Rt, new Vector2(W + 6, H + 2), Vector2.zero, SpriteFactory.Circle, Palette.Ward);
            silenced = UiKit.Img("Silenced", Rt, new Vector2(W - 20, 12), new Vector2(0, 8), SpriteFactory.RoundedSmall,
                new Color(0.75f, 0.15f, 0.15f, 0.85f));
            silenced.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);
            flash = UiKit.Img("Flash", Rt, new Vector2(W + 20, H + 20), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);

            attack = UiKit.Badge("Attack", Rt, 44, new Vector2(-W / 2 + 14, -H / 2 + 18), SpriteFactory.Circle, Palette.AttackBadge, "0", 27);
            health = UiKit.Badge("Health", Rt, 44, new Vector2(W / 2 - 14, -H / 2 + 18), SpriteFactory.Shield, Palette.HealthBadge, "0", 27);

            Image trig = UiKit.Img("Trigger", Rt, new Vector2(28, 28), new Vector2(0, -H / 2 + 6), SpriteFactory.Circle, Palette.Ink);
            UiKit.Img("Fill", trig.transform, new Vector2(22, 22), Vector2.zero, SpriteFactory.Circle, Palette.Hex("6A3E8E"));
            triggerText = UiKit.Txt("Label", trig.transform, new Vector2(28, 28), Vector2.zero, "", 12, Palette.TextLight,
                TextAlignmentOptions.Center, true);
            triggerIcon = trig.gameObject;

            zzz = UiKit.Txt("Zzz", Rt, new Vector2(60, 30), new Vector2(W / 2 - 4, H / 2 - 6), "Zzz", 20,
                new Color(0.85f, 0.9f, 1f, 0.9f), TextAlignmentOptions.Center, true);

            // Gear slots across the top of the medallion.
            var order = new[] { EquipSlot.Weapon, EquipSlot.Armor, EquipSlot.Trinket };
            for (int i = 0; i < order.Length; i++)
            {
                EquipSlot s = order[i];
                if (!def.Slots.Contains(s))
                    continue;
                var pos = new Vector2((i - 1) * 36, H / 2 - 4);
                var ui = new SlotUi();
                ui.Bg = UiKit.Img("Slot " + s, Rt, new Vector2(32, 32), pos, SpriteFactory.RoundedSmall, Palette.Ink);
                ui.Label = UiKit.Txt("Label", ui.Bg.transform, new Vector2(32, 32), new Vector2(0, 1), "", 13, Palette.TextLight,
                    TextAlignmentOptions.Center, true);
                Image dur = UiKit.Img("Dur", ui.Bg.transform, new Vector2(18, 18), new Vector2(12, -12), SpriteFactory.Circle, Palette.Ink);
                UiKit.Img("Fill", dur.transform, new Vector2(14, 14), Vector2.zero, SpriteFactory.Circle, Palette.DurabilityBadge);
                ui.Dur = UiKit.Txt("Value", dur.transform, new Vector2(18, 18), Vector2.zero, "", 11, Palette.TextLight,
                    TextAlignmentOptions.Center, true);
                ui.DurGo = dur.gameObject;
                slots[s] = ui;
            }
        }

        public void Refresh(Game game, bool mine)
        {
            Card c = Card;
            CardDef def = c.Def;
            attack.text = c.Attack.ToString();
            attack.color = c.Attack > c.BaseAttack ? Palette.Buffed : c.Attack < c.BaseAttack ? Palette.Damaged : Palette.TextLight;
            health.text = c.Health.ToString();
            health.color = c.Health < c.MaxHealth ? Palette.Damaged : c.MaxHealth > c.BaseHealth ? Palette.Buffed : Palette.TextLight;

            guardBack.gameObject.SetActive(c.Has(Keyword.Guard));
            ward.gameObject.SetActive(c.HasWard);
            frozen.gameObject.SetActive(c.Frozen);
            stealth.gameObject.SetActive(c.InStealth);
            silenced.gameObject.SetActive(c.Silenced);
            zzz.gameObject.SetActive(mine && c.IsSummoningSick && !c.Has(Keyword.Haste) && !c.Has(Keyword.Rush) && game.Current == c.Owner);

            bool lastBreath = !c.Silenced && def.HasAbility(When.LastBreath);
            bool other = !c.Silenced && (def.Abilities.Any(a => a.When != When.LastBreath && a.When != When.Arrival) || def.Auras.Count > 0 || def.CostAuras.Count > 0);
            bool venom = c.Has(Keyword.Venom);
            triggerIcon.SetActive(lastBreath || other || venom);
            triggerText.text = lastBreath ? "LB" : venom ? "V" : "!";
            triggerIcon.transform.Find("Fill").GetComponent<Image>().color =
                lastBreath ? Palette.Hex("6A3E8E") : venom ? Palette.Hex("3E9A3A") : Palette.Hex("D9822B");

            foreach (var kv in slots)
            {
                Card g = c.GearIn(kv.Key);
                SlotUi ui = kv.Value;
                if (g == null)
                {
                    ui.Bg.color = new Color(0.1f, 0.08f, 0.07f, 0.55f);
                    ui.Label.text = kv.Key.ToString().Substring(0, 1);
                    ui.Label.color = new Color(1, 1, 1, 0.3f);
                    ui.DurGo.SetActive(false);
                }
                else
                {
                    ui.Bg.color = Palette.Slot(kv.Key);
                    ui.Label.text = UiKit.Initials(g.Name);
                    ui.Label.color = Palette.TextLight;
                    bool wears = g.Def.Durability > 0;
                    ui.DurGo.SetActive(wears);
                    if (wears)
                        ui.Dur.text = g.Durability.ToString();
                }
            }
        }

        public RectTransform SlotRect(EquipSlot s) => slots.TryGetValue(s, out SlotUi ui) ? ui.Bg.rectTransform : Rt;

        public void Flash(Color c)
        {
            if (isActiveAndEnabled)
                StartCoroutine(FlashRoutine(c));
        }

        private System.Collections.IEnumerator FlashRoutine(Color c)
        {
            yield return Tween.Run(0.35f, k => flash.color = new Color(c.r, c.g, c.b, Mathf.Sin(k * Mathf.PI) * 0.9f));
            flash.color = Color.clear;
        }

        public void OnPointerEnter(PointerEventData e) => Ctl?.OnEntityHover(Card, this, true);
        public void OnPointerExit(PointerEventData e) => Ctl?.OnEntityHover(Card, this, false);

        public void OnBeginDrag(PointerEventData e)
        {
            if (Ctl == null || !Ctl.BeginAttackDrag(this))
                e.pointerDrag = null;
        }

        public void OnDrag(PointerEventData e) { }

        public void OnEndDrag(PointerEventData e) => Ctl?.EndAttackDrag(this);

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging && e.button == PointerEventData.InputButton.Left)
                Ctl?.MonsterClicked(this);
        }
    }

    // ===================================================================== heroes

    public sealed class HeroView : LayoutView, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Player Player;
        private TextMeshProUGUI health, armor;
        private GameObject armorGo;

        public static HeroView Create(Transform parent, Player p, Vector2 pos, BattleController ctl)
        {
            RectTransform rt = UiKit.Rect("Hero " + p.Name, parent, new Vector2(170, 170), pos);
            var v = rt.gameObject.AddComponent<HeroView>();
            v.Rt = rt;
            v.Group = rt.gameObject.AddComponent<CanvasGroup>();
            v.Player = p;
            v.Ctl = ctl;
            v.TargetPos = pos;
            v.Build();
            return v;
        }

        private void Build()
        {
            Color tone = Palette.Tribe((Tribe)(Mathf.Abs(Player.Tamer.Id.GetHashCode()) % 8 + 1));
            glow = UiKit.Img("Glow", Rt, new Vector2(230, 230), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);
            UiKit.Img("Shadow", Rt, new Vector2(164, 164), new Vector2(5, -8), SpriteFactory.Rounded, new Color(0, 0, 0, 0.5f));
            UiKit.Img("Hit", Rt, new Vector2(164, 164), Vector2.zero, null, Color.clear, true);
            Image frame = UiKit.Img("Frame", Rt, new Vector2(164, 164), Vector2.zero, SpriteFactory.Rounded, Palette.Gold);
            Image portrait = UiKit.Img("Portrait", frame.transform, new Vector2(150, 150), Vector2.zero, SpriteFactory.Rounded, tone);
            Sprite sprite = SpriteFactory.Art(Player.Tamer.ArtKey ?? Player.Tamer.Id);
            if (sprite != null)
            {
                portrait.sprite = sprite;
                portrait.type = Image.Type.Simple;
                portrait.color = Color.white;
            }
            else
            {
                UiKit.Img("Light", portrait.transform, new Vector2(150, 150), Vector2.zero, SpriteFactory.VerticalGradient, new Color(1, 1, 1, 0.25f));
                UiKit.Txt("Initials", portrait.transform, new Vector2(150, 150), new Vector2(0, 10), UiKit.Initials(Player.Tamer.Name), 64,
                    new Color(1, 1, 1, 0.4f));
            }
            Image plate = UiKit.Img("NamePlate", Rt, new Vector2(150, 30), new Vector2(0, -80), SpriteFactory.RoundedSmall,
                new Color(0.1f, 0.08f, 0.07f, 0.95f));
            UiKit.AutoTxt("Name", plate.transform, new Vector2(140, 28), new Vector2(0, 1), Player.Name, 12, 20, Palette.TextLight);
            health = UiKit.Badge("Health", Rt, 60, new Vector2(72, -62), SpriteFactory.Shield, Palette.HealthBadge, "30", 32);
            armor = UiKit.Badge("Armor", Rt, 50, new Vector2(72, -4), SpriteFactory.Shield, Palette.DurabilityBadge, "0", 26);
            armorGo = armor.transform.parent.gameObject;
        }

        public void Refresh()
        {
            Hero h = Player.Hero;
            health.text = h.Health.ToString();
            health.color = h.Health < h.MaxHealth ? Palette.Damaged : Palette.TextLight;
            armorGo.SetActive(h.Armor > 0);
            armor.text = h.Armor.ToString();
        }

        public void OnPointerEnter(PointerEventData e) => Ctl?.OnEntityHover(Player.Hero, this, true);
        public void OnPointerExit(PointerEventData e) => Ctl?.OnEntityHover(Player.Hero, this, false);

        public void OnPointerClick(PointerEventData e) { }
    }

    public sealed class SkillView : LayoutView, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Player Player;
        private Image face;
        private TextMeshProUGUI costText, label;

        public static SkillView Create(Transform parent, Player p, Vector2 pos, BattleController ctl)
        {
            RectTransform rt = UiKit.Rect("Skill", parent, new Vector2(100, 100), pos);
            var v = rt.gameObject.AddComponent<SkillView>();
            v.Rt = rt;
            v.Group = rt.gameObject.AddComponent<CanvasGroup>();
            v.Player = p;
            v.Ctl = ctl;
            v.TargetPos = pos;
            v.Build();
            return v;
        }

        private void Build()
        {
            glow = UiKit.Img("Glow", Rt, new Vector2(150, 150), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);
            UiKit.Img("Hit", Rt, new Vector2(92, 92), Vector2.zero, SpriteFactory.Circle, Palette.Ink, true);
            face = UiKit.Img("Face", Rt, new Vector2(84, 84), Vector2.zero, SpriteFactory.Circle, Palette.Hex("5B4A7A"));
            UiKit.Img("Light", face.transform, new Vector2(64, 36), new Vector2(0, 16), SpriteFactory.Circle, new Color(1, 1, 1, 0.15f));
            TamerSkillDef s = Player.Tamer.Skill;
            label = UiKit.AutoTxt("Name", face.transform, new Vector2(76, 50), new Vector2(0, -4), s?.Name ?? "", 10, 16,
                Palette.TextLight, TextAlignmentOptions.Center, true);
            costText = UiKit.Badge("Cost", Rt, 36, new Vector2(0, 46), SpriteFactory.Circle, Palette.Mana, (s?.Cost ?? 0).ToString(), 22);
        }

        public void Refresh(Game game, bool usable)
        {
            face.color = Player.SkillUsedThisTurn ? Palette.Hex("2B2433") : Palette.Hex("5B4A7A");
            label.color = Player.SkillUsedThisTurn ? new Color(1, 1, 1, 0.35f) : Palette.TextLight;
            SetGlow(usable ? Palette.WithAlpha(Palette.Playable, 0.85f) : Color.clear);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left)
                Ctl?.SkillClicked(this);
        }

        public void OnPointerEnter(PointerEventData e) => Ctl?.ShowSkillTooltip(this, true);
        public void OnPointerExit(PointerEventData e) => Ctl?.ShowSkillTooltip(this, false);
    }

    public sealed class ManaView : MonoBehaviour
    {
        private TextMeshProUGUI text;
        private readonly List<Image> crystals = new List<Image>();

        public static ManaView Create(Transform parent, Vector2 pos)
        {
            RectTransform rt = UiKit.Rect("Mana", parent, new Vector2(420, 44), pos);
            var v = rt.gameObject.AddComponent<ManaView>();
            Image pill = UiKit.Img("Pill", rt, new Vector2(84, 40), new Vector2(-168, 0), SpriteFactory.RoundedSmall, new Color(0.08f, 0.1f, 0.16f, 0.9f));
            v.text = UiKit.Txt("Text", pill.transform, new Vector2(84, 40), new Vector2(0, 1), "0/0", 24, Palette.TextLight,
                TextAlignmentOptions.Center, true);
            for (int i = 0; i < Game.MaxManaCap; i++)
            {
                Image back = UiKit.Img("Crystal", rt, new Vector2(26, 26), new Vector2(-104 + i * 28, 0), SpriteFactory.Diamond, Palette.Ink);
                Image fill = UiKit.Img("Fill", back.transform, new Vector2(20, 20), Vector2.zero, SpriteFactory.Diamond, Palette.Mana);
                v.crystals.Add(fill);
            }
            return v;
        }

        public void Refresh(Player p)
        {
            text.text = $"{p.Mana}/{p.MaxMana}";
            for (int i = 0; i < crystals.Count; i++)
            {
                Image c = crystals[i];
                c.transform.parent.gameObject.SetActive(i < Mathf.Max(p.MaxMana, p.Mana));
                c.color = i < p.Mana ? Palette.Mana : Palette.ManaEmpty;
            }
        }
    }
}
