using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class AudioClip : Object
    {
        public int samples { get; private set; }
        public int channels { get; private set; }
        public int frequency { get; private set; }
        public float[] data { get; private set; } = new float[0];

        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream)
        {
            return new AudioClip
            {
                name = name,
                samples = Math.Max(0, lengthSamples),
                channels = Math.Max(1, channels),
                frequency = Math.Max(1, frequency),
                data = new float[Math.Max(0, lengthSamples) * Math.Max(1, channels)]
            };
        }

        public bool SetData(float[] source, int offsetSamples)
        {
            if (source == null || offsetSamples < 0 || offsetSamples + source.Length > data.Length)
            {
                return false;
            }

            Array.Copy(source, 0, data, offsetSamples, source.Length);
            return true;
        }

        public bool GetData(float[] target, int offsetSamples)
        {
            if (target == null || offsetSamples < 0 || offsetSamples + target.Length > data.Length)
            {
                return false;
            }

            Array.Copy(data, offsetSamples, target, 0, target.Length);
            return true;
        }
    }

    public class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; } = true;
        public float volume { get; set; } = 1f;
        public float pitch { get; set; } = 1f;
        public bool isPlaying { get; private set; }
        public int PlayCount { get; private set; }
        public int OneShotCount { get; private set; }
        public Audio.AudioMixerGroup outputAudioMixerGroup { get; set; }

        public void Play()
        {
            if (clip != null)
            {
                isPlaying = true;
                PlayCount++;
            }
        }

        public void Stop()
        {
            isPlaying = false;
        }

        public void PlayOneShot(AudioClip oneShotClip, float volumeScale = 1f)
        {
            if (oneShotClip != null)
            {
                OneShotCount++;
            }
        }
    }

    public static class AudioSettings
    {
        public static int outputSampleRate => 48000;
    }
}

namespace UnityEngine.Audio
{
    public class AudioMixerGroup : Object
    {
        public AudioMixer audioMixer { get; set; }
    }

    public class AudioMixer : Object
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public bool SetFloat(string name, float value)
        {
            values[name] = value;
            return true;
        }

        public bool GetFloat(string name, out float value)
        {
            return values.TryGetValue(name, out value);
        }

        public AudioMixerGroup FindMatchingGroup(string name)
        {
            return new AudioMixerGroup { audioMixer = this, name = name };
        }
    }
}
