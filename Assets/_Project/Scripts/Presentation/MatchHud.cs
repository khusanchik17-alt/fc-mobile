using System.Collections;
using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Presentation
{
    /// <summary>
    /// Runtime interface: scoreboard, clock, radar, notices, goal banner, pause/full-time panels
    /// and the pre-match team selection screen. Everything is built with uGUI at runtime so the
    /// scene stays a single bootstrap object.
    /// </summary>
    public sealed class MatchHud : MonoBehaviour
    {
        private const float RadarWidth = 230f;
        private const float RadarHeight = 152f;

        private Font font;
        private RectTransform matchRoot;
        private MatchEngine engine;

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

        private GameObject noticeObject;
        private CanvasGroup noticeGroup;
        private Text noticeText;
        private float noticeTimer;
        private float statsTimer;

        private GameObject goalObject;
        private Text goalText;
        private Coroutine goalRoutine;

        private GameObject fullTimeObject;
        private Text fullTimeScore;
        private Text fullTimeHint;
        private GameObject pauseObject;

        private GameObject teamSelectObject;
        private Text teamSelectUserValue;
        private Text teamSelectUserDetail;
        private Text teamSelectOpponentValue;
        private Text teamSelectOpponentDetail;
        private Text teamSelectOpponentLabel;
        private Text teamSelectDifficulty;
        private Text teamSelectSubtitle;
        private Text teamSelectHint;

        public void Bind(MatchEngine match)
        {
            engine = match;
            if (matchRoot == null)
            {
                matchRoot = CreateRect("MatchHudRoot", transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                matchRoot.anchorMin = Vector2.zero;
                matchRoot.anchorMax = Vector2.one;
                matchRoot.offsetMin = Vector2.zero;
                matchRoot.offsetMax = Vector2.zero;
            }

            for (int i = matchRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(matchRoot.GetChild(i).gameObject);
            }

            radarDots.Clear();
            BuildScoreboard();
            BuildRadar();
            BuildStats();
            BuildControls();
            BuildNotices();
            BuildPanels();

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
        }

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            BuildTeamSelect();
        }

        private void Update()
        {
            if (engine == null || engine.Clock == null)
            {
                return;
            }

            clockText.text = engine.Clock.DisplayTime;
            phaseText.text = PhaseLabel(engine.Phase);

            if (shootoutText != null)
            {
                shootoutText.gameObject.SetActive(engine.IsShootout);
                if (engine.IsShootout)
                {
                    shootoutText.text = string.Format("PENS  {0} - {1}", engine.ShootoutScore[0], engine.ShootoutScore[1]);
                }
            }

            UpdateRadar();

            statsTimer -= Time.deltaTime;
            if (statsTimer <= 0f)
            {
                statsTimer = 0.25f;
                UpdateStats();
            }

            if (noticeObject.activeSelf)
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
            if (radarObject == null)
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

            float totalPossession = home.PossessionSeconds + away.PossessionSeconds;
            int homePossession = totalPossession > 0.01f
                ? Mathf.RoundToInt(home.PossessionSeconds / totalPossession * 100f)
                : 50;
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

        private void BuildControls()
        {
            controlsObject = CreatePanel("Controls", matchRoot, new Color(0.015f, 0.03f, 0.055f, 0.72f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(26f, 26f), new Vector2(340f, 236f)).gameObject;

            controlsText = CreateText("ControlsText", controlsObject.transform, 15, TextAnchor.UpperLeft,
                new Color(0.86f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -12f), new Vector2(310f, 212f));
            controlsText.text =
                "CONTROLS\n" +
                "WASD / Arrows   Move\n" +
                "Shift           Sprint\n" +
                "Space           Pass (tap) / Shot (hold)\n" +
                "E               Through ball\n" +
                "J               Tackle\n" +
                "L               Skill move\n" +
                "C               Switch player\n" +
                "V               Substitute (tap)\n" +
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

            fullTimeObject = CreatePanel("FullTime", matchRoot, new Color(0.02f, 0.035f, 0.07f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 320f)).gameObject;

            Text fullTimeTitle = CreateText("FullTimeTitle", fullTimeObject.transform, 42, TextAnchor.MiddleCenter,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(620f, 52f));
            fullTimeTitle.fontStyle = FontStyle.Bold;
            fullTimeTitle.text = "FULL TIME";

            fullTimeScore = CreateText("FullTimeScore", fullTimeObject.transform, 48, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 12f), new Vector2(620f, 60f));
            fullTimeScore.fontStyle = FontStyle.Bold;

            fullTimeHint = CreateText("RestartHint", fullTimeObject.transform, 20, TextAnchor.MiddleCenter,
                new Color(0.78f, 0.86f, 0.95f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 44f), new Vector2(620f, 30f));
            fullTimeHint.text = "Press R to play again";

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
        }

        private void BuildTeamSelect()
        {
            teamSelectObject = CreatePanel("TeamSelect", transform, new Color(0.012f, 0.022f, 0.045f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform selectRect = teamSelectObject.GetComponent<RectTransform>();
            selectRect.offsetMin = Vector2.zero;
            selectRect.offsetMax = Vector2.zero;

            Text title = CreateText("Title", teamSelectObject.transform, 64, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(900f, 80f));
            title.fontStyle = FontStyle.Bold;
            title.text = "ULTIMATE FOOTBALL";

            teamSelectSubtitle = CreateText("Subtitle", teamSelectObject.transform, 24, TextAnchor.MiddleCenter,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -218f), new Vector2(600f, 36f));
            teamSelectSubtitle.text = "SELECT YOUR TEAM";

            teamSelectUserValue = CreateTeamRow("YourTeam", teamSelectObject.transform, -300f, "YOUR TEAM", out _);
            teamSelectUserDetail = CreateDetail("YourTeamDetail", teamSelectObject.transform, -340f);
            teamSelectOpponentValue = CreateTeamRow("Opponent", teamSelectObject.transform, -450f, "OPPONENT", out teamSelectOpponentLabel);
            teamSelectOpponentDetail = CreateDetail("OpponentDetail", teamSelectObject.transform, -490f);

            Text difficultyLabel = CreateText("DifficultyLabel", teamSelectObject.transform, 22, TextAnchor.MiddleRight,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-300f, -600f), new Vector2(220f, 32f));
            difficultyLabel.text = "DIFFICULTY";

            teamSelectDifficulty = CreateText("Difficulty", teamSelectObject.transform, 30, TextAnchor.MiddleLeft,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-260f, -600f), new Vector2(360f, 36f));
            teamSelectDifficulty.fontStyle = FontStyle.Bold;

            teamSelectHint = CreateText("Hint", teamSelectObject.transform, 19, TextAnchor.MiddleCenter,
                new Color(0.8f, 0.88f, 0.98f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 92f), new Vector2(1200f, 34f));
            teamSelectHint.text = "A / D  choose team      W / S  choose opponent      Q / E  difficulty      ENTER  kick off";

            Text hint2 = CreateText("Hint2", teamSelectObject.transform, 17, TextAnchor.MiddleCenter,
                new Color(0.55f, 0.65f, 0.8f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 56f), new Vector2(900f, 28f));
            hint2.text = "Tip: pick a rival with a different rating for a closer match";
        }

        private Text CreateTeamRow(string name, Transform parent, float y, string label, out Text labelText)
        {
            labelText = CreateText(name + "Label", parent, 22, TextAnchor.MiddleRight,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-300f, y), new Vector2(220f, 32f));
            labelText.text = label;

            Text value = CreateText(name + "Value", parent, 30, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-260f, y), new Vector2(520f, 36f));
            value.fontStyle = FontStyle.Bold;
            return value;
        }

        private Text CreateDetail(string name, Transform parent, float y)
        {
            return CreateText(name, parent, 16, TextAnchor.MiddleLeft,
                new Color(0.55f, 0.66f, 0.82f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-260f, y), new Vector2(560f, 26f));
        }

        public void ShowTeamSelect(bool includeOpponent = true)
        {
            teamSelectObject.SetActive(true);
            teamSelectOpponentValue.gameObject.SetActive(includeOpponent);
            teamSelectOpponentDetail.gameObject.SetActive(includeOpponent);
            teamSelectOpponentLabel.gameObject.SetActive(includeOpponent);
            teamSelectSubtitle.text = includeOpponent ? "SELECT YOUR TEAM" : "SELECT YOUR CLUB";
            teamSelectHint.text = includeOpponent
                ? "A / D  choose team      W / S  choose opponent      Q / E  difficulty      ENTER  kick off"
                : "A / D  choose club      Q / E  difficulty      ENTER  confirm      ESC  back";
        }

        public void HideTeamSelect()
        {
            teamSelectObject.SetActive(false);
        }

        public void UpdateTeamSelect(TeamDefinition user, TeamDefinition opponent, Difficulty difficulty)
        {
            teamSelectUserValue.text = user.teamName;
            teamSelectUserValue.color = Brighten(user.primaryColor);
            teamSelectUserDetail.text = string.Format("OVR {0}     {1}     Star: {2}", user.rating, FormationLabel(user.formation), user.starPlayerName);

            teamSelectOpponentValue.text = opponent.teamName;
            teamSelectOpponentValue.color = Brighten(opponent.primaryColor);
            teamSelectOpponentDetail.text = string.Format("OVR {0}     {1}     Star: {2}", opponent.rating, FormationLabel(opponent.formation), opponent.starPlayerName);

            teamSelectDifficulty.text = DifficultyLabel(difficulty);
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

        public void ToggleControls()
        {
            controlsObject.SetActive(!controlsObject.activeSelf);
        }

        private void OnScoreChanged(int home, int away)
        {
            scoreText.text = string.Format("{0} - {1}", home, away);
        }

        private void ShowNotice(string message)
        {
            noticeText.text = message;
            noticeGroup.alpha = 1f;
            noticeTimer = 2.4f;
            noticeObject.SetActive(true);
        }

        private void OnGoalScored(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            TeamDefinition team = engine.GetTeam(teamIndex) != null ? engine.GetTeam(teamIndex).Definition : null;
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
            string score = string.Format("{0} {1} - {2} {3}",
                engine.Config.Home.shortName, engine.Score[0], engine.Score[1], engine.Config.Away.shortName);

            if (engine.IsShootout)
            {
                score += string.Format("   ({0} - {1} pens)", engine.ShootoutScore[0], engine.ShootoutScore[1]);
            }

            fullTimeScore.text = score;
            fullTimeScore.color = Color.white;
            fullTimeObject.SetActive(true);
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

        private static string FormationLabel(FormationId formation)
        {
            switch (formation)
            {
                case FormationId.F442:
                    return "4-4-2";
                case FormationId.F4231:
                    return "4-2-3-1";
                case FormationId.F352:
                    return "3-5-2";
                case FormationId.F4141:
                    return "4-1-4-1";
                default:
                    return "4-3-3";
            }
        }

        private static string DifficultyLabel(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Amateur:
                    return "Amateur";
                case Difficulty.SemiPro:
                    return "Semi-Pro";
                case Difficulty.Professional:
                    return "Professional";
                case Difficulty.WorldClass:
                    return "World Class";
                case Difficulty.Legend:
                    return "Legend";
                default:
                    return difficulty.ToString();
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
