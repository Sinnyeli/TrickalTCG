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
    // Owns one match: builds the battle screen, turns player input into Game actions, and plays
    // the resulting events back as animations. Everything is created in code; see
    // MonsterBattleBootstrap for the entry point.
    public sealed partial class BattleController : MonoBehaviour
    {
        // ---------------- configuration (set by the bootstrap)
        public string PlayerTamerId;
        public string OpponentTamerId;
        public int Seed;
        public float TurnSeconds = 90f;

        // ---------------- state
        public Game Game { get; private set; }
        public Player Me { get; private set; }
        public Player Foe { get; private set; }

        private RectTransform table, boardLayer, handLayer, uiLayer, fxLayer, tooltipLayer, overlayLayer;
        private readonly Dictionary<int, MonsterView> monsterViews = new Dictionary<int, MonsterView>();
        private readonly Dictionary<int, CardView> handViews = new Dictionary<int, CardView>();
        private readonly Dictionary<int, CardView> foeHandViews = new Dictionary<int, CardView>();
        private readonly HeroView[] heroViews = new HeroView[2];
        private readonly SkillView[] skillViews = new SkillView[2];
        private readonly ManaView[] manaViews = new ManaView[2];
        private readonly TextMeshProUGUI[] deckTexts = new TextMeshProUGUI[2];
        private readonly List<GameObject> matchObjects = new List<GameObject>();

        private Button endTurnButton;
        private Image endTurnFace;
        private TextMeshProUGUI endTurnLabel;
        private TextMeshProUGUI logText;
        private readonly List<string> logLines = new List<string>();
        private TextMeshProUGUI toastText;
        private CanvasGroup toastGroup;
        private float toastTimer;
        private TargetArrow arrow;
        private float turnTimer;

        public bool Busy => playing || aiRunning || overlayOpen || Game == null || Game.IsOver || Game.Phase != Phase.Main;
        public bool MyTurn => Game != null && Game.Current == Me && Game.Phase == Phase.Main;

        // ================================================================ setup

        private void Awake()
        {
            BuildScene();
        }

        public void Begin()
        {
            CardDb.EnsureLoaded();
            if (string.IsNullOrEmpty(PlayerTamerId))
                ShowTamerSelect();
            else
                StartMatch(PlayerTamerId, OpponentTamerId);
        }

        private void BuildScene()
        {
            var canvasRt = (RectTransform)transform;
            Image bg = UiKit.Fill("Background", canvasRt, null, Palette.Background);
            UiKit.Fill("Vignette", bg.transform, SpriteFactory.VerticalGradient, new Color(0.35f, 0.25f, 0.15f, 0.25f));

            table = UiKit.Rect("Table", canvasRt, new Vector2(1920, 1080));

            // Table surface
            UiKit.Img("TableShadow", table, new Vector2(1530, 590), new Vector2(8, 8), SpriteFactory.Rounded, new Color(0, 0, 0, 0.5f));
            Image frame = UiKit.Img("TableFrame", table, new Vector2(1520, 580), new Vector2(0, 20), SpriteFactory.Rounded, Palette.TableFrame);
            UiKit.Img("FrameShade", frame.transform, new Vector2(1520, 580), Vector2.zero, SpriteFactory.VerticalGradient, new Color(1, 1, 1, 0.12f));
            Image felt = UiKit.Img("Felt", frame.transform, new Vector2(1480, 540), Vector2.zero, SpriteFactory.Rounded, Palette.TableFelt);
            UiKit.Img("FeltEnemy", felt.transform, new Vector2(1480, 270), new Vector2(0, 135), SpriteFactory.Rounded, Palette.TableFeltEnemy);
            UiKit.Img("Divider", felt.transform, new Vector2(1400, 4), new Vector2(0, 0), null, Palette.WithAlpha(Palette.Gold, 0.35f));
            UiKit.Img("Light", felt.transform, new Vector2(1100, 400), Vector2.zero, SpriteFactory.SoftGlow, new Color(1, 1, 0.85f, 0.06f));
            // Hero platforms
            UiKit.Img("FoePlatform", table, new Vector2(230, 210), new Vector2(0, 356), SpriteFactory.Rounded, new Color(0, 0, 0, 0.35f));
            UiKit.Img("MyPlatform", table, new Vector2(230, 210), new Vector2(0, -318), SpriteFactory.Rounded, new Color(0, 0, 0, 0.35f));
            UiKit.Img("HandTray", table, new Vector2(1060, 150), new Vector2(0, -505), SpriteFactory.Rounded, new Color(0, 0, 0, 0.3f));

            boardLayer = UiKit.Stretch("BoardLayer", table);
            uiLayer = UiKit.Stretch("UiLayer", table);
            handLayer = UiKit.Stretch("HandLayer", table);
            fxLayer = UiKit.Stretch("FxLayer", table);
            tooltipLayer = UiKit.Stretch("TooltipLayer", table);
            overlayLayer = UiKit.Stretch("OverlayLayer", table);

            endTurnButton = UiKit.Button("EndTurn", uiLayer, new Vector2(180, 70), new Vector2(842, 20), "END TURN",
                Palette.Hex("D9A43B"), OnEndTurnClicked, 24);
            endTurnFace = endTurnButton.transform.Find("Face").GetComponent<Image>();
            endTurnLabel = endTurnButton.transform.Find("Label").GetComponent<TextMeshProUGUI>();

            UiKit.Button("MenuButton", uiLayer, new Vector2(110, 44), new Vector2(880, 505), "MENU", Palette.Hex("4A3B30"),
                ToggleMenu, 18);

            Image logPanel = UiKit.Img("History", uiLayer, new Vector2(236, 470), new Vector2(-838, 20), SpriteFactory.Rounded,
                new Color(0.05f, 0.04f, 0.03f, 0.7f));
            UiKit.Txt("Title", logPanel.transform, new Vector2(220, 30), new Vector2(0, 216), "HISTORY", 18, Palette.Gold);
            logText = UiKit.Txt("Lines", logPanel.transform, new Vector2(216, 420), new Vector2(0, -14), "", 14,
                Palette.TextLight, TextAlignmentOptions.BottomLeft);
            logText.overflowMode = TextOverflowModes.Truncate;

            toastText = UiKit.Txt("Toast", fxLayer, new Vector2(1000, 60), new Vector2(0, -205), "", 30, Palette.TextLight,
                TextAlignmentOptions.Center, true);
            toastGroup = toastText.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0;
            toastGroup.blocksRaycasts = false;

            arrow = TargetArrow.Create(fxLayer);
        }

        public void StartMatch(string playerTamerId, string foeTamerId)
        {
            ClearMatch();
            CardDb.EnsureLoaded();
            int seed = Seed != 0 ? Seed : Environment.TickCount;
            var rng = new System.Random(seed);
            TamerDef t0 = CardDb.Tamer(playerTamerId) ?? CardDb.Tamers[0];
            TamerDef t1 = CardDb.Tamer(foeTamerId);
            if (t1 == null)
            {
                var others = CardDb.Tamers.Where(t => t != t0).ToList();
                t1 = others.Count > 0 ? others[rng.Next(others.Count)] : t0;
            }
            List<CardDef> deck0 = CardDb.BuildDeck(SampleTamers.StarterPriority(t0.Id), rng.Next());
            List<CardDef> deck1 = CardDb.BuildDeck(SampleTamers.StarterPriority(t1.Id), rng.Next());
            Game = new Game(t0, deck0, t1, deck1, rng.Next());
            Me = Game.Players[0];
            Foe = Game.Players[1];
            Game.Start();
            Game.Mulligan(Foe, SimpleAI.ChooseMulligan(Foe));
            foreach (GameEvent e in Game.TakeEvents())
                if (e.Kind == EventKind.Log)
                    AddLog(e.Text);

            for (int i = 0; i < 2; i++)
            {
                Player p = Game.Players[i];
                bool mine = p == Me;
                heroViews[i] = HeroView.Create(boardLayer, p, mine ? new Vector2(0, -318) : new Vector2(0, 356), this);
                skillViews[i] = SkillView.Create(uiLayer, p, mine ? new Vector2(175, -330) : new Vector2(175, 368), this);
                manaViews[i] = ManaView.Create(uiLayer, mine ? new Vector2(700, -490) : new Vector2(680, 455));
                Vector2 deckPos = DeckPos(p);
                var stack = UiKit.Rect("Deck", uiLayer, new Vector2(80, 110), deckPos);
                for (int k = 0; k < 3; k++)
                {
                    CardView back = CardView.Create(stack, null, null, true, this);
                    back.FollowTarget = false;
                    back.Rt.localScale = Vector3.one * 0.45f;
                    back.Rt.anchoredPosition = new Vector2(k * 3, k * 3);
                    back.Group.blocksRaycasts = false;
                }
                deckTexts[i] = UiKit.Txt("Count", stack, new Vector2(100, 30), new Vector2(0, -74), "30", 18, Palette.TextLight,
                    TextAlignmentOptions.Center, true);
                matchObjects.Add(heroViews[i].gameObject);
                matchObjects.Add(skillViews[i].gameObject);
                matchObjects.Add(manaViews[i].gameObject);
                matchObjects.Add(stack.gameObject);
            }
            ReconcileFoeHand();
            foreach (CardView v in foeHandViews.Values)
                v.Snap();
            RefreshAll();
            ShowMulligan();
        }

        private void ClearMatch()
        {
            StopAllCoroutines();
            queue.Clear();
            playing = false;
            aiRunning = false;
            aiArrowActive = false;
            CancelInput();
            CloseOverlays();
            foreach (MonsterView v in monsterViews.Values)
                if (v != null)
                    Destroy(v.gameObject);
            foreach (CardView v in handViews.Values.Concat(foeHandViews.Values))
                if (v != null)
                    Destroy(v.gameObject);
            monsterViews.Clear();
            handViews.Clear();
            foeHandViews.Clear();
            foreach (GameObject go in matchObjects)
                if (go != null)
                    Destroy(go);
            matchObjects.Clear();
            foreach (Transform child in fxLayer)
                if (arrow == null || child != arrow.transform)
                    if (toastText == null || child != toastText.transform)
                        Destroy(child.gameObject);
            ClearTooltip();
            logLines.Clear();
            if (logText != null)
                logText.text = "";
            Game = null;
        }

        // ================================================================ frame update

        private void Update()
        {
            if (InputShim.EscapePressed)
            {
                if (mode != InputMode.Idle)
                    CancelInput();
                else
                    ToggleMenu();
            }
            if (Game == null)
                return;
            LayoutBoards();
            LayoutHand();
            LayoutFoeHand();
            UpdateInput();
            UpdateHighlights();
            UpdateTooltip();
            UpdateTimer();
            UpdateToast();
            UpdateWatchdog();
        }

        private Vector2 DeckPos(Player p) => p == Me ? new Vector2(870, -240) : new Vector2(870, 270);

        private static Vector2 BoardPos(bool mine, int index, int count) =>
            new Vector2((index - (count - 1) / 2f) * 140f, mine ? -90f : 134f);

        private void LayoutBoards()
        {
            foreach (Player p in Game.Players)
            {
                bool mine = p == Me;
                List<MonsterView> views = p.Board.Where(c => monsterViews.ContainsKey(c.Id)).Select(c => monsterViews[c.Id]).ToList();
                int gap = mine ? insertIndex : -1;
                int n = views.Count + (gap >= 0 ? 1 : 0);
                int slot = 0;
                foreach (MonsterView v in views)
                {
                    if (slot == gap)
                        slot++;
                    v.TargetPos = BoardPos(mine, slot, n);
                    slot++;
                }
                if (gap >= 0)
                    placementPos = BoardPos(true, Mathf.Min(gap, n - 1), n);
            }
        }

        private void LayoutHand()
        {
            List<CardView> views = Me.Hand
                .Where(c => handViews.ContainsKey(c.Id))
                .Select(c => handViews[c.Id])
                .Where(v => v != dragCard)
                .ToList();
            int n = views.Count;
            float spacing = Mathf.Min(118f, 720f / Mathf.Max(1, n));
            int hoverIndex = hoverCard != null && mode == InputMode.Idle ? views.IndexOf(hoverCard) : -1;
            for (int i = 0; i < n; i++)
            {
                CardView v = views[i];
                float off = i - (n - 1) / 2f;
                float x = off * spacing;
                if (hoverIndex >= 0 && i != hoverIndex)
                    x += Mathf.Sign(i - hoverIndex) * 42f;
                if (i == hoverIndex)
                {
                    v.TargetPos = new Vector2(x, -350f);
                    v.TargetScale = 1.5f;
                    v.TargetRotation = 0f;
                }
                else
                {
                    v.TargetPos = new Vector2(x, -482f - off * off * 2.4f);
                    v.TargetScale = 1f;
                    v.TargetRotation = -off * 2.8f;
                }
                int wanted = i == hoverIndex ? n : i;
                if (v.transform.GetSiblingIndex() != wanted && i != hoverIndex)
                    v.transform.SetSiblingIndex(wanted);
            }
            if (hoverIndex >= 0 && views[hoverIndex].transform.GetSiblingIndex() != handLayer.childCount - 1)
                views[hoverIndex].transform.SetAsLastSibling();
        }

        private void LayoutFoeHand()
        {
            List<CardView> views = Foe.Hand.Where(c => foeHandViews.ContainsKey(c.Id)).Select(c => foeHandViews[c.Id]).ToList();
            int n = views.Count;
            float spacing = Mathf.Min(72f, 560f / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                float off = i - (n - 1) / 2f;
                views[i].TargetPos = new Vector2(off * spacing, 512f + off * off * 1.6f);
                views[i].TargetScale = 0.62f;
                views[i].TargetRotation = off * 2.5f + 180f;
            }
        }

        // ================================================================ syncing views with the model

        private MonsterView EnsureMonsterView(Card c)
        {
            if (monsterViews.TryGetValue(c.Id, out MonsterView v))
                return v;
            v = MonsterView.Create(boardLayer, c, this);
            monsterViews[c.Id] = v;
            int index = c.Owner.Board.IndexOf(c);
            v.TargetPos = BoardPos(c.Owner == Me, Mathf.Max(0, index), Mathf.Max(1, c.Owner.Board.Count));
            v.Rt.anchoredPosition = spawnHints.TryGetValue(c.Id, out Vector2 hint) ? hint : v.TargetPos;
            spawnHints.Remove(c.Id);
            v.Refresh(Game, c.Owner == Me);
            return v;
        }

        private CardView EnsureHandView(Card c, Vector2 from)
        {
            if (c.Owner == Me)
            {
                if (handViews.TryGetValue(c.Id, out CardView v))
                    return v;
                v = CardView.Create(handLayer, c.Def, c, false, this);
                v.Interactive = true;
                v.Rt.anchoredPosition = from;
                v.Rt.localScale = Vector3.one * 0.5f;
                handViews[c.Id] = v;
                v.Refresh(Game);
                return v;
            }
            if (foeHandViews.TryGetValue(c.Id, out CardView back))
                return back;
            back = CardView.Create(handLayer, null, c, true, this);
            back.Group.blocksRaycasts = false;
            back.Rt.anchoredPosition = from;
            back.Rt.localScale = Vector3.one * 0.4f;
            foeHandViews[c.Id] = back;
            return back;
        }

        private void RemoveHandView(Card c, bool animateAway = false)
        {
            Dictionary<int, CardView> dict = c.Owner == Me ? handViews : foeHandViews;
            if (!dict.TryGetValue(c.Id, out CardView v))
                return;
            dict.Remove(c.Id);
            if (v == null)
                return;
            if (animateAway)
                StartCoroutine(FadeAndDestroy(v.Group, v.gameObject, 0.25f));
            else
                Destroy(v.gameObject);
        }

        private void RemoveMonsterView(Card c, bool animate)
        {
            if (!monsterViews.TryGetValue(c.Id, out MonsterView v))
                return;
            monsterViews.Remove(c.Id);
            if (v == null)
                return;
            if (animate)
                StartCoroutine(DeathRoutine(v));
            else
                Destroy(v.gameObject);
        }

        private IEnumerator DeathRoutine(MonsterView v)
        {
            v.FollowTarget = false;
            v.Group.blocksRaycasts = false;
            yield return Tween.Run(0.35f, k =>
            {
                if (v == null)
                    return;
                v.Group.alpha = 1f - k;
                v.Rt.localScale = Vector3.one * (1f - 0.4f * k);
                v.Rt.localRotation = Quaternion.Euler(0, 0, k * 12f);
            });
            if (v != null)
                Destroy(v.gameObject);
        }

        private IEnumerator FadeAndDestroy(CanvasGroup g, GameObject go, float duration)
        {
            yield return Tween.Fade(g, 0f, duration);
            if (go != null)
                Destroy(go);
        }

        private void ReconcileFoeHand()
        {
            foreach (Card c in Foe.Hand)
                EnsureHandView(c, DeckPos(Foe));
            foreach (int id in foeHandViews.Keys.ToList())
                if (!Foe.Hand.Any(c => c.Id == id))
                    RemoveHandView(foeHandViews[id].Card);
        }

        // Brings every view in line with the model (used at the end of each animation batch).
        private void ReconcileAll()
        {
            if (Game == null)
                return;
            var onBoard = new HashSet<int>(Game.Players.SelectMany(p => p.Board).Select(c => c.Id));
            foreach (int id in monsterViews.Keys.ToList())
                if (!onBoard.Contains(id))
                    RemoveMonsterView(monsterViews[id].Card, true);
            foreach (Player p in Game.Players)
                foreach (Card c in p.Board)
                    EnsureMonsterView(c);

            foreach (Card c in Me.Hand)
                if (dragCard == null || c != dragCard.Card)
                    EnsureHandView(c, DeckPos(Me));
            foreach (int id in handViews.Keys.ToList())
                if (!Me.Hand.Any(c => c.Id == id))
                    RemoveHandView(handViews[id].Card, true);
            ReconcileFoeHand();
        }

        public void RefreshAll()
        {
            if (Game == null)
                return;
            foreach (MonsterView v in monsterViews.Values)
                if (v != null)
                    v.Refresh(Game, v.Card.Owner == Me);
            for (int i = 0; i < 2; i++)
            {
                Player p = Game.Players[i];
                heroViews[i]?.Refresh();
                manaViews[i]?.Refresh(p);
                skillViews[i]?.Refresh(Game, p == Me && MyTurn && !Busy && Game.CanUseSkill(p));
                if (deckTexts[i] != null)
                    deckTexts[i].text = p.Deck.Count.ToString();
            }
            foreach (CardView v in handViews.Values)
                v.Refresh(Game);
            RefreshEndTurn();
        }

        private void RefreshEndTurn()
        {
            if (endTurnButton == null || Game == null)
                return;
            bool mine = MyTurn;
            endTurnButton.interactable = mine && !Busy;
            bool nothingLeft = mine && !Me.Hand.Any(c => Game.CanPlay(c)) && !Me.Board.Any(m => Game.CanAttack(m)) && !Game.CanUseSkill(Me);
            endTurnFace.color = !mine ? Palette.Hex("5A5550") : nothingLeft ? Palette.Hex("3FAE57") : Palette.Hex("D9A43B");
            string label = mine ? "END TURN" : "ENEMY TURN";
            if (mine && TurnSeconds > 0 && turnTimer <= 20f)
                label += $"\n<size=70%>{Mathf.CeilToInt(Mathf.Max(0, turnTimer))}s</size>";
            endTurnLabel.text = label;
        }

        // ================================================================ positions

        public Vector2 PosOf(Entity e)
        {
            if (e is Hero h)
                return heroViews[h.Owner.Index] != null ? heroViews[h.Owner.Index].Rt.anchoredPosition : Vector2.zero;
            if (e is Card c)
            {
                if (monsterViews.TryGetValue(c.Id, out MonsterView mv) && mv != null)
                    return mv.Rt.anchoredPosition;
                if (c.IsEquipment && c.Wearer != null && monsterViews.TryGetValue(c.Wearer.Id, out MonsterView wv) && wv != null)
                    return wv.Rt.anchoredPosition + wv.SlotRect(c.Def.Slot).anchoredPosition;
                if (handViews.TryGetValue(c.Id, out CardView hv) && hv != null)
                    return hv.Rt.anchoredPosition;
                if (foeHandViews.TryGetValue(c.Id, out CardView fv) && fv != null)
                    return fv.Rt.anchoredPosition;
            }
            return Vector2.zero;
        }

        private RectTransform RectOf(Entity e)
        {
            if (e is Hero h)
                return heroViews[h.Owner.Index]?.Rt;
            if (e is Card c && monsterViews.TryGetValue(c.Id, out MonsterView mv) && mv != null)
                return mv.Rt;
            return null;
        }

        private Vector2 PointerLocal()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(table, InputShim.PointerPosition, null, out Vector2 local);
            return local;
        }

        // ================================================================ feedback

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;
            toastText.text = message;
            toastGroup.alpha = 1f;
            toastTimer = 1.8f;
        }

        private void UpdateToast()
        {
            if (toastTimer <= 0)
                return;
            toastTimer -= Time.deltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.4f);
        }

        // A burst with a number on it (damage, heal...).
        private void Popup(Vector2 pos, string text, Color color, float size = 96f)
        {
            Image burst = UiKit.Img("Popup", fxLayer, new Vector2(size, size), pos, SpriteFactory.Burst, color);
            UiKit.Txt("Text", burst.transform, new Vector2(size * 1.6f, size), new Vector2(0, 2), text, size * 0.36f,
                Palette.TextLight, TextAlignmentOptions.Center, true);
            var group = burst.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            StartCoroutine(PopupRoutine(burst.rectTransform, group));
        }

        private IEnumerator PopupRoutine(RectTransform rt, CanvasGroup g)
        {
            rt.localScale = Vector3.one * 0.3f;
            yield return Tween.Scale(rt, 1f, 0.16f, Ease.OutBack);
            yield return new WaitForSeconds(0.55f);
            yield return Tween.Run(0.3f, k =>
            {
                if (rt == null)
                    return;
                g.alpha = 1f - k;
                rt.anchoredPosition += new Vector2(0, 40f * Time.deltaTime);
            });
            if (rt != null)
                Destroy(rt.gameObject);
        }

        // Plain floating text that drifts upward.
        private void FloatText(Vector2 pos, string text, Color color, float fontSize = 30f)
        {
            TextMeshProUGUI t = UiKit.Txt("Float", fxLayer, new Vector2(400, 60), pos, text, fontSize, color,
                TextAlignmentOptions.Center, true);
            var g = t.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            StartCoroutine(FloatRoutine(t.rectTransform, g));
        }

        private IEnumerator FloatRoutine(RectTransform rt, CanvasGroup g)
        {
            Vector2 start = rt.anchoredPosition;
            yield return Tween.Run(1.1f, k =>
            {
                if (rt == null)
                    return;
                rt.anchoredPosition = start + new Vector2(0, 60f * k);
                g.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            });
            if (rt != null)
                Destroy(rt.gameObject);
        }

        private void AddLog(string line)
        {
            if (string.IsNullOrEmpty(line))
                return;
            if (line.StartsWith("---"))
                line = $"<color=#D9B45A>{line.Trim('-', ' ')}</color>";
            logLines.Add(line);
            while (logLines.Count > 24)
                logLines.RemoveAt(0);
            if (logText != null)
                logText.text = string.Join("\n", logLines);
        }

        // ================================================================ timer

        private void UpdateTimer()
        {
            if (!MyTurn || TurnSeconds <= 0 || overlayOpen)
                return;
            if (!playing)
                turnTimer -= Time.deltaTime;
            if (turnTimer <= 0f && !playing && !aiRunning)
            {
                Toast("Time's up!");
                CancelInput();
                Game.EndTurn(Me);
                Pump();
            }
        }

        private void OnEndTurnClicked()
        {
            if (!MyTurn || Busy)
                return;
            CancelInput();
            Game.EndTurn(Me);
            Pump();
        }
    }
}
