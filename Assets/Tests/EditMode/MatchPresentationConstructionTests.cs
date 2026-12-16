using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace UF.Tests
{
    public class MatchPresentationConstructionTests
    {
        private GameObject engineObject;
        private GameObject ballObject;
        private MatchEngine engine;

        [SetUp]
        public void SetUp()
        {
            ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            Ball ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            engineObject = new GameObject("MatchEngine");
            engine = engineObject.AddComponent<MatchEngine>();
            engine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = 0,
                Settings = new MatchSettings()
            }, ball);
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
        public void MatchEngineCreatesTwentyTwoPlayerRigs()
        {
            Assert.AreEqual(22, engine.Players.Count);
            Assert.AreEqual(11, engine.GetTeam(0).Players.Count);
            Assert.AreEqual(11, engine.GetTeam(1).Players.Count);

            for (int i = 0; i < engine.Players.Count; i++)
            {
                PlayerAgent player = engine.Players[i];
                Assert.IsNotNull(player.Rig, player.name);
                Assert.IsNotNull(player.Rig.Root, player.name);
                Assert.IsNotNull(player.Rig.Renderer, player.name);
                Assert.IsNotNull(player.Rig.Hips, player.name);
                Assert.IsNotNull(player.Rig.FootLeft, player.name);
                Assert.IsNotNull(player.Rig.FootRight, player.name);
                Assert.IsNotNull(player.Rig.Body, player.name);
                Assert.IsTrue(player.Rig.Body.isKinematic, player.name);
                Assert.IsFalse(player.Rig.Body.useGravity, player.name);
                Assert.IsNotNull(player.Rig.BodyCollider, player.name);
                Assert.IsFalse(player.Rig.BodyCollider.isTrigger, player.name);
                Assert.Greater(player.Rig.BodyCollider.radius, 0.25f, player.name);
                Assert.Less(player.Rig.BodyCollider.radius, 0.4f, player.name);
                Assert.Greater(player.Rig.BodyCollider.height, 1.6f, player.name);
                Assert.Less(player.Rig.BodyCollider.height, 2.1f, player.name);
                Assert.AreEqual(ShadowCastingMode.On, player.Rig.Renderer.shadowCastingMode, player.name);
            }

            PlayerAgent shadowProbe = engine.Players[0];
            shadowProbe.SetShadows(false);
            Assert.AreEqual(ShadowCastingMode.Off, shadowProbe.Rig.Renderer.shadowCastingMode);
            Assert.IsFalse(shadowProbe.Rig.Renderer.receiveShadows);
            shadowProbe.SetShadows(true);
            Assert.AreEqual(ShadowCastingMode.On, shadowProbe.Rig.Renderer.shadowCastingMode);
        }

        [Test]
        public void LowQualityReducesCrowdDensity()
        {
            GameObject highStadium = StadiumBuilder.Build(
                TeamCatalog.Get(0), TeamCatalog.Get(1), true, QualityTier.High);
            GameObject lowStadium = StadiumBuilder.Build(
                TeamCatalog.Get(0), TeamCatalog.Get(1), true, QualityTier.Low);
            try
            {
                int highCount = highStadium.GetComponent<CrowdRenderer>().InstanceCount;
                int lowCount = lowStadium.GetComponent<CrowdRenderer>().InstanceCount;
                Assert.Greater(highCount, 0);
                Assert.Greater(lowCount, 0);
                Assert.Less(lowCount, highCount);
            }
            finally
            {
                Object.DestroyImmediate(highStadium);
                Object.DestroyImmediate(lowStadium);
            }
        }

        [Test]
        public void BallRestsOnPitchAndCarriesSpin()
        {
            Ball ball = engine.Ball;
            Assert.IsNotNull(ball.Body);
            Assert.AreEqual(GameConstants.BallMass, ball.Body.mass, 0.0001f);
            Assert.AreEqual(GameConstants.BallRadius, ball.Sphere.radius, 0.0001f);
            Assert.IsNotNull(ball.Sphere.sharedMaterial);

            ball.ResetTo(Vector3.zero);
            Assert.AreEqual(GameConstants.BallRadius, ball.transform.position.y, 0.0001f);

            ball.TakePossession();
            Assert.IsTrue(ball.IsHeld);

            ball.ReleasePossession(new Vector3(5f, 2f, 0f), new Vector3(0f, 10f, 0f));
            Assert.IsFalse(ball.IsHeld);
            Assert.Greater(ball.Velocity.x, 0f);
            Assert.Greater(ball.Spin.y, 0f);
        }

        [Test]
        public void StadiumBuildsPitchGoalsStandsAndColliders()
        {
            GameObject stadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1));
            try
            {
                Assert.IsNotNull(stadium);
                Assert.IsNotNull(stadium.GetComponent<CrowdRenderer>());

                Transform pitch = FindChild(stadium.transform, "Pitch");
                Transform ground = FindChild(stadium.transform, "Ground");
                Assert.IsNotNull(pitch);
                Assert.IsNotNull(ground);
                Assert.IsNotNull(pitch.GetComponent<BoxCollider>());
                Assert.IsNotNull(ground.GetComponent<BoxCollider>());

                int posts = CountChildren(stadium.transform, "GoalPost");
                int crossbars = CountChildren(stadium.transform, "Crossbar");
                int nets = CountChildren(stadium.transform, "NetBack") + CountChildren(stadium.transform, "NetTop") + CountChildren(stadium.transform, "NetSide");
                int stands = CountChildren(stadium.transform, "StandTier");
                int floodlights = CountChildren(stadium.transform, "Floodlight");

                Assert.GreaterOrEqual(posts, 4);
                Assert.GreaterOrEqual(crossbars, 2);
                Assert.GreaterOrEqual(nets, 8);
                Assert.GreaterOrEqual(stands, 12);
                Assert.GreaterOrEqual(floodlights, 4);
                Assert.IsNotNull(FindChild(stadium.transform, "MoonLight"));

                GameObject dayStadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1), false);
                try
                {
                    Assert.IsNotNull(dayStadium);
                    Assert.IsNotNull(FindChild(dayStadium.transform, "SunLight"));
                }
                finally
                {
                    Object.DestroyImmediate(dayStadium);
                }
            }
            finally
            {
                Object.DestroyImmediate(stadium);
            }
        }

        [Test]
        public void VirtualJoystickTracksOneFingerAndIgnoresASecondFinger()
        {
            GameObject backgroundObject = new GameObject("Joystick", typeof(RectTransform));
            RectTransform background = backgroundObject.GetComponent<RectTransform>();
            background.position = new Vector3(100f, 100f, 0f);

            GameObject knobObject = new GameObject("JoystickKnob", typeof(RectTransform));
            RectTransform knob = knobObject.GetComponent<RectTransform>();
            knob.SetParent(background, false);

            VirtualJoystick joystick = backgroundObject.AddComponent<VirtualJoystick>();
            joystick.Setup(background, knob, 62f);

            joystick.SimulateTouch(4, new Vector2(160f, 100f), TouchPhase.Began);
            Assert.IsTrue(joystick.IsTrackingTouch);
            Assert.AreEqual(4, joystick.ActiveFingerId);
            Assert.Greater(joystick.Output.x, 0.5f);

            joystick.SimulateTouch(4, new Vector2(160f, 100f), TouchPhase.Stationary);
            joystick.SimulateTouch(9, new Vector2(5f, 5f), TouchPhase.Began);
            Assert.AreEqual(4, joystick.ActiveFingerId);
            Assert.Greater(joystick.Output.x, 0.5f);

            joystick.SimulateTouch(4, new Vector2(160f, 100f), TouchPhase.Ended);
            Assert.IsFalse(joystick.IsPressed);
            Assert.AreEqual(-1, joystick.ActiveFingerId);

            Object.DestroyImmediate(backgroundObject);
        }

        [Test]
        public void MockJoystickProviderDrivesTouchAndMouse()
        {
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
            Assert.AreSame(provider, joystick.InputProvider);

            provider.BeginTouch(4, new Vector2(160f, 100f));
            InvokePrivate(joystick, "Update");
            Assert.IsTrue(joystick.IsTrackingTouch);
            Assert.AreEqual(4, joystick.ActiveFingerId);
            Assert.Greater(joystick.Output.x, 0.5f);

            provider.MoveTouch(4, new Vector2(100f, 160f));
            InvokePrivate(joystick, "Update");
            Assert.Greater(joystick.Output.y, 0.5f);
            Assert.Less(joystick.Output.x, 0.2f);

            provider.EndTouch(4, new Vector2(100f, 160f));
            InvokePrivate(joystick, "Update");
            Assert.IsFalse(joystick.IsTrackingTouch);

            provider.Clear();
            provider.SetMouse(new Vector3(150f, 100f, 0f), true);
            InvokePrivate(joystick, "Update");
            Assert.Greater(joystick.Output.x, 0.5f);

            provider.SetMouse(Vector3.zero, false);
            InvokePrivate(joystick, "Update");
            Assert.IsFalse(joystick.IsPressed);

            Object.DestroyImmediate(backgroundObject);
        }

        [Test]
        public void MatchCameraZoomsForGoalAndEndsReplay()
        {
            GameObject cameraObject = new GameObject("MatchCamera", typeof(Camera));
            MatchCamera camera = cameraObject.AddComponent<MatchCamera>();
            camera.Bind(engine);
            Camera view = cameraObject.GetComponent<Camera>();
            Vector3 startPosition = cameraObject.transform.position;

            camera.RegisterGoal(0, new Vector3(GameConstants.HalfLength, 0f, 0f));
            Assert.IsTrue(camera.GoalEffectActive);
            Assert.AreEqual(33f, view.fieldOfView, 0.01f);

            for (int i = 0; i < 10; i++)
            {
                InvokePrivate(camera, "LateUpdate");
            }

            Assert.Greater(Vector3.Distance(startPosition, cameraObject.transform.position), 0.5f);
            Assert.Greater(camera.GoalFocus.x, 0f);

            camera.BeginReplay(new Vector3(45f, 0f, 0f), 0.3f);
            Assert.IsTrue(camera.IsReplaying);
            Assert.AreEqual(30f, view.fieldOfView, 0.01f);

            for (int i = 0; i < 40; i++)
            {
                InvokePrivate(camera, "LateUpdate");
            }

            Assert.IsFalse(camera.IsReplaying);
            Assert.AreEqual(40f, view.fieldOfView, 0.01f);
            camera.Unbind();

            Object.DestroyImmediate(cameraObject);
        }

        [Test]
        public void OneVsOneCameraBalancesBallAndControlledPlayer()
        {
            engine.DestroyMatch();
            Ball ball = ballObject.GetComponent<Ball>();
            engine.Initialize(MatchConfig.OneVsOne(TeamCatalog.Get(0), TeamCatalog.Get(1), 0, OneVsOneDifficulty.Medium), ball);

            GameObject cameraObject = new GameObject("OneVsOneCamera", typeof(Camera));
            MatchCamera camera = cameraObject.AddComponent<MatchCamera>();
            camera.Bind(engine);
            Assert.AreEqual(34f, camera.CurrentFieldOfView, 0.01f, "1v1 should start with a closer mobile lens");

            PlayerAgent controlled = engine.ControlledPlayer;
            controlled.Teleport(new Vector3(-40f, 0f, -20f));
            ball.ResetTo(new Vector3(-10f, GameConstants.BallRadius, 20f));
            for (int step = 0; step < 90; step++)
            {
                InvokePrivate(camera, "LateUpdate");
            }

            Assert.Greater(camera.FollowFocus.x, -26f);
            Assert.Less(camera.FollowFocus.x, -16f, "the camera should blend the ball with the controlled player");
            Assert.Greater(camera.FollowFocus.z, 2f);
            Assert.Less(camera.FollowFocus.z, 10f);
            Assert.Greater(camera.CurrentFieldOfView, 34.5f, "a distant player should widen the lens");
            Assert.Greater(cameraObject.transform.position.z, -40f, "1v1 should use a closer touchline position");

            controlled.Teleport(ball.Position + Vector3.right);
            for (int step = 0; step < 90; step++)
            {
                InvokePrivate(camera, "LateUpdate");
            }

            Assert.Less(camera.CurrentFieldOfView, 34.5f, "nearby ball and player should restore the close lens");
            camera.Unbind();
            Object.DestroyImmediate(cameraObject);
        }

        [Test]
        public void GraphicsQualityAppliesFrameRateAndQualityLevel()
        {
            MatchSettings low = new MatchSettings { qualityTier = QualityTier.Low };
            GraphicsQuality.Apply(low);
            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.AreEqual(0, QualitySettings.GetQualityLevel());

            MatchSettings medium = new MatchSettings { qualityTier = QualityTier.Medium };
            GraphicsQuality.Apply(medium);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(1, QualitySettings.GetQualityLevel());

            MatchSettings high = new MatchSettings { qualityTier = QualityTier.High };
            GraphicsQuality.Apply(high);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(2, QualitySettings.GetQualityLevel());
            Assert.AreEqual(4, QualitySettings.antiAliasing);
            Assert.AreEqual(0.45f, GraphicsQuality.CrowdDensity(QualityTier.Low), 0.01f);
            Assert.AreEqual(0.72f, GraphicsQuality.CrowdDensity(QualityTier.Medium), 0.01f);
            Assert.AreEqual(1f, GraphicsQuality.CrowdDensity(QualityTier.High), 0.01f);
            Assert.IsFalse(GraphicsQuality.PlayerShadows(QualityTier.Low));
            Assert.IsTrue(GraphicsQuality.PlayerShadows(QualityTier.Medium));
            Assert.AreEqual(650f, GraphicsQuality.CameraFarClip(QualityTier.Low), 0.01f);
            Assert.AreEqual(1100f, GraphicsQuality.CameraFarClip(QualityTier.Medium), 0.01f);
            Assert.AreEqual(2000f, GraphicsQuality.CameraFarClip(QualityTier.High), 0.01f);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            System.Reflection.MethodInfo method = target.GetType().GetMethod(methodName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(method, methodName);
            method.Invoke(target, null);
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

        private static int CountChildren(Transform parent, string name)
        {
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                {
                    count++;
                }

                count += CountChildren(child, name);
            }

            return count;
        }
    }
}
