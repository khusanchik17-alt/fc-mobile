#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UF.Editor
{
    /// <summary>
    /// One-time editor setup. The project ships URP shaders, so it needs a Universal pipeline asset
    /// assigned before anything renders. Runs once per editor session and is also available from
    /// the UF/Setup Project menu.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererPath = SettingsFolder + "/URP_Renderer.asset";
        private const string PipelinePath = SettingsFolder + "/URP_Asset.asset";

        static ProjectSetup()
        {
            EditorApplication.delayCall += Run;
        }

        [MenuItem("UF/Setup Project")]
        public static void Run()
        {
            RuntimeMaterialBaker.Bake();

            if (GraphicsSettings.renderPipelineAsset != null)
            {
                return;
            }

            EnsureFolder();
            CreatePipeline();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Ultimate Football: URP pipeline configured.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            }
        }

        private static void CreatePipeline()
        {
            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "URP_Renderer";
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                pipeline.name = "URP_Asset";

                SerializedObject serialized = new SerializedObject(pipeline);
                SerializedProperty rendererList = serialized.FindProperty("m_RendererDataList");
                if (rendererList != null && rendererList.isArray)
                {
                    rendererList.arraySize = 1;
                    rendererList.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.renderPipelineAsset = pipeline;

            int activeQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(activeQuality, false);
        }
    }
}
#endif
