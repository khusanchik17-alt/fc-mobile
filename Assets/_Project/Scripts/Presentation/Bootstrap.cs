using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Rendering;
using UF.Simulation;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Scene entry point and game-flow owner. Handles the main menu, team selection, quick match,
    /// career season, knockout tournament and the hand-off back to the hubs after each match.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private enum AppState
        {
            MainMenu,
            TeamSelect,
            Match,
            PostMatch
        }

        private int userTeamIndex;
        private int opponentTeamIndex = 1;
        private Difficulty difficulty = Difficulty.Professional;
        private bool selectOpponent = true;
        private GameMode pendingMode;
        private GameMode currentMode;
        private AppState state;

        private MatchEngine engine;
        private Ball ball;
        private MatchCamera matchCamera;
        private MatchInput matchInput;
        private MatchHud hud;
        private FrontEndHud frontEnd;
        private GameObject stadium;

        private TeamDefinition currentHome;
        private TeamDefinition currentAway;
        private int currentUserTeamIndex;
        private bool paused;
        private bool resultPending;

        private string resultTitle;
        private string resultScore;
        private string resultDetail;
        private bool resultSuccess;

        private CareerSave career;
        private TournamentState tournament;

        private void Awake()
        {
            Application.targetFrameRate = 60;

            // Touching the library here builds every runtime material up front.
            MaterialLibrary.Instance.CreateLit(Color.white, 0.1f);

            CreateCamera();
            CreateHud();
            CreateInput();
            CreateFrontEnd();
            ShowMainMenu();
        }

        private void Update()
        {
            switch (state)
            {
                case AppState.TeamSelect:
                    HandleTeamSelect();
                    break;
                case AppState.Match:
                    HandleMatchInput();
                    break;
            }
        }

        private void ShowMainMenu()
        {
            state = AppState.MainMenu;
            paused = false;
            resultPending = false;
            Time.timeScale = 1f;
            DestroyMatchObjects();

            if (hud != null)
            {
                hud.HideTeamSelect();
                hud.SetMatchVisible(false);
                hud.ShowPause(false);
            }

            if (frontEnd != null)
            {
                frontEnd.ShowMainMenu(
                    DescribeCareer(SaveSystem.LoadCareer()),
                    DescribeTournament(SaveSystem.LoadTournament()));
            }
        }

        private void OpenQuickMatch()
        {
            pendingMode = GameMode.QuickMatch;
            selectOpponent = true;
            BeginTeamSelect();
        }

        private void OpenCareer()
        {
            CareerSave save = SaveSystem.LoadCareer();
            if (save == null)
            {
                pendingMode = GameMode.Career;
                selectOpponent = false;
                BeginTeamSelect();
                return;
            }

            career = save;
            ShowCareerHub();
        }

        private void OpenTournament()
        {
            TournamentState save = SaveSystem.LoadTournament();
            if (save == null || save.finished)
            {
                pendingMode = GameMode.Tournament;
                selectOpponent = false;
                BeginTeamSelect();
                return;
            }

            tournament = save;
            ShowTournamentHub();
        }

        private void BeginTeamSelect()
        {
            state = AppState.TeamSelect;
            hud.SetMatchVisible(false);
            hud.ShowTeamSelect(selectOpponent);
            frontEnd.HideAll();
            hud.UpdateTeamSelect(
                TeamCatalog.Get(userTeamIndex),
                TeamCatalog.Get(selectOpponent ? opponentTeamIndex : userTeamIndex),
                difficulty);
        }

        private void HandleTeamSelect()
        {
            bool changed = false;

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                userTeamIndex = (userTeamIndex + TeamCatalog.Count - 1) % TeamCatalog.Count;
                changed = true;
            }

            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                userTeamIndex = (userTeamIndex + 1) % TeamCatalog.Count;
                changed = true;
            }

            if (selectOpponent)
            {
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                {
                    opponentTeamIndex = (opponentTeamIndex + 1) % TeamCatalog.Count;
                    changed = true;
                }

                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
                {
                    opponentTeamIndex = (opponentTeamIndex + TeamCatalog.Count - 1) % TeamCatalog.Count;
                    changed = true;
                }

                if (opponentTeamIndex == userTeamIndex)
                {
                    opponentTeamIndex = (opponentTeamIndex + 1) % TeamCatalog.Count;
                    changed = true;
                }
            }

            if (Input.GetKeyDown(KeyCode.Q))
            {
                difficulty = (Difficulty)(((int)difficulty + 4) % 5);
                changed = true;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                difficulty = (Difficulty)(((int)difficulty + 1) % 5);
                changed = true;
            }

            if (changed)
            {
                hud.UpdateTeamSelect(
                    TeamCatalog.Get(userTeamIndex),
                    TeamCatalog.Get(selectOpponent ? opponentTeamIndex : userTeamIndex),
                    difficulty);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ShowMainMenu();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                ConfirmTeamSelection();
            }
        }

        private void ConfirmTeamSelection()
        {
            TeamDefinition user = TeamCatalog.Get(userTeamIndex);
            if (user == null)
            {
                return;
            }

            switch (pendingMode)
            {
                case GameMode.QuickMatch:
                    StartMatch(user, TeamCatalog.Get(opponentTeamIndex), 0, true, GameMode.QuickMatch);
                    break;

                case GameMode.Career:
                    career = CareerSave.CreateNew(user.id, 1, (int)difficulty);
                    SaveSystem.SaveCareer(career);
                    ShowCareerHub();
                    break;

                case GameMode.Tournament:
                    int seed = UnityEngine.Random.Range(1, int.MaxValue);
                    tournament = TournamentState.CreateNew(user.id, seed, (int)difficulty);
                    SimulateTournamentAiTies(tournament, TournamentStage.QuarterFinal, new System.Random(seed));
                    SaveSystem.SaveTournament(tournament);
                    ShowTournamentHub();
                    break;
            }
        }

        private void ShowCareerHub()
        {
            state = AppState.MainMenu;
            hud.HideTeamSelect();
            hud.SetMatchVisible(false);
            frontEnd.ShowCareerHub(career);
        }

        private void ShowTournamentHub()
        {
            state = AppState.MainMenu;
            hud.HideTeamSelect();
            hud.SetMatchVisible(false);
            frontEnd.ShowTournamentHub(tournament);
        }

        private void StartCareerMatch()
        {
            if (career == null)
            {
                ShowMainMenu();
                return;
            }

            CareerFixture fixture = career.NextPlayerFixture();
            if (fixture == null)
            {
                ShowCareerHub();
                return;
            }

            TeamDefinition home = TeamCatalog.Find(fixture.homeId);
            TeamDefinition away = TeamCatalog.Find(fixture.awayId);
            if (home == null || away == null)
            {
                ShowCareerHub();
                return;
            }

            int userIndex = fixture.homeId == career.playerTeamId ? 0 : 1;
            difficulty = (Difficulty)Mathf.Clamp(career.difficulty, 0, 4);
            StartMatch(home, away, userIndex, true, GameMode.Career);
        }

        private void StartTournamentMatch()
        {
            if (tournament == null)
            {
                ShowMainMenu();
                return;
            }

            if (tournament.finished)
            {
                ShowTournamentHub();
                return;
            }

            TournamentTie tie = tournament.NextUnplayedTie();
            if (tie == null)
            {
                ShowTournamentHub();
                return;
            }

            TeamDefinition home = TeamCatalog.Find(tie.homeId);
            TeamDefinition away = TeamCatalog.Find(tie.awayId);
            if (home == null || away == null)
            {
                ShowTournamentHub();
                return;
            }

            int userIndex = tie.homeId == tournament.playerTeamId ? 0 : 1;
            difficulty = (Difficulty)Mathf.Clamp(tournament.difficulty, 0, 4);
            StartMatch(home, away, userIndex, false, GameMode.Tournament);
        }

        private void StartMatch(TeamDefinition home, TeamDefinition away, int userTeamIndex, bool allowDraws, GameMode mode)
        {
            currentMode = mode;
            currentHome = home;
            currentAway = away;
            currentUserTeamIndex = userTeamIndex;
            DestroyMatchObjects();

            stadium = StadiumBuilder.Build(home, away);
            ball = CreateBall();

            GameObject engineObject = new GameObject("MatchEngine");
            engine = engineObject.AddComponent<MatchEngine>();

            MatchConfig config = new MatchConfig
            {
                Home = home,
                Away = away,
                UserTeamIndex = userTeamIndex,
                Settings = new MatchSettings { difficulty = difficulty, realMinutes = 6f },
                Mode = MatchMode.FullMatch,
                StadiumName = home.stadiumName,
                AllowDraws = allowDraws
            };

            engine.Initialize(config, ball);
            matchCamera.Bind(engine);
            matchInput.Bind(engine);
            hud.Bind(engine);
            engine.MatchFinished += OnMatchFinished;

            hud.SetMatchVisible(true);
            hud.SetFullTimeHint(mode == GameMode.QuickMatch
                ? "Press R to play again   |   ESC for menu"
                : "Press ENTER to continue");

            engine.StartMatch();

            Time.timeScale = 1f;
            paused = false;
            resultPending = false;
            hud.ShowPause(false);
            state = AppState.Match;
            frontEnd.HideAll();
            hud.HideTeamSelect();
        }

        private void HandleMatchInput()
        {
            if (engine != null && engine.Phase == MatchPhase.FullTime)
            {
                if (currentMode == GameMode.QuickMatch)
                {
                    if (Input.GetKeyDown(KeyCode.R) && currentHome != null && currentAway != null)
                    {
                        StartMatch(currentHome, currentAway, currentUserTeamIndex, true, GameMode.QuickMatch);
                        return;
                    }

                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        ShowMainMenu();
                        return;
                    }
                }
                else if (resultPending && ConfirmPressed())
                {
                    ShowPostMatchResult();
                    return;
                }

                return;
            }

            if (Input.GetKeyDown(KeyCode.H) && hud != null)
            {
                hud.ToggleControls();
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
            }
        }

        private static bool ConfirmPressed()
        {
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        }

        private void ShowPostMatchResult()
        {
            resultPending = false;
            DestroyMatchObjects();
            hud.SetMatchVisible(false);
            hud.HideTeamSelect();
            state = AppState.PostMatch;
            frontEnd.ShowResult(resultTitle, resultScore, resultDetail, resultSuccess, "Press ENTER to continue");
        }

        private void ContinueFromResult()
        {
            if (currentMode == GameMode.Career)
            {
                ShowCareerHub();
            }
            else if (currentMode == GameMode.Tournament)
            {
                ShowTournamentHub();
            }
            else
            {
                ShowMainMenu();
            }
        }

        private void OnMatchFinished()
        {
            if (currentMode == GameMode.QuickMatch)
            {
                hud.SetFullTimeHint("Press R to play again   |   ESC for menu");
                return;
            }

            if (currentMode == GameMode.Career)
            {
                RecordCareerResult();
            }
            else if (currentMode == GameMode.Tournament)
            {
                RecordTournamentResult();
            }

            hud.SetFullTimeHint("Press ENTER to continue");
            resultPending = true;
        }

        private void RecordCareerResult()
        {
            if (career == null)
            {
                return;
            }

            CareerFixture fixture = career.NextPlayerFixture();
            if (fixture == null)
            {
                return;
            }

            fixture.homeGoals = engine.Score[0];
            fixture.awayGoals = engine.Score[1];
            fixture.played = true;

            ApplyCareerResult(career, fixture);
            SimulateOtherCareerFixtures(career, fixture.round);
            career.roundIndex = fixture.round + 1;

            bool playerIsHome = fixture.homeId == career.playerTeamId;
            int playerGoals = playerIsHome ? fixture.homeGoals : fixture.awayGoals;
            int opponentGoals = playerIsHome ? fixture.awayGoals : fixture.homeGoals;

            resultScore = string.Format("{0} {1} - {2} {3}",
                TeamName(fixture.homeId), fixture.homeGoals, fixture.awayGoals, TeamName(fixture.awayId));

            if (career.SeasonComplete)
            {
                List<CareerTableRow> standings = career.Standings();
                bool champion = standings.Count > 0 && standings[0].teamId == career.playerTeamId;
                if (champion)
                {
                    career.trophies++;
                }

                resultTitle = champion ? "SEASON CHAMPIONS!" : "SEASON COMPLETE";
                resultSuccess = champion;
                resultDetail = "Final position: " + (CareerPosition(career, career.playerTeamId) + 1) +
                               "     Trophies: " + career.trophies;
            }
            else if (playerGoals > opponentGoals)
            {
                resultTitle = "VICTORY";
                resultSuccess = true;
                resultDetail = "Round " + (fixture.round + 1) + " of " + career.TotalRounds;
            }
            else if (playerGoals == opponentGoals)
            {
                resultTitle = "DRAW";
                resultSuccess = false;
                resultDetail = "Round " + (fixture.round + 1) + " of " + career.TotalRounds;
            }
            else
            {
                resultTitle = "DEFEAT";
                resultSuccess = false;
                resultDetail = "Round " + (fixture.round + 1) + " of " + career.TotalRounds;
            }

            SaveSystem.SaveCareer(career);
        }

        private void SimulateCareerMatch()
        {
            if (career == null)
            {
                ShowMainMenu();
                return;
            }

            CareerFixture fixture = career.NextPlayerFixture();
            if (fixture == null)
            {
                ShowCareerHub();
                return;
            }

            TeamDefinition home = TeamCatalog.Find(fixture.homeId);
            TeamDefinition away = TeamCatalog.Find(fixture.awayId);
            if (home == null || away == null)
            {
                ShowCareerHub();
                return;
            }

            System.Random rng = new System.Random(career.season * 100003 + fixture.round * 7919 + 13);
            MatchSimulator.Simulate(home, away, rng, out int homeGoals, out int awayGoals);
            fixture.homeGoals = homeGoals;
            fixture.awayGoals = awayGoals;
            fixture.played = true;

            ApplyCareerResult(career, fixture);
            SimulateOtherCareerFixtures(career, fixture.round);
            career.roundIndex = fixture.round + 1;

            if (career.SeasonComplete)
            {
                List<CareerTableRow> standings = career.Standings();
                if (standings.Count > 0 && standings[0].teamId == career.playerTeamId)
                {
                    career.trophies++;
                }
            }

            SaveSystem.SaveCareer(career);
            ShowCareerHub();
        }

        private void StartNewCareerSeason()
        {
            if (career == null || !career.SeasonComplete)
            {
                return;
            }

            int trophies = career.trophies;
            int difficultyValue = career.difficulty;
            career = CareerSave.CreateNew(career.playerTeamId, career.season + 1, difficultyValue);
            career.trophies = trophies;
            SaveSystem.SaveCareer(career);
            ShowCareerHub();
        }

        private void RecordTournamentResult()
        {
            if (tournament == null)
            {
                return;
            }

            TournamentTie tie = tournament.NextUnplayedTie();
            if (tie == null)
            {
                return;
            }

            tie.homeGoals = engine.Score[0];
            tie.awayGoals = engine.Score[1];
            tie.played = true;

            if (engine.IsShootout)
            {
                tie.homePenalties = engine.ShootoutScore[0];
                tie.awayPenalties = engine.ShootoutScore[1];
                tie.decidedByPenalties = true;
            }

            tournament.playerStageReached = tie.stage;
            bool playerWon = tie.WinnerId == tournament.playerTeamId;

            resultScore = string.Format("{0} {1} - {2} {3}",
                TeamName(tie.homeId), tie.homeGoals, tie.awayGoals, TeamName(tie.awayId));

            if (tie.decidedByPenalties)
            {
                resultScore += string.Format("   ({0}-{1} pens)", tie.homePenalties, tie.awayPenalties);
            }

            System.Random rng = new System.Random(tournament.playerTeamId.GetHashCode() ^ (tie.stage * 7919) ^ tie.homeGoals ^ (tie.awayGoals << 8));

            if (!playerWon)
            {
                SimulateTournamentToEnd(tournament, rng);
                resultTitle = "ELIMINATED";
                resultSuccess = false;
                resultDetail = "Champions: " + TeamName(tournament.championId) +
                               "     Stage reached: " + TournamentState.StageName((TournamentStage)Mathf.Clamp(tie.stage, 0, 2)).ToLowerInvariant();
            }
            else
            {
                tournament.AdvanceStage();
                SimulateTournamentAiTies(tournament, (TournamentStage)Mathf.Clamp(tournament.CurrentStage(), 0, 2), rng);

                if (tournament.finished)
                {
                    resultTitle = tournament.championId == tournament.playerTeamId ? "CHAMPIONS!" : "TOURNAMENT COMPLETE";
                    resultSuccess = tournament.championId == tournament.playerTeamId;
                    resultDetail = "Champions: " + TeamName(tournament.championId);
                }
                else
                {
                    TournamentStage next = (TournamentStage)Mathf.Clamp(tournament.CurrentStage(), 0, 2);
                    resultTitle = "THROUGH!";
                    resultSuccess = true;
                    resultDetail = "Next: " + TournamentState.StageName(next).ToLowerInvariant();
                }
            }

            SaveSystem.SaveTournament(tournament);
        }

        private static void ApplyCareerResult(CareerSave save, CareerFixture fixture)
        {
            CareerTableRow homeRow = save.RowFor(fixture.homeId);
            CareerTableRow awayRow = save.RowFor(fixture.awayId);
            homeRow?.Apply(fixture.homeGoals, fixture.awayGoals);
            awayRow?.Apply(fixture.awayGoals, fixture.homeGoals);
        }

        private static void SimulateOtherCareerFixtures(CareerSave save, int round)
        {
            System.Random rng = new System.Random(save.season * 100003 + round * 7919 + 29);

            for (int i = 0; i < save.fixtures.Count; i++)
            {
                CareerFixture fixture = save.fixtures[i];
                if (fixture.played || fixture.round > round)
                {
                    continue;
                }

                if (fixture.homeId == save.playerTeamId || fixture.awayId == save.playerTeamId)
                {
                    continue;
                }

                TeamDefinition home = TeamCatalog.Find(fixture.homeId);
                TeamDefinition away = TeamCatalog.Find(fixture.awayId);
                if (home == null || away == null)
                {
                    fixture.played = true;
                    continue;
                }

                MatchSimulator.Simulate(home, away, rng, out int homeGoals, out int awayGoals);
                fixture.homeGoals = homeGoals;
                fixture.awayGoals = awayGoals;
                fixture.played = true;
                ApplyCareerResult(save, fixture);
            }
        }

        private static void SimulateTournamentAiTies(TournamentState state, TournamentStage stage, System.Random rng)
        {
            List<TournamentTie> ties = state.TiesForStage(stage);
            for (int i = 0; i < ties.Count; i++)
            {
                TournamentTie tie = ties[i];
                if (tie.played || tie.homeId == state.playerTeamId || tie.awayId == state.playerTeamId)
                {
                    continue;
                }

                MatchSimulator.Simulate(tie, rng);
            }
        }

        private static void SimulateTournamentToEnd(TournamentState state, System.Random rng)
        {
            int guard = 0;
            while (!state.finished && guard++ < 12)
            {
                int stage = state.CurrentStage();
                if (stage < state.StageCount)
                {
                    SimulateTournamentAiTies(state, (TournamentStage)stage, rng);
                }

                state.AdvanceStage();
            }
        }

        private static int CareerPosition(CareerSave save, string teamId)
        {
            List<CareerTableRow> standings = save.Standings();
            for (int i = 0; i < standings.Count; i++)
            {
                if (standings[i].teamId == teamId)
                {
                    return i;
                }
            }

            return 0;
        }

        private static string TeamName(string teamId)
        {
            TeamDefinition team = TeamCatalog.Find(teamId);
            return team != null ? team.teamName : (teamId ?? "Unknown");
        }

        private static string DescribeCareer(CareerSave save)
        {
            if (save == null)
            {
                return "CAREER   —   no save yet";
            }

            string name = TeamName(save.playerTeamId);
            if (save.SeasonComplete)
            {
                return "CAREER   —   " + name + "   •   season " + save.season + " complete";
            }

            return "CAREER   —   " + name + "   •   round " +
                   Mathf.Min(save.roundIndex + 1, save.TotalRounds) + " / " + save.TotalRounds;
        }

        private static string DescribeTournament(TournamentState save)
        {
            if (save == null)
            {
                return "TOURNAMENT   —   no bracket yet";
            }

            string name = TeamName(save.playerTeamId);
            if (save.finished)
            {
                return "TOURNAMENT   —   champion " + TeamName(save.championId);
            }

            TournamentStage stage = (TournamentStage)Mathf.Clamp(save.CurrentStage(), 0, 2);
            return "TOURNAMENT   —   " + name + "   •   " + TournamentState.StageName(stage).ToLowerInvariant();
        }

        private void TogglePause()
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            hud.ShowPause(paused);
            matchInput.enabled = !paused;
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("MatchCamera");
            cameraObject.tag = "MainCamera";
            matchCamera = cameraObject.AddComponent<MatchCamera>();
            cameraObject.AddComponent<AudioListener>();

            Camera camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0f, 23.5f, -45f);
            camera.transform.LookAt(new Vector3(0f, 0.7f, 0f));
        }

        private void CreateHud()
        {
            GameObject hudObject = new GameObject("MatchHud");
            hud = hudObject.AddComponent<MatchHud>();
        }

        private void CreateInput()
        {
            GameObject inputObject = new GameObject("MatchInput");
            matchInput = inputObject.AddComponent<MatchInput>();
        }

        private void CreateFrontEnd()
        {
            GameObject frontEndObject = new GameObject("FrontEndHud");
            frontEnd = frontEndObject.AddComponent<FrontEndHud>();

            frontEnd.QuickMatchSelected += OpenQuickMatch;
            frontEnd.CareerSelected += OpenCareer;
            frontEnd.TournamentSelected += OpenTournament;
            frontEnd.QuitSelected += Application.Quit;
            frontEnd.PlayCareerMatch += StartCareerMatch;
            frontEnd.SimulateCareerMatch += SimulateCareerMatch;
            frontEnd.NewCareerSeason += StartNewCareerSeason;
            frontEnd.PlayTournamentMatch += StartTournamentMatch;
            frontEnd.BackToMenu += ShowMainMenu;
            frontEnd.ContinueFromResult += ContinueFromResult;
        }

        private void DestroyMatchObjects()
        {
            if (engine != null)
            {
                engine.MatchFinished -= OnMatchFinished;
                Destroy(engine.gameObject);
                engine = null;
            }

            if (ball != null)
            {
                Destroy(ball.gameObject);
                ball = null;
            }

            if (stadium != null)
            {
                Destroy(stadium);
                stadium = null;
            }
        }

        private static Ball CreateBall()
        {
            GameObject ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();

            MeshFilter meshFilter = ballObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = ballObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = CreateBallMesh();
            meshRenderer.sharedMaterial = MaterialLibrary.Instance.BallMaterial;

            Ball newBall = ballObject.AddComponent<Ball>();
            newBall.Configure();
            return newBall;
        }

        private static Mesh CreateBallMesh()
        {
            Mesh source = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Mesh mesh = Instantiate(source);
            mesh.name = "BallMesh";

            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] *= GameConstants.BallRadius * 2f;
            }

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
