using System;
using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UF.Presentation
{
    /// <summary>
    /// Everything outside the match: main menu, play menu, team selection, career hub with the
    /// league table, tournament bracket, settings, squad management, post-match summary and the
    /// controls screen. Built with uGUI at runtime so the project stays a single bootstrap scene.
    /// </summary>
    public sealed class FrontEndHud : MonoBehaviour
    {
        private enum Screen
        {
            None,
            MainMenu,
            PlayMenu,
            CareerHub,
            TournamentHub,
            Result,
            Controls,
            Settings,
            Squad,
            Lobby
        }

        private static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        private static readonly Color SoftText = new Color(0.72f, 0.82f, 0.95f);
        private static readonly Color DimText = new Color(0.5f, 0.58f, 0.7f);
        private static readonly Color Defeat = new Color(0.95f, 0.42f, 0.42f);

        private Font font;
        private RectTransform root;

        private GameObject mainMenuObject;
        private GameObject playMenuObject;
        private GameObject careerObject;
        private GameObject tournamentObject;
        private GameObject resultObject;
        private GameObject controlsObject;
        private GameObject settingsObject;
        private GameObject squadObject;
        private GameObject teamSelectObject;
        private GameObject lobbyObject;

        private readonly string[] menuLabels = { "PLAY", "SQUAD", "SETTINGS", "CONTROLS", "QUIT" };
        private readonly string[] playLabels = { "QUICK MATCH", "1 VS AI", "CAREER", "TOURNAMENT", "ONLINE", "BACK" };
        private Text[] menuTexts;
        private Text[] playTexts;
        private int menuIndex;
        private int playIndex;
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

        private readonly string[] settingLabels =
        {
            "DIFFICULTY",
            "MATCH LENGTH",
            "RADAR",
            "NIGHT MATCH",
            "AUTO SWITCH",
            "AUTO SUBS",
            "CAMERA HEIGHT",
            "GRAPHICS",
            "MASTER VOLUME",
            "MUSIC VOLUME",
            "SFX VOLUME"
        };

        private Text[] settingTexts;
        private Text[] settingValues;
        private Button[] settingLeftButtons;
        private Button[] settingRightButtons;
        private MatchSettings settings;
        private int settingIndex;

        private Text squadTeamName;
        private Text squadFormation;
        private Text squadRating;
        private Text squadHint;
        private readonly Text[] squadRows = new Text[18];
        private TeamDefinition squadTeam;

        private Text teamSelectUserValue;
        private Text teamSelectUserDetail;
        private Text teamSelectOpponentValue;
        private Text teamSelectOpponentDetail;
        private Text teamSelectOpponentLabel;
        private Text teamSelectDifficulty;
        private Text teamSelectSubtitle;
        private Text teamSelectHint;
        private Button teamSelectOpponentPreviousButton;
        private Button teamSelectOpponentNextButton;
        private bool teamSelectIncludeOpponent = true;
        private bool teamSelectOneVsOne;

        private Text lobbyStatus;
        private Text lobbyRoomTitle;
        private Text lobbyPlayers;
        private Text lobbyReadyLabel;
        private InputField lobbyAddressInput;
        private InputField lobbyRoomInput;
        private Button lobbyConnectButton;
        private Button lobbyCreateButton;
        private Button lobbyJoinButton;
        private Button lobbyReadyButton;
        private Button lobbyStartButton;
        private Button lobbyLeaveButton;

        public event Action QuickMatchSelected;
        public event Action OneVsOneSelected;
        public event Action CareerSelected;
        public event Action TournamentSelected;
        public event Action OnlineSelected;
        public event Action QuitSelected;
        public event Action PlaySelected;
        public event Action SquadSelected;
        public event Action SettingsSelected;
        public event Action PlayCareerMatch;
        public event Action SimulateCareerMatch;
        public event Action NewCareerSeason;
        public event Action PlayTournamentMatch;
        public event Action BackToMenu;
        public event Action ContinueFromResult;
        public event Action<MatchSettings> SettingsChanged;
        public event Action<TeamDefinition> SquadFormationChanged;
        public event Action<string> LobbyConnectRequested;
        public event Action LobbyCreateRequested;
        public event Action<string> LobbyJoinRequested;
        public event Action LobbyReadyToggled;
        public event Action LobbyStartRequested;
        public event Action LobbyLeaveRequested;
        public event Action<int> TeamSelectUserChanged;
        public event Action<int> TeamSelectOpponentChanged;
        public event Action<int> TeamSelectDifficultyChanged;
        public event Action TeamSelectConfirmed;
        public event Action TeamSelectCancelled;

        public GameObject MainMenuObject => mainMenuObject;
        public GameObject PlayMenuObject => playMenuObject;
        public GameObject CareerHubObject => careerObject;
        public GameObject TournamentHubObject => tournamentObject;
        public GameObject ResultObject => resultObject;
        public GameObject ControlsObject => controlsObject;
        public GameObject SettingsObject => settingsObject;
        public GameObject SquadObject => squadObject;
        public GameObject TeamSelectObject => teamSelectObject;
        public GameObject LobbyObject => lobbyObject;
        public string LobbyAddressText => lobbyAddressInput != null ? lobbyAddressInput.text : string.Empty;
        public string LobbyRoomCodeText => lobbyRoomInput != null ? lobbyRoomInput.text : string.Empty;
        public Button LobbyCreateButton => lobbyCreateButton;
        public Button LobbyJoinButton => lobbyJoinButton;
        public Button LobbyReadyButton => lobbyReadyButton;
        public Button LobbyStartButton => lobbyStartButton;
        public Button LobbyLeaveButton => lobbyLeaveButton;
        public string[] MenuLabels => (string[])menuLabels.Clone();
        public string[] PlayLabels => (string[])playLabels.Clone();
        public string[] SettingLabels => (string[])settingLabels.Clone();
        public int SettingRowCount => settingLabels.Length;
        public Text SquadTeamName => squadTeamName;
        public Text SquadFormation => squadFormation;
        public Text TeamSelectUserValue => teamSelectUserValue;
        public Text TeamSelectOpponentValue => teamSelectOpponentValue;
        public Text TeamSelectDifficulty => teamSelectDifficulty;
        public Text TeamSelectSubtitle => teamSelectSubtitle;
        public Text TeamSelectHint => teamSelectHint;

        private void Awake()
        {
            EnsureCanvas();
            root = CreateRect("FrontEndRoot", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildMainMenu();
            BuildPlayMenu();
            BuildCareerHub();
            BuildTournamentHub();
            BuildResult();
            BuildControls();
            BuildSettings();
            BuildSquad();
            BuildTeamSelect();
            BuildLobby();
            HideAll();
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
                case Screen.PlayMenu:
                    HandlePlayMenu();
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
                case Screen.Settings:
                    HandleSettings();
                    break;
                case Screen.Squad:
                    HandleSquad();
                    break;
                case Screen.Lobby:
                    HandleLobby();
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

        public void ShowPlayMenu()
        {
            screen = Screen.PlayMenu;
            playIndex = 0;
            Activate(playMenuObject);
            RefreshPlayMenu();
            inputLock = 0.2f;
        }

        public void ShowSettings(MatchSettings matchSettings)
        {
            settings = matchSettings;
            settingIndex = 0;
            UpdateSettings();
            Activate(settingsObject);
            screen = Screen.Settings;
            inputLock = 0.2f;
        }

        public void ShowSquad(TeamDefinition team)
        {
            squadTeam = team;
            UpdateSquad();
            Activate(squadObject);
            screen = Screen.Squad;
            inputLock = 0.2f;
        }

        public void ShowTeamSelect(bool includeOpponent = true, bool oneVsOne = false)
        {
            teamSelectIncludeOpponent = includeOpponent;
            teamSelectOneVsOne = oneVsOne;
            teamSelectOpponentValue.gameObject.SetActive(includeOpponent);
            teamSelectOpponentDetail.gameObject.SetActive(includeOpponent);
            teamSelectOpponentLabel.gameObject.SetActive(includeOpponent);
            if (teamSelectOpponentPreviousButton != null) teamSelectOpponentPreviousButton.gameObject.SetActive(includeOpponent);
            if (teamSelectOpponentNextButton != null) teamSelectOpponentNextButton.gameObject.SetActive(includeOpponent);
            teamSelectOpponentLabel.text = oneVsOne ? "AI OPPONENT" : "OPPONENT";
            teamSelectSubtitle.text = oneVsOne
                ? "1 VS AI - TEAM SELECT"
                : includeOpponent ? "SELECT YOUR TEAM" : "SELECT YOUR CLUB";
            teamSelectHint.text = includeOpponent
                ? oneVsOne
                    ? "A / D  choose team      W / S  choose AI club      Q / E  Easy / Medium / Hard      ENTER  kick off"
                    : "A / D  choose team      W / S  choose opponent      Q / E  difficulty      ENTER  kick off"
                : "A / D  choose club      Q / E  difficulty      ENTER  confirm      ESC  back";
            Activate(teamSelectObject);
            screen = Screen.None;
            inputLock = 0.2f;
        }

        public void UpdateTeamSelect(TeamDefinition user, TeamDefinition opponent, Difficulty difficulty,
            OneVsOneDifficulty oneVsOneDifficulty = OneVsOneDifficulty.Medium)
        {
            teamSelectUserValue.text = user.teamName;
            teamSelectUserValue.color = Brighten(user.primaryColor);
            teamSelectUserDetail.text = string.Format("OVR {0}     {1}     Star: {2}", user.rating, FormationLabel(user.formation), user.starPlayerName);

            teamSelectOpponentValue.text = opponent.teamName;
            teamSelectOpponentValue.color = Brighten(opponent.primaryColor);
            teamSelectOpponentDetail.text = string.Format("OVR {0}     {1}     Star: {2}", opponent.rating, FormationLabel(opponent.formation), opponent.starPlayerName);

            teamSelectDifficulty.text = teamSelectOneVsOne
                ? OneVsOneDifficultyLabel(oneVsOneDifficulty)
                : DifficultyLabel(difficulty);
        }

        public void HideTeamSelect()
        {
            if (teamSelectObject != null)
            {
                teamSelectObject.SetActive(false);
            }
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

        public void ShowLobby(string endpoint, string status)
        {
            screen = Screen.Lobby;
            lobbyAddressInput.text = string.IsNullOrEmpty(endpoint) ? "127.0.0.1:7777" : endpoint;
            lobbyRoomInput.text = string.Empty;
            lobbyStatus.text = string.IsNullOrEmpty(status) ? "SERVER OFFLINE" : status;
            lobbyRoomTitle.text = "ROOM: -";
            lobbyPlayers.text = "Create a room or enter a room code.";
            lobbyReadyLabel.text = "READY";
            lobbyCreateButton.interactable = true;
            lobbyJoinButton.interactable = true;
            lobbyReadyButton.interactable = false;
            lobbyStartButton.interactable = false;
            lobbyLeaveButton.interactable = false;
            Activate(lobbyObject);
            inputLock = 0.2f;
        }

        public void SetLobbyStatus(string status)
        {
            lobbyStatus.text = status ?? string.Empty;
        }

        public void SetLobbyRoom(RoomState state, bool isHost, bool localReady)
        {
            lobbyRoomTitle.text = "ROOM: " + state.Room.RoomId;
            string header = state.Room.HostName + "   " + state.Room.PlayerCount + "/" + state.Room.MaxPlayers +
                            "   " + (state.Room.Started ? "IN MATCH" : "WAITING");
            string players = header;
            for (int i = 0; i < state.Players.Length; i++)
            {
                RoomPlayer player = state.Players[i];
                players += "\n" + (i + 1) + ". " + player.PlayerName +
                           "   TEAM " + (player.TeamIndex + 1) +
                           (player.Ready ? "   READY" : "   NOT READY");
            }

            lobbyPlayers.text = players;
            lobbyCreateButton.interactable = false;
            lobbyJoinButton.interactable = false;
            lobbyReadyButton.interactable = !state.Room.Started;
            lobbyStartButton.interactable = isHost && !state.Room.Started &&
                                            state.Players.Length >= 2 && AllPlayersReady(state);
            lobbyLeaveButton.interactable = true;
            lobbyReadyLabel.text = localReady ? "NOT READY" : "READY";
        }

        private static bool AllPlayersReady(RoomState state)
        {
            for (int i = 0; i < state.Players.Length; i++)
            {
                if (!state.Players[i].Ready)
                {
                    return false;
                }
            }

            return state.Players.Length > 0;
        }

        public void HideAll()
        {
            screen = Screen.None;
            if (mainMenuObject != null) mainMenuObject.SetActive(false);
            if (playMenuObject != null) playMenuObject.SetActive(false);
            if (careerObject != null) careerObject.SetActive(false);
            if (tournamentObject != null) tournamentObject.SetActive(false);
            if (resultObject != null) resultObject.SetActive(false);
            if (controlsObject != null) controlsObject.SetActive(false);
            if (settingsObject != null) settingsObject.SetActive(false);
            if (squadObject != null) squadObject.SetActive(false);
            if (teamSelectObject != null) teamSelectObject.SetActive(false);
            if (lobbyObject != null) lobbyObject.SetActive(false);
        }

        private void Activate(GameObject target)
        {
            mainMenuObject.SetActive(false);
            playMenuObject.SetActive(false);
            careerObject.SetActive(false);
            tournamentObject.SetActive(false);
            resultObject.SetActive(false);
            controlsObject.SetActive(false);
            settingsObject.SetActive(false);
            squadObject.SetActive(false);
            teamSelectObject.SetActive(false);
            if (lobbyObject != null) lobbyObject.SetActive(false);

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

            SelectMainMenuItem(menuIndex);
        }

        private void SelectMainMenuItem(int index)
        {
            if (index < 0 || index >= menuLabels.Length)
            {
                return;
            }

            menuIndex = index;
            RefreshMenu();
            inputLock = 0.2f;
            switch (menuIndex)
            {
                case 0:
                    PlaySelected?.Invoke();
                    break;
                case 1:
                    SquadSelected?.Invoke();
                    break;
                case 2:
                    SettingsSelected?.Invoke();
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

        private void HandlePlayMenu()
        {
            if (UpPressed())
            {
                playIndex = (playIndex + playLabels.Length - 1) % playLabels.Length;
                RefreshPlayMenu();
                inputLock = 0.12f;
                return;
            }

            if (DownPressed())
            {
                playIndex = (playIndex + 1) % playLabels.Length;
                RefreshPlayMenu();
                inputLock = 0.12f;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                BackToMenu?.Invoke();
                return;
            }

            if (!ConfirmPressed())
            {
                return;
            }

            inputLock = 0.2f;
            ConfirmPlaySelection();
        }

        private void SelectPlayMenuItem(int index)
        {
            if (index < 0 || index >= playLabels.Length)
            {
                return;
            }

            playIndex = index;
            RefreshPlayMenu();
            inputLock = 0.2f;
            ConfirmPlaySelection();
        }

        private void ConfirmPlaySelection()
        {
            switch (playIndex)
            {
                case 0:
                    QuickMatchSelected?.Invoke();
                    break;
                case 1:
                    OneVsOneSelected?.Invoke();
                    break;
                case 2:
                    CareerSelected?.Invoke();
                    break;
                case 3:
                    TournamentSelected?.Invoke();
                    break;
                case 4:
                    OnlineSelected?.Invoke();
                    break;
                case 5:
                    BackToMenu?.Invoke();
                    break;
            }
        }

        private void HandleLobby()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                LobbyLeaveRequested?.Invoke();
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

        private void HandleSettings()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                BackToMenu?.Invoke();
                return;
            }

            if (UpPressed())
            {
                settingIndex = (settingIndex + settingLabels.Length - 1) % settingLabels.Length;
                UpdateSettings();
                inputLock = 0.12f;
                return;
            }

            if (DownPressed())
            {
                settingIndex = (settingIndex + 1) % settingLabels.Length;
                UpdateSettings();
                inputLock = 0.12f;
                return;
            }

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                ChangeSetting(settingIndex, -1);
                inputLock = 0.12f;
                return;
            }

            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                ChangeSetting(settingIndex, 1);
                inputLock = 0.12f;
            }
        }

        private void HandleSquad()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                inputLock = 0.2f;
                BackToMenu?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                CycleFormation(-1);
                inputLock = 0.12f;
                return;
            }

            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                CycleFormation(1);
                inputLock = 0.12f;
            }
        }

        public void ChangeSetting(int row, int direction)
        {
            if (settings == null)
            {
                return;
            }

            switch (row)
            {
                case 0:
                    settings.difficulty = (Difficulty)Mathf.Clamp((int)settings.difficulty + direction, 0, 4);
                    break;
                case 1:
                    settings.realMinutes = CycleLength(settings.realMinutes, direction);
                    break;
                case 2:
                    settings.showRadar = !settings.showRadar;
                    break;
                case 3:
                    settings.nightMatch = !settings.nightMatch;
                    break;
                case 4:
                    settings.autoSwitch = !settings.autoSwitch;
                    break;
                case 5:
                    settings.autoSubs = !settings.autoSubs;
                    break;
                case 6:
                    settings.cameraHeight = CycleCameraHeight(settings.cameraHeight, direction);
                    break;
                case 7:
                    settings.qualityTier = (QualityTier)Mathf.Clamp((int)settings.qualityTier + direction, 0, 2);
                    break;
                case 8:
                    settings.masterVolume = Mathf.Clamp01(settings.masterVolume + direction * 0.1f);
                    break;
                case 9:
                    settings.musicVolume = Mathf.Clamp01(settings.musicVolume + direction * 0.1f);
                    break;
                case 10:
                    settings.sfxVolume = Mathf.Clamp01(settings.sfxVolume + direction * 0.1f);
                    break;
            }

            UpdateSettings();
            SettingsChanged?.Invoke(settings);
        }

        private static float CycleLength(float current, int direction)
        {
            float[] values = { 4f, 6f, 8f, 10f };
            int index = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (Mathf.Abs(values[i] - current) < 0.01f)
                {
                    index = i;
                }
            }

            return values[(index + direction + values.Length) % values.Length];
        }

        private static float CycleCameraHeight(float current, int direction)
        {
            float[] values = { 0.8f, 1f, 1.2f, 1.5f };
            int index = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (Mathf.Abs(values[i] - current) < 0.01f)
                {
                    index = i;
                }
            }

            return values[(index + direction + values.Length) % values.Length];
        }

        private void UpdateSettings()
        {
            if (settings == null)
            {
                return;
            }

            for (int i = 0; i < settingLabels.Length; i++)
            {
                bool selected = i == settingIndex;
                settingTexts[i].color = selected ? Gold : SoftText;
                settingTexts[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;

                string value;
                switch (i)
                {
                    case 0:
                        value = DifficultyLabel(settings.difficulty);
                        break;
                    case 1:
                        value = Mathf.RoundToInt(settings.realMinutes) + " MIN";
                        break;
                    case 2:
                        value = settings.showRadar ? "ON" : "OFF";
                        break;
                    case 3:
                        value = settings.nightMatch ? "ON" : "OFF";
                        break;
                    case 4:
                        value = settings.autoSwitch ? "ON" : "OFF";
                        break;
                    case 5:
                        value = settings.autoSubs ? "ON" : "OFF";
                        break;
                    case 6:
                        value = settings.cameraHeight.ToString("0.0") + "x";
                        break;
                    case 7:
                        value = GraphicsQuality.Label(settings.qualityTier);
                        break;
                    case 8:
                        value = Mathf.RoundToInt(settings.masterVolume * 100f) + "%";
                        break;
                    case 9:
                        value = Mathf.RoundToInt(settings.musicVolume * 100f) + "%";
                        break;
                    case 10:
                        value = Mathf.RoundToInt(settings.sfxVolume * 100f) + "%";
                        break;
                    default:
                        value = string.Empty;
                        break;
                }

                settingValues[i].text = value;
                settingValues[i].color = selected ? Color.white : SoftText;
            }
        }

        public void CycleFormation(int direction)
        {
            if (squadTeam == null)
            {
                return;
            }

            int formationIndex = (int)squadTeam.formation;
            formationIndex = (formationIndex + direction + FormationCatalog.All.Length) % FormationCatalog.All.Length;
            squadTeam.formation = (FormationId)formationIndex;
            UpdateSquad();
            SquadFormationChanged?.Invoke(squadTeam);
        }

        private void UpdateSquad()
        {
            if (squadTeam == null)
            {
                return;
            }

            squadTeamName.text = squadTeam.teamName;
            squadTeamName.color = Brighten(squadTeam.primaryColor);
            squadFormation.text = "FORMATION   " + FormationLabel(squadTeam.formation);
            squadRating.text = "OVR " + squadTeam.rating + "     STAR " + squadTeam.starPlayerName;

            List<PlayerDefinition> lineup = SquadSelector.PickLineup(squadTeam, squadTeam.formation);
            List<PlayerDefinition> bench = SquadSelector.PickBench(squadTeam, lineup, 7);

            for (int i = 0; i < 11; i++)
            {
                squadRows[i].text = i < lineup.Count ? FormatSquadRow(i + 1, lineup[i], "STARTING XI") : "-";
            }

            for (int i = 0; i < 7; i++)
            {
                squadRows[11 + i].text = i < bench.Count ? FormatSquadRow(i + 1, bench[i], "BENCH") : "-";
            }

            squadHint.text = "A / D  change formation      ESC  back";
        }

        private static string FormatSquadRow(int index, PlayerDefinition player, string group)
        {
            return string.Format("{0,-4} {1,-18} {2,-4} OVR {3,-3} {4}", index + ".", player.playerName, player.PositionLabel, player.rating, group);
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

        private void RefreshPlayMenu()
        {
            for (int i = 0; i < playTexts.Length; i++)
            {
                bool selected = i == playIndex;
                playTexts[i].text = selected ? ">  " + playLabels[i] : "   " + playLabels[i];
                playTexts[i].color = selected ? Gold : SoftText;
                playTexts[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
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
                int menuItemIndex = i;
                Button menuButton = menuTexts[i].gameObject.AddComponent<Button>();
                menuButton.targetGraphic = menuTexts[i];
                menuButton.onClick.AddListener(delegate { SelectMainMenuItem(menuItemIndex); });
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

        private void BuildPlayMenu()
        {
            playMenuObject = CreatePanel("PlayMenu", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform playRect = playMenuObject.GetComponent<RectTransform>();
            playRect.offsetMin = Vector2.zero;
            playRect.offsetMax = Vector2.zero;

            Text title = CreateText("PlayTitle", playMenuObject.transform, 58, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(900f, 76f));
            title.fontStyle = FontStyle.Bold;
            title.text = "PLAY";

            Text subtitle = CreateText("PlaySubtitle", playMenuObject.transform, 22, TextAnchor.MiddleCenter,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -226f), new Vector2(700f, 32f));
            subtitle.text = "SELECT A MODE";

            playTexts = new Text[playLabels.Length];
            for (int i = 0; i < playLabels.Length; i++)
            {
                playTexts[i] = CreateText("PlayItem" + i, playMenuObject.transform, 30, TextAnchor.MiddleCenter,
                    SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -320f - i * 62f), new Vector2(520f, 44f));
                playTexts[i].text = playLabels[i];
                int playItemIndex = i;
                Button playButton = playTexts[i].gameObject.AddComponent<Button>();
                playButton.targetGraphic = playTexts[i];
                playButton.onClick.AddListener(delegate { SelectPlayMenuItem(playItemIndex); });
            }

            Text hint = CreateText("PlayHint", playMenuObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(900f, 24f));
            hint.text = "W / S  choose      ENTER  select      ESC  back";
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

        private void BuildSettings()
        {
            settingsObject = CreatePanel("Settings", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform settingsRect = settingsObject.GetComponent<RectTransform>();
            settingsRect.offsetMin = Vector2.zero;
            settingsRect.offsetMax = Vector2.zero;

            Text title = CreateText("SettingsTitle", settingsObject.transform, 46, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(900f, 60f));
            title.fontStyle = FontStyle.Bold;
            title.text = "SETTINGS";

            settingTexts = new Text[settingLabels.Length];
            settingValues = new Text[settingLabels.Length];
            settingLeftButtons = new Button[settingLabels.Length];
            settingRightButtons = new Button[settingLabels.Length];

            for (int row = 0; row < settingLabels.Length; row++)
            {
                int settingRow = row;
                float y = -150f - row * 54f;

                settingTexts[row] = CreateText("SettingLabel" + row, settingsObject.transform, 20, TextAnchor.MiddleLeft,
                    SoftText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(-340f, y), new Vector2(220f, 32f));
                settingTexts[row].text = settingLabels[row];

                settingLeftButtons[row] = CreateSettingButton("SettingLeft" + row, settingsObject.transform,
                    new Vector2(-110f, y), new Vector2(40f, 32f), "<", delegate { ChangeSetting(settingRow, -1); });

                settingValues[row] = CreateText("SettingValue" + row, settingsObject.transform, 20, TextAnchor.MiddleCenter,
                    Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(-60f, y), new Vector2(200f, 32f));
                settingValues[row].fontStyle = FontStyle.Bold;

                settingRightButtons[row] = CreateSettingButton("SettingRight" + row, settingsObject.transform,
                    new Vector2(150f, y), new Vector2(40f, 32f), ">", delegate { ChangeSetting(settingRow, 1); });
            }

            Text hint = CreateText("SettingsHint", settingsObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(900f, 26f));
            hint.text = "W / S  choose      A / D  change      ESC  back";
        }

        private Button CreateSettingButton(string name, Transform parent, Vector2 position, Vector2 size, string label, UnityAction action)
        {
            RectTransform rect = CreateRect(name, parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.06f, 0.13f, 0.24f, 0.92f);
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.interactable = true;
            button.onClick.AddListener(action);

            Text text = CreateText("Label", rect, 18, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
            return button;
        }

        private void BuildSquad()
        {
            squadObject = CreatePanel("Squad", root, new Color(0.008f, 0.016f, 0.035f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform squadRect = squadObject.GetComponent<RectTransform>();
            squadRect.offsetMin = Vector2.zero;
            squadRect.offsetMax = Vector2.zero;

            Text title = CreateText("SquadTitle", squadObject.transform, 42, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -54f), new Vector2(900f, 56f));
            title.fontStyle = FontStyle.Bold;
            title.text = "SQUAD MANAGEMENT";

            squadTeamName = CreateText("SquadTeamName", squadObject.transform, 28, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-420f, -108f), new Vector2(420f, 36f));
            squadTeamName.fontStyle = FontStyle.Bold;

            squadFormation = CreateText("SquadFormation", squadObject.transform, 19, TextAnchor.MiddleLeft,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-420f, -146f), new Vector2(420f, 28f));

            squadRating = CreateText("SquadRating", squadObject.transform, 19, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-420f, -176f), new Vector2(840f, 28f));

            for (int row = 0; row < squadRows.Length; row++)
            {
                squadRows[row] = CreateText("SquadRow" + row, squadObject.transform, 14, TextAnchor.MiddleLeft,
                    row < 11 ? SoftText : DimText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                    new Vector2(-420f, -214f - row * 29f), new Vector2(840f, 24f));
            }

            squadHint = CreateText("SquadHint", squadObject.transform, 17, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(1000f, 26f));
            squadHint.text = "A / D  change formation      ESC  back";
        }

        private void BuildTeamSelect()
        {
            teamSelectObject = CreatePanel("TeamSelect", root, new Color(0.012f, 0.022f, 0.045f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform selectRect = teamSelectObject.GetComponent<RectTransform>();
            selectRect.offsetMin = Vector2.zero;
            selectRect.offsetMax = Vector2.zero;

            Text title = CreateText("TeamSelectTitle", teamSelectObject.transform, 64, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(900f, 80f));
            title.fontStyle = FontStyle.Bold;
            title.text = "ULTIMATE FOOTBALL";

            teamSelectSubtitle = CreateText("TeamSelectSubtitle", teamSelectObject.transform, 24, TextAnchor.MiddleCenter,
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

            teamSelectDifficulty = CreateText("TeamSelectDifficulty", teamSelectObject.transform, 30, TextAnchor.MiddleLeft,
                new Color(1f, 0.84f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-260f, -600f), new Vector2(360f, 36f));
            teamSelectDifficulty.fontStyle = FontStyle.Bold;

            teamSelectHint = CreateText("TeamSelectHint", teamSelectObject.transform, 19, TextAnchor.MiddleCenter,
                new Color(0.8f, 0.88f, 0.98f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 92f), new Vector2(1200f, 34f));
            teamSelectHint.text = "A / D  choose team      W / S  choose opponent      Q / E  difficulty      ENTER  kick off";

            Text hint2 = CreateText("TeamSelectHint2", teamSelectObject.transform, 17, TextAnchor.MiddleCenter,
                new Color(0.55f, 0.65f, 0.8f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 56f), new Vector2(900f, 28f));
            hint2.text = "Touch the buttons below, then tap KICK OFF";

            CreateSettingButton("TeamPrevious", teamSelectObject.transform, new Vector2(260f, -660f), new Vector2(190f, 58f),
                "TEAM <", delegate { TeamSelectUserChanged?.Invoke(-1); });
            CreateSettingButton("TeamNext", teamSelectObject.transform, new Vector2(465f, -660f), new Vector2(190f, 58f),
                "TEAM >", delegate { TeamSelectUserChanged?.Invoke(1); });
            teamSelectOpponentPreviousButton = CreateSettingButton("OpponentPrevious", teamSelectObject.transform,
                new Vector2(680f, -660f), new Vector2(190f, 58f), "RIVAL <",
                delegate { TeamSelectOpponentChanged?.Invoke(-1); });
            teamSelectOpponentNextButton = CreateSettingButton("OpponentNext", teamSelectObject.transform,
                new Vector2(885f, -660f), new Vector2(190f, 58f), "RIVAL >",
                delegate { TeamSelectOpponentChanged?.Invoke(1); });
            CreateSettingButton("DifficultyPrevious", teamSelectObject.transform, new Vector2(1100f, -660f), new Vector2(190f, 58f),
                "LEVEL <", delegate { TeamSelectDifficultyChanged?.Invoke(-1); });
            CreateSettingButton("DifficultyNext", teamSelectObject.transform, new Vector2(1305f, -660f), new Vector2(190f, 58f),
                "LEVEL >", delegate { TeamSelectDifficultyChanged?.Invoke(1); });
            CreateSettingButton("TeamSelectBack", teamSelectObject.transform, new Vector2(610f, -745f), new Vector2(250f, 68f),
                "BACK", delegate { TeamSelectCancelled?.Invoke(); });
            CreateSettingButton("TeamSelectConfirm", teamSelectObject.transform, new Vector2(880f, -745f), new Vector2(430f, 68f),
                "KICK OFF - 3D MATCH", delegate { TeamSelectConfirmed?.Invoke(); });
        }

        private void BuildLobby()
        {
            lobbyObject = CreatePanel("OnlineLobby", root, new Color(0.006f, 0.014f, 0.03f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero).gameObject;

            RectTransform lobbyRect = lobbyObject.GetComponent<RectTransform>();
            lobbyRect.offsetMin = Vector2.zero;
            lobbyRect.offsetMax = Vector2.zero;

            Text title = CreateText("LobbyTitle", lobbyObject.transform, 52, TextAnchor.MiddleCenter,
                Gold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -54f), new Vector2(900f, 64f));
            title.fontStyle = FontStyle.Bold;
            title.text = "ONLINE LOBBY";

            lobbyStatus = CreateText("LobbyStatus", lobbyObject.transform, 20, TextAnchor.MiddleCenter,
                new Color(0.62f, 0.76f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(820f, 28f));
            lobbyStatus.text = "SERVER OFFLINE";

            Text endpointLabel = CreateText("EndpointLabel", lobbyObject.transform, 17, TextAnchor.MiddleLeft,
                DimText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-330f, -156f), new Vector2(140f, 26f));
            endpointLabel.text = "SERVER";

            lobbyAddressInput = CreateLobbyInput("EndpointInput", lobbyObject.transform,
                new Vector2(20f, -156f), new Vector2(320f, 32f), "127.0.0.1:7777");

            lobbyConnectButton = CreateLobbyButton("ConnectButton", lobbyObject.transform,
                new Vector2(0f, -202f), new Vector2(220f, 34f), "CONNECT", delegate
                {
                    LobbyConnectRequested?.Invoke(lobbyAddressInput.text);
                }, out _);

            Text roomLabel = CreateText("RoomCodeLabel", lobbyObject.transform, 17, TextAnchor.MiddleLeft,
                DimText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-330f, -264f), new Vector2(160f, 26f));
            roomLabel.text = "ROOM CODE";

            lobbyRoomInput = CreateLobbyInput("RoomCodeInput", lobbyObject.transform,
                new Vector2(20f, -264f), new Vector2(320f, 32f), string.Empty);
            lobbyRoomInput.characterLimit = 8;
            lobbyRoomInput.contentType = InputField.ContentType.Alphanumeric;

            lobbyCreateButton = CreateLobbyButton("CreateRoomButton", lobbyObject.transform,
                new Vector2(-180f, -322f), new Vector2(300f, 38f), "CREATE ROOM", delegate
                {
                    LobbyCreateRequested?.Invoke();
                }, out _);

            lobbyJoinButton = CreateLobbyButton("JoinRoomButton", lobbyObject.transform,
                new Vector2(180f, -322f), new Vector2(300f, 38f), "JOIN ROOM", delegate
                {
                    LobbyJoinRequested?.Invoke(lobbyRoomInput.text);
                }, out _);

            lobbyRoomTitle = CreateText("LobbyRoomTitle", lobbyObject.transform, 24, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -390f), new Vector2(700f, 32f));
            lobbyRoomTitle.text = "ROOM: -";

            lobbyPlayers = CreateText("LobbyPlayers", lobbyObject.transform, 18, TextAnchor.UpperLeft,
                SoftText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-300f, -432f), new Vector2(600f, 150f));
            lobbyPlayers.text = "Create a room or enter a room code.";

            lobbyReadyButton = CreateLobbyButton("ReadyButton", lobbyObject.transform,
                new Vector2(-180f, -610f), new Vector2(300f, 38f), "READY", delegate
                {
                    LobbyReadyToggled?.Invoke();
                }, out lobbyReadyLabel);

            lobbyStartButton = CreateLobbyButton("StartMatchButton", lobbyObject.transform,
                new Vector2(180f, -610f), new Vector2(300f, 38f), "START MATCH", delegate
                {
                    LobbyStartRequested?.Invoke();
                }, out _);

            lobbyLeaveButton = CreateLobbyButton("LeaveLobbyButton", lobbyObject.transform,
                new Vector2(0f, -668f), new Vector2(260f, 34f), "LEAVE LOBBY", delegate
                {
                    LobbyLeaveRequested?.Invoke();
                }, out _);

            Text hint = CreateText("LobbyHint", lobbyObject.transform, 16, TextAnchor.MiddleCenter,
                DimText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(1000f, 26f));
            hint.text = "Host creates a room, shares the code, and starts when everyone is ready.";
        }

        private InputField CreateLobbyInput(string name, Transform parent, Vector2 position, Vector2 size, string value)
        {
            RectTransform rect = CreateRect(name, parent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            Image background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.05f, 0.11f, 0.2f, 0.95f);
            background.raycastTarget = true;

            InputField input = rect.gameObject.AddComponent<InputField>();
            Text text = CreateText("Text", rect, 18, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(12f, 0f), new Vector2(-24f, 0f));
            input.textComponent = text;
            input.text = value ?? string.Empty;
            return input;
        }

        private Button CreateLobbyButton(string name, Transform parent, Vector2 position, Vector2 size,
            string label, UnityAction action, out Text labelText)
        {
            RectTransform rect = CreateRect(name, parent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.06f, 0.13f, 0.24f, 0.94f);
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.interactable = true;
            button.onClick.AddListener(action);

            labelText = CreateText("Label", rect, 18, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            labelText.text = label;
            labelText.fontStyle = FontStyle.Bold;
            return button;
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

        public Text GetMenuItem(int index)
        {
            return menuTexts != null && index >= 0 && index < menuTexts.Length ? menuTexts[index] : null;
        }

        public Text GetPlayItem(int index)
        {
            return playTexts != null && index >= 0 && index < playTexts.Length ? playTexts[index] : null;
        }

        public Text GetSettingLabel(int row)
        {
            return settingTexts != null && row >= 0 && row < settingTexts.Length ? settingTexts[row] : null;
        }

        public Text GetSettingValue(int row)
        {
            return settingValues != null && row >= 0 && row < settingValues.Length ? settingValues[row] : null;
        }

        public Button GetSettingButton(int row, bool left)
        {
            Button[] buttons = left ? settingLeftButtons : settingRightButtons;
            return buttons != null && row >= 0 && row < buttons.Length ? buttons[row] : null;
        }

        public Text GetSquadRow(int index)
        {
            return index >= 0 && index < squadRows.Length ? squadRows[index] : null;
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

        private static string OneVsOneDifficultyLabel(OneVsOneDifficulty difficulty)
        {
            switch (difficulty)
            {
                case OneVsOneDifficulty.Easy:
                    return "Easy";
                case OneVsOneDifficulty.Hard:
                    return "Hard";
                default:
                    return "Medium";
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
