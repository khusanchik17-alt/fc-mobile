using System.Collections.Generic;
using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Tests
{
    public class OneVsOneModeTests
    {
        private GameObject engineObject;
        private GameObject ballObject;
        private MatchEngine engine;
        private Ball ball;

        [SetUp]
        public void SetUp()
        {
            ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            engineObject = new GameObject("MatchEngine");
            engine = engineObject.AddComponent<MatchEngine>();
        }

        [TearDown]
        public void TearDown()
        {
            if (engine != null)
            {
                engine.DestroyMatch();
            }

            if (engineObject != null) Object.DestroyImmediate(engineObject);
            if (ballObject != null) Object.DestroyImmediate(ballObject);
        }

        [Test]
        public void OneVsOneCreatesAnOutfieldPlayerAndGoalkeeperPerTeam()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);

            Assert.IsTrue(engine.IsOneVsOne);
            Assert.AreEqual(MatchMode.OneVsOne, engine.Config.Mode);
            Assert.AreEqual(4, engine.Players.Count);
            Assert.IsFalse(engine.IsNetworkSimulated);

            for (int teamIndex = 0; teamIndex < 2; teamIndex++)
            {
                TeamState team = engine.GetTeam(teamIndex);
                Assert.AreEqual(2, team.Players.Count);
                Assert.AreEqual(2, team.Lineup.Count);
                Assert.AreEqual(0, team.Bench.Count);
                Assert.AreEqual(0, team.SubsLeft);
                Assert.IsNotNull(team.Goalkeeper);
                Assert.IsTrue(team.Goalkeeper.IsGoalkeeper);
                Assert.IsNotNull(FindOutfield(team));
                Assert.IsFalse(FindOutfield(team).IsGoalkeeper);
            }

            Assert.AreEqual(FindOutfield(engine.GetTeam(0)), engine.ControlledPlayer);
        }

        [Test]
        public void DifficultyChangesReactionAccuracyAndSpeedFairly()
        {
            float easyDecision = 0f;
            float mediumDecision = 0f;
            float hardDecision = 0f;

            OneVsOneDifficulty[] difficulties = { OneVsOneDifficulty.Easy, OneVsOneDifficulty.Medium, OneVsOneDifficulty.Hard };
            float[] accuracy = new float[3];
            float[] speed = new float[3];
            for (int i = 0; i < difficulties.Length; i++)
            {
                engine.Initialize(CreateConfig(difficulties[i]), ball);
                accuracy[i] = engine.AiAccuracyBonus(1);
                speed[i] = engine.AiSpeedScale(1);
                float decision = engine.AiDecisionScale(1);
                if (difficulties[i] == OneVsOneDifficulty.Easy) easyDecision = decision;
                else if (difficulties[i] == OneVsOneDifficulty.Medium) mediumDecision = decision;
                else hardDecision = decision;
                Assert.AreEqual(1f, engine.AiSpeedScale(0), 0.001f, "the user team must not be slowed");
                engine.DestroyMatch();
            }

            Assert.Greater(easyDecision, mediumDecision, "Easy AI should react more slowly");
            Assert.Greater(mediumDecision, hardDecision, "Hard AI should react faster than Medium");
            Assert.Less(accuracy[0], accuracy[1]);
            Assert.Less(accuracy[1], accuracy[2]);
            Assert.Less(speed[0], speed[1]);
            Assert.LessOrEqual(speed[1], speed[2]);
            Assert.LessOrEqual(speed[2], 1f, "Hard AI must not exceed normal player speed");
        }

        [Test]
        public void KickOffUsesTheOutfieldPlayerAndGoalRestartsKeepScore()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);

            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);
            Assert.AreEqual(FindOutfield(engine.GetTeam(0)), engine.BallOwner, "the goalkeeper must not take the kick-off");

            int goals = 0;
            engine.GoalScored += delegate { goals++; };
            engine.CommitGoal(0, engine.ControlledPlayer, false);
            Assert.AreEqual(1, engine.Score[0]);
            Assert.AreEqual(1, goals);
            Assert.AreEqual(MatchPhase.GoalCelebration, engine.Phase);
            Assert.AreEqual(PlayerAction.Celebrate, engine.ControlledPlayer.Animator.CurrentAction,
                "the scorer should use the goal celebration animation");

            engine.Restarts.KickOff(1);
            engine.Restarts.Tick(2f);
            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);
            Assert.AreEqual(FindOutfield(engine.GetTeam(1)), engine.BallOwner);
            Assert.AreEqual(1, engine.Score[0]);
            Assert.AreEqual(0, engine.Score[1]);
        }

        [Test]
        public void HardAiShootsFromScoringRange()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent ai = FindOutfield(engine.GetTeam(1));
            ai.Teleport(new Vector3(-30f, 0f, 0f));
            ai.ActionCooldown = 0f;
            engine.TakePossession(ai);

            engine.TickSimulation(0.02f);

            Assert.Greater(engine.GetTeam(1).Shots, 0, "the AI should shoot when it reaches a scoring position");
            Assert.IsTrue(engine.BallOwner == null);
            Assert.Greater(ball.Speed, 5f);
            Assert.AreEqual(PlayerAction.Shoot, ai.Animator.CurrentAction, "the AI shot should use the real shot animation");
        }

        [Test]
        public void GoalkeeperSaveReachChangesWithDifficulty()
        {
            bool easySave = AttemptSaveTest(OneVsOneDifficulty.Easy);
            bool hardSave = AttemptSaveTest(OneVsOneDifficulty.Hard);

            Assert.IsFalse(easySave, "Easy goalkeeper should not cover the full goal width");
            Assert.IsTrue(hardSave, "Hard goalkeeper should reach a wider shot");
        }

        [Test]
        public void PressuredAiCanPassToItsGoalkeeper()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent ai = FindOutfield(engine.GetTeam(1));
            PlayerAgent user = FindOutfield(engine.GetTeam(0));
            ai.Teleport(new Vector3(20f, 0f, 0f));
            user.Teleport(new Vector3(21f, 0f, 0f));
            ai.ActionCooldown = 0f;
            engine.TakePossession(ai);

            engine.TickSimulation(0.02f);

            Assert.Greater(engine.GetTeam(1).Passes, 0, "1v1 should allow a backwards pass to the goalkeeper");
            Assert.IsTrue(engine.BallOwner == null);
        }

        [Test]
        public void AiDefenderClosesDownAndAttemptsATackle()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent ai = FindOutfield(engine.GetTeam(1));
            PlayerAgent user = FindOutfield(engine.GetTeam(0));
            user.Teleport(Vector3.zero);
            ai.Teleport(new Vector3(0.9f, 0f, 0f));
            ai.ActionCooldown = 0f;
            engine.TakePossession(user);

            engine.TickSimulation(0.2f);

            Assert.Greater(engine.GetTeam(1).Tackles, 0, "the AI should attempt to win the ball");
            Assert.Less(Vector3.Distance(ai.Position, user.Position), 1f);
            Assert.AreEqual(PlayerAction.Tackle, ai.Animator.CurrentAction, "the AI tackle should use the real tackle animation");
        }

        [Test]
        public void ManualSwitchControlsOutfieldAndGoalkeeper()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);
            engine.SetPhase(MatchPhase.InPlay);
            PlayerAgent outfield = engine.ControlledPlayer;
            PlayerAgent goalkeeper = engine.GetTeam(0).Goalkeeper;

            engine.SwitchPlayer();
            Assert.AreEqual(goalkeeper, engine.ControlledPlayer, "1v1 should allow manual goalkeeper control");
            Vector3 start = goalkeeper.Position;
            engine.SetUserInput(Vector3.forward, false);
            engine.TickSimulation(0.1f);
            Assert.AreEqual(goalkeeper, engine.ControlledPlayer);
            Assert.Greater(Vector3.Distance(start, goalkeeper.Position), 0.001f);

            engine.SwitchPlayer();
            Assert.AreEqual(outfield, engine.ControlledPlayer);
        }

        [Test]
        public void DefenderTakesAGoalSidePositionBeforePressing()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent defender = FindOutfield(engine.GetTeam(1));
            PlayerAgent carrier = engine.ControlledPlayer;
            carrier.Teleport(Vector3.zero);
            defender.Teleport(new Vector3(0f, 0f, -3f));
            engine.TakePossession(carrier);

            engine.TickSimulation(0.02f);

            Assert.Greater(defender.Brain.CurrentTarget.x, 0.8f,
                "the away defender should first move between the carrier and its +X goal");
        }

        [Test]
        public void DefenderLeadsAMovingCarrier()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent defender = FindOutfield(engine.GetTeam(1));
            PlayerAgent carrier = engine.ControlledPlayer;
            carrier.Teleport(Vector3.zero);
            carrier.MoveInDirection(Vector3.forward, true, 0.2f);
            defender.Teleport(new Vector3(0f, 0f, -4f));
            engine.TakePossession(carrier);

            engine.TickSimulation(0.02f);

            Assert.Greater(defender.Brain.CurrentTarget.z, 0.5f,
                "the defender should intercept the moving carrier instead of chasing the old position");
        }

        [Test]
        public void AiDribbleTargetStaysInsideThePitch()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            PlayerAgent carrier = FindOutfield(engine.GetTeam(1));
            carrier.Teleport(new Vector3(-50f, 0f, 32f));
            engine.TakePossession(carrier);

            engine.TickSimulation(0.02f);

            Vector3 target = carrier.Brain.CurrentTarget;
            Assert.LessOrEqual(Mathf.Abs(target.x), GameConstants.HalfLength - 0.99f);
            Assert.LessOrEqual(Mathf.Abs(target.z), GameConstants.HalfWidth - 0.99f);
            Assert.GreaterOrEqual(target.x, -GameConstants.HalfLength + 0.99f,
                "the AI should turn inside instead of dribbling through the goal line");
        }

        [Test]
        public void GoalkeeperWaitsAgainAfterRegainingPossession()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            PlayerAgent goalkeeper = engine.GetTeam(1).Goalkeeper;
            engine.TakePossession(goalkeeper);
            engine.DistributeFromGoalkeeper(goalkeeper, 1f);
            Assert.AreEqual(goalkeeper, engine.BallOwner);

            engine.ReleaseBall(goalkeeper, Vector3.zero, Vector3.zero);
            engine.TakePossession(goalkeeper);
            engine.DistributeFromGoalkeeper(goalkeeper, 1f);
            Assert.AreEqual(goalkeeper, engine.BallOwner,
                "the distribution timer should restart after a new goalkeeper possession");

            engine.DistributeFromGoalkeeper(goalkeeper, 0.5f);
            Assert.IsTrue(engine.BallOwner == null, "the goalkeeper should distribute after the delay");
        }

        [Test]
        public void OfflineMatchRunsForEveryDifficultyWithoutNetwork()
        {
            OfflineNetworkTransport transport = new OfflineNetworkTransport();
            Assert.AreEqual(NetworkConnectionState.Offline, transport.State);
            Assert.IsFalse(transport.Connect("example.com", 7777, "token"));

            OneVsOneDifficulty[] difficulties = { OneVsOneDifficulty.Easy, OneVsOneDifficulty.Medium, OneVsOneDifficulty.Hard };
            for (int difficultyIndex = 0; difficultyIndex < difficulties.Length; difficultyIndex++)
            {
                engine.Initialize(CreateConfig(difficulties[difficultyIndex]), ball);
                engine.StartMatch();
                engine.Restarts.Tick(2f);
                engine.SetUserInput(new Vector3(1f, 0f, 0.2f), true);

                for (int step = 0; step < 150; step++)
                {
                    engine.TickSimulation(0.02f);
                    IntegrateBall(0.02f);
                }

                Assert.IsFalse(engine.IsNetworkSimulated);
                Assert.Greater(engine.Clock.MatchMinutes, 0f);
                Assert.AreEqual(4, engine.Players.Count);
                for (int playerIndex = 0; playerIndex < engine.Players.Count; playerIndex++)
                {
                    Vector3 position = engine.Players[playerIndex].Position;
                    Assert.IsFalse(float.IsNaN(position.x) || float.IsInfinity(position.z));
                }

                engine.DestroyMatch();
            }
        }

        [Test]
        public void OneVsOneHudKeepsMobileControlsAndRemovesSubstitution()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);
            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();

            hud.Bind(engine, input);

            string[] requiredButtons = { "PASS", "SHOT", "SPRINT", "TACKLE", "SWITCH" };
            string[] expectedCommands = { "Pass", "Shot", "Sprint", "Tackle", "Switch" };
            for (int i = 0; i < requiredButtons.Length; i++)
            {
                Button button = hud.GetControlButton(requiredButtons[i]);
                Assert.IsNotNull(button, requiredButtons[i]);
                int commandCount = input.CommandCount;
                button.onClick.Invoke();
                Assert.AreEqual(commandCount + 1, input.CommandCount, requiredButtons[i] + " should be wired");
                Assert.AreEqual(expectedCommands[i], input.LastCommand);
            }

            Assert.IsTrue(hud.GetControlButton("SUB") == null, "1v1 has no bench and should not offer substitutions");
            Assert.IsNotNull(hud.Joystick);
            Object.DestroyImmediate(hudObject);
            Object.DestroyImmediate(inputObject);
        }

        [Test]
        public void TouchPauseRematchAndMenuButtonsAreWired()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);
            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            hud.Bind(engine, input);
            hud.SetRematchAvailable(true);

            int pauseRequests = 0;
            int resumeRequests = 0;
            int rematchRequests = 0;
            int menuRequests = 0;
            hud.PauseRequested += delegate { pauseRequests++; };
            hud.ResumeRequested += delegate { resumeRequests++; };
            hud.RematchRequested += delegate { rematchRequests++; };
            hud.MenuRequested += delegate { menuRequests++; };

            Assert.IsNotNull(hud.PauseButton);
            Assert.IsNotNull(hud.ResumeButton);
            Assert.IsNotNull(hud.RematchButton);
            Assert.IsNotNull(hud.PauseMenuButton);
            Assert.IsNotNull(hud.FullTimeMenuButton);

            hud.PauseButton.onClick.Invoke();
            hud.ResumeButton.onClick.Invoke();
            hud.RematchButton.onClick.Invoke();
            hud.PauseMenuButton.onClick.Invoke();
            Assert.AreEqual(1, pauseRequests);
            Assert.AreEqual(1, resumeRequests);
            Assert.AreEqual(1, rematchRequests);
            Assert.AreEqual(1, menuRequests);

            engine.StartMatch();
            engine.FinishMatch();
            Assert.IsTrue(hud.RematchButton.gameObject.activeSelf);
            hud.SetRematchAvailable(false);
            Assert.IsFalse(hud.RematchButton.gameObject.activeSelf);

            Object.DestroyImmediate(hudObject);
            Object.DestroyImmediate(inputObject);
        }

        [Test]
        public void FullTimeRaisesResultAndRematchStartsWithACleanScore()
        {
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);
            int finished = 0;
            engine.MatchFinished += delegate { finished++; };
            engine.StartMatch();
            engine.FinishMatch();

            Assert.AreEqual(MatchPhase.FullTime, engine.Phase);
            Assert.AreEqual(1, finished);

            engine.DestroyMatch();
            engine.Initialize(CreateConfig(OneVsOneDifficulty.Medium), ball);
            Assert.AreEqual(0, engine.Score[0]);
            Assert.AreEqual(0, engine.Score[1]);
            Assert.AreEqual(4, engine.Players.Count);
        }

        private static MatchConfig CreateConfig(OneVsOneDifficulty difficulty)
        {
            MatchConfig config = MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, difficulty);
            config.Settings.realMinutes = 6f;
            return config;
        }

        private bool AttemptSaveTest(OneVsOneDifficulty difficulty)
        {
            engine.DestroyMatch();
            engine.Initialize(CreateConfig(difficulty), ball);
            engine.SetPhase(MatchPhase.InPlay);
            PlayerAgent shooter = FindOutfield(engine.GetTeam(0));
            shooter.Teleport(new Vector3(45f, 0f, 0f));
            shooter.ActionCooldown = 0f;
            ball.ResetTo(new Vector3(45f, GameConstants.BallRadius, 0f));
            engine.TakePossession(shooter);

            Assert.IsTrue(engine.TryShot(shooter, new Vector3(GameConstants.HalfLength, 0.4f, 3.45f), 0.9f));
            return engine.TryGetSavePoint(1, out Vector3 savePoint);
        }

        private static PlayerAgent FindOutfield(TeamState team)
        {
            for (int i = 0; i < team.Players.Count; i++)
            {
                if (!team.Players[i].IsGoalkeeper)
                {
                    return team.Players[i];
                }
            }

            return null;
        }

        private void IntegrateBall(float deltaTime)
        {
            if (ball.IsHeld)
            {
                return;
            }

            Vector3 velocity = ball.Body.linearVelocity;
            velocity.y -= 9.81f * deltaTime;
            ball.Body.linearVelocity = velocity;
            ball.transform.position += velocity * deltaTime;
        }
    }
}
