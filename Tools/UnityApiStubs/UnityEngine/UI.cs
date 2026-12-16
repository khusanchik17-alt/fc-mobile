using System;
using System.Collections.Generic;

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

    public class Button : MonoBehaviour
    {
        public bool interactable { get; set; } = true;

        public ButtonClickedEvent onClick { get; } = new ButtonClickedEvent();

        public sealed class ButtonClickedEvent
        {
            private readonly List<UnityAction> listeners = new List<UnityAction>();

            public int ListenerCount => listeners.Count;

            public void AddListener(UnityAction call)
            {
                if (call != null)
                {
                    listeners.Add(call);
                }
            }

            public void RemoveListener(UnityAction call)
            {
                listeners.Remove(call);
            }

            public void RemoveAllListeners()
            {
                listeners.Clear();
            }

            public void Invoke()
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    listeners[i]();
                }
            }
        }
    }

    public class InputField : MonoBehaviour
    {
        public enum ContentType
        {
            Standard = 0,
            IntegerNumber = 1,
            DecimalNumber = 2,
            Alphanumeric = 3
        }

        public Text textComponent { get; set; }
        public string text { get; set; } = string.Empty;
        public int characterLimit { get; set; }
        public ContentType contentType { get; set; }
        public OnChangeEvent onValueChanged { get; } = new OnChangeEvent();
        public SubmitEvent onEndEdit { get; } = new SubmitEvent();

        public void ActivateInputField()
        {
        }

        public void DeactivateInputField()
        {
        }

        public class OnChangeEvent
        {
            private readonly List<UnityAction<string>> listeners = new List<UnityAction<string>>();

            public void AddListener(UnityAction<string> call)
            {
                if (call != null)
                {
                    listeners.Add(call);
                }
            }

            public void RemoveListener(UnityAction<string> call)
            {
                listeners.Remove(call);
            }

            public void Invoke(string value)
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    listeners[i](value);
                }
            }
        }

        public class SubmitEvent
        {
            private readonly List<UnityAction<string>> listeners = new List<UnityAction<string>>();

            public void AddListener(UnityAction<string> call)
            {
                if (call != null)
                {
                    listeners.Add(call);
                }
            }

            public void Invoke(string value)
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    listeners[i](value);
                }
            }
        }
    }

    public delegate void UnityAction();
    public delegate void UnityAction<T>(T argument);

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
