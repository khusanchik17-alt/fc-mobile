using System;
using System.Collections;
using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Simulation;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UF.Presentation
{
    /// <summary>
    /// Runtime match interface: scoreboard, clock, radar, stamina and possession indicators,
    /// touch controls, notices, goal banner, pause/full-time panels and the keyboard help panel.
    /// Everything is built with uGUI at runtime so the scene stays a single bootstrap object.
    /// </summary>
    public sealed class MatchHud : MonoBehaviour
    {
        private const float RadarWidth = 230f;
        private const float RadarHeight = 152f;
        private const float StaminaBarWidth = 278f;
        private const float PossessionBarWidth = 278f;

        private Font font;
        private RectTransform matchRoot;
        private MatchEngine engine;
        private MatchInput input;

        private RectTransform scoreboardRoot;
        private Text homeText;
        private Text awayText;
        private Text scoreText;
        private Text clockText;
        private Text phaseText;
        private Text shootoutText;
        private Text controlsText;
        private Text statsText;
        private GameObject controlsObject;
        private GameObject radarObject;
        private Image ballDot;
        private readonly List<Image> radarDots = new List<Image>(22);

        private RectTransform playerStatusRoot;
        private Text playerStatusName;
        private Text playerStatusDetail;
        private Image staminaFill;
        private Text staminaText;
        private float displayedStamina = 1f;

        private RectTransform matchIndicatorRoot;
        private Text possessionText;
        private Image possessionFill;
        private Image possessionAwayFill;
        private Text attackText;
        private float displayedPossessionHome = 0.5f;

        private RectTransform touchControlsRoot;
        private VirtualJoystick joystick;
        private readonly Dictionary<string, Button> controlButtons = new Dictionary<string, Button>();
        private readonly List<string> controlButtonIds = new List<string>();

        private GameObject noticeObject;
        private CanvasGroup noticeGroup;
        private Text noticeText;
        private float noticeTimer;
        private float statsTimer;

        private GameObject goalObject;
        private Text goalText;
        private Coroutine goalRoutine;

        private GameObject fullTimeObject;
        private Text fullTimeTitle;
        private Text fullTimeScore;
        private Text fullTimeStats;
        private Text fullTimeHint;
        private GameObject pauseObject;
        private Button pauseButton;
        private Button resumeButton;
        private Button pauseMenuButton;
        private Button rematchButton;
        private Button fullTimeMenuButton;
        private bool rematchAvailable;
        private Rect appliedSafeArea;
        private int appliedScreenWidth;
        private int appliedScreenHeight;
        private bool safeAreaApplied;

        public RectTransform MatchRoot => matchRoot;
        public RectTransform ScoreboardRoot => scoreboardRoot;
        public Text HomeText => homeText;
        public Text AwayText => awayText;
        public Text ScoreText => scoreText;
        public Text ClockText => clockText;
        public Text PhaseText => phaseText;
        public Text StaminaText => staminaText;
        public Image StaminaFill => staminaFill;
        public RectTransform PlayerStatusRoot => playerStatusRoot;
        public RectTransform MatchIndicatorRoot => matchIndicatorRoot;
        public Text PossessionText => possessionText;
        public Image PossessionFill => possessionFill;
        public Image PossessionAwayFill => possessionAwayFill;
        public Text AttackText => attackText;
        public VirtualJoystick Joystick => joystick;
        public RectTransform TouchControlsRoot => touchControlsRoot;
        public IReadOnlyList<string> ControlButtonIds => controlButtonIds;
        public bool IsInputBound => input != null;
        public float DisplayedStamina => displayedStamina;
        public float DisplayedPossessionHome => displayedPossessionHome;
        public Button PauseButton => pauseButton;
        public Button ResumeButton => resumeButton;
        public Button PauseMenuButton => pauseMenuButton;
        public Button RematchButton => rematchButton;
        public Button FullTimeMenuButton => fullTimeMenuButton;
        public Text FullTimeTitle => fullTimeTitle;
        public Text FullTimeScore => fullTimeScore;
        public Text FullTimeStats => fullTimeStats;

        public event Action PauseRequested;
        public event Action ResumeRequested;
        public event Action RematchRequested;
        public event Action MenuRequested;

        public void Bind(MatchEngine match, MatchInput matchInput = null)
        {
            EnsureCanvas();
            Unsubscribe();

            engine = match;
            input = matchInput;

            if (matchRoot == null)
            {
                matchRoot = CreateRect("MatchHudRoot", transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                matchRoot.anchorMin = Vector2.zero;
                matchRoot.anchorMax = Vector2.one;
                matchRoot.offsetMin = Vector2.zero;
                matchRoot.offsetMax = Vector2.zero;
            }

            ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);

            for (int i = matchRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(matchRoot.GetChild(i).gameObject);
            }

            radarDots.Clear();
            controlButtons.Clear();
            controlButtonIds.Clear();
            rematchAvailable = false;

            BuildScoreboard();
            BuildRadar();
            BuildStats();
            BuildPlayerStatus();
            BuildMatchIndicator();
            BuildTouchControls();
            BuildControls();
            BuildNotices();
            BuildPanels();
            BuildPauseButton();

            if (engine.IsOneVsOne)
            {
                Button substitute = GetControlButton("SUB");
                if (substitute != null)
                {
                    substitute.gameObject.SetActive(false);
                    controlButtons.Remove("SUB");
                    controlButtonIds.Remove("SUB");
                }
            }

            WireControlButtons();

            engine.ScoreChanged += OnScoreChanged;
            engine.NoticeRaised += ShowNotice;
            engine.GoalScored += OnGoalScored;
            engine.MatchFinished += OnMatchFinished;

            fullTimeObject.SetActive(false);
            pauseObject.SetActive(false);
            goalObject.SetActive(false);
            noticeObject.SetActive(false);
            statsTimer = 0f;
            OnScoreChanged(engine.Score[0], engine.Score[1]);
            UpdatePlayerStatus();
            UpdateMatchIndicator();
            UpdateSprintButton();

            if (clockText != null && engine.Clock != null)
            {
                clockText.text = engine.Clock.DisplayTime;
            }

            if (phaseText != null)
            {
                phaseText.text = PhaseLabel(engine.Phase);
            }

            rematchButton.gameObject.SetActive(rematchAvailable);
        }

        private void Awake()
        {
            EnsureCanvas();
        }

        private void EnsureCanvas()
        {
            if (gameObject.GetComponent<Canvas>() == null)
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            if (gameObject.GetComponent<CanvasScaler>() == null)
            {
                CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null)
                {
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
            }
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (engine == null)
            {
                return;
            }

            engine.ScoreChanged -= OnScoreChanged;
            engine.NoticeRaised -= ShowNotice;
            engine.GoalScored -= OnGoalScored;
            engine.MatchFinished -= OnMatchFinished;
        }

        private void Update()
        {
            if (engine == null || engine.Clock == null)
            {
                return;
            }

            if (clockText != null)
            {
                clockText.text = engine.Clock.DisplayTime;
            }

            if (phaseText != null)
            {
                phaseText.text = PhaseLabel(engine.Phase);
            }

            if (shootoutText != null)
            {
                shootoutText.gameObject.SetActive(engine.IsShootout);
                if (engine.IsShootout)
                {
                    shootoutText.text = string.Format("PENS  {0} - {1}", engine.ShootoutScore[0], engine.ShootoutScore[1]);
                }
            }

            if (pauseButton != null)
            {
                pauseButton.gameObject.SetActive(engine.Phase != MatchPhase.FullTime && !pauseObject.activeSelf);
            }

            UpdateRadar();
            UpdatePlayerStatus();
            UpdateMatchIndicator();
            UpdateSprintButton();

            ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);

            statsTimer -= Time.deltaTime;
            if (statsTimer <= 0f)
            {
                statsTimer = 0.25f;
                UpdateStats();
            }

            if (noticeObject != null && noticeObject.activeSelf)
            {
                noticeTimer -= Time.unscaledDeltaTime;
                if (noticeTimer <= 0f)
                {
                    noticeGroup.alpha = Mathf.MoveTowards(noticeGroup.alpha, 0f, Time.unscaledDeltaTime * 2.2f);
                    if (noticeGroup.alpha <= 0.01f)
                    {
                        noticeObject.SetActive(false);
                    }
                }
            }
        }

        private void BuildScoreboard()
        {
            Image bar = CreatePanel("Scoreboard", matchRoot, new Color(0.015f, 0.025f, 0.055f, 0.86f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(600f, 70f));
            scoreboardRoot = bar.rectTransform;

            homeText = CreateText("HomeName", bar.transform, 26, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 0f), new Vector2(210f, 44f));
            awayText = CreateText("AwayName", bar.transform, 26, TextAnchor.MiddleRight,
                Color.white, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-26f, 0f), new Vector2(210f, 44f));
            scoreText = CreateText("Score", bar.transform, 34, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(150f, 48f));
            scoreText.fontStyle = FontStyle.Bold;

            TeamDefinition home = engine.Config.Home;
            TeamDefinition away = engine.Config.Away;
            homeText.text = home.shortName;
            awayText.text = away.shortName;
            homeText.color = Brighten(home.primaryColor);
            awayText.color = Brighten(away.primaryColor);

            clockText = CreateText("Clock", matchRoot, 22, TextAnchor.MiddleCenter,
                new Color(0.82f, 0.90f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(180f, 30f));
            phaseText = CreateText("Phase", matchRoot, 15, TextAnchor.MiddleCenter,
                new Color(1f, 0.82f, 0.32f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -122f), new Vector2(360f, 24f));

            shootoutText = CreateText("ShootoutScore", matchRoot, 24, TextAnchor.MiddleCenter,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -152f), new Vector2(420f, 30f));
            shootoutText.fontStyle = FontStyle.Bold;
            shootoutText.gameObject.SetActive(false);
        }

        private void BuildRadar()
        {
            radarObject = CreatePanel("Radar", matchRoot, new Color(0.02f, 0.07f, 0.045f, 0.88f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-26f, 26f), new Vector2(RadarWidth, RadarHeight)).gameObject;

            Image centerLine = CreatePanel("RadarLine", radarObject.transform, new Color(1f, 1f, 1f, 0.16f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(2f, RadarHeight - 12f));
            centerLine.transform.SetAsFirstSibling();

            for (int i = 0; i < engine.Players.Count; i++)
            {
                Image dot = CreatePanel("RadarDot", radarObject.transform, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(8f, 8f));
                radarDots.Add(dot);
            }

            ballDot = CreatePanel("RadarBall", radarObject.transform, new Color(1f, 0.9f, 0.2f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(10f, 10f));
        }

        private void UpdateRadar()
        {
            if (radarObject == null || engine == null || engine.Ball == null)
            {
                return;
            }

            bool visible = engine.Config.Settings.showRadar;
            radarObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            float halfX = RadarWidth * 0.5f - 10f;
            float halfZ = RadarHeight * 0.5f - 10f;
            Color homeColor = Brighten(engine.Config.Home.primaryColor);
            Color awayColor = Brighten(engine.Config.Away.primaryColor);

            for (int i = 0; i < radarDots.Count && i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                Image dot = radarDots[i];
                dot.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Clamp(player.Position.x / GameConstants.HalfLength, -1f, 1f) * halfX,
                    Mathf.Clamp(player.Position.z / GameConstants.HalfWidth, -1f, 1f) * halfZ);
                dot.color = player.TeamIndex == 0 ? homeColor : awayColor;
            }

            ballDot.rectTransform.anchoredPosition = new Vector2(
                Mathf.Clamp(engine.Ball.Position.x / GameConstants.HalfLength, -1f, 1f) * halfX,
                Mathf.Clamp(engine.Ball.Position.z / GameConstants.HalfWidth, -1f, 1f) * halfZ);
        }

        private void BuildStats()
        {
            Image panel = CreatePanel("Stats", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.78f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(560f, 96f));

            statsText = CreateText("StatsText", panel.transform, 14, TextAnchor.MiddleLeft,
                new Color(0.86f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -10f), new Vector2(528f, 76f));
            statsText.text = string.Empty;
        }

        private void UpdateStats()
        {
            if (statsText == null || engine == null)
            {
                return;
            }

            TeamState home = engine.GetTeam(0);
            TeamState away = engine.GetTeam(1);
            if (home == null || away == null)
            {
                return;
            }

            int homePossession = HomePossessionPercent(home, away);
            int awayPossession = 100 - homePossession;

            statsText.text = string.Format(
                "POSSESSION   {0}% - {1}%          SUBS   {2} - {3}\n" +
                "SHOTS   {4} - {5}     ON TARGET   {6} - {7}\n" +
                "PASSES   {8} - {9}     CROSSES   {10} - {11}\n" +
                "CORNERS   {12} - {13}     FOULS   {14} - {15}",
                homePossession, awayPossession, home.SubsLeft, away.SubsLeft,
                home.Shots, away.Shots, home.ShotsOnTarget, away.ShotsOnTarget,
                home.Passes, away.Passes, home.Crosses, away.Crosses,
                home.Corners, away.Corners, home.Fouls, away.Fouls);
        }

        private void BuildPlayerStatus()
        {
            playerStatusRoot = CreatePanel("PlayerStatus", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.8f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -18f), new Vector2(310f, 96f)).rectTransform;

            Text title = CreateText("PlayerStatusTitle", playerStatusRoot, 12, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -8f), new Vector2(278f, 18f));
            title.text = "SELECTED PLAYER";

            playerStatusName = CreateText("PlayerName", playerStatusRoot, 20, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -26f), new Vector2(278f, 26f));
            playerStatusName.fontStyle = FontStyle.Bold;

            playerStatusDetail = CreateText("PlayerDetail", playerStatusRoot, 13, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -50f), new Vector2(278f, 18f));

            Image staminaBackground = CreatePanel("StaminaBar", playerStatusRoot, new Color(0f, 0f, 0f, 0.55f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(16f, 12f), new Vector2(StaminaBarWidth, 14f));

            staminaFill = CreatePanel("StaminaFill", staminaBackground.transform, new Color(0.24f, 0.86f, 0.38f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(StaminaBarWidth, 14f));

            staminaText = CreateText("StaminaValue", playerStatusRoot, 13, TextAnchor.MiddleRight,
                new Color(0.86f, 0.92f, 1f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-16f, 10f), new Vector2(80f, 18f));
            staminaText.text = "100%";
        }

        private void UpdatePlayerStatus()
        {
            if (playerStatusRoot == null || playerStatusName == null)
            {
                return;
            }

            PlayerAgent controlled = engine != null ? engine.ControlledPlayer : null;
            if (controlled == null || controlled.Definition == null)
            {
                playerStatusName.text = "NO PLAYER";
                playerStatusDetail.text = "Waiting for kick off";
                displayedStamina = 0f;
                if (staminaFill != null)
                {
                    staminaFill.rectTransform.sizeDelta = new Vector2(0f, 14f);
                }

                if (staminaText != null)
                {
                    staminaText.text = "0%";
                }

                return;
            }

            displayedStamina = Mathf.Clamp01(controlled.Stamina);
            playerStatusName.text = string.Format("{0}. {1}", controlled.Definition.number, controlled.Definition.playerName);
            playerStatusDetail.text = string.Format("{0}     OVR {1}     {2}", controlled.Definition.PositionLabel,
                controlled.Definition.rating, controlled.IsGoalkeeper ? "GK" : "OUTFIELD");

            if (staminaFill != null)
            {
                staminaFill.rectTransform.sizeDelta = new Vector2(StaminaBarWidth * displayedStamina, 14f);
                staminaFill.color = displayedStamina > 0.55f
                    ? new Color(0.24f, 0.86f, 0.38f)
                    : displayedStamina > 0.28f
                        ? new Color(1f, 0.78f, 0.18f)
                        : new Color(0.95f, 0.32f, 0.3f);
            }

            if (staminaText != null)
            {
                staminaText.text = Mathf.RoundToInt(displayedStamina * 100f) + "%";
            }
        }

        private void BuildMatchIndicator()
        {
            matchIndicatorRoot = CreatePanel("MatchIndicator", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.8f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -18f), new Vector2(310f, 64f)).rectTransform;

            Text title = CreateText("MatchIndicatorTitle", matchIndicatorRoot, 12, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -8f), new Vector2(278f, 18f));
            title.text = "MATCH INDICATOR";

            possessionText = CreateText("PossessionText", matchIndicatorRoot, 13, TextAnchor.MiddleLeft,
                new Color(0.86f, 0.92f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -26f), new Vector2(278f, 18f));
            possessionText.text = "POSSESSION  50% - 50%";

            Image possessionBackground = CreatePanel("PossessionBar", matchIndicatorRoot, new Color(0f, 0f, 0f, 0.55f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(16f, 12f), new Vector2(PossessionBarWidth, 10f));

            possessionFill = CreatePanel("PossessionHomeFill", possessionBackground.transform, new Color(0.2f, 0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(PossessionBarWidth, 10f));

            possessionAwayFill = CreatePanel("PossessionAwayFill", possessionBackground.transform, new Color(1f, 0.55f, 0.2f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(PossessionBarWidth * 0.5f, 0f), new Vector2(PossessionBarWidth * 0.5f, 10f));

            attackText = CreateText("AttackIndicator", matchIndicatorRoot, 13, TextAnchor.MiddleLeft,
                new Color(1f, 0.84f, 0.3f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -26f), new Vector2(140f, 18f));
            attackText.text = "MIDFIELD";
        }

        private void UpdateMatchIndicator()
        {
            if (matchIndicatorRoot == null || possessionText == null || engine == null)
            {
                return;
            }

            TeamState home = engine.GetTeam(0);
            TeamState away = engine.GetTeam(1);
            if (home == null || away == null)
            {
                return;
            }

            float total = home.PossessionSeconds + away.PossessionSeconds;
            float homeShare = total > 0.01f ? home.PossessionSeconds / total : 0.5f;
            displayedPossessionHome = homeShare;

            if (possessionFill != null)
            {
                possessionFill.rectTransform.sizeDelta = new Vector2(PossessionBarWidth * homeShare, 10f);
                possessionFill.color = Brighten(engine.Config.Home.primaryColor);
            }

            if (possessionAwayFill != null)
            {
                possessionAwayFill.rectTransform.sizeDelta = new Vector2(PossessionBarWidth * (1f - homeShare), 10f);
                possessionAwayFill.rectTransform.anchoredPosition = new Vector2(PossessionBarWidth * homeShare, 0f);
                possessionAwayFill.color = Brighten(engine.Config.Away.primaryColor);
            }

            int homePercent = Mathf.RoundToInt(homeShare * 100f);
            possessionText.text = string.Format("POSSESSION  {0}% - {1}%", homePercent, 100 - homePercent);
            if (attackText != null)
            {
                attackText.text = AttackLabel();
            }
        }

        private string AttackLabel()
        {
            if (engine == null || engine.Ball == null)
            {
                return "BALL READY";
            }

            if (!engine.HasUserTeam)
            {
                return "SPECTATOR";
            }

            float relative = engine.Ball.Position.x * (engine.UserTeamIndex == 0 ? 1f : -1f);
            if (relative > 18f)
            {
                return "ATTACKING";
            }

            if (relative < -18f)
            {
                return "DEFENDING";
            }

            return "MIDFIELD";
        }

        private void BuildTouchControls()
        {
            touchControlsRoot = CreatePanel("TouchControls", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.55f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-26f, 190f), new Vector2(330f, 170f)).rectTransform;

            Text title = CreateText("TouchControlsTitle", touchControlsRoot, 12, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -8f), new Vector2(300f, 18f));
            title.text = "TOUCH CONTROLS";

            string[] ids = { "PASS", "SHOT", "THROUGH", "SPRINT", "TACKLE", "SWITCH", "SKILL", "SUB" };
            string[] labels = { "PASS", "SHOT", "THRU", "SPRINT", "TACKLE", "SWITCH", "SKILL", "SUB" };

            for (int i = 0; i < ids.Length; i++)
            {
                int column = i % 4;
                int row = i / 4;
                CreateControlButton(ids[i], labels[i], touchControlsRoot,
                    new Vector2(12f + column * 79f, -32f - row * 68f), new Vector2(72f, 60f));
            }

            RectTransform joystickBackground = CreatePanel("Joystick", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.45f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(120f, 380f), new Vector2(170f, 170f)).rectTransform;

            RectTransform knob = CreatePanel("JoystickKnob", joystickBackground, new Color(0.72f, 0.84f, 1f, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(76f, 76f)).rectTransform;

            joystick = joystickBackground.gameObject.AddComponent<VirtualJoystick>();
            joystick.Setup(joystickBackground, knob, 62f);
        }

        private void CreateControlButton(string id, string label, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = CreateRect("Control_" + id, parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.06f, 0.13f, 0.24f, 0.92f);
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.interactable = true;

            Text text = CreateText("Label", rect, 13, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            text.text = label;
            text.fontStyle = FontStyle.Bold;

            controlButtons[id] = button;
            controlButtonIds.Add(id);
        }

        private void WireControlButtons()
        {
            if (input == null)
            {
                return;
            }

            if (joystick != null)
            {
                input.BindJoystick(joystick);
            }

            WireControlButton("PASS", input.PressPass);
            WireControlButton("SHOT", input.PressShot);
            WireControlButton("THROUGH", input.PressThroughBall);
            WireControlButton("SPRINT", input.ToggleSprint);
            WireControlButton("TACKLE", input.PressTackle);
            WireControlButton("SWITCH", input.PressSwitch);
            WireControlButton("SKILL", input.PressSkill);
            WireControlButton("SUB", input.PressSubstitute);
        }

        private void WireControlButton(string id, UnityAction action)
        {
            Button button = GetControlButton(id);
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        public Button GetControlButton(string id)
        {
            Button button;
            return controlButtons.TryGetValue(id, out button) ? button : null;
        }

        private void UpdateSprintButton()
        {
            Button sprintButton = GetControlButton("SPRINT");
            if (sprintButton == null)
            {
                return;
            }

            Image image = sprintButton.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            image.color = input != null && input.SprintHeld
                ? new Color(0.95f, 0.72f, 0.16f, 0.95f)
                : new Color(0.06f, 0.13f, 0.24f, 0.92f);
        }

        private void BuildControls()
        {
            controlsObject = CreatePanel("Controls", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.72f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(26f, 26f), new Vector2(340f, 236f)).gameObject;

            controlsText = CreateText("ControlsText", controlsObject.transform, 15, TextAnchor.UpperLeft,
                new Color(0.86f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -12f), new Vector2(310f, 212f));
            string substituteLine = engine.IsOneVsOne ? string.Empty : "V               Substitute (tap)\n";
            string switchLine = engine.IsOneVsOne
                ? "C               Switch outfield / goalkeeper\n"
                : "C               Switch player\n";
            controlsText.text =
                (engine.IsOneVsOne ? "1 VS AI CONTROLS\n" : "CONTROLS\n") +
                "WASD / Arrows   Move\n" +
                "Shift           Sprint\n" +
                "Space           Pass (tap) / Shot (hold)\n" +
                "E               Through ball\n" +
                "J               Tackle\n" +
                "L               Skill move\n" +
                switchLine +
                substituteLine +
                "H               Toggle this help\n" +
                "Esc / P         Pause";
        }

        private void BuildNotices()
        {
            noticeObject = CreatePanel("Notice", matchRoot, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 120f), new Vector2(1000f, 64f)).gameObject;
            noticeGroup = noticeObject.AddComponent<CanvasGroup>();
            noticeText = CreateText("NoticeText", noticeObject.transform, 36, TextAnchor.MiddleCenter,
                new Color(1f, 0.86f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1000f, 64f));
        }

        private void BuildPanels()
        {
            goalObject = CreatePanel("GoalBanner", matchRoot, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(1200f, 150f)).gameObject;

            Text shadow = CreateText("GoalShadow", goalObject.transform, 92, TextAnchor.MiddleCenter,
                new Color(0f, 0f, 0f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(5f, -5f), new Vector2(1200f, 150f));
            shadow.fontStyle = FontStyle.Bold;
            shadow.text = "GOAL!";

            goalText = CreateText("GoalText", goalObject.transform, 92, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1200f, 150f));
            goalText.fontStyle = FontStyle.Bold;
            goalText.text = "GOAL!";

            fullTimeObject = CreatePanel("FullTime", matchRoot, new Color(0.02f, 0.035f, 0.07f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 430f)).gameObject;

            fullTimeTitle = CreateText("FullTimeTitle", fullTimeObject.transform, 42, TextAnchor.MiddleCenter,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -28f), new Vector2(680f, 52f));
            fullTimeTitle.fontStyle = FontStyle.Bold;
            fullTimeTitle.text = "FULL TIME";

            fullTimeScore = CreateText("FullTimeScore", fullTimeObject.transform, 48, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -82f), new Vector2(680f, 54f));
            fullTimeScore.fontStyle = FontStyle.Bold;

            fullTimeStats = CreateText("FullTimeStats", fullTimeObject.transform, 18, TextAnchor.MiddleLeft,
                new Color(0.86f, 0.92f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -142f), new Vector2(620f, 118f));
            fullTimeStats.text = string.Empty;

            fullTimeHint = CreateText("RestartHint", fullTimeObject.transform, 20, TextAnchor.MiddleCenter,
                new Color(0.78f, 0.86f, 0.95f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(660f, 30f));
            fullTimeHint.text = "Press R to play again";

            rematchButton = CreateFlowButton("RematchButton", "REMATCH", fullTimeObject.transform,
                new Vector2(-150f, 22f), new Vector2(180f, 46f));
            rematchButton.onClick.AddListener(delegate { RematchRequested?.Invoke(); });
            rematchButton.gameObject.SetActive(false);

            fullTimeMenuButton = CreateFlowButton("FullTimeMenuButton", "MENU", fullTimeObject.transform,
                new Vector2(150f, 22f), new Vector2(180f, 46f));
            fullTimeMenuButton.onClick.AddListener(delegate { MenuRequested?.Invoke(); });

            pauseObject = CreatePanel("Pause", matchRoot, new Color(0.02f, 0.035f, 0.07f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(460f, 220f)).gameObject;

            Text pauseTitle = CreateText("PauseTitle", pauseObject.transform, 42, TextAnchor.MiddleCenter,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 34f), new Vector2(420f, 52f));
            pauseTitle.fontStyle = FontStyle.Bold;
            pauseTitle.text = "PAUSED";

            Text pauseHint = CreateText("PauseHint", pauseObject.transform, 20, TextAnchor.MiddleCenter,
                new Color(0.8f, 0.88f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -32f), new Vector2(420f, 30f));
            pauseHint.text = "Press Esc to resume";

            resumeButton = CreateFlowButton("ResumeButton", "RESUME", pauseObject.transform,
                new Vector2(-90f, 20f), new Vector2(150f, 44f));
            resumeButton.onClick.AddListener(delegate { ResumeRequested?.Invoke(); });

            pauseMenuButton = CreateFlowButton("PauseMenuButton", "MENU", pauseObject.transform,
                new Vector2(90f, 20f), new Vector2(150f, 44f));
            pauseMenuButton.onClick.AddListener(delegate { MenuRequested?.Invoke(); });
        }

        private void BuildPauseButton()
        {
            pauseButton = CreateFlowButton("PauseButton", "PAUSE", matchRoot,
                new Vector2(-24f, -18f), new Vector2(66f, 40f));
            pauseButton.GetComponent<RectTransform>().anchorMin = new Vector2(1f, 1f);
            pauseButton.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 1f);
            pauseButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            pauseButton.onClick.AddListener(delegate { PauseRequested?.Invoke(); });
        }

        private Button CreateFlowButton(string objectName, string label, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = CreateRect(objectName, parent,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.06f, 0.13f, 0.24f, 0.96f);
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.interactable = true;

            Text text = CreateText("Label", rect, 15, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
            return button;
        }

        public void ShowPause(bool paused)
        {
            if (pauseObject != null)
            {
                pauseObject.SetActive(paused);
            }
        }

        public void SetMatchVisible(bool visible)
        {
            if (matchRoot != null)
            {
                matchRoot.gameObject.SetActive(visible);
            }
        }

        public void SetFullTimeHint(string hint)
        {
            if (fullTimeHint != null)
            {
                fullTimeHint.text = hint;
            }
        }

        public void SetRematchAvailable(bool available)
        {
            rematchAvailable = available;
            if (rematchButton != null)
            {
                rematchButton.gameObject.SetActive(available && fullTimeObject.activeSelf);
            }
        }

        public void ToggleControls()
        {
            if (controlsObject != null)
            {
                controlsObject.SetActive(!controlsObject.activeSelf);
            }
        }

        private void OnScoreChanged(int home, int away)
        {
            if (scoreText != null)
            {
                scoreText.text = string.Format("{0} - {1}", home, away);
            }
        }

        private void ShowNotice(string message)
        {
            if (noticeText == null || noticeObject == null)
            {
                return;
            }

            noticeText.text = message;
            noticeGroup.alpha = 1f;
            noticeTimer = 2.4f;
            noticeObject.SetActive(true);
        }

        private void OnGoalScored(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            if (goalText == null || goalObject == null)
            {
                return;
            }

            TeamDefinition team = engine != null && engine.GetTeam(teamIndex) != null
                ? engine.GetTeam(teamIndex).Definition
                : null;
            goalText.text = ownGoal ? "OWN GOAL!" : "GOAL!";
            goalText.color = team != null ? Brighten(team.primaryColor) : Color.white;
            goalObject.SetActive(true);

            if (goalRoutine != null)
            {
                StopCoroutine(goalRoutine);
            }

            goalRoutine = StartCoroutine(AnimateGoalBanner());
        }

        private IEnumerator AnimateGoalBanner()
        {
            float elapsed = 0f;
            while (elapsed < 2.8f)
            {
                elapsed += Time.unscaledDeltaTime;
                float scale = 1f + Mathf.Sin(elapsed * 7f) * 0.035f;
                goalObject.transform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            goalObject.transform.localScale = Vector3.one;
            goalObject.SetActive(false);
            goalRoutine = null;
        }

        private void OnMatchFinished()
        {
            if (fullTimeScore == null || fullTimeObject == null || engine == null || engine.Config == null)
            {
                return;
            }

            string score = string.Format("{0} {1} - {2} {3}",
                engine.Config.Home.shortName, engine.Score[0], engine.Score[1], engine.Config.Away.shortName);

            if (engine.IsShootout)
            {
                score += string.Format("   ({0} - {1} pens)", engine.ShootoutScore[0], engine.ShootoutScore[1]);
            }

            fullTimeScore.text = score;
            fullTimeScore.color = Color.white;
            int winner = engine.Score[0] == engine.Score[1]
                ? engine.ShootoutWinner()
                : engine.Score[0] > engine.Score[1] ? 0 : 1;

            if (!engine.HasUserTeam)
            {
                fullTimeTitle.text = "FULL TIME";
                fullTimeTitle.color = new Color(1f, 0.84f, 0.3f);
            }
            else if (winner < 0)
            {
                fullTimeTitle.text = "DRAW";
                fullTimeTitle.color = new Color(0.95f, 0.9f, 0.72f);
            }
            else if (winner == engine.UserTeamIndex)
            {
                fullTimeTitle.text = "VICTORY";
                fullTimeTitle.color = new Color(0.42f, 1f, 0.62f);
            }
            else
            {
                fullTimeTitle.text = "DEFEAT";
                fullTimeTitle.color = new Color(1f, 0.48f, 0.46f);
            }

            fullTimeStats.text = BuildFullTimeStats();
            fullTimeObject.SetActive(true);
            rematchButton.gameObject.SetActive(rematchAvailable);
        }

        private string BuildFullTimeStats()
        {
            TeamState home = engine.GetTeam(0);
            TeamState away = engine.GetTeam(1);
            if (home == null || away == null)
            {
                return string.Empty;
            }

            int homePossession = HomePossessionPercent(home, away);
            string result = string.Format(
                "SHOTS   {0} - {1}     ON TARGET   {2} - {3}\n" +
                "POSSESSION   {4}% - {5}%\n" +
                "PASSES   {6} - {7}",
                home.Shots, away.Shots, home.ShotsOnTarget, away.ShotsOnTarget,
                homePossession, 100 - homePossession, home.Passes, away.Passes);

            if (engine.IsOneVsOne && engine.Config.Settings != null)
            {
                result += "\nAI DIFFICULTY   " + engine.Config.Settings.oneVsOneDifficulty.ToString().ToUpperInvariant();
            }

            return result;
        }

        private static int HomePossessionPercent(TeamState home, TeamState away)
        {
            if (home == null || away == null)
            {
                return 50;
            }

            float totalPossession = home.PossessionSeconds + away.PossessionSeconds;
            return totalPossession > 0.01f
                ? Mathf.RoundToInt(home.PossessionSeconds / totalPossession * 100f)
                : 50;
        }

        public void ApplySafeArea(Rect area, int width, int height)
        {
            if (matchRoot == null || (safeAreaApplied && appliedScreenWidth == width &&
                appliedScreenHeight == height && appliedSafeArea.Equals(area)))
            {
                return;
            }

            if (width <= 0 || height <= 0)
            {
                matchRoot.anchorMin = Vector2.zero;
                matchRoot.anchorMax = Vector2.one;
                matchRoot.offsetMin = Vector2.zero;
                matchRoot.offsetMax = Vector2.zero;
                appliedSafeArea = new Rect(0f, 0f, width, height);
                appliedScreenWidth = width;
                appliedScreenHeight = height;
                safeAreaApplied = true;
                return;
            }

            float left = Mathf.Clamp01(area.xMin / width);
            float right = Mathf.Clamp01(area.xMax / width);
            float bottom = Mathf.Clamp01(area.yMin / height);
            float top = Mathf.Clamp01(area.yMax / height);
            bool valid = left <= right && bottom <= top;

            matchRoot.anchorMin = valid ? new Vector2(left, bottom) : Vector2.zero;
            matchRoot.anchorMax = valid ? new Vector2(right, top) : Vector2.one;
            matchRoot.offsetMin = Vector2.zero;
            matchRoot.offsetMax = Vector2.zero;

            appliedSafeArea = valid ? area : new Rect(0f, 0f, width, height);
            appliedScreenWidth = width;
            appliedScreenHeight = height;
            safeAreaApplied = true;
        }

        private static string PhaseLabel(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.KickOff:
                    return "KICK OFF";
                case MatchPhase.OutOfPlay:
                    return "OUT OF PLAY";
                case MatchPhase.GoalCelebration:
                    return "GOAL!";
                case MatchPhase.HalfTime:
                    return "HALF TIME";
                case MatchPhase.FullTime:
                    return "FULL TIME";
                case MatchPhase.PenaltyShootout:
                    return "PENALTIES";
                default:
                    return string.Empty;
            }
        }

        private static Color Brighten(Color color)
        {
            return Color.Lerp(color, Color.white, 0.35f);
        }

        private RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private Image CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text CreateText(string name, Transform parent, int size, TextAnchor anchor, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
