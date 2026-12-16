using UF.Core;
using UF.Match;
using UF.Simulation;
using UnityEngine;
using UnityEngine.Audio;

namespace UF.Audio
{
    /// <summary>
    /// Runtime audio director. Every clip is generated procedurally, then routed through separate
    /// music, SFX and crowd sources so volume can be controlled per bus without mixer assets.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioSource crowdSource;
        private AudioSource cheerSource;

        private AudioClip crowdClip;
        private AudioClip cheerClip;
        private AudioClip startWhistleClip;
        private AudioClip fullTimeWhistleClip;
        private AudioClip kickClip;
        private AudioClip passClip;
        private AudioClip postClip;
        private AudioClip netClip;
        private AudioClip menuClip;

        private MatchEngine engine;
        private Ball ball;
        private float masterVolume = 0.8f;
        private float musicVolume = 0.6f;
        private float sfxVolume = 0.9f;

        public bool IsInitialized { get; private set; }
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;
        public bool IsCrowdPlaying => crowdSource != null && crowdSource.isPlaying;
        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public int GoalCheerCount { get; private set; }
        public int WhistleCount { get; private set; }
        public int KickCount { get; private set; }
        public int PostCount { get; private set; }
        public int NetCount { get; private set; }
        public int MenuMusicCount { get; private set; }
        public int MatchStartCount { get; private set; }
        public int FullTimeCount { get; private set; }

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            musicSource = CreateSource("MusicSource");
            sfxSource = CreateSource("SfxSource");
            crowdSource = CreateSource("CrowdSource");
            cheerSource = CreateSource("CheerSource");

            crowdClip = CreateClip("CrowdAmbience", ProceduralAudioFactory.CreateCrowdAmbience());
            cheerClip = CreateClip("CrowdCheer", ProceduralAudioFactory.CreateCheer());
            startWhistleClip = CreateClip("StartWhistle", ProceduralAudioFactory.CreateStartWhistle());
            fullTimeWhistleClip = CreateClip("FullTimeWhistle", ProceduralAudioFactory.CreateFullTimeWhistle());
            kickClip = CreateClip("BallKick", ProceduralAudioFactory.CreateShot());
            passClip = CreateClip("BallPass", ProceduralAudioFactory.CreatePass());
            postClip = CreateClip("GoalPost", ProceduralAudioFactory.CreatePost());
            netClip = CreateClip("GoalNet", ProceduralAudioFactory.CreateNet());
            menuClip = CreateClip("MenuMusic", ProceduralAudioFactory.CreateMenuMusic());

