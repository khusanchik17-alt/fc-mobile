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
    public class OneVsOnePlayModeTests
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
            MatchConfig config = MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, OneVsOneDifficulty.Hard);
            config.Settings.qualityTier = QualityTier.Medium;
            engine.Initialize(config, ball);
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
        public IEnumerator FourPlayerMatchRunsWithLiveAiAndPhysics()
        {
            engine.StartMatch();
            yield return new WaitForSeconds(2f);

            Assert.AreEqual(4, engine.Players.Count);
            Assert.IsFalse(engine.IsNetworkSimulated);
            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);

            int moving = 0;
            for (int i = 0; i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                Assert.IsTrue(player.IsActive);
                Assert.IsFalse(float.IsNaN(player.Position.x) || float.IsInfinity(player.Position.z));
                if (player.DistanceTravelled > 0.05f)
                {
                    moving++;
                }
            }

            Assert.GreaterOrEqual(moving, 3, "the AI outfield player and both goalkeepers should move");
            Assert.IsNotNull(engine.BallOwner);
        }

        [UnityTest]
        public IEnumerator GoalScoreAndKickOffUseTheOneVsOneRoster()
        {
            int goals = 0;
            engine.GoalScored += delegate { goals++; };
            engine.StartMatch();
            engine.Restarts.Tick(2f);
            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);
            Assert.AreNotEqual(engine.GetTeam(0).Goalkeeper, engine.BallOwner);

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
            Assert.AreNotEqual(engine.GetTeam(1).Goalkeeper, engine.BallOwner);
            Assert.AreEqual(1, engine.Score[0]);
        }

        [UnityTest]
        public IEnumerator MobileSwitchButtonCanSelectGoalkeeperAndReturnToOutfield()
        {
            GameObject inputObject = new GameObject("MatchInput");
            MatchInput input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);
            engine.StartMatch();
            engine.Restarts.Tick(2f);

            PlayerAgent outfield = engine.ControlledPlayer;
            PlayerAgent goalkeeper = engine.GetTeam(0).Goalkeeper;
            input.PressSwitch();
            Assert.AreEqual(goalkeeper, engine.ControlledPlayer);
            yield return null;

            input.PressSwitch();
            Assert.AreEqual(outfield, engine.ControlledPlayer);
            Object.DestroyImmediate(inputObject);
        }

        [UnityTest]
        public IEnumerator OneVsOneCameraAdaptsToPlayerAndBallSeparation()
        {
            GameObject cameraObject = new GameObject("OneVsOneCamera", typeof(Camera));
            MatchCamera camera = cameraObject.AddComponent<MatchCamera>();
            camera.Bind(engine);
            PlayerAgent controlled = engine.ControlledPlayer;
            controlled.Teleport(new Vector3(-40f, 0f, -20f));
            ball.ResetTo(new Vector3(-10f, GameConstants.BallRadius, 20f));

            yield return new WaitForSeconds(1f);
            Assert.Greater(camera.CurrentFieldOfView, 34.5f);
            Assert.Greater(cameraObject.transform.position.z, -40f);

            controlled.Teleport(ball.Position + Vector3.right);
            yield return new WaitForSeconds(1f);
            Assert.Less(camera.CurrentFieldOfView, 34.5f);

            camera.Unbind();
            Object.DestroyImmediate(cameraObject);
        }
    }
}
