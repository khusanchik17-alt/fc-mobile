namespace UnityEngine
{
    public static class QualitySettings
    {
        public static string[] names => new string[0];

        public static int GetQualityLevel()
        {
            return 0;
        }

        public static void SetQualityLevel(int index, bool applyExpensiveChanges)
        {
        }

        public static Rendering.RenderPipelineAsset renderPipeline { get; set; }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode
    {
        Off = 0,
        On = 1,
        TwoSided = 2,
        ShadowsOnly = 3
    }

    public enum IndexFormat
    {
        UInt16 = 0,
        UInt32 = 1
    }

    public enum BlendMode
    {
        Zero = 0,
        One = 1,
        DstColor = 2,
        SrcColor = 3,
        OneMinusDstColor = 4,
        SrcAlpha = 5,
        OneMinusSrcColor = 6,
        DstAlpha = 7,
        OneMinusDstAlpha = 8,
        SrcAlphaSaturate = 9,
        OneMinusSrcAlpha = 10
    }

    public enum CastShadows
    {
        Off = 0,
        On = 1,
        TwoSided = 2,
        ShadowsOnly = 3
    }

    public class RenderPipelineAsset : ScriptableObject
    {
    }

    public static class GraphicsSettings
    {
        public static RenderPipelineAsset renderPipelineAsset { get; set; }
    }
}
