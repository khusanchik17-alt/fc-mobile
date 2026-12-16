using System;
using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Presentation
{
    /// <summary>
    /// Everything outside the match: main menu, career hub with the league table, tournament
    /// bracket, post-match summary and the controls screen. Built with uGUI at runtime so the
    /// project stays a single bootstrap scene with no prefab or scene plumbing.
    /// </summary>
    public sealed class FrontEndHud : MonoBehaviour
    {
        private enum Screen
        {
            None,
            MainMenu,
            CareerHub,
            TournamentHub,
            Result,
            Controls
        }

        private static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        private static readonly Color SoftText = new Color(0.72f, 0.82f, 0.95f);
        private static readonly Color DimText = new Color(0.5f, 0.58f, 0.7f);
        private static readonly Color Defeat = new Color(0.95f, 0.42f, 0.42f);

        private Font font;
        private RectTransform root;

        private GameObject mainMenuObject;
        private GameObject careerObject;
        private GameObject tournamentObject;
        private GameObject resultObject;
        private GameObject controlsObject;

        private readonly string[] menuLabels = { "QUICK MATCH", "CAREER", "TOURNAMENT", "CONTROLS", "QUIT" };
        private Text[] menuTexts;
        private int menuIndex;
        private float inputLock;
        private Screen screen;

        private Text mainMenuCareerSummary;
        private Text mainMenuTournamentSummary;

        private Text careerTitle;
        private Text careerInfo;
        private Text careerFixture;
        private Text careerFixtureDetail;
        private Text careerHint;
        private readonly Text[][] tableCells = new Text[11][];
        private CareerSave career;

        private Text tournamentTitle;
        private Text tournamentInfo;
        private Text tournamentHint;
        private readonly Text[] quarterTexts = new Text[4];
        private readonly Text[] semiTexts = new Text[2];
        private Text finalText;
        private TournamentState tournament;

        private Text resultTitle;
        private Text resultScore;
        private Text resultDetail;
        private Text resultHint;

        public event Action QuickMatchSelected;
        public event Action CareerSelected;
        public event Action TournamentSelected;
        public event Action QuitSelected;
        public event Action PlayCareerMatch;
        public event Action SimulateCareerMatch;
        public event Action NewCareerSeason;
        public event Action PlayTournamentMatch;
        public event Action BackToMenu;
        public event Action ContinueFromResult;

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

            root = CreateRect("FrontEndRoot", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildMainMenu();
            BuildCareerHub();
            BuildTournamentHub();
            BuildResult();
            BuildControls();
            HideAll();
        }

        private void Update()
        {
            if (screen == Screen.None)
            {
                return;
            }

            if (inputLock > 0f)
            {
                inputLock -= Time.unscaledDeltaTime;
                return;
            }

            switch (screen)
            {
                case Screen.MainMenu:
                    HandleMainMenu();
                    break;
                case Screen.CareerHub:
                    HandleCareerHub();
                    break;
                case Screen.TournamentHub:
                    HandleTournamentHub();
                    break;
                case Screen.Result:
                    if (ConfirmPressed())
                    {
                        ContinueFromResult?.Invoke();
                    }
                    break;
                case Screen.Controls:
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        BackToMenu?.Invoke();
                    }
                    break;
            }
        }

        public void ShowMainMenu(string careerSummary, string tournamentSummary)
        {
            screen = Screen.MainMenu;
            mainMenuCareerSummary.text = careerSummary ?? string.Empty;
            mainMenuTournamentSummary.text = tournamentSummary ?? string.Empty;
            Activate(mainMenuObject);
            RefreshMenu();
            inputLock = 0.2f;
        }

        public void ShowCareerHub(CareerSave save)
        {
            career = save;
            UpdateCareerHub();
            Activate(careerObject);
            screen = Screen.CareerHub;
            inputLock = 0.2f;
        }

        public void ShowTournamentHub(TournamentState state)
        {
            tournament = state;
            UpdateTournamentHub();
            Activate(tournamentObject);
            screen = Screen.TournamentHub;
            inputLock = 0.2f;
        }

        public void ShowResult(string title, string score, string detail, bool success, string hint)
        {
            screen = Screen.Result;
            resultTitle.text = title ?? string.Empty;
            resultTitle.color = success ? Gold : Defeat;
            resultScore.text = score ?? string.Empty;
            resultDetail.text = detail ?? string.Empty;
            resultHint.text = hint ?? "Press ENTER to continue";
            Activate(resultObject);
            inputLock = 0.2f;
        }

        public void HideAll()
        {
            screen = Screen.None;
            if (mainMenuObject != null) mainMenuObject.SetActive(false);
            if (careerObject != null) careerObject.SetActive(false);
            if (tournamentObject != null) tournamentObject.SetActive(false);
            if (resultObject != null) resultObject.SetActive(false);
            if (controlsObject != null) controlsObject.SetActive(false);
        }

        private void Activate(GameObject target)
        {
            mainMenuObject.SetActive(false);
            careerObject.SetActive(false);
            tournamentObject.SetActive(false);
            resultObject.SetActive(false);
            controlsObject.SetActive(false);

            if (target != null)
            {
                target.SetActive(true);
            }
        }

        private void HandleMainMenu()
        {
            if (UpPressed())
            {
                menuIndex = (menuIndex + menuLabels.Length - 1) % menuLabels.Length;
                RefreshMenu();
                inputLock = 0.12f;
                return;
            }

            if (DownPressed())
            {
                menuIndex = (menuIndex + 1) % menuLabels.Length;
                RefreshMenu();
                inputLock = 0.12f;
                return;
            }

            if (!ConfirmPressed())
            {
                return;
            }

            inputLock = 0.2f;
            switch (menuIndex)
            {
                case 0:
                    QuickMatchSelected?.Invoke();
                    break;
                case 1:
                    CareerSelected?.Invoke();
                    break;
                case 2:
                    TournamentSelected?.Invoke();
                    break;
                case 3:
                    screen = Screen.Controls;
                    Activate(controlsObject);
                    break;
                case 4:
                    QuitSelected?.Invoke();
                    break;
            }
        }

        private void HandleCareerHub()
        {
            if (ConfirmPressed())
            {
                inputLock = 0.2f;
                PlayCareerMatch?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.S))
            {
                inputLock = 0.2f;
                SimulateCareerMatch?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.N) && career != null && career.SeasonComplete)
            {
                inputLock = 0.2f;
                NewCareerSeason?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                BackToMenu?.Invoke();
            }
        }

        private void HandleTournamentHub()
        {
            if (ConfirmPressed() && tournament != null && !tournament.finished)
            {
                inputLock = 0.2f;
                PlayTournamentMatch?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                BackToMenu?.Invoke();
            }
        }

        private void RefreshMenu()
        {
            for (int i = 0; i < menuTexts.Length; i++)
            {
                bool selected = i == menuIndex;
                menuTexts[i].text = selected ? ">  " + menuLabels[i] : "   " + menuLabels[i];
                menuTexts[i].color = selected ? Gold : SoftText;
                menuTexts[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private void UpdateCareerHub()
        {
            if (career == null)
            {
                return;
            }

            TeamDefinition player = TeamCatalog.Find(career.playerTeamId);
            careerTitle.text = "CAREER  —  SEASON " + career.season;
            careerInfo.text = (player != null ? player.teamName : "Your Club") +
                              "     Round " + Mathf.Min(career.roundIndex + 1, career.TotalRounds) + " / " + career.TotalRounds +
                              "     Trophies: " + career.trophies;

            CareerFixture next = career.NextPlayerFixture();
            if (next != null)
            {
                TeamDefinition home = TeamCatalog.Find(next.homeId);
                TeamDefinition away = TeamCatalog.Find(next.awayId);
                careerFixture.text = (home != null ? home.teamName : next.homeId) + "   vs   " +
                                      (away != null ? away.teamName : next.awayId);
                careerFixtureDetail.text = "ROUND " + (next.round + 1) + "     " +
                                           (home != null ? home.stadiumName : string.Empty);
                careerHint.text = "ENTER  play next match      S  simulate      ESC  main menu";
            }
            else
            {
                List<CareerTableRow> standings = career.Standings();
                string champion = standings.Count > 0 ? TeamName(standings[0].teamId) : "Unknown";
                careerFixture.text = "SEASON COMPLETE";
                careerFixtureDetail.text = "Champions: " + champion +
                                           (standings.Count > 0 && standings[0].teamId == career.playerTeamId
                                               ? "   —   you won the title!"
                                               : string.Empty);
                careerHint.text = "N  start next season      ESC  main menu";
            }

            UpdateTable();
        }

        private void UpdateTable()
        {
            List<CareerTableRow> standings = career.Standings();
            for (int row = 0; row < 10; row++)
            {
                CareerTableRow entry = row < standings.Count ? standings[row] : null;
                bool playerRow = entry != null && entry.teamId == career.playerTeamId;
                Color color = playerRow ? Gold : SoftText;

                string[] values =
                {
                    (row + 1).ToString(),
                    entry != null ? TeamName(entry.teamId) : "-",
                    entry != null ? entry.played.ToString() : "-",
                    entry != null ? entry.won.ToString() : "-",
                    entry != null ? entry.drawn.ToString() : "-",
                    entry != null ? entry.lost.ToString() : "-",
                    entry != null ? entry.GoalDifference.ToString("+0;-0;0") : "-",
                    entry != null ? entry.points.ToString() : "-"
                };

                for (int column = 0; column < tableCells[row + 1].Length; column++)
                {
                    tableCells[row + 1][column].text = values[column];
                    tableCells[row + 1][column].color = color;
                }
            }
        }

        private void UpdateTournamentHub()
        {
            if (tournament == null)
            {
                return;
            }

            TeamDefinition player = TeamCatalog.Find(tournament.playerTeamId);
            tournamentTitle.text = "TOURNAMENT";

            if (tournament.finished)
            {
                tournamentInfo.text = (player != null ? player.teamName : "Your Club") +
                                      "     Champions: " + TeamName(tournament.championId);
                tournamentHint.text = "ESC  main menu";
            }
            else
            {
                TournamentStage stage = (TournamentStage)Mathf.Clamp(tournament.CurrentStage(), 0, 2);
                tournamentInfo.text = (player != null ? player.teamName : "Your Club") +
                                      "     " + TournamentState.StageName(stage);
                tournamentHint.text = "ENTER  play next tie      ESC  main menu";
            }

            List<TournamentTie> quarters = tournament.TiesForStage(TournamentStage.QuarterFinal);
            for (int i = 0; i < quarterTexts.Length; i++)
            {
                SetTieText(quarterTexts[i], i < quarters.Count ? quarters[i] : null);
            }

            List<TournamentTie> semis = tournament.TiesForStage(TournamentStage.SemiFinal);
            for (int i = 0; i < semiTexts.Length; i++)
            {
                SetTieText(semiTexts[i], i < semis.Count ? semis[i] : null);
            }

            List<TournamentTie> finals = tournament.TiesForStage(TournamentStage.Final);
            SetTieText(finalText, finals.Count > 0 ? finals[0] : null);
        }

        private void SetTieText(Text text, TournamentTie tie)
        {
            if (text == null)
            {
                return;
            }

            if (tie == null)
            {
                text.text = string.Empty;
                return;
            }

            text.text = FormatTie(tie);

            bool involvesPlayer = tie.homeId == tournament.playerTeamId || tie.awayId == tournament.playerTeamId;
            if (!involvesPlayer)
            {
                text.color = tie.played ? DimText : SoftText;
                return;
            }

            if (!tie.played)
            {
                text.color = Gold;
                return;
            }

            text.color = tie.WinnerId == tournament.playerTeamId ? Gold : Defeat;
        }

        private static string FormatTie(TournamentTie tie)
        {
            string home = TeamName(tie.homeId);
            string away = TeamName(tie.awayId);
            if (!tie.played)
            {
                return home + "  vs  " + away;
            }

            string score = home + "  " + tie.homeGoals + " - " + tie.awayGoals + "  " + away;
            if (tie.decidedByPenalties)
            {
                score += "   (" + tie.homePenalties + "-" + tie.awayPenalties + " pens)";
            }

            return score;
        }

        private static string TeamName(string teamId)
        {
            TeamDefinition team = TeamCatalog.Find(teamId);
            return team != null ? team.teamName : teamId;
        }

        private static bool UpPressed()
        {
            return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        }

        private static bool DownPressed()
        {
            return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        }

        private static bool ConfirmPressed()
        {
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        }

        private void BuildMainMenu()
        {
            mainMenuObject = CreatePanel("MainMenu", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform menuRect = mainMenuObject.GetComponent<RectTransform>();
            menuRect.offsetMin = Vector2.zero;
            menuRect.offsetMax = Vector2.zero;

            Text title = CreateText("Title", mainMenuObject.transform, 68, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(1000f, 90f));
            title.fontStyle = FontStyle.Bold;
            title.text = "ULTIMATE FOOTBALL";

            Text subtitle = CreateText("Subtitle", mainMenuObject.transform, 24, TextAnchor.MiddleCenter,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -198f), new Vector2(700f, 36f));
            subtitle.text = "SEASON 2026";

            menuTexts = new Text[menuLabels.Length];
            for (int i = 0; i < menuLabels.Length; i++)
            {
                menuTexts[i] = CreateText("MenuItem" + i, mainMenuObject.transform, 32, TextAnchor.MiddleCenter,
                    SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -300f - i * 62f), new Vector2(520f, 44f));
                menuTexts[i].text = menuLabels[i];
            }

            mainMenuCareerSummary = CreateText("CareerSummary", mainMenuObject.transform, 18, TextAnchor.MiddleCenter,
                new Color(0.55f, 0.68f, 0.85f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 92f), new Vector2(1000f, 26f));
            mainMenuTournamentSummary = CreateText("TournamentSummary", mainMenuObject.transform, 18, TextAnchor.MiddleCenter,
                new Color(0.55f, 0.68f, 0.85f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 64f), new Vector2(1000f, 26f));

            Text hint = CreateText("MenuHint", mainMenuObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 28f), new Vector2(900f, 24f));
            hint.text = "W / S  choose      ENTER  select";
        }

        private void BuildCareerHub()
        {
            careerObject = CreatePanel("CareerHub", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform hubRect = careerObject.GetComponent<RectTransform>();
            hubRect.offsetMin = Vector2.zero;
            hubRect.offsetMax = Vector2.zero;

            careerTitle = CreateText("CareerTitle", careerObject.transform, 42, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(1000f, 56f));
            careerTitle.fontStyle = FontStyle.Bold;

            careerInfo = CreateText("CareerInfo", careerObject.transform, 19, TextAnchor.MiddleCenter,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(1100f, 30f));

            Text fixtureLabel = CreateText("NextFixtureLabel", careerObject.transform, 17, TextAnchor.MiddleCenter,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -162f), new Vector2(500f, 24f));
            fixtureLabel.text = "NEXT FIXTURE";

            careerFixture = CreateText("NextFixture", careerObject.transform, 30, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -200f), new Vector2(1100f, 40f));
            careerFixture.fontStyle = FontStyle.Bold;

            careerFixtureDetail = CreateText("NextFixtureDetail", careerObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -236f), new Vector2(1100f, 26f));

            RectTransform table = CreatePanel("TablePanel", careerObject.transform, new Color(0.02f, 0.04f, 0.08f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(1000f, 480f)).rectTransform;

            tableCells[0] = new Text[8];
            string[] headers = { "#", "TEAM", "P", "W", "D", "L", "GD", "PTS" };
            float[] positions = { -455f, -400f, -60f, -12f, 36f, 84f, 140f, 220f };
            float[] widths = { 44f, 320f, 48f, 48f, 48f, 48f, 60f, 70f };

            for (int column = 0; column < headers.Length; column++)
            {
                Text header = CreateText("TableHeader" + column, table.transform, 15,
                    column == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                    new Color(0.62f, 0.76f, 0.95f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(positions[column], 212f), new Vector2(widths[column], 26f));
                header.fontStyle = FontStyle.Bold;
                header.text = headers[column];
                tableCells[0][column] = header;
            }

            for (int row = 0; row < 10; row++)
            {
                tableCells[row + 1] = new Text[8];
                for (int column = 0; column < headers.Length; column++)
                {
                    tableCells[row + 1][column] = CreateText("TableRow" + row + "_" + column, table.transform, 16,
                        column == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                        SoftText,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(positions[column], 176f - row * 36f), new Vector2(widths[column], 28f));
                }
            }

            careerHint = CreateText("CareerHint", careerObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(1200f, 26f));
        }

        private void BuildTournamentHub()
        {
            tournamentObject = CreatePanel("TournamentHub", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform hubRect = tournamentObject.GetComponent<RectTransform>();
            hubRect.offsetMin = Vector2.zero;
            hubRect.offsetMax = Vector2.zero;

            tournamentTitle = CreateText("TournamentTitle", tournamentObject.transform, 42, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(900f, 56f));
            tournamentTitle.fontStyle = FontStyle.Bold;
            tournamentTitle.text = "TOURNAMENT";

            tournamentInfo = CreateText("TournamentInfo", tournamentObject.transform, 19, TextAnchor.MiddleCenter,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(1100f, 30f));

            CreateBracketHeader("QuarterHeader", tournamentObject.transform, -430f, "QUARTER-FINALS");
            CreateBracketHeader("SemiHeader", tournamentObject.transform, -80f, "SEMI-FINALS");
            CreateBracketHeader("FinalHeader", tournamentObject.transform, 290f, "FINAL");

            for (int i = 0; i < quarterTexts.Length; i++)
            {
                quarterTexts[i] = CreateTieText("QuarterTie" + i, tournamentObject.transform, -430f, -210f - i * 52f);
            }

            for (int i = 0; i < semiTexts.Length; i++)
            {
                semiTexts[i] = CreateTieText("SemiTie" + i, tournamentObject.transform, -80f, -236f - i * 74f);
            }

            finalText = CreateTieText("FinalTie", tournamentObject.transform, 290f, -274f);

            tournamentHint = CreateText("TournamentHint", tournamentObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(1200f, 26f));
        }

        private Text CreateTieText(string name, Transform parent, float x, float y)
        {
            return CreateText(name, parent, 19, TextAnchor.MiddleLeft,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(x, y), new Vector2(380f, 30f));
        }

        private void CreateBracketHeader(string name, Transform parent, float x, string label)
        {
            Text header = CreateText(name, parent, 18, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(x, -172f), new Vector2(380f, 26f));
            header.fontStyle = FontStyle.Bold;
            header.text = label;
        }

        private void BuildResult()
        {
            resultObject = CreatePanel("Result", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform resultRect = resultObject.GetComponent<RectTransform>();
            resultRect.offsetMin = Vector2.zero;
            resultRect.offsetMax = Vector2.zero;

            resultTitle = CreateText("ResultTitle", resultObject.transform, 48, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 70f), new Vector2(1000f, 62f));
            resultTitle.fontStyle = FontStyle.Bold;

            resultScore = CreateText("ResultScore", resultObject.transform, 36, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 6f), new Vector2(1100f, 48f));

            resultDetail = CreateText("ResultDetail", resultObject.transform, 20, TextAnchor.MiddleCenter,
                SoftText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -52f), new Vector2(1000f, 30f));

            resultHint = CreateText("ResultHint", resultObject.transform, 18, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(800f, 26f));
        }

        private void BuildControls()
        {
            controlsObject = CreatePanel("Controls", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform controlsRect = controlsObject.GetComponent<RectTransform>();
            controlsRect.offsetMin = Vector2.zero;
            controlsRect.offsetMax = Vector2.zero;

            Text title = CreateText("ControlsTitle", controlsObject.transform, 42, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -80f), new Vector2(800f, 56f));
            title.fontStyle = FontStyle.Bold;
            title.text = "CONTROLS";

            Text body = CreateText("ControlsBody", controlsObject.transform, 20, TextAnchor.UpperLeft,
                SoftText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 60f), new Vector2(760f, 500f));
            body.text =
                "WASD / Arrows      Move\n" +
                "Shift              Sprint\n" +
                "Space              Pass (tap) / Shot (hold)\n" +
                "E                  Through ball\n" +
                "J                  Tackle\n" +
                "L                  Skill move\n" +
                "C                  Switch player\n" +
                "H                  Toggle in-match help\n" +
                "Esc / P            Pause\n\n" +
                "Menus\n" +
                "W / S              Choose\n" +
                "Enter / Space      Confirm\n" +
                "Esc                Back";

            Text hint = CreateText("ControlsHint", controlsObject.transform, 18, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(800f, 26f));
            hint.text = "ESC  back";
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