            IsInitialized = true;
            ApplyVolumes();
        }

        private AudioSource CreateSource(string sourceName)
        {
            GameObject sourceObject = new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);
            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static AudioClip CreateClip(string clipName, float[] samples)
        {
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, ProceduralAudioFactory.DefaultSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void BindMatch(MatchEngine match)
        {
            Unbind();
            engine = match;
            if (engine == null)
            {
                return;
            }

            engine.GoalScored += OnGoalScored;
            engine.MatchFinished += OnMatchFinished;
            engine.NoticeRaised += OnNoticeRaised;
            ball = engine.Ball;
            if (ball != null)
            {
                ball.Launched += OnBallLaunched;
                ball.Deflected += OnBallDeflected;
            }
        }

        public void Unbind()
        {
            if (engine != null)
            {
                engine.GoalScored -= OnGoalScored;
                engine.MatchFinished -= OnMatchFinished;
                engine.NoticeRaised -= OnNoticeRaised;
            }

            if (ball != null)
            {
                ball.Launched -= OnBallLaunched;
                ball.Deflected -= OnBallDeflected;
            }

            engine = null;
            ball = null;
        }

        public void PlayMenuMusic()
        {
            EnsureInitialized();
            StopMatchAudio();
            if (musicSource == null || menuClip == null)
            {
                return;
            }

            musicSource.Stop();
            musicSource.clip = menuClip;
            musicSource.loop = true;
            musicSource.Play();
            MenuMusicCount++;
        }

        public void StopMenuMusic()
        {
            if (musicSource != null)
            {
                musicSource.Stop();
            }
        }

        public void PlayMatchStart()
        {
            EnsureInitialized();
            StopMenuMusic();
            if (crowdSource != null && crowdClip != null)
            {
                crowdSource.Stop();
                crowdSource.clip = crowdClip;
                crowdSource.loop = true;
                crowdSource.Play();
            }

            PlaySfx(startWhistleClip, 0.9f);
            WhistleCount++;
            MatchStartCount++;
        }

        public void StopMatchAudio()
        {
            if (crowdSource != null)
            {
                crowdSource.Stop();
            }
        }

        public void PlayGoalCheer()
        {
            EnsureInitialized();
            if (cheerSource != null && cheerClip != null)
            {
                cheerSource.Stop();
                cheerSource.PlayOneShot(cheerClip, 1f);
                GoalCheerCount++;
            }
        }

        public void PlayFullTimeWhistle()
        {
            EnsureInitialized();
            PlaySfx(fullTimeWhistleClip, 0.95f);
            WhistleCount++;
            FullTimeCount++;
        }

        public void PlayShot()
        {
            EnsureInitialized();
            PlaySfx(kickClip, 1f);
            KickCount++;
        }

        public void PlayPass()
        {
            EnsureInitialized();
            PlaySfx(passClip, 0.8f);
            KickCount++;
        }

        public void PlayPost()
        {
            EnsureInitialized();
            PlaySfx(postClip, 0.9f);
            PostCount++;
        }

        public void PlayNet()
        {
            EnsureInitialized();
            PlaySfx(netClip, 0.85f);
            NetCount++;
        }

        public void ApplySettings(MatchSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            SetMasterVolume(settings.masterVolume);
            SetMusicVolume(settings.musicVolume);
            SetSfxVolume(settings.sfxVolume);
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = ClampVolume(volume);
            ApplyVolumes();
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = ClampVolume(volume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = ClampVolume(volume);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (musicSource != null)
            {
                musicSource.volume = masterVolume * musicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = masterVolume * sfxVolume;
            }

            if (crowdSource != null)
            {
                crowdSource.volume = masterVolume * sfxVolume * 0.35f;
            }

            if (cheerSource != null)
            {
                cheerSource.volume = masterVolume * sfxVolume * 0.9f;
            }
        }

        private void PlaySfx(AudioClip clip, float volumeScale)
        {
            EnsureInitialized();
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volumeScale);
            }
        }

        private void OnGoalScored(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            PlayGoalCheer();
        }

        private void OnMatchFinished()
        {
            StopMatchAudio();
            PlayFullTimeWhistle();
        }

        private void OnNoticeRaised(string notice)
        {
            if (string.IsNullOrEmpty(notice))
            {
                return;
            }

            if (notice.Contains("Penalty scored!"))
            {
                PlayGoalCheer();
                return;
            }

            if (notice.Contains("Half Time") || notice.Contains("Offside") ||
                notice.Contains("Foul") || notice.Contains("Free kick") || notice.Contains("Penalty"))
            {
                PlaySfx(startWhistleClip, 0.7f);
                WhistleCount++;
            }
        }

        private void OnBallLaunched(Vector3 velocity)
        {
            float speed = velocity.magnitude;
            if (speed > 15f)
            {
                PlayShot();
            }
            else if (speed > 4.5f)
            {
                PlayPass();
            }
        }

        private void OnBallDeflected(Collision collision)
        {
            StadiumAudioTag tag = collision != null && collision.collider != null
                ? collision.collider.GetComponentInParent<StadiumAudioTag>()
                : null;
            if (tag == null)
            {
                return;
            }

            if (tag.Kind == StadiumAudioKind.GoalPost)
            {
                PlayPost();
            }
            else if (tag.Kind == StadiumAudioKind.Net)
            {
                PlayNet();
            }
        }

        private void EnsureInitialized()
        {
            if (!IsInitialized)
            {
                Initialize();
            }
        }

        private static float ClampVolume(float volume)
        {
            return Mathf.Clamp01(volume);
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
