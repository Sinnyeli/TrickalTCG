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
        private bool overlayOpen;
        private readonly List<GameObject> overlays = new List<GameObject>();
        private GameObject menu;
        private string opponentChoice; // null = random
        private string lastPlayerTamer, lastFoeTamer;

        private RectTransform OverlayRoot(string name, float dim)
        {
            RectTransform root = UiKit.Stretch(name, overlayLayer);
            root.offsetMin = new Vector2(-400, -200);
            root.offsetMax = new Vector2(400, 200);
            var img = root.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, dim);
            img.raycastTarget = true;
            overlays.Add(root.gameObject);
            overlayOpen = true;
            return root;
        }

        // Child container that uses the table's coordinates (the dim root is oversized).
        private static RectTransform Content(RectTransform root) => UiKit.Rect("Content", root, new Vector2(1920, 1080));

        private void CloseOverlays()
        {
            foreach (GameObject go in overlays)
                if (go != null)
                    Destroy(go);
            overlays.Clear();
            menu = null;
            overlayOpen = false;
        }

        // ================================================================ Tamer select

        public void ShowTamerSelect()
        {
            ClearMatch();
            RectTransform root = OverlayRoot("TamerSelect", 0.85f);
            RectTransform c = Content(root);
            UiKit.Txt("Title", c, new Vector2(1400, 90), new Vector2(0, 380), "CHOOSE YOUR TAMER", 64, Palette.Gold,
                TextAlignmentOptions.Center, true);
            UiKit.Txt("Subtitle", c, new Vector2(1400, 40), new Vector2(0, 320),
                "Battle system prototype. All cards and names are placeholders.", 24, Palette.TextLight);

            IReadOnlyList<TamerDef> tamers = CardDb.Tamers;
            for (int i = 0; i < tamers.Count; i++)
            {
                TamerDef t = tamers[i];
                float x = (i - (tamers.Count - 1) / 2f) * 340f;
                Image panel = UiKit.Img("Tamer", c, new Vector2(310, 470), new Vector2(x, -10), SpriteFactory.Rounded,
                    new Color(0.12f, 0.1f, 0.09f, 0.96f));
                Color tone = Palette.Tribe((Tribe)(Mathf.Abs(t.Id.GetHashCode()) % 8 + 1));
                Image portrait = UiKit.Img("Portrait", panel.transform, new Vector2(150, 150), new Vector2(0, 140), SpriteFactory.Rounded, tone);
                UiKit.Txt("Initials", portrait.transform, new Vector2(150, 150), Vector2.zero, UiKit.Initials(t.Name), 60, new Color(1, 1, 1, 0.45f));
                UiKit.Txt("Name", panel.transform, new Vector2(290, 40), new Vector2(0, 40), t.Name, 34, Palette.Gold);
                UiKit.Txt("Text", panel.transform, new Vector2(280, 50), new Vector2(0, 0), t.Text, 19, Palette.TextLight);
                if (t.Skill != null)
                {
                    UiKit.Txt("Skill", panel.transform, new Vector2(280, 30), new Vector2(0, -50), $"{t.Skill.Name} ({t.Skill.Cost})", 22,
                        Palette.Hex("9DB8FF"));
                    UiKit.Txt("SkillText", panel.transform, new Vector2(270, 80), new Vector2(0, -105), t.Skill.Text, 17,
                        Palette.TextLight);
                }
                string id = t.Id;
                UiKit.Button("Play", panel.transform, new Vector2(200, 56), new Vector2(0, -190), "PLAY", Palette.Hex("3FAE57"),
                    () => StartMatch(id, opponentChoice), 26);
            }

            Button opp = null;
            opp = UiKit.Button("Opponent", c, new Vector2(420, 54), new Vector2(0, -330), OpponentLabel(), Palette.Hex("4A3B30"),
                () =>
                {
                    var ids = new List<string> { null };
                    ids.AddRange(CardDb.Tamers.Select(t => t.Id));
                    opponentChoice = ids[(ids.IndexOf(opponentChoice) + 1) % ids.Count];
                    opp.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = OpponentLabel();
                }, 22);
        }

        private string OpponentLabel() =>
            "Opponent: " + (opponentChoice == null ? "Random" : CardDb.Tamer(opponentChoice)?.Name ?? "Random");

        // ================================================================ mulligan

        private readonly List<CardView> mulliganViews = new List<CardView>();
        private readonly HashSet<Card> mulliganMarked = new HashSet<Card>();

        private void ShowMulligan()
        {
            lastPlayerTamer = Me.Tamer.Id;
            lastFoeTamer = Foe.Tamer.Id;
            mulliganViews.Clear();
            mulliganMarked.Clear();
            RectTransform root = OverlayRoot("Mulligan", 0.65f);
            RectTransform c = Content(root);
            UiKit.Txt("Title", c, new Vector2(1400, 80), new Vector2(0, 330), "STARTING HAND", 58, Palette.Gold,
                TextAlignmentOptions.Center, true);
            string order = Game.First == Me ? "You go first." : "You go second and get a Spark (+1 mana once).";
            UiKit.Txt("Subtitle", c, new Vector2(1400, 40), new Vector2(0, 270), "Click cards to replace them. " + order, 24, Palette.TextLight);

            List<Card> hand = Me.Hand.ToList();
            for (int i = 0; i < hand.Count; i++)
            {
                Card card = hand[i];
                CardView v = CardView.Create(c, card.Def, card, false, this);
                v.TargetPos = new Vector2((i - (hand.Count - 1) / 2f) * 250f, 20f);
                v.TargetScale = 1.3f;
                v.Rt.anchoredPosition = DeckPos(Me);
                v.Rt.localScale = Vector3.one * 0.4f;
                v.Clicked = view =>
                {
                    bool marked = !mulliganMarked.Remove(view.Card);
                    if (marked)
                        mulliganMarked.Add(view.Card);
                    view.SetMarked(marked);
                };
                mulliganViews.Add(v);
            }
            UiKit.Button("Confirm", c, new Vector2(240, 66), new Vector2(0, -260), "CONFIRM", Palette.Hex("3FAE57"), ConfirmMulligan, 28);
        }

        private void ConfirmMulligan()
        {
            foreach (CardView v in mulliganViews)
            {
                if (v == null)
                    continue;
                if (mulliganMarked.Contains(v.Card))
                {
                    v.transform.SetParent(fxLayer, true);
                    v.Group.blocksRaycasts = false;
                    v.FollowTarget = false;
                    StartCoroutine(Tween.Move(v.Rt, DeckPos(Me), 0.3f, Ease.InCubic));
                    StartCoroutine(FadeAndDestroy(v.Group, v.gameObject, 0.35f));
                }
                else
                {
                    v.transform.SetParent(handLayer, true);
                    v.Clicked = null;
                    v.Interactive = true;
                    v.SetMarked(false);
                    handViews[v.Card.Id] = v;
                }
            }
            mulliganViews.Clear();
            CloseOverlays();
            Game.Mulligan(Me, mulliganMarked.ToList());
            mulliganMarked.Clear();
            Pump();
        }

        // ================================================================ Pick choice

        private void ShowChoice()
        {
            PendingChoice pc = Game.PendingChoiceFor(Me);
            if (pc == null)
                return;
            RectTransform root = OverlayRoot("Choice", 0.7f);
            RectTransform c = Content(root);
            UiKit.Txt("Title", c, new Vector2(1400, 80), new Vector2(0, 300), pc.Prompt ?? "Pick a card", 54, Palette.Gold,
                TextAlignmentOptions.Center, true);
            for (int i = 0; i < pc.Options.Count; i++)
            {
                int index = i;
                CardView v = CardView.Create(c, pc.Options[i], null, false, this);
                v.TargetPos = new Vector2((i - (pc.Options.Count - 1) / 2f) * 290f, 0f);
                v.TargetScale = 1.45f;
                v.Rt.anchoredPosition = new Vector2(0, -100);
                v.Rt.localScale = Vector3.one * 0.3f;
                v.Clicked = _ =>
                {
                    CloseOverlays();
                    Game.ResolveChoice(Me, index);
                    Pump();
                };
            }
        }

        // ================================================================ game over

        private void ShowGameOver()
        {
            CancelInput();
            RectTransform root = OverlayRoot("GameOver", 0.7f);
            RectTransform c = Content(root);
            string title = Game.IsDraw ? "DRAW" : Game.Winner == Me ? "VICTORY" : "DEFEAT";
            Color color = Game.Winner == Me ? Palette.Gold : Palette.TextLight;
            TextMeshProUGUI t = UiKit.Txt("Title", c, new Vector2(1400, 160), new Vector2(0, 120), title, 130, color,
                TextAlignmentOptions.Center, true);
            t.rectTransform.localScale = Vector3.one * 0.3f;
            StartCoroutine(Tween.Scale(t.rectTransform, 1f, 0.45f, Ease.OutBack));
            UiKit.Txt("Turns", c, new Vector2(1000, 40), new Vector2(0, 20), $"Game length: {Game.TurnNumber} turns", 26, Palette.TextLight);
            UiKit.Button("Rematch", c, new Vector2(240, 66), new Vector2(-140, -110), "REMATCH", Palette.Hex("3FAE57"),
                () => StartMatch(lastPlayerTamer, lastFoeTamer), 26);
            UiKit.Button("NewGame", c, new Vector2(240, 66), new Vector2(140, -110), "NEW GAME", Palette.Hex("D9A43B"),
                ShowTamerSelect, 26);
        }

        // ================================================================ pause menu

        private void ToggleMenu()
        {
            if (menu != null)
            {
                overlays.Remove(menu);
                Destroy(menu);
                menu = null;
                overlayOpen = overlays.Count > 0;
                return;
            }
            if (overlayOpen)
                return;
            CancelInput();
            RectTransform root = OverlayRoot("Menu", 0.6f);
            menu = root.gameObject;
            RectTransform c = Content(root);
            UiKit.Img("Panel", c, new Vector2(420, 460), Vector2.zero, SpriteFactory.Rounded, new Color(0.12f, 0.1f, 0.09f, 0.97f));
            UiKit.Txt("Title", c, new Vector2(400, 60), new Vector2(0, 170), "MENU", 44, Palette.Gold);
            UiKit.Button("Resume", c, new Vector2(300, 60), new Vector2(0, 80), "RESUME", Palette.Hex("3FAE57"), ToggleMenu, 24);
            UiKit.Button("Concede", c, new Vector2(300, 60), new Vector2(0, 0), "CONCEDE", Palette.Hex("B5573C"), () =>
            {
                ToggleMenu();
                if (Game != null && !Game.IsOver && Game.Phase == Phase.Main)
                {
                    Game.Concede(Me);
                    Pump();
                }
            }, 24);
            UiKit.Button("NewGame", c, new Vector2(300, 60), new Vector2(0, -80), "NEW GAME", Palette.Hex("D9A43B"), ShowTamerSelect, 24);
            UiKit.Button("Quit", c, new Vector2(300, 60), new Vector2(0, -160), "QUIT", Palette.Hex("4A3B30"), Quit, 24);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
