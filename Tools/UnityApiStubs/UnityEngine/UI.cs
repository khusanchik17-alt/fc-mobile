namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour
    {
        public Color color { get; set; } = Color.white;

        public bool raycastTarget { get; set; }

        public RectTransform rectTransform => GetComponent<RectTransform>();
    }

    public class Image : Graphic
    {
    }

    public class Text : Graphic
    {
        public Font font { get; set; }

        public FontStyle fontStyle { get; set; }

        public int fontSize { get; set; }

        public TextAnchor alignment { get; set; }

        public HorizontalWrapMode horizontalOverflow { get; set; }

        public VerticalWrapMode verticalOverflow { get; set; }

        public string text { get; set; }
    }

    public class CanvasScaler : MonoBehaviour
    {
        public enum ScaleMode
        {
            ConstantPixelSize = 0,
            ScaleWithScreenSize = 1,
            ConstantPhysicalSize = 2
        }

        public ScaleMode uiScaleMode { get; set; }

        public Vector2 referenceResolution { get; set; }

        public float matchWidthOrHeight { get; set; }
    }

    public class GraphicRaycaster : MonoBehaviour
    {
    }
}
