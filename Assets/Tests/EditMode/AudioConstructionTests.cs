using NUnit.Framework;
using UF.Audio;
using UF.Data;
using UF.Match;
using UF.Presentation;
using UF.Simulation;
using UnityEngine;

namespace UF.Tests
{
    public class AudioConstructionTests
    {
        [Test]
        public void ProceduralFactoryCreatesAudibleClips()
        {
            AssertAudible(ProceduralAudioFactory.CreateCrowdAmbience(22050, 0.25f), "crowd ambience");
            AssertAudible(ProceduralAudioFactory.CreateCheer(22050, 0.25f), "goal cheer");
            AssertAudible(ProceduralAudioFactory.CreateStartWhistle(22050), "start whistle");
            AssertAudible(ProceduralAudioFactory.CreateFullTimeWhistle(22050), "full-time whistle");
            AssertAudible(ProceduralAudioFactory.CreateShot(22050), "shot");
            AssertAudible(ProceduralAudioFactory.CreatePass(22050), "pass");
            AssertAudible(ProceduralAudioFactory.CreatePost(22050), "goal post");
            AssertAudible(ProceduralAudioFactory.CreateNet(22050), "goal net");
            AssertAudible(ProceduralAudioFactory.CreateMenuMusic(22050, 0.25f), "menu music");
        }

        [Test]
        public void AudioDirectorSeparatesMusicSfxAndMasterVolumes()
        {
            GameObject audioObject = new GameObject("AudioDirector");
            AudioDirector director = audioObject.AddComponent<AudioDirector>();
            director.Initialize();

            MatchSettings settings = new MatchSettings
            {
                masterVolume = 0.5f,
                musicVolume = 0.25f,
                sfxVolume = 0.75f
            };
            director.ApplySettings(settings);

            Assert.AreEqual(0.5f, director.MasterVolume, 0.01f);
            Assert.AreEqual(0.25f, director.MusicVolume, 0.01f);
            Assert.AreEqual(0.75f, director.SfxVolume, 0.01f);

            director.PlayMenuMusic();
            Assert.IsTrue(director.IsMusicPlaying);
            Assert.AreEqual(1, director.MenuMusicCount);

            director.PlayMatchStart();
            Assert.IsFalse(director.IsMusicPlaying);
            Assert.IsTrue(director.IsCrowdPlaying);
            Assert.AreEqual(1, director.MatchStartCount);

            director.PlayGoalCheer();
            Assert.AreEqual(1, director.GoalCheerCount);
            director.PlayShot();
            director.PlayPass();
            Assert.AreEqual(2, director.KickCount);
            director.PlayPost();
            director.PlayNet();
            Assert.AreEqual(1, director.PostCount);
            Assert.AreEqual(1, director.NetCount);

            Object.DestroyImmediate(audioObject);
        }

        [Test]
        public void MatchFinishPlaysOneFullTimeWhistle()
        {
            GameObject ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            Ball ball = ballObject.AddComponent<Ball>();
            ball.Configure();

            GameObject engineObject = new GameObject("MatchEngine");
            MatchEngine engine = engineObject.AddComponent<MatchEngine>();
            engine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = -1,
                Settings = new MatchSettings()
            }, ball);

            GameObject audioObject = new GameObject("AudioDirector");
            AudioDirector director = audioObject.AddComponent<AudioDirector>();
            director.Initialize();
            director.BindMatch(engine);
            engine.StartMatch();
            director.PlayMatchStart();
            int whistlesBefore = director.WhistleCount;

            engine.FinishMatch();

            Assert.AreEqual(1, director.FullTimeCount);
            Assert.AreEqual(whistlesBefore + 1, director.WhistleCount);

            director.Unbind();
            engine.DestroyMatch();
            Object.DestroyImmediate(audioObject);
            Object.DestroyImmediate(engineObject);
            Object.DestroyImmediate(ballObject);
        }

        [Test]
        public void StadiumGoalPostsAndNetsCarryAudioTags()
        {
            GameObject stadium = StadiumBuilder.Build(TeamCatalog.Get(0), TeamCatalog.Get(1));
            try
            {
                Transform post = FindChild(stadium.transform, "GoalPost");
                Transform net = FindChild(stadium.transform, "NetBack");
                Assert.IsNotNull(post);
                Assert.IsNotNull(net);

                StadiumAudioTag postTag = post.GetComponent<StadiumAudioTag>();
                StadiumAudioTag netTag = net.GetComponent<StadiumAudioTag>();
                Assert.IsNotNull(postTag);
                Assert.IsNotNull(netTag);
                Assert.AreEqual(StadiumAudioKind.GoalPost, postTag.Kind);
                Assert.AreEqual(StadiumAudioKind.Net, netTag.Kind);
            }
            finally
            {
                Object.DestroyImmediate(stadium);
            }
        }

        private static void AssertAudible(float[] samples, string name)
        {
            Assert.IsNotNull(samples, name);
            Assert.Greater(samples.Length, 0, name);

            bool audible = false;
            for (int i = 0; i < samples.Length; i++)
            {
                Assert.LessOrEqual(Mathf.Abs(samples[i]), 1.001f, name);
                if (Mathf.Abs(samples[i]) > 0.01f)
                {
                    audible = true;
                }
            }

            Assert.IsTrue(audible, name + " should contain audible samples");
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
    }
}
