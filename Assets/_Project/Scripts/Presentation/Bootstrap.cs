using System.Collections.Generic;
using UF.Audio;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Rendering;
using UF.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UF.Presentation
{
    /// <summary>
    /// Scene entry point and game-flow owner. Handles the main menu, team selection, quick match,
    /// career season, knockout tournament and the hand-off back to the hubs after each match.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private const string DefaultOnlineEndpoint = "127.0.0.1:7777";

        private enum AppState
        {
            MainMenu,
            TeamSelect,
            Match,
            PostMatch
        }

        private int userTeamIndex;
        private int opponentTeamIndex = 1;
        private MatchSettings settings = new MatchSettings();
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
        private AudioDirector audioDirector;
        private GameObject stadium;
        private OnlineMatchCoordinator online;

        private TeamDefinition currentHome;
        private TeamDefinition currentAway;
        private int currentUserTeamIndex;
        private bool paused;
        private bool resultPending;

        private string resultTitle;
        private string resultScore;
        private string resultDetail;
        private bool resultSuccess;
        private float replayDelay;
        private Vector3 replayFocus;

        private CareerSave career;
        private TournamentState tournament;

        private void Awake()
        {
            StartupDiagnostics.Install();

            Application.targetFrameRate = 60;
            GraphicsQuality.Apply(settings);

            // Touching the library here builds every runtime material up front.
            MaterialLibrary.Instance.CreateLit(Color.white, 0.1f);

            CreateCamera();
            CreateEventSystem();
            CreateHud();
            CreateInput();
            CreateAudio();
            CreateFrontEnd();
            ShowMainMenu();
            StartupDiagnostics.MarkStarted();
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
                    TickReplay();
                    TickOnlineMatch();
                    break;
            }
        }

        private void ShowMainMenu()
        {
            state = AppState.MainMenu;
            paused = false;
            resultPending = false;
            Time.timeScale = 1f;
            if (online != null)
            {
                online.Shutdown();
            }

            DestroyMatchObjects();

            if (hud != null)
            {
                hud.SetMatchVisible(false);
                hud.ShowPause(false);
            }

            if (frontEnd != null)
            {
                frontEnd.ShowMainMenu(
                    DescribeCareer(SaveSystem.LoadCareer()),
                    DescribeTournament(SaveSystem.LoadTournament()));
            }

            if (audioDirector != null)
            {
                audioDirector.PlayMenuMusic();
            }
        }

        private void OpenQuickMatch()
        {
            pendingMode = GameMode.QuickMatch;
            selectOpponent = true;
            BeginTeamSelect();
        }

        private void OpenOneVsOne()
        {
            pendingMode = GameMode.OneVsOne;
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

        private void OpenOnline()
        {
            state = AppState.PostMatch;
            resultPending = false;
            EnsureOnlineCoordinator();
            frontEnd.ShowLobby(DefaultOnlineEndpoint, OnlineStatusText());
            RefreshOnlineLobby();
        }

        private void EnsureOnlineCoordinator()
        {
            if (online != null)
            {
                return;
            }

            online = new OnlineMatchCoordinator();
            online.StatusChanged += delegate(string status)
            {
                if (frontEnd != null)
                {
                    frontEnd.SetLobbyStatus(status);
                }
            };
            online.RoomStateChanged += delegate(RoomState state) { RefreshOnlineLobby(); };
            online.MatchStarted += StartOnlineMatch;
            online.ConnectionChanged += delegate(NetworkConnectionState state) { RefreshOnlineLobby(); };
        }

        private string OnlineStatusText()
        {
            if (online == null)
            {
                return "SERVER OFFLINE";
            }

            if (online.RoomState.HasValue)
            {
                return "ROOM " + online.RoomState.Value.Room.RoomId + "   PING " + online.PingMs + " ms";
            }

            if (online.State == NetworkConnectionState.Connected)
            {
                return "CONNECTED   PING " + online.PingMs + " ms";
            }

            if (online.State == NetworkConnectionState.Connecting)
            {
                return "CONNECTING...";
            }

            if (online.State == NetworkConnectionState.Disconnected)
            {
                return "CONNECTION LOST";
            }

            return "SERVER OFFLINE";
        }

        private void RefreshOnlineLobby()
        {
            if (frontEnd == null || online == null)
            {
                return;
            }

            if (online.RoomState.HasValue)
            {
                frontEnd.SetLobbyRoom(online.RoomState.Value, online.IsHost, online.IsReady);
            }

            frontEnd.SetLobbyStatus(OnlineStatusText());
        }

        private void OnLobbyConnectRequested(string endpoint)
        {
            EnsureOnlineCoordinator();
            string address;
            int port;
            if (!TryParseEndpoint(endpoint, out address, out port))
            {
                frontEnd.SetLobbyStatus("INVALID SERVER ADDRESS");
                return;
            }

            if (!online.Join(address, port, "PLAYER", null))
            {
                frontEnd.SetLobbyStatus("CONNECT FAILED");
            }
        }

        private void OnLobbyCreateRequested()
        {
            EnsureOnlineCoordinator();
            string address;
            int port;
            if (!TryParseEndpoint(frontEnd.LobbyAddressText, out address, out port))
            {
                frontEnd.SetLobbyStatus("INVALID SERVER ADDRESS");
                return;
            }

            if (!online.StartHost(port, "HOST", 4))
            {
                frontEnd.SetLobbyStatus("SERVER START FAILED - PORT IN USE");
                return;
            }

            RefreshOnlineLobby();
        }

        private void OnLobbyJoinRequested(string roomCode)
        {
            EnsureOnlineCoordinator();
            string roomId = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
            if (roomId.Length == 0)
            {
                frontEnd.SetLobbyStatus("ENTER A ROOM CODE");
                return;
            }

            if (online.IsConnected)
            {
                online.JoinRoom(roomId);
                return;
            }

            string address;
            int port;
            if (!TryParseEndpoint(frontEnd.LobbyAddressText, out address, out port))
            {
                frontEnd.SetLobbyStatus("INVALID SERVER ADDRESS");
                return;
            }

            if (!online.Join(address, port, "PLAYER", roomId))
            {
                frontEnd.SetLobbyStatus("CONNECT FAILED");
            }
        }

        private void OnLobbyReadyToggled()
        {
            if (online == null || !online.RoomState.HasValue)
            {
                return;
            }

            online.SetReady(!online.IsReady);
            RefreshOnlineLobby();
        }

        private void OnLobbyStartRequested()
        {
            if (online == null)
            {
                return;
            }

            if (!online.CanStartMatch)
            {
                frontEnd.SetLobbyStatus("WAITING FOR ALL PLAYERS TO BE READY");
                return;
            }

            online.StartMatch();
        }

        private void OnLobbyLeaveRequested()
        {
            if (online != null)
            {
                online.Leave();
            }

            ShowMainMenu();
        }

        private static bool TryParseEndpoint(string text, out string address, out int port)
        {
            address = "127.0.0.1";
            port = 7777;
            if (string.IsNullOrEmpty(text))
            {
                return true;
            }

            string[] parts = text.Split(':');
            if (parts.Length == 1)
            {
                address = parts[0].Trim();
                return address.Length > 0;
            }

            if (parts.Length < 2)
            {
                return false;
            }

            address = parts[0].Trim();
            return address.Length > 0 && int.TryParse(parts[parts.Length - 1], out port);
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
            frontEnd.HideAll();
            bool oneVsOne = pendingMode == GameMode.OneVsOne;
            frontEnd.ShowTeamSelect(selectOpponent, oneVsOne);
            frontEnd.UpdateTeamSelect(
                TeamCatalog.Get(userTeamIndex),
                TeamCatalog.Get(selectOpponent ? opponentTeamIndex : userTeamIndex),
                settings.difficulty,
                settings.oneVsOneDifficulty);
        }

        private void ChangeUserTeam(int direction)
        {
            userTeamIndex = (userTeamIndex + direction + TeamCatalog.Count) % TeamCatalog.Count;
            if (selectOpponent && opponentTeamIndex == userTeamIndex)
            {
                opponentTeamIndex = (opponentTeamIndex + 1) % TeamCatalog.Count;
            }

            RefreshTeamSelection();
        }

        private void ChangeOpponentTeam(int direction)
        {
            if (!selectOpponent)
            {
                return;
            }

            opponentTeamIndex = (opponentTeamIndex + direction + TeamCatalog.Count) % TeamCatalog.Count;
            if (opponentTeamIndex == userTeamIndex)
            {
                opponentTeamIndex = (opponentTeamIndex + direction + TeamCatalog.Count) % TeamCatalog.Count;
            }

            RefreshTeamSelection();
        }

        private void ChangeTeamSelectDifficulty(int direction)
        {
            if (pendingMode == GameMode.OneVsOne)
            {
                settings.oneVsOneDifficulty = (OneVsOneDifficulty)(((int)settings.oneVsOneDifficulty + direction + 3) % 3);
            }
            else
            {
                settings.difficulty = (Difficulty)(((int)settings.difficulty + direction + 5) % 5);
            }

            RefreshTeamSelection();
        }

        private void RefreshTeamSelection()
        {
            frontEnd.UpdateTeamSelect(
                TeamCatalog.Get(userTeamIndex),
                TeamCatalog.Get(selectOpponent ? opponentTeamIndex : userTeamIndex),
                settings.difficulty,
                settings.oneVsOneDifficulty);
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
                if (pendingMode == GameMode.OneVsOne)
                {
                    settings.oneVsOneDifficulty = (OneVsOneDifficulty)(((int)settings.oneVsOneDifficulty + 2) % 3);
                }
                else
                {
                    settings.difficulty = (Difficulty)(((int)settings.difficulty + 4) % 5);
                }
                changed = true;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (pendingMode == GameMode.OneVsOne)
                {
                    settings.oneVsOneDifficulty = (OneVsOneDifficulty)(((int)settings.oneVsOneDifficulty + 1) % 3);
                }
                else
                {
                    settings.difficulty = (Difficulty)(((int)settings.difficulty + 1) % 5);
                }
                changed = true;
            }

            if (changed)
            {
                frontEnd.UpdateTeamSelect(
                    TeamCatalog.Get(userTeamIndex),
                    TeamCatalog.Get(selectOpponent ? opponentTeamIndex : userTeamIndex),
                settings.difficulty,
                settings.oneVsOneDifficulty);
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

                case GameMode.OneVsOne:
                    StartMatch(user, TeamCatalog.Get(opponentTeamIndex), 0, true, GameMode.OneVsOne);
                    break;

                case GameMode.Career:
                    career = CareerSave.CreateNew(user.id, 1, (int)settings.difficulty);
                    SaveSystem.SaveCareer(career);
                    ShowCareerHub();
                    break;

                case GameMode.Tournament:
                    int seed = UnityEngine.Random.Range(1, int.MaxValue);
                    tournament = TournamentState.CreateNew(user.id, seed, (int)settings.difficulty);
                    SimulateTournamentAiTies(tournament, TournamentStage.QuarterFinal, new System.Random(seed));
                    SaveSystem.SaveTournament(tournament);
                    ShowTournamentHub();
                    break;
            }
        }

        private void ShowCareerHub()
        {
            state = AppState.MainMenu;
            hud.SetMatchVisible(false);
            frontEnd.ShowCareerHub(career);
        }

        private void ShowTournamentHub()
        {
            state = AppState.MainMenu;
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
            settings.difficulty = (Difficulty)Mathf.Clamp(career.difficulty, 0, 4);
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
            settings.difficulty = (Difficulty)Mathf.Clamp(tournament.difficulty, 0, 4);
            StartMatch(home, away, userIndex, false, GameMode.Tournament);
        }

        private void StartMatch(TeamDefinition home, TeamDefinition away, int userTeamIndex, bool allowDraws, GameMode mode)
        {
            currentMode = mode;
            currentHome = home;
            currentAway = away;
            currentUserTeamIndex = userTeamIndex;
            GraphicsQuality.Apply(settings);
            DestroyMatchObjects();

            stadium = StadiumBuilder.Build(home, away, settings.nightMatch, settings.qualityTier);
            ball = CreateBall();

            GameObject engineObject = new GameObject("MatchEngine");
            engine = engineObject.AddComponent<MatchEngine>();

            MatchConfig config = new MatchConfig
            {
                Home = home,
                Away = away,
                UserTeamIndex = userTeamIndex,
                Settings = settings,
                Mode = mode == GameMode.OneVsOne ? MatchMode.OneVsOne : MatchMode.FullMatch,
                StadiumName = home.stadiumName,
                AllowDraws = allowDraws
            };

            engine.Initialize(config, ball);
            if (audioDirector != null)
            {
                audioDirector.BindMatch(engine);
            }

            matchCamera.Bind(engine);
            matchInput.Bind(engine);
            hud.Bind(engine, matchInput);
            hud.SetRematchAvailable(mode == GameMode.QuickMatch || mode == GameMode.OneVsOne);
            engine.MatchFinished += OnMatchFinished;
            engine.GoalScored += OnGoalScoredForReplay;
            replayDelay = 0f;
            replayFocus = Vector3.zero;

            hud.SetMatchVisible(true);
            hud.SetFullTimeHint(mode == GameMode.QuickMatch || mode == GameMode.OneVsOne
                ? "Press R to play again   |   ESC for menu"
                : "Press ENTER to continue");

            engine.StartMatch();
            if (audioDirector != null)
            {
                audioDirector.PlayMatchStart();
            }

            Time.timeScale = 1f;
            paused = false;
            resultPending = false;
            hud.ShowPause(false);
            state = AppState.Match;
            frontEnd.HideAll();
        }

        private void StartOnlineMatch(RoomState roomState)
        {
            if (online == null)
            {
                ShowMainMenu();
                return;
            }

            currentMode = GameMode.Online;
            currentHome = TeamCatalog.Get(0);
            currentAway = TeamCatalog.Get(1);
            int localTeamIndex = online.IsHost ? 0 : 1;
            int localClientId = online.IsHost ? 1 : online.ClientId;
            for (int i = 0; i < roomState.Players.Length; i++)
            {
                if (roomState.Players[i].ClientId == localClientId)
                {
                    localTeamIndex = roomState.Players[i].TeamIndex;
                    break;
                }
            }

            currentUserTeamIndex = localTeamIndex;
            GraphicsQuality.Apply(settings);
            DestroyMatchObjects();

            stadium = StadiumBuilder.Build(currentHome, currentAway, settings.nightMatch, settings.qualityTier);
            ball = CreateBall();

            GameObject engineObject = new GameObject("MatchEngine");
            engine = engineObject.AddComponent<MatchEngine>();

            MatchConfig config = new MatchConfig
            {
                Home = currentHome,
                Away = currentAway,
                UserTeamIndex = currentUserTeamIndex,
                Settings = settings,
                Mode = MatchMode.FullMatch,
                StadiumName = currentHome.stadiumName,
                AllowDraws = true
            };

            engine.Initialize(config, ball);
            engine.SetNetworkSimulated(true);
            if (audioDirector != null)
            {
                audioDirector.BindMatch(engine);
            }

            matchCamera.Bind(engine);
            matchInput.Bind(engine);
            hud.Bind(engine, matchInput);
            hud.SetRematchAvailable(false);
            engine.MatchFinished += OnMatchFinished;
            engine.GoalScored += OnGoalScoredForReplay;
            replayDelay = 0f;
            replayFocus = Vector3.zero;

            hud.SetMatchVisible(true);
            hud.SetFullTimeHint("Press ESC to leave the online match");

            if (online.IsHost)
            {
                online.AttachMatchServer(engine, ball);
            }
            else
            {
                engine.StartMatch();
                online.AttachMatchClient(engine);
                matchInput.BindNetwork(delegate(NetworkAction action)
                {
                    online.SendInput(matchInput.NetworkMovement, matchInput.NetworkSprint, action);
                });
            }

            if (audioDirector != null)
            {
                audioDirector.PlayMatchStart();
            }

            Time.timeScale = 1f;
            paused = false;
            resultPending = false;
            hud.ShowPause(false);
            state = AppState.Match;
            frontEnd.HideAll();
        }

        private void TickOnlineMatch()
        {
            if (currentMode != GameMode.Online || online == null)
            {
                return;
            }

            online.Tick(Time.deltaTime);
            if (!online.IsHost && matchInput != null)
            {
                online.SendInput(matchInput.NetworkMovement, matchInput.NetworkSprint, NetworkAction.None);
            }
        }

        private void TickReplay()
        {
            if (replayDelay <= 0f || matchCamera == null)
            {
                return;
            }

            replayDelay -= Time.deltaTime;
            if (replayDelay <= 0f)
            {
                matchCamera.BeginReplay(replayFocus, 1.8f);
            }
        }

        private void OnGoalScoredForReplay(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            replayFocus = scorer != null
                ? scorer.Position
                : new Vector3((teamIndex == 0 ? 1f : -1f) * GameConstants.HalfLength, 0.6f, 0f);
            replayDelay = 1.5f;
        }

        private void HandleMatchInput()
        {
            if (currentMode == GameMode.Online && Input.GetKeyDown(KeyCode.Escape))
            {
                if (online != null)
                {
                    online.Leave();
                }

                ShowMainMenu();
                return;
            }

            if (engine != null && engine.Phase == MatchPhase.FullTime)
            {
                if (currentMode == GameMode.QuickMatch || currentMode == GameMode.OneVsOne)
                {
                    if (Input.GetKeyDown(KeyCode.R) && currentHome != null && currentAway != null)
                    {
                        StartMatch(currentHome, currentAway, currentUserTeamIndex, true, currentMode);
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
            if (currentMode == GameMode.QuickMatch || currentMode == GameMode.OneVsOne)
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

        private void RequestRematch()
        {
            if (state != AppState.Match || engine == null || engine.Phase != MatchPhase.FullTime ||
                currentHome == null || currentAway == null ||
                (currentMode != GameMode.QuickMatch && currentMode != GameMode.OneVsOne))
            {
                return;
            }

            StartMatch(currentHome, currentAway, currentUserTeamIndex, true, currentMode);
        }

        private void ApplySettings(MatchSettings updatedSettings)
        {
            settings = updatedSettings;
            GraphicsQuality.Apply(settings);
            if (audioDirector != null)
            {
                audioDirector.ApplySettings(settings);
            }

            if (matchCamera != null)
            {
                matchCamera.ApplyQuality(settings.qualityTier);
            }
        }

        private void OpenPlayMenu()
        {
            state = AppState.MainMenu;
            hud.SetMatchVisible(false);
            frontEnd.ShowPlayMenu();
        }

        private void OpenSquad()
        {
            state = AppState.MainMenu;
            hud.SetMatchVisible(false);
            frontEnd.ShowSquad(TeamCatalog.Get(userTeamIndex));
        }

        private void OpenSettings()
        {
            state = AppState.MainMenu;
            hud.SetMatchVisible(false);
            frontEnd.ShowSettings(settings);
        }

        private void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("MatchCamera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            matchCamera = cameraObject.AddComponent<MatchCamera>();
            cameraObject.AddComponent<AudioListener>();

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.13f, 0.26f);
            camera.transform.position = new Vector3(0f, 23.5f, -45f);
            camera.transform.LookAt(new Vector3(0f, 0.7f, 0f));
        }

        private void CreateHud()
        {
            GameObject hudObject = new GameObject("MatchHud");
            hud = hudObject.AddComponent<MatchHud>();
            hud.PauseRequested += TogglePause;
            hud.ResumeRequested += TogglePause;
            hud.RematchRequested += RequestRematch;
            hud.MenuRequested += ShowMainMenu;
        }

        private void CreateInput()
        {
            GameObject inputObject = new GameObject("MatchInput");
            matchInput = inputObject.AddComponent<MatchInput>();
        }

        private void CreateAudio()
        {
            GameObject audioObject = new GameObject("AudioDirector");
            audioDirector = audioObject.AddComponent<AudioDirector>();
            audioDirector.ApplySettings(settings);
        }

        private void CreateFrontEnd()
        {
            GameObject frontEndObject = new GameObject("FrontEndHud");
            frontEnd = frontEndObject.AddComponent<FrontEndHud>();

            frontEnd.PlaySelected += OpenPlayMenu;
            frontEnd.SettingsChanged += ApplySettings;
            frontEnd.SquadSelected += OpenSquad;
            frontEnd.SettingsSelected += OpenSettings;
            frontEnd.QuickMatchSelected += OpenQuickMatch;
            frontEnd.OneVsOneSelected += OpenOneVsOne;
            frontEnd.CareerSelected += OpenCareer;
            frontEnd.TournamentSelected += OpenTournament;
            frontEnd.OnlineSelected += OpenOnline;
            frontEnd.QuitSelected += Application.Quit;
            frontEnd.PlayCareerMatch += StartCareerMatch;
            frontEnd.SimulateCareerMatch += SimulateCareerMatch;
            frontEnd.NewCareerSeason += StartNewCareerSeason;
            frontEnd.PlayTournamentMatch += StartTournamentMatch;
            frontEnd.BackToMenu += ShowMainMenu;
            frontEnd.ContinueFromResult += ContinueFromResult;
            frontEnd.LobbyConnectRequested += OnLobbyConnectRequested;
            frontEnd.LobbyCreateRequested += OnLobbyCreateRequested;
            frontEnd.LobbyJoinRequested += OnLobbyJoinRequested;
            frontEnd.LobbyReadyToggled += OnLobbyReadyToggled;
            frontEnd.LobbyStartRequested += OnLobbyStartRequested;
            frontEnd.LobbyLeaveRequested += OnLobbyLeaveRequested;
            frontEnd.TeamSelectUserChanged += ChangeUserTeam;
            frontEnd.TeamSelectOpponentChanged += ChangeOpponentTeam;
            frontEnd.TeamSelectDifficultyChanged += ChangeTeamSelectDifficulty;
            frontEnd.TeamSelectConfirmed += ConfirmTeamSelection;
            frontEnd.TeamSelectCancelled += ShowMainMenu;
        }

        private void DestroyMatchObjects()
        {
            if (audioDirector != null)
            {
                audioDirector.Unbind();
            }

            if (engine != null)
            {
                engine.MatchFinished -= OnMatchFinished;
                engine.GoalScored -= OnGoalScoredForReplay;
                Destroy(engine.gameObject);
                engine = null;
            }

            if (matchCamera != null)
            {
                matchCamera.Unbind();
            }

            if (matchInput != null)
            {
                matchInput.Bind(null);
                matchInput.BindNetwork(null);
            }

            replayDelay = 0f;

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

            ballObject.transform.position = new Vector3(0f, GameConstants.BallRadius, 0f);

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
