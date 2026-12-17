using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace UF.Tests
{
    public class FrontEndConstructionTests
    {
        private GameObject frontEndObject;
        private FrontEndHud frontEnd;

        [SetUp]
        public void SetUp()
        {
            frontEndObject = new GameObject("FrontEndHud");
            frontEnd = frontEndObject.AddComponent<FrontEndHud>();
            if (frontEnd.MainMenuObject == null)
            {
                typeof(FrontEndHud).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(frontEnd, null);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (frontEndObject != null)
            {
                Object.DestroyImmediate(frontEndObject);
            }
        }

        [Test]
        public void BuildsEveryFrontEndScreen()
        {
            Assert.IsNotNull(frontEndObject.GetComponent<Canvas>());
            Assert.IsNotNull(frontEndObject.GetComponent<CanvasScaler>());
            Assert.IsNotNull(frontEndObject.GetComponent<GraphicRaycaster>());

            Assert.IsNotNull(frontEnd.MainMenuObject);
            Assert.IsNotNull(frontEnd.PlayMenuObject);
            Assert.IsNotNull(frontEnd.CareerHubObject);
            Assert.IsNotNull(frontEnd.TournamentHubObject);
            Assert.IsNotNull(frontEnd.ResultObject);
            Assert.IsNotNull(frontEnd.ControlsObject);
            Assert.IsNotNull(frontEnd.SettingsObject);
            Assert.IsNotNull(frontEnd.SquadObject);
            Assert.IsNotNull(frontEnd.TeamSelectObject);
            Assert.IsNotNull(frontEnd.LobbyObject);
        }

        [Test]
        public void OnlineLobbyShowsRoomPlayersAndReadyControls()
        {
            frontEnd.ShowLobby("127.0.0.1:7777", "SERVER OFFLINE");
            Assert.IsTrue(frontEnd.LobbyObject.activeSelf);
            Assert.IsTrue(frontEnd.LobbyCreateButton.interactable);
            Assert.IsTrue(frontEnd.LobbyJoinButton.interactable);
            Assert.IsFalse(frontEnd.LobbyStartButton.interactable);

            RoomState state = new RoomState
            {
                Room = new RoomInfo
                {
                    RoomId = "ROOM01",
                    HostName = "HOST",
                    HostClientId = 1,
                    PlayerCount = 2,
                    MaxPlayers = 2
                },
                Players = new[]
                {
                    new RoomPlayer { ClientId = 1, PlayerName = "HOST", TeamIndex = 0, Ready = true },
                    new RoomPlayer { ClientId = 2, PlayerName = "GUEST", TeamIndex = 1, Ready = true }
                }
            };

            frontEnd.SetLobbyRoom(state, true, true);
            Assert.IsFalse(frontEnd.LobbyCreateButton.interactable);
            Assert.IsFalse(frontEnd.LobbyJoinButton.interactable);
            Assert.IsTrue(frontEnd.LobbyReadyButton.interactable);
            Assert.IsTrue(frontEnd.LobbyStartButton.interactable);
            Assert.IsTrue(frontEnd.LobbyLeaveButton.interactable);
        }

        [Test]
        public void MainMenuContainsPlaySquadSettingsControlsAndQuit()
        {
            frontEnd.ShowMainMenu("career", "tournament");
            Assert.IsTrue(frontEnd.MainMenuObject.activeSelf);

            string[] labels = frontEnd.MenuLabels;
            CollectionAssert.Contains(labels, "PLAY");
            CollectionAssert.Contains(labels, "SQUAD");
            CollectionAssert.Contains(labels, "SETTINGS");
            CollectionAssert.Contains(labels, "CONTROLS");
            CollectionAssert.Contains(labels, "QUIT");

            for (int i = 0; i < labels.Length; i++)
            {
                Assert.IsNotNull(frontEnd.GetMenuItem(i));
                Assert.IsNotNull(frontEnd.GetMenuItem(i).font);
                Assert.IsFalse(string.IsNullOrEmpty(frontEnd.GetMenuItem(i).text));
                Assert.IsNotNull(frontEnd.GetMenuItem(i).GetComponent<Button>(), labels[i] + " must be touchable");
            }
        }

        [Test]
        public void PlayMenuListsAllModes()
        {
            frontEnd.ShowPlayMenu();
            Assert.IsTrue(frontEnd.PlayMenuObject.activeSelf);

            string[] labels = frontEnd.PlayLabels;
            CollectionAssert.Contains(labels, "QUICK MATCH");
            CollectionAssert.Contains(labels, "1 VS AI");
            CollectionAssert.Contains(labels, "CAREER");
            CollectionAssert.Contains(labels, "TOURNAMENT");
            CollectionAssert.Contains(labels, "ONLINE");
            Assert.AreEqual(6, labels.Length);
            for (int i = 0; i < labels.Length; i++)
            {
                Assert.IsNotNull(frontEnd.GetPlayItem(i).GetComponent<Button>(), labels[i] + " must be touchable");
            }
        }

        [Test]
        public void TouchingPlayAndOneVsAiRaisesItsOwnEvent()
        {
            int playSelected = 0;
            int oneVsAiSelected = 0;
            frontEnd.PlaySelected += delegate { playSelected++; };
            frontEnd.OneVsOneSelected += delegate { oneVsAiSelected++; };

            frontEnd.ShowMainMenu("career", "tournament");
            frontEnd.GetMenuItem(0).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, playSelected);

            frontEnd.ShowPlayMenu();
            frontEnd.GetPlayItem(1).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, oneVsAiSelected);
        }

        [Test]
        public void OneVsAiMenuItemRaisesItsOwnEvent()
        {
            int selected = 0;
            frontEnd.OneVsOneSelected += delegate { selected++; };
            frontEnd.ShowPlayMenu();
            typeof(FrontEndHud).GetField("playIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(frontEnd, 1);
            typeof(FrontEndHud).GetMethod("ConfirmPlaySelection", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(frontEnd, null);

            Assert.AreEqual(1, selected);
        }

        [Test]
        public void SettingsButtonsChangeMatchSettings()
        {
            MatchSettings settings = new MatchSettings();
            frontEnd.ShowSettings(settings);

            Assert.IsTrue(frontEnd.SettingsObject.activeSelf);
            Assert.AreEqual(11, frontEnd.SettingRowCount);
            Assert.AreEqual("6 MIN", frontEnd.GetSettingValue(1).text);
            Assert.AreEqual("MASTER VOLUME", frontEnd.GetSettingLabel(8).text);
            Assert.AreEqual("MUSIC VOLUME", frontEnd.GetSettingLabel(9).text);
            Assert.AreEqual("SFX VOLUME", frontEnd.GetSettingLabel(10).text);
            Assert.AreEqual("80%", frontEnd.GetSettingValue(8).text);

            frontEnd.GetSettingButton(1, false).onClick.Invoke();
            Assert.AreEqual(8f, settings.realMinutes, 0.01f);
            Assert.AreEqual("8 MIN", frontEnd.GetSettingValue(1).text);

            frontEnd.GetSettingButton(3, true).onClick.Invoke();
            Assert.IsFalse(settings.nightMatch);
            Assert.AreEqual("OFF", frontEnd.GetSettingValue(3).text);

            Assert.AreEqual("GRAPHICS", frontEnd.GetSettingLabel(7).text);
            Assert.AreEqual("HIGH", frontEnd.GetSettingValue(7).text);
            frontEnd.GetSettingButton(7, true).onClick.Invoke();
            Assert.AreEqual(QualityTier.Medium, settings.qualityTier);
            Assert.AreEqual("MEDIUM", frontEnd.GetSettingValue(7).text);

            frontEnd.GetSettingButton(8, true).onClick.Invoke();
            Assert.AreEqual(0.7f, settings.masterVolume, 0.01f);
            Assert.AreEqual("70%", frontEnd.GetSettingValue(8).text);

            frontEnd.GetSettingButton(9, false).onClick.Invoke();
            Assert.AreEqual(0.7f, settings.musicVolume, 0.01f);

            frontEnd.GetSettingButton(10, false).onClick.Invoke();
            Assert.AreEqual(1f, settings.sfxVolume, 0.01f);
            Assert.AreEqual("100%", frontEnd.GetSettingValue(10).text);
        }

        [Test]
        public void SquadManagementListsEighteenPlayersAndCyclesFormation()
        {
            TeamDefinition team = TeamCatalog.Get(0);
            FormationId before = team.formation;

            frontEnd.ShowSquad(team);
            Assert.IsTrue(frontEnd.SquadObject.activeSelf);
            Assert.AreEqual(team.teamName, frontEnd.SquadTeamName.text);

            for (int row = 0; row < 18; row++)
            {
                Assert.IsNotNull(frontEnd.GetSquadRow(row));
                Assert.IsFalse(string.IsNullOrEmpty(frontEnd.GetSquadRow(row).text));
            }

            frontEnd.CycleFormation(1);
            Assert.AreNotEqual(before, team.formation);
            Assert.IsTrue(frontEnd.SquadFormation.text.Contains("4-4-2"));
        }

        [Test]
        public void TeamSelectionShowsClubsAndDifficulty()
        {
            frontEnd.ShowTeamSelect(true);
            Assert.IsTrue(frontEnd.TeamSelectObject.activeSelf);

            frontEnd.UpdateTeamSelect(TeamCatalog.Get(0), TeamCatalog.Get(1), Difficulty.Legend);
            Assert.AreEqual(TeamCatalog.Get(0).teamName, frontEnd.TeamSelectUserValue.text);
            Assert.AreEqual(TeamCatalog.Get(1).teamName, frontEnd.TeamSelectOpponentValue.text);
            Assert.AreEqual("Legend", frontEnd.TeamSelectDifficulty.text);
            Assert.AreEqual("SELECT YOUR TEAM", frontEnd.TeamSelectSubtitle.text);
        }

        [Test]
        public void OneVsOneTeamSelectionUsesThreeDifficulties()
        {
            frontEnd.ShowTeamSelect(true, true);
            frontEnd.UpdateTeamSelect(TeamCatalog.Get(0), TeamCatalog.Get(1), Difficulty.Legend, OneVsOneDifficulty.Hard);

            Assert.AreEqual("1 VS AI - TEAM SELECT", frontEnd.TeamSelectSubtitle.text);
            Assert.AreEqual("Hard", frontEnd.TeamSelectDifficulty.text);
            frontEnd.UpdateTeamSelect(TeamCatalog.Get(0), TeamCatalog.Get(1), Difficulty.Legend, OneVsOneDifficulty.Easy);
            Assert.AreEqual("Easy", frontEnd.TeamSelectDifficulty.text);
        }

        [Test]
        public void CareerAndTournamentHubsActivate()
        {
            frontEnd.ShowCareerHub(CareerSave.CreateNew("rma", 1, 2));
            Assert.IsTrue(frontEnd.CareerHubObject.activeSelf);

            frontEnd.ShowTournamentHub(TournamentState.CreateNew("rma", 42, 2));
            Assert.IsTrue(frontEnd.TournamentHubObject.activeSelf);
        }
    }
}
