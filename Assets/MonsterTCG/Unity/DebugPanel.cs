using System.Linq;
using MonsterTCG.Core;
using UnityEngine;

namespace MonsterTCG.UnityUI
{
    // A quick sandbox for testing cards in play mode. Toggle with F2.
    public sealed class DebugPanel : MonoBehaviour
    {
        public BattleController Controller;
        public bool Visible;

        private string search = "";
        private Vector2 scroll;
        private bool toOpponent;
        private Rect window = new Rect(10, 60, 340, 640);

        private void Update()
        {
            if (InputShim.DebugTogglePressed)
                Visible = !Visible;
        }

        private void OnGUI()
        {
            if (!Visible || Controller == null || Controller.Game == null)
            {
                if (Controller != null && GUI.Button(new Rect(10, 10, 110, 26), "Debug (F2)"))
                    Visible = !Visible;
                return;
            }
            window = GUI.Window(73541, window, Draw, "Monster TCG sandbox");
        }

        private void Draw(int id)
        {
            Game g = Controller.Game;
            Player me = Controller.Me, foe = Controller.Foe;
            Player side = toOpponent ? foe : me;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hide"))
                Visible = false;
            toOpponent = GUILayout.Toggle(toOpponent, "Act on opponent");
            GUILayout.EndHorizontal();

            GUILayout.Label($"Turn {g.TurnNumber} - {g.Current.Name} - {g.Phase}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("10 mana"))
                Do(() => g.CheatSetMana(side, 10, 10));
            if (GUILayout.Button("Draw"))
                Do(() => g.Draw(side));
            if (GUILayout.Button("Ready all"))
                Do(() =>
                {
                    foreach (Card m in side.Board)
                        g.CheatReady(m);
                });
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear enemy board"))
                Do(() =>
                {
                    foreach (Card m in g.OpponentOf(side).Board.ToList())
                        g.Destroy(m);
                });
            if (GUILayout.Button("Enemy hero to 5"))
                Do(() => g.CheatSetHeroHealth(g.OpponentOf(side), 5));
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("Search cards (click: add to hand, Summon: put on board)");
            search = GUILayout.TextField(search ?? "");
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(400));
            foreach (CardDef d in CardDb.All)
            {
                if (!string.IsNullOrEmpty(search)
                    && d.Name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0
                    && d.Id.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"{d.Cost}  {d.Name}  <{d.Type}>", GUILayout.Width(230)))
                    Do(() => g.AddToHand(side, d));
                GUI.enabled = d.IsMonster;
                if (GUILayout.Button("Summon"))
                    Do(() => g.Summon(d, side));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUI.DragWindow();
        }

        private void Do(System.Action action)
        {
            if (Controller.Game == null || Controller.Game.IsOver)
                return;
            action();
            Controller.Game.ResolveDeaths();
            Controller.Pump();
        }
    }
}
