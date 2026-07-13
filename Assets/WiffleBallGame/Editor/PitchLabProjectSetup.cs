#if UNITY_EDITOR
using BackyardWiffle.PitchLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackyardWiffle.Editor
{
    [InitializeOnLoad]
    public static class PitchLabProjectSetup
    {
        private const string SceneDirectory = "Assets/Scenes";
        private const string ScenePath = SceneDirectory + "/PitchLab.unity";

        static PitchLabProjectSetup()
        {
            EditorApplication.delayCall += CreateSceneIfMissing;
        }

        [MenuItem("Wiffle Ball/Create Pitch Lab Scene")]
        public static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder(SceneDirectory))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Pitch Lab Runtime Bootstrap").AddComponent<PitchLabBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log($"Created Pitch Lab scene at {ScenePath}");
        }

        private static void CreateSceneIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                CreateScene();
            }
        }
    }
}
#endif

