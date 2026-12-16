using System.Collections;
using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.TestTools;

namespace UF.Tests.PlayMode
{
    /// <summary>
    /// PlayMode checks for the live simulation. They need a Unity Editor with the PlayMode test
    /// runner; the headless GameplayCheck covers the same invariants without the engine.
    /// </summary>
    public class MatchPlayModeTests
    {
        private GameObject engineObject;
        private GameObject ballObject;
        private MatchEngine engine;
        private Ball ball;

        [UnitySetUp]
        public IEnumerator SetUp()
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
            engine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = 0,
                Settings = new MatchSettings { qualityTier = QualityTier.Medium },
                Mode = MatchMode.FullMatch
            }, ball);

            yield return null;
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

        [UnityTest]
        public IEnumerator TwentyTwoPlayersMoveDuringLiveMatch()
        {
            engine.StartMatch();
            yield return new WaitForSeconds(2f);

            Assert.AreEqual(22, engine.Players.Count);
            int movingPlayers = 0;
            for (int i = 0; i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                Assert.IsTrue(player.IsActive, player.name);
                Assert.GreaterOrEqual(player.DistanceTravelled, 0f);
                if (player.DistanceTravelled > 0.2f)
                {
                    movingPlayers++;
                }
            }

            Assert.GreaterOrEqual(movingPlayers, 18);
        }

        [UnityTest]
        public IEnumerator GoalRaisesScoreAndKickOffRestartsPlay()
        {
            int goals = 0;
            engine.GoalScored += delegate { goals++; };
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);

            ball.ResetTo(new Vector3(GameConstants.HalfLength - 0.4f, 0.4f, 0f));
            ball.ReleasePossession(new Vector3(18f, 0f, 0f), Vector3.zero);

            float elapsed = 0f;
            while (engine.Score[0] == 0 && elapsed < 2f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.AreEqual(1, engine.Score[0]);
            Assert.AreEqual(1, goals);
            Assert.AreEqual(MatchPhase.GoalCelebration, engine.Phase);

            engine.Restarts.KickOff(1);
            engine.Restarts.Tick(2f);
            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);
            Assert.IsNotNull(engine.BallOwner);
        }

        [UnityTest]
        public IEnumerator MockJoystickDrivesTheControlledPlayer()
        {
            GameObject joystickObject = new GameObject("Joystick", typeof(RectTransform));
            RectTransform background = joystickObject.GetComponent<RectTransform>();
            background.position = new Vector3(100f, 100f, 0f);

            GameObject knobObject = new GameObject("JoystickKnob", typeof(RectTransform));
            RectTransform knob = knobObject.GetComponent<RectTransform>();
            knob.SetParent(background, false);

            VirtualJoystick joystick = joystickObject.AddComponent<VirtualJoystick>();
            joystick.Setup(background, knob, 62f);
            MockJoystickInputProvider provider = new MockJoystickInputProvider();
            joystick.SetInputProvider(provider);

            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            input.BindJoystick(joystick);

            engine.StartMatch();
            engine.Restarts.Tick(2f);
            engine.TakePossession(engine.ControlledPlayer);
            Vector3 startPosition = engine.ControlledPlayer.Position;

            provider.BeginTouch(1, new Vector2(160f, 100f));
            yield return new WaitForSeconds(0.45f);
            yield return null;

            Assert.IsTrue(joystick.IsTrackingTouch);
            Assert.Greater(engine.ControlledPlayer.Speed, 0.1f);
            Assert.Greater(Vector3.Distance(startPosition, engine.ControlledPlayer.Position), 0.01f);

            provider.EndTouch(1, new Vector2(160f, 100f));
            yield return null;
            Assert.IsFalse(joystick.IsTrackingTouch);

            Object.DestroyImmediate(inputObject);
            Object.DestroyImmediate(joystickObject);
        }

        [UnityTest]
        public IEnumerator BallDeflectsOffAPlayerBody()
        {
            engine.enabled = false;
            PlayerAgent blocker = engine.GetTeam(1).Players[9];
            blocker.Teleport(Vector3.zero);
            blocker.FaceDirection(Vector3.left);

            ball.ResetTo(new Vector3(-2f, GameConstants.BallRadius, 0f));
            ball.ReleasePossession(new Vector3(14f, 0f, 0f), Vector3.zero);

            float elapsed = 0f;
            while (elapsed < 1.2f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.Less(ball.transform.position.x, -0.6f, "the ball should rebound from the player body");
            Assert.AreEqual(blocker, engine.LastTouchPlayer, "the deflection should credit the blocking player");
        }

        [UnityTest]
        public IEnumerator MatchInputButtonsDriveTheLiveEngine()
        {
            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            input.BindJoystick(null);

            engine.StartMatch();
            engine.Restarts.Tick(2f);
            engine.TakePossession(engine.ControlledPlayer);

            int commands = input.CommandCount;
            input.PressPass();
            input.PressSwitch();
            input.ToggleSprint();
            Assert.AreEqual(commands + 3, input.CommandCount);
            Assert.AreEqual("Sprint", input.LastCommand);

            yield return null;
            Object.DestroyImmediate(inputObject);
        }
    }
}
