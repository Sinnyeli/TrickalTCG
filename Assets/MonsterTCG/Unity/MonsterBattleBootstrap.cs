using UnityEngine;
using UnityEngine.UI;

namespace MonsterTCG.UnityUI
{
    // Drop this on an empty GameObject in any scene and press Play: it builds the camera (if the
    // scene has none), the EventSystem, the canvas and the whole battle screen in code.
    public sealed class MonsterBattleBootstrap : MonoBehaviour
    {
        [Tooltip("Tamer id for the player (e.g. T_ARMSMITH). Empty = show the Tamer select screen.")]
        public string playerTamer = "";

        [Tooltip("Tamer id for the opponent. Empty = random.")]
        public string opponentTamer = "";

        [Tooltip("Random seed. 0 = different every game.")]
        public int seed;

        [Tooltip("Seconds per player turn. 0 = no timer.")]
        public float turnSeconds = 90f;

        [Tooltip("Adds the F2 sandbox panel for testing cards.")]
        public bool debugPanel = true;

        private void Start()
        {
            CardData.LoadFromResources();
            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                var cam = camGo.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.Background;
                cam.orthographic = true;
            }
            InputShim.AddEventSystem();

            var canvasGo = new GameObject("MonsterTCG Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var controller = canvasGo.AddComponent<BattleController>();
            controller.PlayerTamerId = playerTamer;
            controller.OpponentTamerId = opponentTamer;
            controller.Seed = seed;
            controller.TurnSeconds = turnSeconds;

            if (debugPanel)
                canvasGo.AddComponent<DebugPanel>().Controller = controller;

            controller.Begin();
        }
    }
}
