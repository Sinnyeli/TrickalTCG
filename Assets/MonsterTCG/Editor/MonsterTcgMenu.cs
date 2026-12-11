using System.IO;
using MonsterTCG.UnityUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterTCG.EditorTools
{
    public static class MonsterTcgMenu
    {
        private const string ScenePath = "Assets/MonsterTCG/Scenes/MonsterBattle.unity";

        [MenuItem("Tools/Monster TCG/Open Battle Scene", priority = 0)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                RebuildScene();
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // Recreates the test scene from scratch: a camera and one GameObject with the bootstrap.
        [MenuItem("Tools/Monster TCG/Rebuild Battle Scene", priority = 1)]
        public static void RebuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(21, 17, 14, 255);
            cam.orthographic = true;
            camGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("MonsterTCG", typeof(MonsterBattleBootstrap));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Monster TCG: battle scene saved to " + ScenePath + ". Press Play to start.");
        }
    }
}
