using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Presentation
{
    /// <summary>
    /// Draws a visible startup backdrop and surfaces unhandled Unity errors on screen. This keeps
    /// a broken startup from looking like an empty black screen on a device without logcat.
    /// </summary>
    public sealed class StartupDiagnostics : MonoBehaviour
    {
        private const int MaxErrorLength = 2400;
        private static StartupDiagnostics instance;
        private GameObject startupPanel;
        private Text errorText;
        private string errors = string.Empty;
        private bool startupComplete;

        public static void Install()
        {
            if (instance != null)
            {
                return;
            }

            GameObject diagnosticsObject = new GameObject("StartupDiagnostics");
            instance = diagnosticsObject.AddComponent<StartupDiagnostics>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            BuildBackdrop();
            BuildErrorOverlay();
            Application.logMessageReceived += HandleLog;
        }

        public static void MarkStarted()
        {
            if (instance == null)
            {
                return;
            }

            instance.startupComplete = true;
            if (instance.startupPanel != null)
            {
                instance.startupPanel.SetActive(false);
            }

            if (string.IsNullOrEmpty(instance.errors) && instance.errorText != null)
            {
                instance.errorText.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void BuildBackdrop()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            startupPanel = new GameObject("StartupPanel", typeof(RectTransform), typeof(Image));
            startupPanel.transform.SetParent(canvas.transform, false);
            Image background = startupPanel.GetComponent<Image>();
            background.color = new Color(0.025f, 0.055f, 0.12f, 0.9f);

            RectTransform panelRect = startupPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(980f, 210f);

            Text title = CreateText(startupPanel.transform, "ULTIMATE FOOTBALL", 52, new Color(1f, 0.84f, 0.3f),
                new Vector2(0.5f, 0.66f), new Vector2(940f, 90f));
            title.fontStyle = FontStyle.Bold;

            CreateText(startupPanel.transform, "Starting match engine...", 24, new Color(0.72f, 0.82f, 0.95f),
                new Vector2(0.5f, 0.3f), new Vector2(800f, 40f));
        }

        private void BuildErrorOverlay()
        {
            GameObject overlayObject = new GameObject("StartupErrorOverlay", typeof(Canvas));
            overlayObject.transform.SetParent(gameObject.transform, false);

            Canvas canvas = overlayObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvas.overrideSorting = true;

            CanvasScaler scaler = overlayObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panelObject = new GameObject("ErrorPanel", typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(canvas.transform, false);
            Image panel = panelObject.GetComponent<Image>();
            panel.color = new Color(0.12f, 0.01f, 0.01f, 0.94f);
            Stretch(panelObject.GetComponent<RectTransform>());

            errorText = CreateText(canvas.transform, string.Empty, 22, new Color(1f, 0.85f, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(1500f, 700f));
            errorText.alignment = TextAnchor.UpperLeft;
            errorText.gameObject.SetActive(false);
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            string message = condition + "\n" + stackTrace;
            errors += message + "\n\n";
            if (errors.Length > MaxErrorLength)
            {
                errors = errors.Substring(errors.Length - MaxErrorLength);
            }

            if (!startupComplete && errorText != null)
            {
                errorText.text = errors;
                errorText.gameObject.SetActive(true);
            }

            try
            {
                string path = Path.Combine(Application.persistentDataPath, "startup-errors.txt");
                File.AppendAllText(path, message + "\n\n");
            }
            catch (Exception)
            {
                // Diagnostics must never crash the game.
            }
        }

        private static Text CreateText(Transform parent, string value, int size, Color color, Vector2 anchor, Vector2 sizeDelta)
        {
            GameObject textObject = new GameObject("StartupText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = UiFont.Resolve();
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = sizeDelta;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
