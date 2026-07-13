#if UNITY_EDITOR
using PlasticBallLab.PitchLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PlasticBallLab.Editor
{
    [InitializeOnLoad]
    public static class PitchLabProjectSetup
    {
        private const string SceneDirectory = "Assets/Scenes";
        private const string ScenePath = SceneDirectory + "/PitchLab.unity";
        private const string SettingsDirectory = "Assets/Settings";
        private const string RendererPath = SettingsDirectory + "/BackyardBallRenderer.asset";
        private const string PipelinePath = SettingsDirectory + "/BackyardBallURP.asset";

        static PitchLabProjectSetup()
        {
            EditorApplication.delayCall += SetupProject;
        }

        [MenuItem("Plastic Ball Lab/Create Pitch Lab Scene")]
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

        private static void SetupProject()
        {
            EnsureUrpConfigured();
            CreateSceneIfMissing();
        }

        private static void EnsureUrpConfigured()
        {
            if (!AssetDatabase.IsValidFolder(SettingsDirectory))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }

            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            // Keep the prototype capture-friendly on Apple Silicon. HDR and the SRP
            // batcher can be enabled again once the art pipeline replaces the small
            // runtime-created materials used by the pitch lab.
            pipeline.supportsHDR = false;
            pipeline.useSRPBatcher = false;

            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null || renderer.postProcessData == null)
            {
                if (renderer != null)
                {
                    AssetDatabase.DeleteAsset(RendererPath);
                }

                ScriptableRendererData initializedRenderer = pipeline.LoadBuiltinRendererData();
                string initializedPath = AssetDatabase.GetAssetPath(initializedRenderer);
                if (initializedPath != RendererPath)
                {
                    string moveError = AssetDatabase.MoveAsset(initializedPath, RendererPath);
                    if (!string.IsNullOrEmpty(moveError))
                    {
                        Debug.LogError($"Could not move initialized URP renderer: {moveError}");
                    }
                }
            }

            if (GraphicsSettings.defaultRenderPipeline != pipeline)
            {
                GraphicsSettings.defaultRenderPipeline = pipeline;
            }

            int previousQualityLevel = QualitySettings.GetQualityLevel();
            for (int qualityLevel = 0; qualityLevel < QualitySettings.names.Length; qualityLevel++)
            {
                QualitySettings.SetQualityLevel(qualityLevel, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(previousQualityLevel, false);

            AssetDatabase.SaveAssets();
        }
    }
}
#endif
