using System;
using UF.Core;
using UF.Match;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Applies the selected graphics tier to Unity's quality settings. Low targets 30 FPS on
    /// weaker Android GPUs, Medium and High target 60 FPS.
    /// </summary>
    public static class GraphicsQuality
    {
        public static void Apply(MatchSettings settings)
        {
            QualityTier tier = settings != null ? settings.qualityTier : QualityTier.High;
            QualitySettings.SetQualityLevel(ResolveQualityLevel(tier), true);
            Application.targetFrameRate = settings != null ? settings.TargetFrameRate : 60;
            QualitySettings.antiAliasing = tier == QualityTier.High ? 4 : tier == QualityTier.Medium ? 2 : 0;
            QualitySettings.shadowDistance = tier == QualityTier.High ? 60f : tier == QualityTier.Medium ? 35f : 15f;
            QualitySettings.pixelLightCount = tier == QualityTier.High ? 4 : tier == QualityTier.Medium ? 2 : 1;
        }

        public static string Label(QualityTier tier)
        {
            return tier.ToString().ToUpperInvariant();
        }

        public static float CrowdDensity(QualityTier tier)
        {
            if (tier == QualityTier.Low)
            {
                return 0.45f;
            }

            return tier == QualityTier.Medium ? 0.72f : 1f;
        }

        public static bool PlayerShadows(QualityTier tier)
        {
            return tier != QualityTier.Low;
        }

        public static float CameraFarClip(QualityTier tier)
        {
            if (tier == QualityTier.Low)
            {
                return 650f;
            }

            return tier == QualityTier.Medium ? 1100f : 2000f;
        }

        private static int ResolveQualityLevel(QualityTier tier)
        {
            string[] names = QualitySettings.names ?? new string[0];
            string wanted = tier.ToString();

            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            int count = Mathf.Max(1, names.Length);
            if (tier == QualityTier.Low)
            {
                return 0;
            }

            return tier == QualityTier.Medium ? count / 2 : count - 1;
        }
    }
}
