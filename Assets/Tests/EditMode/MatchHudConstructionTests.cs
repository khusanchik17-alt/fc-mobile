using System.Reflection;
using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Tests
{
    public class MatchHudConstructionTests
    {
        private GameObject engineObject;
        private GameObject ballObject;
        private GameObject inputObject;
        private GameObject hudObject;
        private MatchEngine engine;
        private MatchHud hud;
        private MatchInput input;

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
                Settings = new MatchSettings(),
                Mode = MatchMode.FullMatch
            }, ball);
            engine.StartMatch();

            inputObject = new GameObject("MatchInput");
            input = inputObject.AddComponent<MatchInput>();
            input.Bind(engine);

            hudObject = new GameObject("MatchHud");
            hud = hudObject.AddComponent<MatchHud>();
            if (hudObject.GetComponent<Canvas>() == null)
            {
                InvokePrivate(hud, "Awake");
            }

            hud.Bind(engine, input);
            InvokePrivate(hud, "Update");
        }

        [TearDown]
        public void TearDown()
        {
            if (engine != null)
            {
                engine.DestroyMatch();
            }

            if (hudObject != null) Object.DestroyImmediate(hudObject);
            if (inputObject != null) Object.DestroyImmediate(inputObject);
            if (engineObject != null) Object.DestroyImmediate(engineObject);
            if (ballObject != null) Object.DestroyImmediate(ballObject);
        }

        [Test]
        public void BuildsScoreboardClockAndMatchIndicators()
        {
            Assert.IsNotNull(hudObject.GetComponent<Canvas>());
            Assert.IsNotNull(hudObject.GetComponent<CanvasScaler>());
            Assert.IsNotNull(hudObject.GetComponent<GraphicRaycaster>());

            Assert.IsNotNull(hud.ScoreboardRoot);
            Assert.AreEqual(TeamCatalog.Get(0).shortName, hud.HomeText.text);
            Assert.AreEqual(TeamCatalog.Get(1).shortName, hud.AwayText.text);
            Assert.AreEqual("0 - 0", hud.ScoreText.text);
            Assert.AreEqual(engine.Clock.DisplayTime, hud.ClockText.text);
            Assert.IsNotNull(hud.PhaseText);

            Assert.IsNotNull(hud.PlayerStatusRoot);
            Assert.IsNotNull(hud.StaminaFill);
            Assert.IsNotNull(hud.StaminaText);
            Assert.IsNotNull(hud.MatchIndicatorRoot);
            Assert.IsNotNull(hud.PossessionText);
            Assert.IsNotNull(hud.PossessionFill);
            Assert.IsNotNull(hud.AttackText);
        }

        [Test]
        public void BuildsTouchControlsAndRoutesCommands()
        {
            Assert.IsNotNull(hud.TouchControlsRoot);
            Assert.IsNotNull(hud.Joystick);
            Assert.IsTrue(hud.IsInputBound);
            Assert.IsTrue(input.HasJoystick);
            Assert.AreEqual(8, hud.ControlButtonIds.Count);

            string[] expected = { "PASS", "SHOT", "THROUGH", "SPRINT", "TACKLE", "SWITCH", "SKILL", "SUB" };
            int commandsBefore = input.CommandCount;

            for (int i = 0; i < expected.Length; i++)
            {
                Button button = hud.GetControlButton(expected[i]);
                Assert.IsNotNull(button, expected[i]);
                Assert.IsNotNull(button.GetComponent<Image>(), expected[i]);
                Assert.IsNotNull(button.GetComponentInChildren<Text>(), expected[i]);
                Assert.IsNotNull(button.onClick);
                button.onClick.Invoke();
            }

            Assert.AreEqual(commandsBefore + expected.Length, input.CommandCount);
        }

        [Test]
        public void ReflectsStaminaPossessionAndAttackIndicator()
        {
            PlayerAgent controlled = engine.ControlledPlayer;
            Assert.IsNotNull(controlled);
            typeof(PlayerAgent).GetProperty("Stamina").SetValue(controlled, 0.4f);

            InvokePrivate(hud, "Update");
            Assert.AreEqual(0.4f, hud.DisplayedStamina, 0.01f);
            Assert.IsTrue(hud.StaminaText.text.Contains("40"));

            engine.GetTeam(0).PossessionSeconds = 30f;
            engine.GetTeam(1).PossessionSeconds = 10f;
            InvokePrivate(hud, "Update");
            Assert.AreEqual(0.75f, hud.DisplayedPossessionHome, 0.01f);
            Assert.IsTrue(hud.PossessionText.text.Contains("75%"));

            engine.Ball.transform.position = new Vector3(40f, GameConstants.BallRadius, 0f);
            InvokePrivate(hud, "Update");
            Assert.AreEqual("ATTACKING", hud.AttackText.text);

            engine.Ball.transform.position = new Vector3(-40f, GameConstants.BallRadius, 0f);
            InvokePrivate(hud, "Update");
            Assert.AreEqual("DEFENDING", hud.AttackText.text);
        }

        [Test]
        public void FullTimePanelReportsResultAndTeamStatistics()
        {
            TeamState home = engine.GetTeam(0);
            TeamState away = engine.GetTeam(1);
            engine.Score[0] = 2;
            engine.Score[1] = 1;
            home.Shots = 7;
            away.Shots = 3;
            home.ShotsOnTarget = 4;
            away.ShotsOnTarget = 2;
            home.Passes = 24;
            away.Passes = 16;
            home.PossessionSeconds = 30f;
            away.PossessionSeconds = 10f;

            InvokePrivate(hud, "OnMatchFinished");

            Assert.IsNotNull(hud.FullTimeTitle);
            Assert.IsNotNull(hud.FullTimeStats);
            Assert.AreEqual("VICTORY", hud.FullTimeTitle.text);
            Assert.IsTrue(hud.FullTimeScore.text.Contains("2 - 1"));
            Assert.IsTrue(hud.FullTimeStats.text.Contains("SHOTS   7 - 3"));
            Assert.IsTrue(hud.FullTimeStats.text.Contains("ON TARGET   4 - 2"));
            Assert.IsTrue(hud.FullTimeStats.text.Contains("POSSESSION   75% - 25%"));
            Assert.IsTrue(hud.FullTimeStats.text.Contains("PASSES   24 - 16"));
            Assert.IsFalse(hud.FullTimeStats.text.Contains("AI DIFFICULTY"), "11v11 has no 1v1 AI difficulty label");

            engine.Score[0] = 1;
            engine.Score[1] = 2;
            InvokePrivate(hud, "OnMatchFinished");
            Assert.AreEqual("DEFEAT", hud.FullTimeTitle.text);

            engine.Score[1] = 1;
            InvokePrivate(hud, "OnMatchFinished");
            Assert.AreEqual("DRAW", hud.FullTimeTitle.text);

            engine.Config.UserTeamIndex = -1;
            InvokePrivate(hud, "OnMatchFinished");
            Assert.AreEqual("FULL TIME", hud.FullTimeTitle.text, "spectators should see a neutral result title");
        }

        [Test]
        public void OneVsOneFullTimePanelIncludesAiDifficulty()
        {
            engine.DestroyMatch();
            Ball ball = ballObject.GetComponent<Ball>();
            engine.Initialize(MatchConfig.OneVsOne(
                TeamCatalog.Get(0), TeamCatalog.Get(1), 0, OneVsOneDifficulty.Hard), ball);
            input.Bind(engine);
            hud.Bind(engine, input);

            InvokePrivate(hud, "OnMatchFinished");

            Assert.AreEqual("DRAW", hud.FullTimeTitle.text);
            Assert.IsTrue(hud.FullTimeStats.text.Contains("AI DIFFICULTY   HARD"));
            Assert.IsTrue(hud.RematchButton != null);
        }

        [Test]
        public void AppliesNotchSafeAreaAndRestoresFullScreen()
        {
            RectTransform root = hud.MatchRoot;
            Assert.IsNotNull(root);
            hud.ApplySafeArea(new Rect(96f, 54f, 1728f, 972f), 1920, 1080);

            Assert.AreEqual(0.05f, root.anchorMin.x, 0.001f);
            Assert.AreEqual(0.05f, root.anchorMin.y, 0.001f);
            Assert.AreEqual(0.95f, root.anchorMax.x, 0.001f);
            Assert.AreEqual(0.95f, root.anchorMax.y, 0.001f);
            Assert.AreEqual(0f, root.offsetMin.x, 0.001f);
            Assert.AreEqual(0f, root.offsetMax.y, 0.001f);

            hud.ApplySafeArea(new Rect(0f, 0f, 1920f, 1080f), 1920, 1080);
            Assert.AreEqual(0f, root.anchorMin.x, 0.001f);
            Assert.AreEqual(0f, root.anchorMin.y, 0.001f);
            Assert.AreEqual(1f, root.anchorMax.x, 0.001f);
            Assert.AreEqual(1f, root.anchorMax.y, 0.001f);

            hud.ApplySafeArea(new Rect(0f, 0f, 0f, 0f), 0, 0);
            Assert.AreEqual(1f, root.anchorMax.x, 0.001f, "invalid screen data must restore full-screen anchors");
            Assert.AreEqual(1f, root.anchorMax.y, 0.001f);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, methodName);
            method.Invoke(target, null);
        }
    }
}
