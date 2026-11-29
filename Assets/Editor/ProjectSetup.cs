// Exit Liquidity v2 — Unity editor setup.
// Creates the Main scene (GameManager + camera) so the project opens playable.
// Run from the editor menu (Exit Liquidity > Setup Main Scene) or headless:
//   Unity -batchmode -nographics -quit -projectPath <path>
//         -executeMethod ExitLiquidity.Editor.ProjectSetup.CreateMainScene
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExitLiquidity.Editor
{
    public static class ProjectSetup
    {
        [MenuItem("Exit Liquidity/Setup Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var gm = new GameObject("GameManager");
            gm.AddComponent<ExitLiquidity.Unity.GameManager>();
            gm.AddComponent<ExitLiquidity.Unity.InputController>();

            var cam = new GameObject("Main Camera");
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 0, -10);

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            bool saved = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            AssetDatabase.Refresh();
            if (saved)
                Debug.Log("[ExitLiquidity] Main scene created at Assets/Scenes/Main.unity");
            else
                Debug.LogError("[ExitLiquidity] FAILED to save Main scene at Assets/Scenes/Main.unity");
        }
    }
}
