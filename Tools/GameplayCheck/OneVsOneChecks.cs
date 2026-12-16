using System;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Tools
{
    internal static partial class Program
    {
        private static void CheckOneVsOneMode()
        {
            Console.WriteLine("Checking offline 1v1 roster, AI difficulty, controls and match flow...");
            MatchEngine engine = CreateOneVsOneEngine(out Ball ball, OneVsOneDifficulty.Medium);
            Require(engine.IsOneVsOne, "1v1 config should enable the match engine mode");
            Require(engine.Players.Count == 4, "1v1 should field one outfield player and one goalkeeper per side");
            Require(!engine.IsNetworkSimulated, "offline 1v1 must not enable network simulation");

            for (int side = 0; side < 2; side++)
            {
                TeamState team = engine.GetTeam(side);
                Require(team.Players.Count == 2, "1v1 side " + side + " should have two players");
                Require(team.Lineup.Count == 2, "1v1 side " + side + " should have a two-player lineup");
                Require(team.Bench.Count == 0 && team.SubsLeft == 0, "1v1 should not offer bench substitutions");
                Require(team.Goalkeeper != null && team.Goalkeeper.IsGoalkeeper, "1v1 side " + side + " needs a real goalkeeper");
                Require(FindOneVsOneOutfield(team) != null, "1v1 side " + side + " needs an outfield player");
                Require(team.Brain != null, "1v1 side " + side + " needs the real TeamBrain");
            }

            Require(engine.ControlledPlayer == FindOneVsOneOutfield(engine.GetTeam(0)),
                "the user should start by controlling the outfield player, not the goalkeeper");

            float easyDecision = 0f;
            float mediumDecision = 0f;
            float hardDecision = 0f;
            float easyAccuracy = 0f;
            float hardAccuracy = 0f;
            float easySpeed = 0f;
            float mediumSpeed = 0f;
            float hardSpeed = 0f;
            OneVsOneDifficulty[] difficulties =
            {
                OneVsOneDifficulty.Easy,
                OneVsOneDifficulty.Medium,
                OneVsOneDifficulty.Hard
            };

            engine.DestroyMatch();
            for (int i = 0; i < difficulties.Length; i++)
            {
                engine.Initialize(MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, difficulties[i]), ball);
                float decision = engine.AiDecisionScale(1);
                if (difficulties[i] == OneVsOneDifficulty.Easy)
                {
                    easyDecision = decision;
                    easyAccuracy = engine.AiAccuracyBonus(1);
                    easySpeed = engine.AiSpeedScale(1);
                }
                else if (difficulties[i] == OneVsOneDifficulty.Medium)
                {
                    mediumDecision = decision;
                    mediumSpeed = engine.AiSpeedScale(1);
                }
                else
                {
                    hardDecision = decision;
                    hardAccuracy = engine.AiAccuracyBonus(1);
                    hardSpeed = engine.AiSpeedScale(1);
                }

                Require(Mathf.Abs(engine.AiSpeedScale(0) - 1f) < 0.001f, "1v1 difficulty must not slow the user player");
                engine.DestroyMatch();
            }

            Require(easyDecision > mediumDecision && mediumDecision > hardDecision,
                "Easy, Medium and Hard should change AI reaction time");
            Require(easyAccuracy < hardAccuracy, "Hard AI should be more accurate than Easy AI");
            Require(easySpeed < mediumSpeed && mediumSpeed <= hardSpeed && hardSpeed <= 1f,
                "AI speed should rise with difficulty without exceeding normal player speed");

            engine.Initialize(MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, OneVsOneDifficulty.Hard), ball);
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            Require(engine.Phase == MatchPhase.InPlay, "1v1 kick-off should start play");
            Require(engine.BallOwner == FindOneVsOneOutfield(engine.GetTeam(0)),
                "1v1 kick-off must be taken by the outfield player");

            PlayerAgent shooter = FindOneVsOneOutfield(engine.GetTeam(1));
            shooter.Teleport(new Vector3(-30f, 0f, 0f));
            shooter.ActionCooldown = 0f;
            engine.TakePossession(shooter);
            engine.TickSimulation(0.02f);
            Require(engine.GetTeam(1).Shots > 0, "Hard AI should shoot from a scoring position");
            Require(engine.BallOwner == null && ball.Speed > 5f, "the AI shot should release the ball with real velocity");
            Require(shooter.Animator.CurrentAction == PlayerAction.Shoot, "AI shooting should trigger the shot animation");

            MatchEngine defenderEngine = CreateOneVsOneEngine(out Ball defenderBall, OneVsOneDifficulty.Hard);
            defenderEngine.StartMatch();
            defenderEngine.Restarts.Tick(2f);
            PlayerAgent defender = FindOneVsOneOutfield(defenderEngine.GetTeam(1));
            PlayerAgent carrier = defenderEngine.ControlledPlayer;
            carrier.Teleport(Vector3.zero);
            defender.Teleport(new Vector3(0.9f, 0f, 0f));
            defender.ActionCooldown = 0f;
            defenderEngine.TakePossession(carrier);
            defenderEngine.TickSimulation(0.2f);
            Require(defenderEngine.GetTeam(1).Tackles > 0, "AI defender should close down and attempt a tackle");
            Require(defender.Animator.CurrentAction == PlayerAction.Tackle, "AI tackling should trigger the tackle animation");

            defenderEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(defenderBall.gameObject);

            MatchEngine passerEngine = CreateOneVsOneEngine(out Ball passerBall, OneVsOneDifficulty.Hard);
            passerEngine.StartMatch();
            passerEngine.Restarts.Tick(2f);
            PlayerAgent passer = FindOneVsOneOutfield(passerEngine.GetTeam(1));
            PlayerAgent presser = passerEngine.ControlledPlayer;
            passer.Teleport(new Vector3(20f, 0f, 0f));
            presser.Teleport(new Vector3(21f, 0f, 0f));
            passer.ActionCooldown = 0f;
            passerEngine.TakePossession(passer);
            passerEngine.TickSimulation(0.02f);
            Require(passerEngine.GetTeam(1).Passes > 0, "pressured AI should be able to pass to its goalkeeper in 1v1");
            passerEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(passerBall.gameObject);

            MatchEngine tacticalEngine = CreateOneVsOneEngine(out Ball tacticalBall, OneVsOneDifficulty.Hard);
            tacticalEngine.StartMatch();
            tacticalEngine.Restarts.Tick(2f);
            PlayerAgent tacticalDefender = FindOneVsOneOutfield(tacticalEngine.GetTeam(1));
            PlayerAgent tacticalCarrier = tacticalEngine.ControlledPlayer;
            tacticalCarrier.Teleport(Vector3.zero);
            tacticalDefender.Teleport(new Vector3(0f, 0f, -3f));
            tacticalEngine.TakePossession(tacticalCarrier);
            tacticalEngine.TickSimulation(0.02f);
            Require(tacticalDefender.Brain.CurrentTarget.x > 0.8f,
                "1v1 defender should take a goal-side position before pressing");

            MatchEngine movingEngine = CreateOneVsOneEngine(out Ball movingBall, OneVsOneDifficulty.Hard);
            movingEngine.StartMatch();
            movingEngine.Restarts.Tick(2f);
            PlayerAgent movingDefender = FindOneVsOneOutfield(movingEngine.GetTeam(1));
            PlayerAgent movingCarrier = movingEngine.ControlledPlayer;
            movingCarrier.Teleport(Vector3.zero);
            movingCarrier.MoveInDirection(Vector3.forward, true, 0.2f);
            movingDefender.Teleport(new Vector3(0f, 0f, -4f));
            movingEngine.TakePossession(movingCarrier);
            movingEngine.TickSimulation(0.02f);
            Require(movingDefender.Brain.CurrentTarget.z > 0.5f,
                "1v1 defender should lead a moving carrier");
            movingEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(movingBall.gameObject);

            PlayerAgent wideCarrier = FindOneVsOneOutfield(tacticalEngine.GetTeam(1));
            wideCarrier.Teleport(new Vector3(-50f, 0f, 32f));
            tacticalEngine.TakePossession(wideCarrier);
            tacticalEngine.TickSimulation(0.02f);
            Require(Mathf.Abs(wideCarrier.Brain.CurrentTarget.x) <= GameConstants.HalfLength - 0.99f &&
                    Mathf.Abs(wideCarrier.Brain.CurrentTarget.z) <= GameConstants.HalfWidth - 0.99f,
                "1v1 dribble target should remain inside the pitch");
            tacticalEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(tacticalBall.gameObject);

            MatchEngine distributionEngine = CreateOneVsOneEngine(out Ball distributionBall, OneVsOneDifficulty.Hard);
            distributionEngine.StartMatch();
            PlayerAgent distributionGoalkeeper = distributionEngine.GetTeam(1).Goalkeeper;
            distributionEngine.TakePossession(distributionGoalkeeper);
            distributionEngine.DistributeFromGoalkeeper(distributionGoalkeeper, 1f);
            Require(distributionEngine.BallOwner == distributionGoalkeeper, "goalkeeper should hold briefly before distribution");
            distributionEngine.ReleaseBall(distributionGoalkeeper, Vector3.zero, Vector3.zero);
            distributionEngine.TakePossession(distributionGoalkeeper);
            distributionEngine.DistributeFromGoalkeeper(distributionGoalkeeper, 1f);
            Require(distributionEngine.BallOwner == distributionGoalkeeper,
                "goalkeeper distribution timer should reset after regaining possession");
            distributionEngine.DistributeFromGoalkeeper(distributionGoalkeeper, 0.5f);
            Require(distributionEngine.BallOwner == null, "goalkeeper should distribute after the full delay");
            distributionEngine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(distributionBall.gameObject);

            PlayerAgent initial = engine.ControlledPlayer;
            PlayerAgent goalkeeper = engine.GetTeam(0).Goalkeeper;
            engine.SwitchPlayer();
            Require(engine.ControlledPlayer == goalkeeper, "manual switch should optionally select the 1v1 goalkeeper");
            engine.SwitchPlayer();
            Require(engine.ControlledPlayer == initial, "a second switch should return to the outfield player");

            int goals = 0;
            engine.GoalScored += delegate { goals++; };
            engine.CommitGoal(0, initial, false);
            Require(engine.Score[0] == 1 && goals == 1, "1v1 goal should update the score and raise its event");
            Require(engine.Phase == MatchPhase.GoalCelebration, "1v1 goal should trigger the celebration phase");
            Require(initial.Animator.CurrentAction == PlayerAction.Celebrate, "1v1 scorer should play the celebration animation");
            engine.Restarts.KickOff(1);
            engine.Restarts.Tick(2f);
            Require(engine.BallOwner == FindOneVsOneOutfield(engine.GetTeam(1)),
                "the conceding outfield player should restart after a 1v1 goal");
            Require(engine.Score[0] == 1 && engine.Score[1] == 0, "the score should survive the 1v1 kick-off");

            OfflineNetworkTransport offline = new OfflineNetworkTransport();
            Require(!offline.Connect("example.com", 7777, "token"), "offline 1v1 must never invent an online connection");
            Require(offline.State == NetworkConnectionState.Offline, "offline 1v1 transport should remain Offline");
            engine.SetUserInput(new Vector3(1f, 0f, 0.2f), true);
            for (int step = 0; step < 150; step++)
            {
                engine.TickSimulation(0.02f);
                IntegrateBall(ball, 0.02f);
            }

            Require(engine.Clock.MatchMinutes > 0f, "offline 1v1 clock should run");
            Require(!engine.IsNetworkSimulated && engine.Players.Count == 4, "offline 1v1 should keep its four-player roster");

            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            GameObject hudObject = new GameObject("MatchHud");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            hud.Bind(engine, input);
            string[] required = { "PASS", "SHOT", "SPRINT", "TACKLE", "SWITCH" };
            for (int i = 0; i < required.Length; i++)
            {
                Button button = hud.GetControlButton(required[i]);
                Require(button != null && button.onClick.ListenerCount > 0, "1v1 touch control missing: " + required[i]);
            }

            Require(hud.GetControlButton("SUB") == null, "1v1 HUD should remove the unavailable substitution button");
            Require(hud.Joystick != null, "1v1 HUD should retain the virtual joystick");
            Require(hud.PauseButton != null && hud.PauseButton.onClick.ListenerCount > 0, "1v1 needs a touch pause button");
            Require(hud.ResumeButton != null && hud.ResumeButton.onClick.ListenerCount > 0, "pause needs a touch resume button");
            Require(hud.RematchButton != null && hud.RematchButton.onClick.ListenerCount > 0, "full-time needs a touch rematch button");
            Require(hud.PauseMenuButton != null && hud.PauseMenuButton.onClick.ListenerCount > 0, "pause needs a touch menu button");
            Require(hud.FullTimeMenuButton != null && hud.FullTimeMenuButton.onClick.ListenerCount > 0, "full-time needs a touch menu button");

            int finished = 0;
            engine.MatchFinished += delegate { finished++; };
            hud.SetRematchAvailable(true);
            engine.FinishMatch();
            Require(finished == 1 && engine.Phase == MatchPhase.FullTime, "1v1 should raise the full-time result event");
            Require(hud.RematchButton.gameObject.activeSelf, "1v1 full-time should expose the rematch button");
            Require(hud.FullTimeStats != null && hud.FullTimeStats.text.Contains("AI DIFFICULTY   HARD"),
                "the 1v1 result should identify the selected AI difficulty");
            engine.DestroyMatch();
            engine.Initialize(MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, OneVsOneDifficulty.Medium), ball);
            Require(engine.Score[0] == 0 && engine.Score[1] == 0 && engine.Players.Count == 4,
                "a rematch should start with a clean score and a fresh 1v1 roster");

            UnityEngine.Object.DestroyImmediate(hudObject);
            UnityEngine.Object.DestroyImmediate(inputObject);
            engine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(ball.gameObject);
        }

        private static MatchEngine CreateOneVsOneEngine(out Ball ball, OneVsOneDifficulty difficulty)
        {
            GameObject ballObject = new GameObject("OneVsOneBall");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            GameObject engineObject = new GameObject("OneVsOneMatchEngine");
            MatchEngine engine = engineObject.AddComponent<MatchEngine>();
            engine.Initialize(MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, difficulty), ball);
            return engine;
        }

        private static PlayerAgent FindOneVsOneOutfield(TeamState team)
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
    }
}
