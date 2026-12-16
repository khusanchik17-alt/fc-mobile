using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Resolves the font used by every runtime-built uGUI screen. The font is bundled in
    /// Resources instead of relying on a built-in editor font, which is not guaranteed to be
    /// present in an Android player build.
    /// </summary>
    public static class UiFont
    {
        private const string BundledFontPath = "Fonts/DejaVuSans";
        private static Font resolved;

        public static Font Resolve()
        {
            if (resolved != null)
            {
                return resolved;
            }

            resolved = Resources.Load<Font>(BundledFontPath);
            if (resolved == null)
            {
                resolved = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (resolved == null)
            {
                resolved = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return resolved;
        }
    }
}
