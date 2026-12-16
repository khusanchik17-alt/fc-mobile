using System;
using System.Collections.Generic;
using System.Reflection;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;

namespace UF.Tools
{
    /// <summary>
    /// Headless gameplay smoke test. It runs without Unity: the compile-time API stubs provide
    /// enough behaviour to exercise squad selection, substitutions, AI decisions and the match
    /// loop, while ball motion is integrated manually because the stubs have no physics engine.
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            try
            {
                CheckData();
                CheckMatchEngine();
                CheckPresentation();
                CheckStadium();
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
            Console.WriteLine("Checking runtime HUD and front-end construction...");
            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            typeof(MatchHud).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null);

            MatchEngine engine = CreateEngine(out Ball ball);
            hud.Bind(engine);
            typeof(MatchHud).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null);
            engine.DestroyMatch();

            GameObject frontEndObject = new GameObject("FrontEndHud");
            FrontEndHud frontEnd = frontEndObject.AddComponent<FrontEndHud>();
            typeof(FrontEndHud).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(frontEnd, null);
            frontEnd.ShowMainMenu("CAREER - test", "TOURNAMENT - test");
        }

        private static void CheckStadium()
        {
            Console.WriteLine("Checking procedural 3D stadium construction...");
            GameObject stadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1));
            Require(stadium != null, "stadium should be created");
            Require(stadium.transform.childCount > 0, "stadium should contain child objects");
            UnityEngine.Object.Destroy(stadium);
        }

        private static MatchEngine CreateEngine(out Ball ball)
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
                UserTeamIndex = -1,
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

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Assertion failed: " + message);
            }
        }
    }
}
