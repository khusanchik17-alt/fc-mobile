namespace UnityEngine
{
    public static class QualitySettings
    {
        private static int qualityLevel;

        public static string[] names => new[] { "Low", "Medium", "High" };
        public static int antiAliasing { get; set; }
        public static float shadowDistance { get; set; }
        public static int pixelLightCount { get; set; }

        public static int GetQualityLevel()
        {
            return qualityLevel;
        }

        public static void SetQualityLevel(int index, bool applyExpensiveChanges)
        {
            qualityLevel = index;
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
