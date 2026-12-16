using System;
using System.Collections.Generic;
using System.Reflection;
using UF.Audio;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace UF.Tools
{
    /// <summary>
    /// Headless gameplay smoke test. It runs without Unity: the compile-time API stubs provide
    /// enough behaviour to exercise squad selection, substitutions, AI decisions and the match
    /// loop, while ball motion is integrated manually because the stubs have no physics engine.
    /// </summary>
    internal static partial class Program
    {
        private static int Main()
        {
            try
            {
                CheckData();
                CheckMatchEngine();
                CheckOneVsOneMode();
                CheckPresentation();
                CheckStadium();
                CheckBallPhysics();
                CheckIntegratedMatch();
                CheckPlayerMovement();
                CheckGoalDetectionAndRestart();
                CheckMatchClockAndFullTime();
                CheckMatchInputIntegration();
                CheckTouchJoystick();
                CheckJoystickMockProvider();
                CheckBallDeflection();
                CheckCameraPresentation();
                CheckQualitySettings();
                CheckAudio();
                CheckNetworkSerializer();
                CheckMatchmaking();
                CheckLobbyProtocol();
                CheckReconnect();
                CheckAuthoritativeNetworkMatch();
                Console.WriteLine("GAMEPLAY CHECK PASSED");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("GAMEPLAY CHECK FAILED: " + exception);
                return 1;
            }
        }

        private static void CheckData()
        {
            Console.WriteLine("Checking clubs, formations and squad selection...");
            Require(TeamCatalog.Count == 10, "expected 10 clubs");

            for (int teamIndex = 0; teamIndex < TeamCatalog.Count; teamIndex++)
            {
                TeamDefinition team = TeamCatalog.Get(teamIndex);
                Require(team.squad.Count == 20, team.id + " should have a 20-man squad");

                HashSet<int> numbers = new HashSet<int>();
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
                for (int playerIndex = 0; playerIndex < team.squad.Count; playerIndex++)
                {
                    PlayerDefinition player = team.squad[playerIndex];
                    Require(player != null, team.id + " has a null squad player");
                    Require(numbers.Add(player.number), team.id + " has duplicate shirt number " + player.number);
                    Require(names.Add(player.playerName), team.id + " has duplicate player name " + player.playerName);
                }

                foreach (FormationId formation in FormationCatalog.All)
                {
                    IReadOnlyList<FormationSlot> slots = FormationCatalog.Get(formation);
                    Require(slots.Count == 11, formation + " should have 11 slots");

                    int slotGoalkeepers = 0;
                    for (int slotIndex = 0; slotIndex < slots.Count; slotIndex++)
                    {
                        if (slots[slotIndex].position == PlayerPosition.GK)
                        {
                            slotGoalkeepers++;
                        }
                    }

                    Require(slotGoalkeepers == 1, formation + " should have exactly one goalkeeper slot");

                    List<PlayerDefinition> lineup = SquadSelector.PickLineup(team, formation);
                    Require(lineup.Count == 11, team.id + " " + formation + " should select 11 players");

                    int lineupGoalkeepers = 0;
                    HashSet<int> lineupNumbers = new HashSet<int>();
                    for (int playerIndex = 0; playerIndex < lineup.Count; playerIndex++)
                    {
                        PlayerDefinition player = lineup[playerIndex];
                        Require(player != null, team.id + " " + formation + " selected a null player");
                        Require(lineupNumbers.Add(player.number), team.id + " " + formation + " has duplicate lineup numbers");
                        if (player.position == PlayerPosition.GK)
                        {
                            lineupGoalkeepers++;
                        }
                    }

                    Require(lineupGoalkeepers == 1, team.id + " " + formation + " should field one goalkeeper");

                    List<PlayerDefinition> bench = SquadSelector.PickBench(team, lineup, 7);
                    Require(bench.Count == 7, team.id + " " + formation + " should have a seven-man bench");
                    for (int playerIndex = 0; playerIndex < bench.Count; playerIndex++)
                    {
                        Require(!lineup.Contains(bench[playerIndex]), team.id + " bench overlaps the lineup");
                    }
                }
            }

            CheckCareerAndTournament();
            CheckMatchSimulator();
        }

        private static void CheckCareerAndTournament()
        {
            CareerSave career = CareerSave.CreateNew("rma", 1, 2);
            Require(career.fixtures.Count == 90, "career should have 90 fixtures");
            Require(career.TotalRounds == 18, "career should have 18 rounds");
            Require(career.table.Count == 10, "career table should have 10 clubs");
            Require(career.NextPlayerFixture() != null, "career should have a next player fixture");

            Dictionary<string, int> appearances = new Dictionary<string, int>();
            for (int fixtureIndex = 0; fixtureIndex < career.fixtures.Count; fixtureIndex++)
            {
                CareerFixture fixture = career.fixtures[fixtureIndex];
                Require(TeamCatalog.Find(fixture.homeId) != null, "career fixture has unknown home club");
                Require(TeamCatalog.Find(fixture.awayId) != null, "career fixture has unknown away club");
                Count(appearances, fixture.homeId);
                Count(appearances, fixture.awayId);
            }

            for (int teamIndex = 0; teamIndex < TeamCatalog.Count; teamIndex++)
            {
                string teamId = TeamCatalog.Get(teamIndex).id;
                Require(appearances.TryGetValue(teamId, out int count) && count == 18, teamId + " should play 18 matches");
            }

            TournamentState tournament = TournamentState.CreateNew("rma", 42, 2);
            Require(tournament.ties.Count == 4, "tournament should start with four quarter-finals");
            Require(tournament.TiesForStage(TournamentStage.QuarterFinal).Count == 4, "tournament should have four quarter-finals");

            int playerTies = 0;
            for (int tieIndex = 0; tieIndex < tournament.ties.Count; tieIndex++)
            {
                TournamentTie tie = tournament.ties[tieIndex];
                Require(TeamCatalog.Find(tie.homeId) != null, "tournament tie has unknown home club");
                Require(TeamCatalog.Find(tie.awayId) != null, "tournament tie has unknown away club");
                if (tie.homeId == tournament.playerTeamId || tie.awayId == tournament.playerTeamId)
                {
                    playerTies++;
                }
            }

            Require(playerTies == 1, "player club should appear in one quarter-final");

            for (int tieIndex = 0; tieIndex < tournament.TiesForStage(TournamentStage.QuarterFinal).Count; tieIndex++)
            {
                TournamentTie tie = tournament.TiesForStage(TournamentStage.QuarterFinal)[tieIndex];
                tie.homeGoals = 2;
                tie.awayGoals = 0;
                tie.played = true;
            }

            tournament.AdvanceStage();
            Require(tournament.TiesForStage(TournamentStage.SemiFinal).Count == 2, "tournament should create two semi-finals");

            for (int tieIndex = 0; tieIndex < tournament.TiesForStage(TournamentStage.SemiFinal).Count; tieIndex++)
            {
                TournamentTie tie = tournament.TiesForStage(TournamentStage.SemiFinal)[tieIndex];
                tie.homeGoals = 1;
                tie.awayGoals = 0;
                tie.played = true;
            }

            tournament.AdvanceStage();
            Require(tournament.TiesForStage(TournamentStage.Final).Count == 1, "tournament should create one final");

            TournamentTie final = tournament.TiesForStage(TournamentStage.Final)[0];
            final.homeGoals = 3;
            final.awayGoals = 2;
            final.played = true;
            tournament.AdvanceStage();
            Require(tournament.finished, "tournament should finish after the final");
            Require(!string.IsNullOrEmpty(tournament.championId), "tournament should record a champion");
        }

        private static void CheckMatchSimulator()
        {
            const int SampleCount = 200;
            int totalGoals = 0;
            int draws = 0;
            int decisive = 0;

            for (int matchIndex = 0; matchIndex < SampleCount; matchIndex++)
            {
                TeamDefinition home = TeamCatalog.Get(matchIndex % TeamCatalog.Count);
                TeamDefinition away = TeamCatalog.Get((matchIndex * 3 + 1) % TeamCatalog.Count);
                MatchSimulator.Simulate(home, away, new System.Random(1000 + matchIndex), out int homeGoals, out int awayGoals);

                Require(homeGoals >= 0 && homeGoals <= 12, "simulated home goals out of range");
                Require(awayGoals >= 0 && awayGoals <= 12, "simulated away goals out of range");
                totalGoals += homeGoals + awayGoals;
                if (homeGoals == awayGoals) draws++; else decisive++;
            }

            float average = totalGoals / (float)SampleCount;
            Require(average > 0.5f && average < 6f, "simulated match average should be believable");
            Require(draws > 0, "simulated matches should include draws");
            Require(decisive > 0, "simulated matches should include decisive results");

            System.Random first = new System.Random(777);
            MatchSimulator.Simulate(TeamCatalog.Get(0), TeamCatalog.Get(1), first, out int homeA, out int awayA);
            System.Random second = new System.Random(777);
            MatchSimulator.Simulate(TeamCatalog.Get(0), TeamCatalog.Get(1), second, out int homeB, out int awayB);
            Require(homeA == homeB && awayA == awayB, "match simulator should be deterministic for a seed");
        }

        private static void CheckMatchEngine()
        {
            Console.WriteLine("Checking 11v11 match engine, AI and substitutions...");
            MatchEngine engine = CreateEngine(out Ball ball);

            Require(engine.Players.Count == 22, "match should start with 22 players");
            CheckPlayerRigs(engine);
            Require(engine.GetTeam(0).Players.Count == 11, "home side should have 11 players");
            Require(engine.GetTeam(1).Players.Count == 11, "away side should have 11 players");
            Require(engine.GetTeam(0).Goalkeeper != null, "home side needs a goalkeeper");
            Require(engine.GetTeam(1).Goalkeeper != null, "away side needs a goalkeeper");
            Require(engine.GetTeam(0).Bench.Count == 7, "home side needs a bench");
            Require(engine.GetTeam(1).Bench.Count == 7, "away side needs a bench");
            Require(engine.GetTeam(0).SubsLeft == 3, "home side should have three substitutions");
            Require(engine.GetTeam(1).SubsLeft == 3, "away side should have three substitutions");

            CheckSubstitutions(engine);
            CheckCrossing(engine);
            CheckAutoSubstitution(engine);
            engine.DestroyMatch();

            MatchEngine loopEngine = CreateEngine(out Ball loopBall);
            CheckMatchLoop(loopEngine, loopBall);
            loopEngine.DestroyMatch();
        }

        private static void CheckSubstitutions(MatchEngine engine)
        {
            TeamState home = engine.GetTeam(0);
            PlayerAgent outfield = null;
            PlayerDefinition outfieldReplacement = null;

            for (int playerIndex = 0; playerIndex < home.Players.Count && outfield == null; playerIndex++)
            {
                PlayerAgent candidate = home.Players[playerIndex];
                if (!candidate.IsGoalkeeper)
                {
                    outfield = candidate;
                }
            }

            Require(outfield != null, "home side should have an outfield player");

            for (int benchIndex = 0; benchIndex < home.Bench.Count; benchIndex++)
            {
                PlayerDefinition candidate = home.Bench[benchIndex];
                if (!candidate.IsGoalkeeper)
                {
                    outfieldReplacement = candidate;
                    break;
                }
            }

            Require(outfieldReplacement != null, "home bench should include an outfield player");
            Require(engine.SubstitutePlayer(outfield, outfieldReplacement), "outfield substitution should succeed");
            Require(home.SubsLeft == 2, "outfield substitution should consume one change");
            Require(!outfield.IsActive, "replaced player should be inactive");
            Require(home.Players.Count == 11, "home side should still have 11 players");
            Require(engine.Players.Count == 22, "match should still have 22 players");

            bool replacementFound = false;
            for (int playerIndex = 0; playerIndex < home.Players.Count; playerIndex++)
            {
                if (home.Players[playerIndex] != null && home.Players[playerIndex].Definition == outfieldReplacement)
                {
                    replacementFound = true;
                    Require(home.Players[playerIndex].IsActive, "replacement should be active");
                }
            }

            Require(replacementFound, "replacement should be on the pitch");
            Require(!home.Bench.Contains(outfieldReplacement), "used substitute should leave the bench");

            PlayerAgent goalkeeper = home.Goalkeeper;
            PlayerDefinition goalkeeperReplacement = null;
            for (int benchIndex = 0; benchIndex < home.Bench.Count; benchIndex++)
            {
                if (home.Bench[benchIndex].IsGoalkeeper)
                {
                    goalkeeperReplacement = home.Bench[benchIndex];
                    break;
                }
            }

            Require(goalkeeperReplacement != null, "home bench should include a goalkeeper");
            Require(engine.SubstitutePlayer(goalkeeper, goalkeeperReplacement), "goalkeeper substitution should succeed");
            Require(home.SubsLeft == 1, "goalkeeper substitution should consume one change");
            Require(home.Goalkeeper != null && home.Goalkeeper.Definition == goalkeeperReplacement, "goalkeeper replacement should take over");

            PlayerAgent anotherOutfield = null;
            for (int playerIndex = 0; playerIndex < home.Players.Count && anotherOutfield == null; playerIndex++)
            {
                if (!home.Players[playerIndex].IsGoalkeeper)
                {
                    anotherOutfield = home.Players[playerIndex];
                }
            }

            Require(!engine.SubstitutePlayer(anotherOutfield, goalkeeperReplacement), "goalkeeper should not replace an outfield player");
        }

        private static void CheckCrossing(MatchEngine engine)
        {
            TeamState home = engine.GetTeam(0);
            PlayerAgent crosser = null;

            for (int playerIndex = 0; playerIndex < home.Players.Count; playerIndex++)
            {
                PlayerAgent candidate = home.Players[playerIndex];
                if (!candidate.IsGoalkeeper && Mathf.Abs(candidate.Position.z) > 12f)
                {
                    crosser = candidate;
                    break;
                }
            }

            if (crosser == null)
            {
                for (int playerIndex = 0; playerIndex < home.Players.Count && crosser == null; playerIndex++)
                {
                    if (!home.Players[playerIndex].IsGoalkeeper)
                    {
                        crosser = home.Players[playerIndex];
                    }
                }
            }

            Require(crosser != null, "home side should have a crosser");
            engine.TakePossession(crosser);
            Vector3 target = engine.AttackGoal(0) - new Vector3(6f, 0f, 0f);
            Require(engine.TryCross(crosser, target), "wide cross should be taken");
            Require(home.Crosses == 1, "cross should be recorded in team statistics");
        }

        private static void CheckAutoSubstitution(MatchEngine engine)
        {
            engine.StartMatch();

            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int step = 0; step < 60; step++)
            {
                fixedUpdate.Invoke(engine, null);
            }

            Require(engine.Phase == MatchPhase.InPlay, "auto-substitution check should start in play");

            TeamState home = engine.GetTeam(0);
            PlayerAgent tired = null;
            for (int playerIndex = 0; playerIndex < home.Players.Count && tired == null; playerIndex++)
            {
                if (!home.Players[playerIndex].IsGoalkeeper)
                {
                    tired = home.Players[playerIndex];
                }
            }

            Require(tired != null, "auto-substitution check needs an outfield player");
            int previousSubs = home.SubsLeft;
            int previousBench = home.Bench.Count;
            typeof(PlayerAgent).GetProperty("Stamina").SetValue(tired, 0.2f);
            typeof(MatchClock).GetProperty("MatchMinutes").SetValue(engine.Clock, 60f);

            MethodInfo updateSubstitutions = typeof(MatchEngine).GetMethod("UpdateSubstitutions", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(updateSubstitutions != null, "UpdateSubstitutions should exist");
            updateSubstitutions.Invoke(engine, new object[] { 2f });

            Require(home.SubsLeft == previousSubs - 1, "AI should make an automatic substitution");
            Require(home.Bench.Count == previousBench - 1, "used substitute should leave the bench");
        }

        private static void CheckMatchLoop(MatchEngine engine, Ball ball)
        {
            engine.StartMatch();
            int possessionChanges = 0;
            engine.PossessionChanged += teamIndex => possessionChanges++;

            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(fixedUpdate != null, "MatchEngine.FixedUpdate should exist");

            const float DeltaTime = 0.02f;
            const int Steps = 1800;
            Vector3 initialBallPosition = ball.transform.position;

            for (int step = 0; step < Steps; step++)
            {
                fixedUpdate.Invoke(engine, null);
                IntegrateBall(ball, DeltaTime);

                if (step % 300 == 0)
                {
                    Console.WriteLine("  t=" + (step * DeltaTime).ToString("F1") + "s phase=" + engine.Phase +
                                      " score=" + engine.Score[0] + "-" + engine.Score[1] +
                                      " passes=" + engine.GetTeam(0).Passes + "/" + engine.GetTeam(1).Passes +
                                      " shots=" + engine.GetTeam(0).Shots + "/" + engine.GetTeam(1).Shots +
                                      " crosses=" + engine.GetTeam(0).Crosses + "/" + engine.GetTeam(1).Crosses);
                }
            }

            Require(possessionChanges > 0, "possession should change at least once");
            Require(engine.GetTeam(0).Passes + engine.GetTeam(1).Passes > 0, "AI should complete passes");
            Require(engine.GetTeam(0).Shots + engine.GetTeam(1).Shots > 0, "AI should take shots");
            Require(engine.Clock.MatchMinutes > 0f, "match clock should advance");
            Require(engine.GetTeam(0).PossessionSeconds + engine.GetTeam(1).PossessionSeconds > 0f, "possession statistics should accumulate");
            Require(engine.Players.Count == 22, "match should keep 22 registered players");
            Require(engine.GetTeam(0).Players.Count == 11 && engine.GetTeam(1).Players.Count == 11, "both sides should keep 11 slots");

            for (int playerIndex = 0; playerIndex < engine.Players.Count; playerIndex++)
            {
                Vector3 position = engine.Players[playerIndex].Position;
                Require(!float.IsNaN(position.x) && !float.IsNaN(position.y) && !float.IsNaN(position.z), "player position should not be NaN");
            }

            Require(!float.IsNaN(ball.transform.position.x), "ball position should not be NaN");
            Require(Vector3.Distance(initialBallPosition, ball.transform.position) > 0.01f || possessionChanges > 0, "ball should move or possession should change");
        }

        private static void CheckPresentation()
        {
            Console.WriteLine("Checking runtime HUD construction...");
            CheckMatchHudConstruction();

            Console.WriteLine("Checking front-end construction...");
            CheckFrontEndConstruction();
        }

        private static void CheckMatchHudConstruction()
        {
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            engine.StartMatch();

            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);

            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            InvokePrivate(hud, "Awake");
            hud.Bind(engine, input);
            InvokePrivate(hud, "Update");

            Require(hudObject.GetComponent<Canvas>() != null, "match HUD needs a Canvas");
            Require(hudObject.GetComponent<CanvasScaler>() != null, "match HUD needs a CanvasScaler");
            Require(hudObject.GetComponent<GraphicRaycaster>() != null, "match HUD needs a GraphicRaycaster");

            Require(hud.ScoreboardRoot != null, "scoreboard should be constructed");
            Require(hud.HomeText != null && hud.HomeText.text == engine.Config.Home.shortName, "scoreboard home name should match the home club");
            Require(hud.AwayText != null && hud.AwayText.text == engine.Config.Away.shortName, "scoreboard away name should match the away club");
            Require(hud.ScoreText != null && hud.ScoreText.text == "0 - 0", "scoreboard score should start at 0 - 0");
            Require(hud.ClockText != null && hud.ClockText.text == engine.Clock.DisplayTime, "match clock text should mirror the engine clock");
            Require(hud.PhaseText != null && hud.PhaseText.text == "OUT OF PLAY", "phase indicator should show the restart phase");
            Require(hud.HomeText.font != null, "scoreboard text should have a font");

            Require(hud.PlayerStatusRoot != null, "player status panel should be constructed");
            Require(hud.StaminaFill != null, "stamina fill should be constructed");
            Require(hud.StaminaText != null, "stamina text should be constructed");
            Require(hud.MatchIndicatorRoot != null, "match indicator panel should be constructed");
            Require(hud.PossessionText != null, "possession text should be constructed");
            Require(hud.PossessionFill != null, "possession fill should be constructed");
            Require(hud.PossessionAwayFill != null, "away possession fill should be constructed");
            Require(hud.AttackText != null, "attack indicator should be constructed");
            Require(hud.TouchControlsRoot != null, "touch controls should be constructed");
            Require(hud.Joystick != null, "virtual joystick should be constructed");

            RectTransform matchRoot = hud.MatchRoot;
            Require(matchRoot != null, "match HUD should expose its safe-area root");
            hud.ApplySafeArea(new Rect(96f, 54f, 1728f, 972f), 1920, 1080);
            Require(Mathf.Abs(matchRoot.anchorMin.x - 0.05f) < 0.001f &&
                Mathf.Abs(matchRoot.anchorMin.y - 0.05f) < 0.001f &&
                Mathf.Abs(matchRoot.anchorMax.x - 0.95f) < 0.001f &&
                Mathf.Abs(matchRoot.anchorMax.y - 0.95f) < 0.001f,
                "notch and navigation insets should resize the entire match HUD");
            hud.ApplySafeArea(new Rect(0f, 0f, 1920f, 1080f), 1920, 1080);
            Require(matchRoot.anchorMin.x == 0f && matchRoot.anchorMin.y == 0f &&
                matchRoot.anchorMax.x == 1f && matchRoot.anchorMax.y == 1f,
                "a full-screen safe area should restore full-screen HUD anchors");

            string[] expectedButtons = { "PASS", "SHOT", "THROUGH", "SPRINT", "TACKLE", "SWITCH", "SKILL", "SUB" };
            Require(hud.ControlButtonIds.Count == expectedButtons.Length, "touch HUD should expose eight player control buttons");

            for (int i = 0; i < expectedButtons.Length; i++)
            {
                string id = expectedButtons[i];
                Button button = hud.GetControlButton(id);
                Require(button != null, "missing touch control button " + id);
                Require(button.GetComponent<Image>() != null, id + " button needs an Image");
                Text label = button.GetComponentInChildren<Text>();
                Require(label != null, id + " button needs a label");
                Require(label.font != null, id + " button label needs a font");
                Require(button.onClick.ListenerCount > 0, id + " button should be wired to MatchInput");
            }

            int commandsBefore = input.CommandCount;
            for (int i = 0; i < expectedButtons.Length; i++)
            {
                hud.GetControlButton(expectedButtons[i]).onClick.Invoke();
            }

            Require(input.CommandCount == commandsBefore + expectedButtons.Length, "every touch control should route a command to MatchInput");
            Require(input.LastCommand == "Substitute", "SUB should be the last invoked touch command");
            Require(hud.IsInputBound, "HUD should keep a reference to the bound MatchInput");
            Require(input.HasJoystick, "HUD should bind its virtual joystick to MatchInput");

            PlayerAgent controlled = engine.ControlledPlayer;
            Require(controlled != null, "match should have a controlled player");
            typeof(PlayerAgent).GetProperty("Stamina").SetValue(controlled, 0.42f);
            InvokePrivate(hud, "Update");
            Require(Mathf.Abs(hud.DisplayedStamina - 0.42f) < 0.01f, "stamina indicator should follow the controlled player");
            Require(hud.StaminaText.text.Contains("42"), "stamina text should show the percentage");
            Require(hud.StaminaFill.rectTransform.sizeDelta.x > 0f, "stamina fill should have a visible width");

            TeamState home = engine.GetTeam(0);
            TeamState away = engine.GetTeam(1);
            home.PossessionSeconds = 30f;
            away.PossessionSeconds = 10f;
            InvokePrivate(hud, "Update");
            Require(Mathf.Abs(hud.DisplayedPossessionHome - 0.75f) < 0.01f, "possession indicator should reflect team possession");
            Require(hud.PossessionText.text.Contains("75%"), "possession text should show the home share");
            Require(hud.PossessionFill.rectTransform.sizeDelta.x > hud.PossessionAwayFill.rectTransform.sizeDelta.x, "home possession fill should be wider than away fill");

            ball.transform.position = new Vector3(40f, GameConstants.BallRadius, 0f);
            InvokePrivate(hud, "Update");
            Require(hud.AttackText.text == "ATTACKING", "match indicator should show ATTACKING in the opponent third");
            ball.transform.position = new Vector3(-40f, GameConstants.BallRadius, 0f);
            InvokePrivate(hud, "Update");
            Require(hud.AttackText.text == "DEFENDING", "match indicator should show DEFENDING in the defensive third");

            home.Shots = 5;
            away.Shots = 2;
            home.ShotsOnTarget = 3;
            away.ShotsOnTarget = 1;
            home.Passes = 18;
            away.Passes = 12;
            engine.Score[0] = 2;
            engine.Score[1] = 0;
            InvokePrivate(hud, "OnMatchFinished");
            Require(hud.FullTimeTitle != null && hud.FullTimeTitle.text == "VICTORY",
                "the user's full-time win should be labelled VICTORY");
            Require(hud.FullTimeStats != null && hud.FullTimeStats.text.Contains("SHOTS   5 - 2") &&
                hud.FullTimeStats.text.Contains("ON TARGET   3 - 1") &&
                hud.FullTimeStats.text.Contains("POSSESSION   75% - 25%") &&
                hud.FullTimeStats.text.Contains("PASSES   18 - 12"),
                "full-time statistics should mirror both teams' live match data");
            engine.Score[0] = 0;
            engine.Score[1] = 1;
            InvokePrivate(hud, "OnMatchFinished");
            Require(hud.FullTimeTitle.text == "DEFEAT", "the user's full-time loss should be labelled DEFEAT");
            engine.Score[1] = 0;
            InvokePrivate(hud, "OnMatchFinished");
            Require(hud.FullTimeTitle.text == "DRAW", "an unresolved draw should be labelled DRAW");
            engine.Config.UserTeamIndex = -1;
            InvokePrivate(hud, "OnMatchFinished");
            Require(hud.FullTimeTitle.text == "FULL TIME", "spectator results should use a neutral title");

            hud.Joystick.transform.position = new Vector3(100f, 100f, 0f);
            Input.ResetInput();
            Input.mousePosition = new Vector3(150f, 100f, 0f);
            Input.SimulateMouseButton(0, true);
            InvokePrivate(hud.Joystick, "Update");
            Require(hud.Joystick.Output.x > 0.5f, "virtual joystick should map a pointer into movement");
            Input.ResetInput();

            CheckUiTree(hudObject.transform, "MatchHud");
            engine.DestroyMatch();
        }

        private static void CheckFrontEndConstruction()
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
            Require(eventSystemObject.GetComponent<EventSystem>() != null, "UI needs an EventSystem for pointer events");
            Require(eventSystemObject.GetComponent<StandaloneInputModule>() != null, "UI needs a StandaloneInputModule for pointer events");

            GameObject frontEndObject = new GameObject("FrontEndHud");
            FrontEndHud frontEnd = frontEndObject.AddComponent<FrontEndHud>();
            InvokePrivate(frontEnd, "Awake");

            Require(frontEndObject.GetComponent<Canvas>() != null, "front-end needs a Canvas");
            Require(frontEndObject.GetComponent<CanvasScaler>() != null, "front-end needs a CanvasScaler");
            Require(frontEndObject.GetComponent<GraphicRaycaster>() != null, "front-end needs a GraphicRaycaster");

            Require(frontEnd.MainMenuObject != null, "main menu should be constructed");
            Require(frontEnd.PlayMenuObject != null, "play menu should be constructed");
            Require(frontEnd.CareerHubObject != null, "career hub should be constructed");
            Require(frontEnd.TournamentHubObject != null, "tournament hub should be constructed");
            Require(frontEnd.ResultObject != null, "result screen should be constructed");
            Require(frontEnd.ControlsObject != null, "controls screen should be constructed");
            Require(frontEnd.SettingsObject != null, "settings screen should be constructed");
            Require(frontEnd.SquadObject != null, "squad management screen should be constructed");
            Require(frontEnd.TeamSelectObject != null, "team selection screen should be constructed");

            frontEnd.ShowMainMenu("CAREER - test", "TOURNAMENT - test");
            Require(frontEnd.MainMenuObject.activeSelf, "main menu should activate");

            string[] menuLabels = frontEnd.MenuLabels;
            Require(menuLabels.Length == 5, "main menu should have five entries");
            Require(Array.IndexOf(menuLabels, "PLAY") >= 0, "main menu should include PLAY");
            Require(Array.IndexOf(menuLabels, "SQUAD") >= 0, "main menu should include SQUAD");
            Require(Array.IndexOf(menuLabels, "SETTINGS") >= 0, "main menu should include SETTINGS");
            Require(Array.IndexOf(menuLabels, "CONTROLS") >= 0, "main menu should include CONTROLS");
            Require(Array.IndexOf(menuLabels, "QUIT") >= 0, "main menu should include QUIT");

            for (int i = 0; i < menuLabels.Length; i++)
            {
                Text item = frontEnd.GetMenuItem(i);
                Require(item != null, "main menu item " + i + " should exist");
                Require(item.font != null, "main menu item " + i + " needs a font");
                Require(!string.IsNullOrEmpty(item.text), "main menu item " + i + " should have a label");
            }

            int playSelected = 0;
            frontEnd.PlaySelected += delegate { playSelected++; };
            SetPrivateField(frontEnd, "inputLock", 0f);
            SetPrivateField(frontEnd, "menuIndex", 0);
            Input.ResetInput();
            Input.SimulateKeyDown(KeyCode.Return);
            InvokePrivate(frontEnd, "Update");
            Input.SimulateKeyUp(KeyCode.Return);
            Require(playSelected == 1, "confirming PLAY should raise PlaySelected");

            frontEnd.ShowPlayMenu();
            Require(frontEnd.PlayMenuObject.activeSelf, "play menu should activate");
            string[] playLabels = frontEnd.PlayLabels;
            Require(playLabels.Length == 6, "play menu should have six entries");
            Require(Array.IndexOf(playLabels, "QUICK MATCH") >= 0, "play menu should include QUICK MATCH");
            Require(Array.IndexOf(playLabels, "1 VS AI") >= 0, "play menu should include the offline 1v1 mode");
            Require(Array.IndexOf(playLabels, "CAREER") >= 0, "play menu should include CAREER");
            Require(Array.IndexOf(playLabels, "TOURNAMENT") >= 0, "play menu should include TOURNAMENT");
            Require(Array.IndexOf(playLabels, "ONLINE") >= 0, "play menu should include ONLINE");

            for (int i = 0; i < playLabels.Length; i++)
            {
                Text item = frontEnd.GetPlayItem(i);
                Require(item != null, "play menu item " + i + " should exist");
                Require(item.font != null, "play menu item " + i + " needs a font");
            }

            int quickMatchSelected = 0;
            frontEnd.QuickMatchSelected += delegate { quickMatchSelected++; };
            SetPrivateField(frontEnd, "inputLock", 0f);
            SetPrivateField(frontEnd, "playIndex", 0);
            Input.ResetInput();
            Input.SimulateKeyDown(KeyCode.Return);
            InvokePrivate(frontEnd, "Update");
            Input.SimulateKeyUp(KeyCode.Return);
            Require(quickMatchSelected == 1, "confirming QUICK MATCH should raise QuickMatchSelected");

            MatchSettings settings = new MatchSettings();
            frontEnd.ShowSettings(settings);
            Require(frontEnd.SettingsObject.activeSelf, "settings screen should activate");
            Require(frontEnd.SettingRowCount == 11, "settings screen should expose eleven options including audio volumes");

            for (int row = 0; row < frontEnd.SettingRowCount; row++)
            {
                Text label = frontEnd.GetSettingLabel(row);
                Text value = frontEnd.GetSettingValue(row);
                Button left = frontEnd.GetSettingButton(row, true);
                Button right = frontEnd.GetSettingButton(row, false);
                Require(label != null, "settings label " + row + " should exist");
                Require(value != null, "settings value " + row + " should exist");
                Require(label.font != null, "settings label " + row + " needs a font");
                Require(left != null && left.onClick.ListenerCount > 0, "settings row " + row + " needs a working left button");
                Require(right != null && right.onClick.ListenerCount > 0, "settings row " + row + " needs a working right button");
            }

            Require(frontEnd.GetSettingValue(1).text == "6 MIN", "default match length should be six minutes");
            frontEnd.ChangeSetting(1, 1);
            Require(Mathf.Abs(settings.realMinutes - 8f) < 0.01f, "match length setting should change");
            Require(frontEnd.GetSettingValue(1).text == "8 MIN", "settings value should refresh after a change");
            frontEnd.GetSettingButton(3, true).onClick.Invoke();
            Require(!settings.nightMatch, "night match button should toggle the setting");
            Require(frontEnd.GetSettingLabel(7).text == "GRAPHICS", "settings should expose a graphics quality row");
            Require(frontEnd.GetSettingValue(7).text == "HIGH", "graphics quality should default to high");
            frontEnd.GetSettingButton(7, true).onClick.Invoke();
            Require(settings.qualityTier == QualityTier.Medium, "graphics quality button should lower the tier");
            Require(frontEnd.GetSettingValue(7).text == "MEDIUM", "graphics quality value should refresh");
            Require(frontEnd.GetSettingLabel(8).text == "MASTER VOLUME", "settings should expose a master volume row");
            Require(frontEnd.GetSettingLabel(9).text == "MUSIC VOLUME", "settings should expose a music volume row");
            Require(frontEnd.GetSettingLabel(10).text == "SFX VOLUME", "settings should expose an sfx volume row");
            Require(frontEnd.GetSettingValue(8).text == "80%", "master volume should default to 80%");
            frontEnd.GetSettingButton(8, true).onClick.Invoke();
            Require(Mathf.Abs(settings.masterVolume - 0.7f) < 0.01f, "master volume button should lower the volume");
            frontEnd.GetSettingButton(10, false).onClick.Invoke();
            Require(Mathf.Abs(settings.sfxVolume - 1f) < 0.01f, "sfx volume button should raise the volume");

            TeamDefinition squadTeam = TeamCatalog.Get(0);
            frontEnd.ShowSquad(squadTeam);
            Require(frontEnd.SquadObject.activeSelf, "squad management screen should activate");
            Require(frontEnd.SquadTeamName.text == squadTeam.teamName, "squad screen should show the club name");
            Require(frontEnd.SquadFormation.text.Contains("4-3-3"), "squad screen should show the formation");

            for (int row = 0; row < 18; row++)
            {
                Text squadRow = frontEnd.GetSquadRow(row);
                Require(squadRow != null, "squad row " + row + " should exist");
                Require(!string.IsNullOrEmpty(squadRow.text), "squad row " + row + " should contain a player");
                Require(squadRow.font != null, "squad row " + row + " needs a font");
            }

            FormationId formationBefore = squadTeam.formation;
            frontEnd.CycleFormation(1);
            Require(squadTeam.formation != formationBefore, "squad management should change the formation");
            Require(frontEnd.SquadFormation.text.Contains("4-4-2"), "squad screen should refresh after a formation change");

            frontEnd.ShowTeamSelect(true);
            Require(frontEnd.TeamSelectObject.activeSelf, "team selection screen should activate");
            frontEnd.UpdateTeamSelect(TeamCatalog.Get(0), TeamCatalog.Get(1), Difficulty.Professional);
            Require(frontEnd.TeamSelectUserValue.text == TeamCatalog.Get(0).teamName, "team selection should show the user club");
            Require(frontEnd.TeamSelectOpponentValue.text == TeamCatalog.Get(1).teamName, "team selection should show the opponent club");
            Require(frontEnd.TeamSelectDifficulty.text == "Professional", "team selection should show the difficulty");
            Require(frontEnd.TeamSelectSubtitle.text == "SELECT YOUR TEAM", "team selection should have a subtitle");

            CareerSave career = CareerSave.CreateNew("rma", 1, 2);
            frontEnd.ShowCareerHub(career);
            Require(frontEnd.CareerHubObject.activeSelf, "career hub should activate");

            Text[][] tableCells = GetPrivateField<Text[][]>(frontEnd, "tableCells");
            Require(tableCells.Length == 11, "career table should have a header plus ten rows");
            for (int row = 0; row < tableCells.Length; row++)
            {
                Require(tableCells[row] != null && tableCells[row].Length == 8, "career table row " + row + " needs eight columns");
                for (int column = 0; column < tableCells[row].Length; column++)
                {
                    Require(tableCells[row][column] != null, "career table cell " + row + "," + column + " should exist");
                    Require(tableCells[row][column].font != null, "career table cell " + row + "," + column + " needs a font");
                }
            }

            TournamentState tournament = TournamentState.CreateNew("rma", 42, 2);
            frontEnd.ShowTournamentHub(tournament);
            Require(frontEnd.TournamentHubObject.activeSelf, "tournament hub should activate");

            Text[] quarterTexts = GetPrivateField<Text[]>(frontEnd, "quarterTexts");
            Text[] semiTexts = GetPrivateField<Text[]>(frontEnd, "semiTexts");
            Require(quarterTexts.Length == 4, "tournament bracket should show four quarter-finals");
            Require(semiTexts.Length == 2, "tournament bracket should show two semi-finals");
            for (int i = 0; i < quarterTexts.Length; i++)
            {
                Require(quarterTexts[i] != null && quarterTexts[i].font != null, "quarter-final text " + i + " should be constructed");
            }

            for (int i = 0; i < semiTexts.Length; i++)
            {
                Require(semiTexts[i] != null && semiTexts[i].font != null, "semi-final text " + i + " should be constructed");
            }

            Text finalText = GetPrivateField<Text>(frontEnd, "finalText");
            Require(finalText != null, "tournament bracket should show the final");

            frontEnd.ShowResult("VICTORY", "2 - 1", "Round 1", true, "Press ENTER to continue");
            Require(frontEnd.ResultObject.activeSelf, "result screen should activate");
            Text resultTitle = GetPrivateField<Text>(frontEnd, "resultTitle");
            Text resultScore = GetPrivateField<Text>(frontEnd, "resultScore");
            Require(resultTitle != null && resultTitle.text == "VICTORY", "result screen should show the title");
            Require(resultScore != null && resultScore.text == "2 - 1", "result screen should show the score");

            frontEnd.HideAll();
            Require(!frontEnd.MainMenuObject.activeSelf && !frontEnd.PlayMenuObject.activeSelf &&
                    !frontEnd.CareerHubObject.activeSelf && !frontEnd.TournamentHubObject.activeSelf &&
                    !frontEnd.ResultObject.activeSelf && !frontEnd.ControlsObject.activeSelf &&
                    !frontEnd.SettingsObject.activeSelf && !frontEnd.SquadObject.activeSelf &&
                    !frontEnd.TeamSelectObject.activeSelf, "HideAll should deactivate every front-end screen");

            CheckUiTree(frontEndObject.transform, "FrontEndHud");
        }

        private static void CheckUiTree(Transform root, string path)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                GameObject childObject = child.gameObject;
                string childPath = path + "/" + childObject.name;

                Text text = childObject.GetComponent<Text>();
                if (text != null)
                {
                    Require(text.font != null, childPath + " Text is missing a font");
                    Require(text.rectTransform != null, childPath + " Text is missing a RectTransform");
                }

                Image image = childObject.GetComponent<Image>();
                if (image != null)
                {
                    Require(image.rectTransform != null, childPath + " Image is missing a RectTransform");
                }

                Button button = childObject.GetComponent<Button>();
                if (button != null)
                {
                    Require(button.onClick.ListenerCount > 0, childPath + " Button has no click listener");
                }

                CheckUiTree(child, childPath);
            }
        }

        private static void CheckStadium()
        {
            Console.WriteLine("Checking procedural 3D stadium construction...");
            GameObject stadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1));
            Require(stadium != null, "stadium should be created");

            Dictionary<string, int> names = new Dictionary<string, int>();
            CountNames(stadium.transform, names);

            Require(names.TryGetValue("Sky", out int sky) && sky >= 1, "stadium needs a sky dome");
            Require(names.TryGetValue("Ground", out int ground) && ground >= 1, "stadium needs a ground plane");
            Require(names.TryGetValue("Pitch", out int pitch) && pitch >= 1, "stadium needs a football pitch");
            Require(names.TryGetValue("PitchLines", out int lines) && lines >= 1, "stadium needs pitch markings");
            Require(names.TryGetValue("GoalPost", out int posts) && posts >= 4, "stadium needs four goal posts");
            Require(names.TryGetValue("Crossbar", out int crossbars) && crossbars >= 2, "stadium needs two crossbars");
            Require(names.TryGetValue("NetBack", out int netBacks) && netBacks >= 2, "stadium needs two back nets");
            Require(names.TryGetValue("NetTop", out int netTops) && netTops >= 2, "stadium needs two top nets");
            Require(names.TryGetValue("NetSide", out int netSides) && netSides >= 4, "stadium needs four side nets");
            Require(names.TryGetValue("AdBoard", out int adBoards) && adBoards >= 20, "stadium needs advertising boards");
            Require(names.TryGetValue("StandTier", out int standTiers) && standTiers >= 12, "stadium needs stand tiers");
            Require(names.TryGetValue("Roof", out int roofs) && roofs >= 4, "stadium needs roofs");
            Require(names.TryGetValue("FloodlightPylon", out int pylons) && pylons >= 4, "stadium needs four floodlight pylons");
            Require(names.TryGetValue("FloodlightHead", out int heads) && heads >= 4, "stadium needs four floodlight heads");
            Require(names.TryGetValue("Floodlight", out int lights) && lights >= 4, "stadium needs four working floodlights");
            Require(names.TryGetValue("CornerFlagPole", out int flagPoles) && flagPoles >= 4, "stadium needs four corner flags");
            Require(names.TryGetValue("CornerFlag", out int flags) && flags >= 4, "stadium needs four corner flags");
            Require(stadium.GetComponent<CrowdRenderer>() != null, "stadium needs a crowd renderer");

            Transform pitchTransform = FindChild(stadium.transform, "Pitch");
            Require(pitchTransform != null, "pitch transform should exist");
            Require(pitchTransform.GetComponent<BoxCollider>() != null, "pitch needs a physics collider");

            Transform groundTransform = FindChild(stadium.transform, "Ground");
            Require(groundTransform != null, "ground transform should exist");
            Require(groundTransform.GetComponent<BoxCollider>() != null, "ground needs a physics collider");

            Require(FindChild(stadium.transform, "MoonLight") != null, "night stadium needs a moon light");

            GameObject dayStadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1), false);
            Require(dayStadium != null, "day stadium should be created");
            Require(FindChild(dayStadium.transform, "SunLight") != null, "day stadium needs a sun light");

            UnityEngine.Object.Destroy(stadium);
            UnityEngine.Object.Destroy(dayStadium);
        }

        private static void CountNames(Transform parent, Dictionary<string, int> names)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                names.TryGetValue(child.name, out int count);
                names[child.name] = count + 1;
                CountNames(child, names);
            }
        }

        private static Transform FindChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                {
                    return child;
                }

                Transform nested = FindChild(child, name);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static void CheckBallPhysics()
        {
            Console.WriteLine("Checking ball physics configuration...");
            GameObject ballObject = new GameObject("BallPhysicsCheck");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            Ball ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            Require(ball.Body != null, "ball needs a Rigidbody");
            Require(ball.Sphere != null, "ball needs a SphereCollider");
            Require(Mathf.Abs(ball.Body.mass - GameConstants.BallMass) < 0.0001f, "ball mass should match the match constant");
            Require(Mathf.Abs(ball.Sphere.radius - GameConstants.BallRadius) < 0.0001f, "ball radius should match the match constant");
            Require(ball.Sphere.sharedMaterial != null, "ball needs a physics material");
            Require(Mathf.Abs(ball.Sphere.sharedMaterial.bounciness - 0.58f) < 0.001f, "ball should bounce with the tuned restitution");

            ball.ResetTo(new Vector3(3f, 5f, -2f));
            Require(ball.transform.position.y >= GameConstants.BallRadius - 0.0001f, "ball reset should never place the ball below the pitch");
            ball.ResetTo(Vector3.zero);
            Require(Mathf.Abs(ball.transform.position.y - GameConstants.BallRadius) < 0.0001f, "ball reset at ground level should rest on the pitch");
            Require(!ball.IsHeld, "reset ball should be free");

            ball.TakePossession();
            Require(ball.IsHeld, "ball should enter the held state");
            Require(!ball.Sphere.enabled, "held ball should disable its collider");

            int launches = 0;
            int kicks = 0;
            ball.Launched += delegate { launches++; };
            ball.Kicked += delegate { kicks++; };

            ball.ReleasePossession(new Vector3(6f, 2f, 0f), new Vector3(0f, 12f, 0f));
            Require(!ball.IsHeld, "released ball should leave the held state");
            Require(ball.Sphere.enabled, "released ball should re-enable its collider");
            Require(ball.Velocity.x > 0f, "released ball should carry the launch velocity");
            Require(ball.Spin.y > 0f, "released ball should carry spin");
            Require(launches == 1, "releasing the ball should raise Launched");

            ball.TakePossession();
            ball.Kick(new Vector3(8f, 1f, 0f), new Vector3(0f, 14f, 0f), 0.8f);
            Require(!ball.IsHeld, "a kick should release the ball");
            Require(kicks == 1, "a kick should raise Kicked");
            Require(ball.Velocity.x > 0f, "a kick should launch the ball forward");

            ball.Spin = new Vector3(0f, 14f, 0f);
            ball.FixedUpdate();
            Require(ball.Spin.y < 14f, "ball spin should decay over time");

            UnityEngine.Object.Destroy(ballObject);
        }

        private static void CheckIntegratedMatch()
        {
            Console.WriteLine("Checking integrated match presentation (22 players, ball, HUD)...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);

            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            InvokePrivate(hud, "Awake");
            hud.Bind(engine, input);
            engine.StartMatch();

            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo hudUpdate = typeof(MatchHud).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(fixedUpdate != null, "MatchEngine.FixedUpdate should exist");
            Require(hudUpdate != null, "MatchHud.Update should exist");

            const float DeltaTime = 0.02f;
            const int Steps = 900;
            for (int step = 0; step < Steps; step++)
            {
                fixedUpdate.Invoke(engine, null);
                IntegrateBall(ball, DeltaTime);
                if (step % 30 == 0)
                {
                    hudUpdate.Invoke(hud, null);
                }
            }

            Require(engine.Players.Count == 22, "integrated match should keep 22 players");
            Require(engine.GetTeam(0).Players.Count == 11 && engine.GetTeam(1).Players.Count == 11, "both sides should keep 11 players");
            Require(engine.Clock.MatchMinutes > 0f, "integrated match clock should advance");
            Require(engine.Ball != null && !float.IsNaN(engine.Ball.Position.x), "integrated match ball should stay finite");
            Require(hud.ClockText != null && !string.IsNullOrEmpty(hud.ClockText.text), "integrated HUD should show a clock");
            Require(hud.DisplayedStamina >= 0f && hud.DisplayedStamina <= 1f, "integrated HUD stamina should stay normalised");
            Require(hud.DisplayedPossessionHome >= 0f && hud.DisplayedPossessionHome <= 1f, "integrated HUD possession should stay normalised");

            CheckUiTree(hudObject.transform, "IntegratedMatchHud");
            engine.DestroyMatch();
        }

        private static void CheckPlayerMovement()
        {
            Console.WriteLine("Checking independent movement of all 22 players...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            engine.StartMatch();

            Vector3[] start = new Vector3[engine.Players.Count];
            for (int i = 0; i < start.Length; i++)
            {
                start[i] = engine.Players[i].Position;
            }

            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(fixedUpdate != null, "MatchEngine.FixedUpdate should exist");

            const float DeltaTime = 0.02f;
            for (int step = 0; step < 900; step++)
            {
                fixedUpdate.Invoke(engine, null);
                IntegrateBall(ball, DeltaTime);
            }

            int longRuns = 0;
            for (int i = 0; i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                float distance = Vector3.Distance(start[i], player.Position);
                Require(distance > 0.15f, player.Definition.playerName + " never moved during the match");
                Require(!float.IsNaN(player.Position.x) && !float.IsInfinity(player.Position.z), player.Definition.playerName + " has an invalid position");
                Require(Mathf.Abs(player.Position.x) < GameConstants.PitchLength, player.Definition.playerName + " left the stadium");
                Require(Mathf.Abs(player.Position.z) < GameConstants.PitchWidth, player.Definition.playerName + " left the touchline");

                if (distance > 2f)
                {
                    longRuns++;
                }
            }

            Require(longRuns >= 18, "at least 18 players should cover more than two metres, moved=" + longRuns);
            Require(engine.Players.Count == 22, "movement check should keep 22 players");
            engine.DestroyMatch();
        }

        private static void CheckGoalDetectionAndRestart()
        {
            Console.WriteLine("Checking goal detection, score events and kick-off restart...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            int goals = 0;
            int scoreEvents = 0;
            engine.GoalScored += delegate { goals++; };
            engine.ScoreChanged += delegate { scoreEvents++; };
            engine.StartMatch();

            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(fixedUpdate != null, "MatchEngine.FixedUpdate should exist");

            engine.Restarts.Tick(2f);
            Require(engine.Phase == MatchPhase.InPlay, "kick-off should put the match in play");
            Require(engine.BallOwner != null, "kick-off should give the ball to a taker");

            ball.ResetTo(new Vector3(GameConstants.HalfLength - 0.45f, 0.4f, 0f));
            ball.ReleasePossession(new Vector3(18f, 0f, 0f), Vector3.zero);

            for (int step = 0; step < 6 && engine.Score[0] == 0; step++)
            {
                fixedUpdate.Invoke(engine, null);
                IntegrateBall(ball, 0.02f);
            }

            Require(engine.Score[0] == 1, "a ball crossing the goal line should be a goal, score=" + engine.Score[0]);
            Require(goals == 1, "GoalScored should fire once");
            Require(scoreEvents == 1, "ScoreChanged should fire once");
            Require(engine.Phase == MatchPhase.GoalCelebration, "a goal should start the celebration phase");

            engine.Restarts.KickOff(1);
            engine.Restarts.Tick(2f);

            Require(engine.Phase == MatchPhase.InPlay, "a goal restart should return the match to play");
            Require(engine.BallOwner != null, "the restart should give the ball to the kicking team");
            Require(engine.Restarts.RestartTeam == 1, "the conceding team should kick off after a goal");
            Require(Vector3.Distance(ball.Position, Vector3.zero) < 0.5f, "the ball should restart at the centre spot");
            Require(engine.Score[0] == 1 && engine.Score[1] == 0, "the score should survive the restart");
            engine.DestroyMatch();
        }

        private static void CheckMatchClockAndFullTime()
        {
            Console.WriteLine("Checking match clock, half time and full time...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            int finished = 0;
            engine.MatchFinished += delegate { finished++; };
            engine.StartMatch();

            Require(engine.Clock.IsRunning, "the match clock should start running");
            Require(engine.Clock.Half == 1, "the match should start in the first half");

            engine.Clock.Tick(400f);
            Require(engine.Clock.Half == 2 || engine.Phase == MatchPhase.HalfTime,
                "the clock should reach half time, phase=" + engine.Phase);
            Require(!engine.Clock.IsRunning, "the clock should pause at half time");
            Require(engine.Phase == MatchPhase.HalfTime, "half time should change the match phase");

            engine.Clock.BeginSecondHalf();
            engine.SetPhase(MatchPhase.InPlay);
            Require(engine.Clock.Half == 2, "the second half should be active");

            engine.Clock.Tick(400f);
            Require(engine.Phase == MatchPhase.FullTime, "the clock should reach full time, phase=" + engine.Phase);
            Require(engine.Clock.IsFinished, "the clock should be finished");
            Require(finished == 1, "MatchFinished should fire once at full time");
            engine.DestroyMatch();
        }

        private static void CheckMatchInputIntegration()
        {
            Console.WriteLine("Checking MatchInput against the live match engine...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            engine.StartMatch();
            engine.Restarts.Tick(2f);

            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            SetPrivateField(input, "inputLock", 0f);

            MethodInfo inputUpdate = typeof(MatchInput).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo fixedUpdate = typeof(MatchEngine).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(inputUpdate != null, "MatchInput.Update should exist");

            PlayerAgent controlled = engine.ControlledPlayer;
            Require(controlled != null, "match input needs a controlled player");
            engine.TakePossession(controlled);
            Require(engine.BallOwner == controlled, "the controlled player should be able to take possession");

            GameObject joystickObject = new GameObject("Joystick", typeof(RectTransform));
            RectTransform joystickBackground = joystickObject.GetComponent<RectTransform>();
            joystickBackground.position = new Vector3(100f, 100f, 0f);
            GameObject knobObject = new GameObject("JoystickKnob", typeof(RectTransform));
            RectTransform knob = knobObject.GetComponent<RectTransform>();
            knob.SetParent(joystickBackground, false);
            VirtualJoystick joystick = joystickObject.AddComponent<VirtualJoystick>();
            joystick.Setup(joystickBackground, knob, 62f);
            input.BindJoystick(joystick);

            Input.ResetInput();
            Input.SimulateTouch(3, new Vector2(160f, 100f), TouchPhase.Began);
            InvokePrivate(joystick, "Update");
            InvokePrivate(input, "Update");
            fixedUpdate.Invoke(engine, null);
            Require(engine.ControlledPlayer.Speed > 0.1f, "joystick movement should move the controlled player");
            Input.ResetInput();
            Input.SimulateKeyDown(KeyCode.Space);
            InvokePrivate(input, "Update");
            Require(engine.IsShotCharging, "holding space should start a shot charge");

            Input.SimulateKeyUp(KeyCode.Space);
            InvokePrivate(input, "Update");
            Require(!engine.IsShotCharging, "releasing space should release the shot");
            Require(engine.BallOwner == null, "a released shot should leave the controlled player");
            Require(ball.Speed > 5f, "a shot should give the ball real speed, speed=" + ball.Speed);
            Input.ResetInput();

            PlayerAgent beforeSwitch = engine.ControlledPlayer;
            input.PressSwitch();
            Require(engine.ControlledPlayer != null && engine.ControlledPlayer != beforeSwitch, "switching should select a different player");

            PlayerAgent victim = engine.GetTeam(1).Players[9];
            engine.TakePossession(victim);
            engine.ControlledPlayer.Teleport(victim.Position + new Vector3(0.5f, 0f, 0f));
            int tackles = engine.GetTeam(0).Tackles;
            input.PressTackle();
            Require(engine.GetTeam(0).Tackles == tackles + 1, "a tackle attempt should be recorded");

            engine.TakePossession(engine.ControlledPlayer);
            engine.ControlledPlayer.ActionCooldown = 0f;
            input.PressPass();
            Require(engine.BallOwner == null, "the pass button should release the ball");

            engine.TakePossession(engine.ControlledPlayer);
            engine.ControlledPlayer.ActionCooldown = 0f;
            input.PressThroughBall();
            Require(engine.BallOwner == null, "the through-ball button should release the ball");

            engine.TakePossession(engine.ControlledPlayer);
            engine.ControlledPlayer.ActionCooldown = 0f;
            input.PressShot();
            Require(engine.BallOwner == null, "the shot button should release the ball");

            engine.TakePossession(engine.ControlledPlayer);
            engine.ControlledPlayer.ActionCooldown = 0f;
            input.PressSkill();
            Require(engine.ControlledPlayer.SpeedBoost > 0f, "the skill button should trigger a speed boost");

            int commands = input.CommandCount;
            input.ToggleSprint();
            Require(input.SprintHeld, "sprint should toggle on");
            input.ToggleSprint();
            Require(!input.SprintHeld, "sprint should toggle off");
            Require(input.CommandCount == commands + 2, "sprint toggles should be recorded as commands");
            Require(input.LastCommand == "Sprint", "the last command should be sprint");

            int substituteCommands = input.CommandCount;
            input.PressSubstitute();
            Require(input.CommandCount == substituteCommands + 1, "the substitute button should route to MatchInput");

            Input.ResetInput();
            engine.DestroyMatch();
        }

        private static void CheckTouchJoystick()
        {
            Console.WriteLine("Checking multitouch virtual joystick...");
            GameObject backgroundObject = new GameObject("Joystick", typeof(RectTransform));
            RectTransform background = backgroundObject.GetComponent<RectTransform>();
            background.position = new Vector3(100f, 100f, 0f);

            GameObject knobObject = new GameObject("JoystickKnob", typeof(RectTransform));
            RectTransform knob = knobObject.GetComponent<RectTransform>();
            knob.SetParent(background, false);

            VirtualJoystick joystick = backgroundObject.AddComponent<VirtualJoystick>();
            joystick.Setup(background, knob, 62f);
            MethodInfo update = typeof(VirtualJoystick).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(update != null, "VirtualJoystick.Update should exist");

            Input.ResetInput();
            Input.SimulateTouch(7, new Vector2(160f, 100f), TouchPhase.Began);
            InvokePrivate(joystick, "Update");
            Require(joystick.IsTrackingTouch, "the joystick should capture a touch");
            Require(joystick.ActiveFingerId == 7, "the joystick should track the touching finger");
            Require(joystick.Output.x > 0.5f, "the joystick should map the touch into movement");

            Input.SimulateTouch(7, new Vector2(160f, 100f), TouchPhase.Stationary);
            Input.SimulateTouch(12, new Vector2(5f, 5f), TouchPhase.Began);
            InvokePrivate(joystick, "Update");
            Require(joystick.ActiveFingerId == 7, "a second finger should not steal joystick control");
            Require(joystick.Output.x > 0.5f, "a second finger should not change joystick output");

            Input.SimulateTouch(7, new Vector2(160f, 100f), TouchPhase.Ended);
            InvokePrivate(joystick, "Update");
            Require(!joystick.IsPressed, "ending the tracked touch should release the joystick");
            Require(joystick.ActiveFingerId == -1, "the joystick should forget the ended finger");

            Input.ResetInput();
            background.position = new Vector3(100f, 100f, 0f);
            Input.mousePosition = new Vector3(150f, 100f, 0f);
            Input.SimulateMouseButton(0, true);
            InvokePrivate(joystick, "Update");
            Require(joystick.Output.x > 0.5f, "the joystick should keep a mouse fallback");
            Input.ResetInput();
            UnityEngine.Object.Destroy(backgroundObject);
        }

        private static void CheckJoystickMockProvider()
        {
            Console.WriteLine("Checking mock joystick input provider...");
            Touch unityTouch = new Touch
            {
                fingerId = 21,
                position = new Vector2(4f, 5f),
                phase = TouchPhase.Moved
            };
            JoystickTouch converted = JoystickTouch.FromTouch(unityTouch);
            Require(converted.fingerId == 21, "the legacy touch adapter should preserve the finger id");
            Require(converted.position.x == 4f && converted.position.y == 5f, "the legacy touch adapter should preserve the position");
            Require(converted.phase == JoystickTouchPhase.Moved, "the legacy touch adapter should preserve the phase");

            GameObject backgroundObject = new GameObject("Joystick", typeof(RectTransform));
            RectTransform background = backgroundObject.GetComponent<RectTransform>();
            background.position = new Vector3(100f, 100f, 0f);

            GameObject knobObject = new GameObject("JoystickKnob", typeof(RectTransform));
            RectTransform knob = knobObject.GetComponent<RectTransform>();
            knob.SetParent(background, false);

            VirtualJoystick joystick = backgroundObject.AddComponent<VirtualJoystick>();
            joystick.Setup(background, knob, 62f);
            MockJoystickInputProvider provider = new MockJoystickInputProvider();
            joystick.SetInputProvider(provider);
            Require(ReferenceEquals(joystick.InputProvider, provider), "the joystick should expose its mock input provider");

            MethodInfo update = typeof(VirtualJoystick).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(update != null, "VirtualJoystick.Update should exist");

            provider.BeginTouch(3, new Vector2(160f, 100f));
            update.Invoke(joystick, null);
            Require(joystick.IsTrackingTouch, "the mock provider should start touch tracking");
            Require(joystick.ActiveFingerId == 3, "the mock provider should report the tracked finger");
            Require(joystick.Output.x > 0.5f, "the mock provider should produce horizontal movement");

            provider.MoveTouch(3, new Vector2(100f, 160f));
            update.Invoke(joystick, null);
            Require(joystick.Output.y > 0.5f, "the mock provider should produce vertical movement");
            Require(joystick.Output.x < 0.2f, "the mock provider should replace the previous touch position");

            provider.EndTouch(3, new Vector2(100f, 160f));
            update.Invoke(joystick, null);
            Require(!joystick.IsTrackingTouch, "ending the mock touch should release the joystick");

            provider.Clear();
            provider.SetMouse(new Vector3(150f, 100f, 0f), true);
            update.Invoke(joystick, null);
            Require(joystick.Output.x > 0.5f, "the mock provider should support the mouse fallback");

            provider.SetMouse(Vector3.zero, false);
            update.Invoke(joystick, null);
            Require(!joystick.IsPressed, "releasing the mock mouse button should stop the joystick");

            UnityEngine.Object.Destroy(backgroundObject);
        }

        private static void CheckBallDeflection()
        {
            Console.WriteLine("Checking ball deflection attribution...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            engine.StartMatch();
            PlayerAgent passer = engine.ControlledPlayer;
            PlayerAgent blocker = engine.GetTeam(1).Players[9];
            Require(passer != null && blocker != null, "deflection check needs a passer and a blocker");

            engine.TakePossession(passer);
            engine.ReleaseBall(passer, Vector3.zero, Vector3.zero);
            Require(engine.BallOwner == null, "the deflection check needs a loose ball");
            Require(ball.IgnoredCollider == passer.Rig.BodyCollider, "a kick should briefly ignore the kicker collider");
            for (int step = 0; step < 20; step++)
            {
                ball.FixedUpdate();
            }

            Require(ball.IgnoredCollider == null, "the kicker collider should be restored after the release window");

            MethodInfo handler = typeof(MatchEngine).GetMethod("OnBallDeflected", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(handler != null, "MatchEngine.OnBallDeflected should exist");

            Collision block = new Collision
            {
                collider = blocker.Rig.BodyCollider,
                relativeVelocity = new Vector3(8f, 0f, 0f)
            };
            handler.Invoke(engine, new object[] { block });
            Require(engine.LastTouchPlayer == blocker, "a deflection off a player should credit that player");
            Require(engine.LastTouchTeam == blocker.TeamIndex, "a deflection should update the last touch team");

            GameObject groundObject = new GameObject("DeflectionGround", typeof(BoxCollider));
            Collision groundHit = new Collision
            {
                collider = groundObject.GetComponent<BoxCollider>(),
                relativeVelocity = new Vector3(1f, 1f, 1f)
            };
            handler.Invoke(engine, new object[] { groundHit });
            Require(engine.LastTouchPlayer == blocker, "a non-player collision should not steal the last touch");

            UnityEngine.Object.Destroy(groundObject);
            engine.DestroyMatch();
        }

        private static void CheckCameraPresentation()
        {
            Console.WriteLine("Checking match camera goal effect and replay...");
            MatchEngine engine = CreateEngine(out Ball ball, 0);
            engine.StartMatch();

            GameObject cameraObject = new GameObject("MatchCamera", typeof(Camera));
            MatchCamera camera = cameraObject.AddComponent<MatchCamera>();
            camera.Bind(engine);

            MethodInfo lateUpdate = typeof(MatchCamera).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(lateUpdate != null, "MatchCamera.LateUpdate should exist");

            Vector3 startPosition = cameraObject.transform.position;
            engine.CommitGoal(0, null, false);
            Require(camera.GoalEffectActive, "GoalScored should trigger the camera effect");

            camera.RegisterGoal(0, new Vector3(GameConstants.HalfLength, 0f, 0f));
            Require(camera.GoalEffectActive, "a goal should activate the camera effect");
            Require(Mathf.Abs(cameraObject.GetComponent<Camera>().fieldOfView - 33f) < 0.01f, "the goal camera should zoom in");

            for (int step = 0; step < 12; step++)
            {
                lateUpdate.Invoke(camera, null);
            }

            Require(Vector3.Distance(startPosition, cameraObject.transform.position) > 0.5f, "the goal camera should move towards the goal");
            Require(camera.GoalFocus.x > 0f, "the goal camera should focus on the scoring end");

            camera.BeginReplay(new Vector3(45f, 0f, 0f), 0.4f);
            Require(camera.IsReplaying, "the replay camera should activate");
            Require(Mathf.Abs(cameraObject.GetComponent<Camera>().fieldOfView - 30f) < 0.01f, "the replay camera should use its own lens");

            for (int step = 0; step < 40; step++)
            {
                lateUpdate.Invoke(camera, null);
            }

            Require(!camera.IsReplaying, "the replay camera should end after its duration");
            Require(Mathf.Abs(cameraObject.GetComponent<Camera>().fieldOfView - 40f) < 0.01f, "the camera should restore its match lens");
            camera.Unbind();
            engine.DestroyMatch();

            MatchEngine oneVsOneEngine = CreateOneVsOneEngine(out Ball oneVsOneBall, OneVsOneDifficulty.Medium);
            camera.Bind(oneVsOneEngine);
            Require(Mathf.Abs(camera.CurrentFieldOfView - 34f) < 0.01f,
                "1v1 should use a closer default camera lens");

            PlayerAgent controlled = oneVsOneEngine.ControlledPlayer;
            controlled.Teleport(new Vector3(-40f, 0f, -20f));
            oneVsOneBall.ResetTo(new Vector3(-10f, GameConstants.BallRadius, 20f));
            for (int step = 0; step < 90; step++)
            {
                lateUpdate.Invoke(camera, null);
            }

            Require(camera.FollowFocus.x > -26f && camera.FollowFocus.x < -16f,
                "1v1 camera should keep both the ball and controlled player in focus");
            Require(camera.CurrentFieldOfView > 34.5f,
                "1v1 camera should widen when the controlled player is far from the ball");
            Require(cameraObject.transform.position.z > -40f, "1v1 camera should move closer to the touchline");

            controlled.Teleport(oneVsOneBall.Position + Vector3.right);
            for (int step = 0; step < 90; step++)
            {
                lateUpdate.Invoke(camera, null);
            }

            Require(camera.CurrentFieldOfView < 34.5f,
                "1v1 camera should zoom in again when the player and ball are close");
            camera.Unbind();
            oneVsOneEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(oneVsOneBall.gameObject);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static void CheckQualitySettings()
        {
            Console.WriteLine("Checking Low/Medium/High graphics tiers...");
            MatchSettings settings = new MatchSettings { qualityTier = QualityTier.Low };
            GraphicsQuality.Apply(settings);
            Require(Application.targetFrameRate == 30, "Low graphics should target 30 FPS");
            Require(QualitySettings.GetQualityLevel() == 0, "Low graphics should select quality level 0");
            Require(QualitySettings.antiAliasing == 0, "Low graphics should disable anti-aliasing");

            settings.qualityTier = QualityTier.Medium;
            GraphicsQuality.Apply(settings);
            Require(Application.targetFrameRate == 60, "Medium graphics should target 60 FPS");
            Require(QualitySettings.GetQualityLevel() == 1, "Medium graphics should select quality level 1");
            Require(QualitySettings.antiAliasing == 2, "Medium graphics should use 2x anti-aliasing");

            settings.qualityTier = QualityTier.High;
            GraphicsQuality.Apply(settings);
            Require(Application.targetFrameRate == 60, "High graphics should target 60 FPS");
            Require(QualitySettings.GetQualityLevel() == 2, "High graphics should select quality level 2");
            Require(QualitySettings.antiAliasing == 4, "High graphics should use 4x anti-aliasing");
            Require(Mathf.Abs(QualitySettings.shadowDistance - 60f) < 0.01f, "High graphics should keep long shadows");
            Require(Mathf.Abs(GraphicsQuality.CrowdDensity(QualityTier.Low) - 0.45f) < 0.01f, "Low graphics should reduce crowd density");
            Require(!GraphicsQuality.PlayerShadows(QualityTier.Low), "Low graphics should disable player shadow casting");
            Require(Mathf.Abs(GraphicsQuality.CameraFarClip(QualityTier.Low) - 650f) < 0.01f, "Low graphics should shorten the camera far plane");
        }

        private static void CheckPlayerRigs(MatchEngine engine)
        {
            for (int i = 0; i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                Require(player.Rig != null, "player " + player.name + " needs a rig");
                Require(player.Rig.Root != null, "player " + player.name + " needs a rig root");
                Require(player.Rig.Renderer != null, "player " + player.name + " needs a skinned renderer");
                Require(player.Rig.Hips != null, "player " + player.name + " needs hips");
                Require(player.Rig.Head != null, "player " + player.name + " needs a head");
                Require(player.Rig.FootLeft != null && player.Rig.FootRight != null, "player " + player.name + " needs feet");
                Require(player.Rig.Body != null, "player " + player.name + " needs a kinematic physics body");
                Require(player.Rig.Body.isKinematic, "player " + player.name + " physics body should be kinematic");
                Require(!player.Rig.Body.useGravity, "player " + player.name + " physics body should not use gravity");
                Require(player.Rig.BodyCollider != null, "player " + player.name + " needs a body collider");
                Require(!player.Rig.BodyCollider.isTrigger, "player " + player.name + " body collider should be solid");
                Require(player.Rig.BodyCollider.radius > 0.25f && player.Rig.BodyCollider.radius < 0.4f, "player " + player.name + " body collider should match a footballer's shoulders");
                Require(player.Rig.BodyCollider.height > 1.6f && player.Rig.BodyCollider.height < 2.1f, "player " + player.name + " body collider should match a footballer's height");
            }

            PlayerAgent first = engine.Players[0];
            first.SetActive(false);
            Require(!first.Rig.Root.gameObject.activeSelf, "an inactive player rig should disable its body collider");
            first.SetActive(true);
            Require(first.Rig.Root.gameObject.activeSelf, "reactivating a player should restore its rig");
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Require(method != null, target.GetType().Name + "." + methodName + " should exist");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null, target.GetType().Name + " should have field " + fieldName);
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null, target.GetType().Name + " should have field " + fieldName);
            return (T)field.GetValue(target);
        }

        private static MatchEngine CreateEngine(out Ball ball, int userTeamIndex = -1)
        {
            GameObject engineObject = new GameObject("MatchEngine");
            MatchEngine engine = engineObject.AddComponent<MatchEngine>();

            GameObject ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            MatchConfig config = new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = userTeamIndex,
                Settings = new MatchSettings { difficulty = Difficulty.Professional, realMinutes = 6f },
                Mode = MatchMode.FullMatch,
                AllowDraws = true
            };

            engine.Initialize(config, ball);
            return engine;
        }

        private static void IntegrateBall(Ball ball, float deltaTime)
        {
            if (ball.IsHeld)
            {
                return;
            }

            Vector3 velocity = ball.Body.linearVelocity;
            float speed = velocity.magnitude;
            if (speed > 0.05f)
            {
                velocity -= velocity.normalized * (0.0042f * speed * speed * deltaTime);
            }

            velocity.y -= 9.81f * deltaTime;
            ball.Body.linearVelocity = velocity;
            ball.transform.position += velocity * deltaTime;

            if (ball.transform.position.y < GameConstants.BallRadius)
            {
                Vector3 grounded = ball.transform.position;
                grounded.y = GameConstants.BallRadius;
                ball.transform.position = grounded;
                velocity.y = Mathf.Abs(velocity.y) * 0.58f;
                float groundFriction = Mathf.Exp(-3.4f * deltaTime);
                velocity.x *= groundFriction;
                velocity.z *= groundFriction;
                ball.Body.linearVelocity = velocity;
            }
        }

        private static void Count(Dictionary<string, int> dictionary, string key)
        {
            dictionary.TryGetValue(key, out int count);
            dictionary[key] = count + 1;
        }

        private static void CheckAudio()
        {
            Console.WriteLine("Checking procedural stadium audio...");
            float[] crowd = ProceduralAudioFactory.CreateCrowdAmbience(22050, 0.5f);
            Require(crowd.Length == 11025, "crowd ambience should respect the requested duration");
            Require(HasAudibleSample(crowd), "crowd ambience should not be silent");
            Require(IsInRange(crowd), "crowd ambience should stay inside the audible range");

            float[] cheer = ProceduralAudioFactory.CreateCheer(22050, 0.4f);
            float[] whistle = ProceduralAudioFactory.CreateStartWhistle(22050);
            float[] fullTime = ProceduralAudioFactory.CreateFullTimeWhistle(22050);
            float[] kick = ProceduralAudioFactory.CreateShot(22050);
            float[] pass = ProceduralAudioFactory.CreatePass(22050);
            float[] post = ProceduralAudioFactory.CreatePost(22050);
            float[] net = ProceduralAudioFactory.CreateNet(22050);
            float[] music = ProceduralAudioFactory.CreateMenuMusic(22050, 0.5f);

            Require(HasAudibleSample(cheer), "goal cheer should be audible");
            Require(whistle.Length > 0 && HasAudibleSample(whistle), "whistle should be audible");
            Require(fullTime.Length > whistle.Length, "full-time whistle should be longer than the start whistle");
            Require(HasAudibleSample(kick), "shot kick should be audible");
            Require(HasAudibleSample(pass), "pass kick should be audible");
            Require(HasAudibleSample(post), "goal post should be audible");
            Require(HasAudibleSample(net), "goal net should be audible");
            Require(HasAudibleSample(music), "menu music should be audible");

            GameObject audioObject = new GameObject("AudioDirector");
            AudioDirector director = audioObject.AddComponent<AudioDirector>();
            director.Initialize();
            MatchSettings settings = new MatchSettings { masterVolume = 0.5f, musicVolume = 0.25f, sfxVolume = 0.75f };
            director.ApplySettings(settings);
            Require(Mathf.Abs(director.MasterVolume - 0.5f) < 0.01f, "master volume should be applied");
            Require(Mathf.Abs(director.MusicVolume - 0.25f) < 0.01f, "music volume should be applied");
            Require(Mathf.Abs(director.SfxVolume - 0.75f) < 0.01f, "sfx volume should be applied");

            director.PlayMenuMusic();
            Require(director.IsMusicPlaying, "menu music should start");
            Require(director.MenuMusicCount == 1, "menu music should be requested once");

            director.PlayMatchStart();
            Require(!director.IsMusicPlaying, "match start should stop menu music");
            Require(director.IsCrowdPlaying, "match start should start crowd ambience");
            Require(director.MatchStartCount == 1, "match start should be counted");
            Require(director.WhistleCount >= 1, "match start should play the whistle");

            director.PlayGoalCheer();
            Require(director.GoalCheerCount == 1, "goal cheer should be counted");
            director.PlayShot();
            director.PlayPass();
            Require(director.KickCount == 2, "shot and pass should be counted");
            director.PlayPost();
            director.PlayNet();
            Require(director.PostCount == 1, "goal post sound should be counted");
            Require(director.NetCount == 1, "goal net sound should be counted");
            director.PlayFullTimeWhistle();
            Require(director.FullTimeCount == 1, "full-time whistle should be counted");

            MatchEngine audioEngine = CreateEngine(out Ball audioBall, 0);
            director.BindMatch(audioEngine);
            audioEngine.StartMatch();
            director.PlayMatchStart();
            audioEngine.CommitGoal(0, null, false);
            Require(director.GoalCheerCount == 2, "a match goal should trigger exactly one crowd cheer");

            GameObject audioStadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1));
            Transform postTransform = FindChild(audioStadium.transform, "GoalPost");
            Require(postTransform != null, "audio routing needs a tagged goal post");
            Collision postHit = new Collision
            {
                collider = postTransform.GetComponent<Collider>(),
                relativeVelocity = new Vector3(9f, 0f, 0f)
            };
            MethodInfo deflected = typeof(AudioDirector).GetMethod("OnBallDeflected", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(deflected != null, "AudioDirector.OnBallDeflected should exist");
            deflected.Invoke(director, new object[] { postHit });
            Require(director.PostCount >= 2, "a goal-post deflection should play the post sound");

            director.Unbind();
            UnityEngine.Object.Destroy(audioStadium);
            audioEngine.DestroyMatch();
            UnityEngine.Object.Destroy(audioObject);
        }

        private static bool HasAudibleSample(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                if (Mathf.Abs(samples[i]) > 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInRange(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                if (Mathf.Abs(samples[i]) > 1.001f)
                {
                    return false;
                }
            }

            return true;
        }

        private static void CheckNetworkSerializer()
        {
            Console.WriteLine("Checking network packet serialization...");
            ClientInputFrame input = new ClientInputFrame
            {
                Frame = 42,
                Movement = new Vector3(0.4f, 0f, 0.8f),
                Sprint = true,
                Action = NetworkAction.Shot,
                AimX = 0.25f,
                AimY = 0.75f
            };

            byte[] inputPayload = NetworkSerializer.Serialize(input);
            Require(NetworkSerializer.TryDeserialize(inputPayload, out ClientInputFrame decodedInput), "client input should round-trip");
            Require(decodedInput.Frame == 42, "client input frame should round-trip");
            Require(Vector3.Distance(decodedInput.Movement, input.Movement) < 0.001f, "client movement should round-trip");
            Require(decodedInput.Sprint, "client sprint should round-trip");
            Require(decodedInput.Action == NetworkAction.Shot, "client action should round-trip");
            Require(Mathf.Abs(decodedInput.AimX - input.AimX) < 0.001f, "aim x should round-trip");

            MatchSnapshot snapshot = CreateTestSnapshot();
            byte[] snapshotPayload = NetworkSerializer.Serialize(snapshot);
            Require(NetworkSerializer.TryDeserialize(snapshotPayload, out MatchSnapshot decoded), "match snapshot should round-trip");
            Require(decoded.Frame == snapshot.Frame, "snapshot frame should round-trip");
            Require(decoded.HomeScore == snapshot.HomeScore && decoded.AwayScore == snapshot.AwayScore, "snapshot score should round-trip");
            Require(Mathf.Abs(decoded.MatchMinutes - snapshot.MatchMinutes) < 0.001f, "snapshot clock should round-trip");
            Require(decoded.Players.Length == snapshot.Players.Length, "snapshot player count should round-trip");
            Require(Vector3.Distance(decoded.Players[0].Position, snapshot.Players[0].Position) < 0.001f, "snapshot player position should round-trip");
            Require(Vector3.Distance(decoded.Ball.Position, snapshot.Ball.Position) < 0.001f, "snapshot ball position should round-trip");
        }

        private static void CheckMatchmaking()
        {
            Console.WriteLine("Checking room creation and joining...");
            MatchmakingService matchmaking = new MatchmakingService();
            RoomInfo room = matchmaking.CreateRoom("HOST", 2, 1);
            Require(!string.IsNullOrEmpty(room.RoomId), "room creation should return an id");
            Require(room.PlayerCount == 1, "a new room should contain its host");
            Require(room.MaxPlayers == 2, "room capacity should be configurable");

            RoomInfo joined;
            Require(matchmaking.JoinRoom(room.RoomId, 2, out joined), "a second player should join the room");
            Require(joined.PlayerCount == 2, "joining should increase room occupancy");

            RoomInfo rejected;
            Require(!matchmaking.JoinRoom(room.RoomId, 3, out rejected), "a full room should reject extra players");
            Require(!matchmaking.JoinRoom("MISSING", 4, out rejected), "an unknown room should be rejected");

            matchmaking.MarkStarted(room.RoomId);
            Require(!matchmaking.JoinRoom(room.RoomId, 5, out rejected), "a started room should reject new players");

            RoomInfo matched = matchmaking.FindOrCreateRoom("HOST", 10, 2);
            Require(matched.PlayerCount == 1, "a new matchmaking request should create a room when none are open");
            RoomInfo secondMatch = matchmaking.FindOrCreateRoom("GUEST", 11, 2);
            Require(secondMatch.RoomId == matched.RoomId, "matchmaking should fill an open room before creating another");
            Require(secondMatch.PlayerCount == 2, "matchmaking should pair two players in one room");

            matchmaking.LeaveRoom(10);
            matchmaking.LeaveRoom(11);
            matchmaking.LeaveRoom(2);
            Require(matchmaking.Rooms.Count == 1, "leaving should keep the host room alive");
            matchmaking.LeaveRoom(1);
            Require(matchmaking.Rooms.Count == 0, "an empty room should be removed");
        }

        private static void CheckLobbyProtocol()
        {
            Console.WriteLine("Checking lobby client/server protocol...");
            LoopbackHub hub = new LoopbackHub();
            Require(hub.Server.StartServer(7777), "the loopback lobby server should start");
            NetworkLobbyServer server = new NetworkLobbyServer(hub.Server);
            RoomInfo serverCreated = default;
            RoomInfo serverJoined = default;
            int serverCreatedCount = 0;
            int serverJoinedCount = 0;
            server.RoomCreated += delegate(RoomInfo room)
            {
                serverCreated = room;
                serverCreatedCount++;
            };
            server.RoomJoined += delegate(RoomInfo room)
            {
                serverJoined = room;
                serverJoinedCount++;
            };

            LoopbackTransport hostTransport = hub.CreateClient(1);
            NetworkLobbyClient host = new NetworkLobbyClient(1, "HOST", hostTransport);
            RoomInfo hostCreated = default;
            int hostCreatedCount = 0;
            string hostError = null;
            host.RoomCreated += delegate(RoomInfo room)
            {
                hostCreated = room;
                hostCreatedCount++;
            };
            host.ErrorReceived += delegate(string message) { hostError = message; };
            Require(host.Connect("127.0.0.1", 7777, "host-token"), "the host lobby client should connect");

            host.CreateRoom(2);
            hub.Tick(1f / 60f);
            Require(serverCreatedCount == 1, "the server should create one room from the host request");
            Require(hostCreatedCount == 1, "the host should receive the authoritative room state");
            Require(!string.IsNullOrEmpty(hostCreated.RoomId), "the host room should carry a server-generated id");
            Require(host.Room.HasValue && host.Room.Value.RoomId == serverCreated.RoomId, "client and server room ids should agree");
            Require(hostError == null, "the host should not receive an error after creating a room");

            LoopbackTransport guestTransport = hub.CreateClient(2);
            NetworkLobbyClient guest = new NetworkLobbyClient(2, "GUEST", guestTransport);
            RoomInfo guestJoined = default;
            int guestJoinedCount = 0;
            string guestError = null;
            guest.RoomJoined += delegate(RoomInfo room)
            {
                guestJoined = room;
                guestJoinedCount++;
            };
            guest.ErrorReceived += delegate(string message) { guestError = message; };
            Require(guest.Connect("127.0.0.1", 7777, "guest-token"), "the guest lobby client should connect");

            guest.JoinRoom(hostCreated.RoomId);
            hub.Tick(1f / 60f);
            Require(serverJoinedCount == 1, "the server should accept the guest join request");
            Require(guestJoinedCount == 1, "the guest should receive the joined room state");
            Require(guestJoined.PlayerCount == 2, "the joined room should report both players");
            Require(guest.Room.HasValue && guest.Room.Value.RoomId == hostCreated.RoomId, "the guest should track the authoritative room");
            Require(server.Rooms.Count == 1, "the lobby should keep exactly one room");
            Require(hostError == null, "the host should not receive the guest join response");

            guest.JoinRoom(hostCreated.RoomId);
            hub.Tick(1f / 60f);
            Require(guestError == "ALREADY_IN_ROOM", "the guest should receive a targeted already-in-room error");
            Require(hostError == null, "the host should not receive the guest error");

            LoopbackTransport lateTransport = hub.CreateClient(3);
            NetworkLobbyClient late = new NetworkLobbyClient(3, "LATE", lateTransport);
            string lateError = null;
            late.ErrorReceived += delegate(string message) { lateError = message; };
            Require(late.Connect("127.0.0.1", 7777, "late-token"), "a late lobby client should connect");
            late.JoinRoom("MISSING");
            hub.Tick(1f / 60f);
            Require(lateError == "ROOM_NOT_FOUND_OR_FULL", "an unknown room should produce a targeted lobby error");
            Require(server.Rooms.Count == 1, "a rejected join should not create a room");

            guest.LeaveRoom();
            hub.Tick(1f / 60f);
            Require(!guest.Room.HasValue, "the guest should clear its room after leaving");
            Require(server.Rooms.Count == 1, "the room should survive while the host is still inside");
            Require(serverJoined.PlayerCount == 2, "the last joined snapshot should keep the authoritative occupancy");

            host.LeaveRoom();
            hub.Tick(1f / 60f);
            Require(!host.Room.HasValue, "the host should clear its room after leaving");
            Require(server.Rooms.Count == 0, "the room should be removed once every client has left");

            host.Disconnect();
            guest.Disconnect();
            late.Disconnect();
        }

        private static void CheckReconnect()
        {
            Console.WriteLine("Checking reconnect backoff...");
            int attempts = 0;
            ReconnectController reconnect = new ReconnectController(delegate
            {
                attempts++;
                return attempts >= 3;
            }, 5);

            NetworkConnectionState? lastState = null;
            reconnect.StateChanged += delegate(NetworkConnectionState state) { lastState = state; };
            reconnect.Begin();
            Require(reconnect.IsReconnecting, "reconnect should start in the reconnecting state");

            for (int step = 0; step < 40; step++)
            {
                reconnect.Tick(0.1f);
            }

            Require(attempts == 3, "reconnect should retry until the transport succeeds");
            Require(!reconnect.IsReconnecting, "a successful reconnect should leave the reconnecting state");
            Require(lastState == NetworkConnectionState.Connected, "a successful reconnect should report connected");

            ReconnectController failing = new ReconnectController(delegate { return false; }, 2);
            NetworkConnectionState? failedState = null;
            failing.StateChanged += delegate(NetworkConnectionState state) { failedState = state; };
            failing.Begin();
            for (int step = 0; step < 20; step++)
            {
                failing.Tick(0.1f);
            }

            Require(failing.GaveUp, "reconnect should give up after the attempt budget");
            Require(failedState == NetworkConnectionState.Disconnected, "a failed reconnect should report disconnected");
        }

        private static void CheckAuthoritativeNetworkMatch()
        {
            Console.WriteLine("Checking authoritative network match sync...");
            MatchEngine engine = CreateEngine(out Ball ball, -1);
            PlayerAgent homePlayer = engine.GetTeam(0).Players[9];
            PlayerAgent awayPlayer = engine.GetTeam(1).Players[9];

            LoopbackHub hub = new LoopbackHub();
            Require(hub.Server.StartServer(7777), "the loopback server should start");
            NetworkMatchServer server = new NetworkMatchServer(engine, ball, hub.Server, "ROOM1", 20);
            Require(server.RegisterClient(7, 0, homePlayer) == homePlayer, "the server should assign the requested home player");
            Require(server.RegisterClient(8, 1, awayPlayer) == awayPlayer, "the server should assign the requested away player");
            Require(engine.IsNetworkControlledTeam(0) && engine.IsNetworkControlledTeam(1), "both teams should be network controlled");

            LoopbackTransport clientTransport = hub.CreateClient(7);
            NetworkMatchClient client = new NetworkMatchClient(7, clientTransport);
            Require(client.Connect("127.0.0.1", 7777, "session-token"), "the loopback client should connect");
            Require(client.IsConnected, "the client should report connected");

            Require(server.Start(), "the authoritative server should start the match");
            TickNetwork(server, hub, 72);
            Require(engine.Phase == MatchPhase.InPlay, "the server should finish the kick-off before accepting play input");

            Vector3 start = homePlayer.Position;
            client.SendInput(new ClientInputFrame
            {
                Frame = 1,
                Movement = new Vector3(0f, 0f, 1f),
                Sprint = true,
                Action = NetworkAction.None
            });

            TickNetwork(server, hub, 60);
            Require(homePlayer.Position.z > start.z + 0.05f, "authoritative input should move the network-controlled player");
            Require(server.LatestSnapshot.Players.Length == 22, "server snapshots should contain 22 players");
            Require(server.LatestSnapshot.HomeScore == engine.Score[0], "server snapshots should carry the authoritative score");
            Require(client.SnapshotCount > 0, "the client should receive snapshots");

            MatchSnapshot latest;
            Require(client.TryGetLatestSnapshot(out latest), "the client should expose the latest snapshot");
            Require(latest.Players.Length == 22, "client snapshots should contain 22 players");
            Require(Mathf.Abs(latest.MatchMinutes - engine.Clock.MatchMinutes) < 0.01f, "the client clock should match the server clock");

            engine.CommitGoal(0, null, false);
            TickNetwork(server, hub, 20);

            Require(client.TryGetLatestSnapshot(out latest), "the client should receive the post-goal snapshot");
            Require(latest.HomeScore == 1, "the client score should synchronize after a goal");
            Require(latest.HomeScore == engine.Score[0], "client and server scores should agree");

            SnapshotInterpolationBuffer buffer = new SnapshotInterpolationBuffer();
            MatchSnapshot first = CreateTestSnapshot();
            MatchSnapshot second = first;
            second.ServerTime = first.ServerTime + 1d;
            second.Players = new NetworkPlayerSnapshot[1];
            second.Players[0] = first.Players[0];
            second.Players[0].Position = new Vector3(10f, 0f, 0f);
            buffer.Add(first);
            buffer.Add(second);
            MatchSnapshot interpolated;
            Require(buffer.TrySample(first.ServerTime + 0.5d, out interpolated), "interpolation should find a sample between snapshots");
            Require(Mathf.Abs(interpolated.Players[0].Position.x - 5.5f) < 0.01f, "interpolation should blend player positions");

            MatchEngine snapshotEngine = CreateEngine(out Ball snapshotBall, -1);
            snapshotEngine.ApplyNetworkSnapshot(latest);
            Require(snapshotEngine.Score[0] == latest.HomeScore, "applying a snapshot should synchronize the score");
            Require(Vector3.Distance(snapshotEngine.Ball.Position, latest.Ball.Position) < 0.01f, "applying a snapshot should synchronize the ball");

            server.Stop();
            client.Disconnect();
            snapshotEngine.DestroyMatch();
            engine.DestroyMatch();

            MatchEngine duoEngine = CreateEngine(out Ball duoBall, -1);
            NetworkMatchServer duoServer = new NetworkMatchServer(
                duoEngine, duoBall, new OfflineNetworkTransport(), "ROOM2");
            PlayerAgent firstHomePlayer = duoEngine.GetTeam(0).Players[9];
            PlayerAgent secondHomePlayer = duoEngine.GetTeam(0).Players[8];
            Require(duoServer.RegisterClient(21, 0, firstHomePlayer) == firstHomePlayer, "the first 2v2 player should be assigned");
            Require(duoServer.RegisterClient(22, 0, secondHomePlayer) == secondHomePlayer, "the second 2v2 player should be assigned");
            Require(duoEngine.GetNetworkControlledPlayers(0).Count == 2, "a team should support two network-controlled players");
            Require(duoServer.RegisterClient(23, 1) != null, "the opposing 2v2 team should receive a player");
            duoServer.UnregisterClient(21);
            Require(duoEngine.GetNetworkControlledPlayers(0).Count == 1, "unregistering should release only that client's player");
            duoEngine.DestroyMatch();
        }

        private static void TickNetwork(NetworkMatchServer server, LoopbackHub hub, int steps)
        {
            const float DeltaTime = 1f / 60f;
            for (int step = 0; step < steps; step++)
            {
                server.Tick(DeltaTime);
                hub.Tick(DeltaTime);
            }
        }

        private static MatchSnapshot CreateTestSnapshot()
        {
            NetworkPlayerSnapshot[] players = new NetworkPlayerSnapshot[2];
            players[0] = new NetworkPlayerSnapshot
            {
                PlayerIndex = 0,
                Position = new Vector3(1f, 0f, 2f),
                Rotation = Quaternion.identity,
                Speed = 3f,
                Active = true,
                HasBall = true
            };
            players[1] = new NetworkPlayerSnapshot
            {
                PlayerIndex = 1,
                Position = new Vector3(-2f, 0f, 1f),
                Rotation = Quaternion.identity,
                Speed = 2f,
                Active = true,
                HasBall = false
            };

            return new MatchSnapshot
            {
                Frame = 9,
                ServerTime = 12.5,
                HomeScore = 2,
                AwayScore = 1,
                MatchMinutes = 34.5f,
                Half = 1,
                Phase = 2,
                Ball = new NetworkBallSnapshot
                {
                    Position = new Vector3(0.5f, 0.11f, -0.25f),
                    Velocity = new Vector3(3f, 0.5f, 1f),
                    Spin = new Vector3(0f, 4f, 0f),
                    Held = false
                },
                Players = players,
                ShotCharge = 0.25f
            };
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Assertion failed: " + message);
            }
        }
    }
}
