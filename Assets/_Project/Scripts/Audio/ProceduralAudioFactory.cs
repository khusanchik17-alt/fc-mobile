using System;

namespace UF.Audio
{
    /// <summary>
    /// Generates every sound at runtime so the project ships without audio assets. All buffers are
    /// deterministic for a given sample rate, which keeps headless audio tests reproducible.
    /// </summary>
    public static class ProceduralAudioFactory
    {
        public const int DefaultSampleRate = 22050;

        public static float[] CreateCrowdAmbience(int sampleRate = DefaultSampleRate, float seconds = 4f)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            Random random = new Random(1701);
            float brown = 0f;

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                brown = (brown + ((float)random.NextDouble() * 2f - 1f) * 0.025f) * 0.996f;
                float swell = 0.52f + 0.16f * (float)Math.Sin(time * 0.83) + 0.08f * (float)Math.Sin(time * 2.1);
                float chatter = (float)random.NextDouble() * 0.08f;
                samples[i] = Clamp((brown * 2.6f + chatter) * swell);
            }

            return samples;
        }

        public static float[] CreateCheer(int sampleRate = DefaultSampleRate, float seconds = 3.2f)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            Random random = new Random(2903);
            float smooth = 0f;

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                float progress = time / seconds;
                float attack = Math.Min(1f, progress / 0.16f);
                float decay = Math.Max(0f, 1f - Math.Max(0f, progress - 0.22f) / 0.78f);
                float envelope = attack * attack * decay;
                float white = (float)random.NextDouble() * 2f - 1f;
                smooth += (white - smooth) * 0.18f;
                float clap = Math.Max(0f, (float)Math.Sin(time * 37f)) * 0.12f * envelope;
                samples[i] = Clamp((smooth * 0.95f + clap) * envelope);
            }

            return samples;
        }

        public static float[] CreateWhistle(int sampleRate = DefaultSampleRate, float seconds = 0.9f, int bursts = 1)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            float burstLength = seconds / Math.Max(1, bursts);

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                float local = time % burstLength;
                float progress = local / burstLength;
                float envelope = Math.Min(1f, progress / 0.05f) * Math.Max(0f, 1f - Math.Max(0f, progress - 0.82f) / 0.18f);
                float vibrato = 1f + 0.018f * (float)Math.Sin(time * 44f);
                float tone = (float)Math.Sin(time * 2f * Math.PI * 2350f * vibrato);
                float overtone = (float)Math.Sin(time * 2f * Math.PI * 3520f * vibrato) * 0.25f;
                samples[i] = Clamp((tone * 0.55f + overtone) * envelope * 0.8f);
            }

            return samples;
        }

        public static float[] CreateKick(int sampleRate = DefaultSampleRate, float seconds = 0.22f, bool hard = true)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            Random random = new Random(hard ? 4407 : 4408);

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                float progress = time / seconds;
                float envelope = (float)Math.Exp(-progress * (hard ? 12f : 18f));
                float frequency = hard ? 120f - 55f * progress : 95f - 30f * progress;
                float body = (float)Math.Sin(time * 2f * Math.PI * frequency);
                float click = ((float)random.NextDouble() * 2f - 1f) * (float)Math.Exp(-progress * 70f) * (hard ? 0.35f : 0.15f);
                samples[i] = Clamp((body * 0.9f + click) * envelope * (hard ? 1f : 0.65f));
            }

            return samples;
        }

        public static float[] CreatePost(int sampleRate = DefaultSampleRate, float seconds = 0.7f)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                float progress = time / seconds;
                float envelope = (float)Math.Exp(-progress * 9f);
                float ping = (float)Math.Sin(time * 2f * Math.PI * 880f) * 0.55f
                             + (float)Math.Sin(time * 2f * Math.PI * 1320f) * 0.3f
                             + (float)Math.Sin(time * 2f * Math.PI * 1760f) * 0.15f;
                samples[i] = Clamp(ping * envelope * 0.75f);
            }

            return samples;
        }

        public static float[] CreateNet(int sampleRate = DefaultSampleRate, float seconds = 0.45f)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            Random random = new Random(6607);
            float smooth = 0f;

            for (int i = 0; i < length; i++)
            {
                float progress = i / (float)length;
                float envelope = Math.Min(1f, progress / 0.08f) * (float)Math.Exp(-progress * 7f);
                float white = (float)random.NextDouble() * 2f - 1f;
                smooth += (white - smooth) * 0.45f;
                samples[i] = Clamp(smooth * envelope * 0.55f);
            }

            return samples;
        }

        public static float[] CreateMenuMusic(int sampleRate = DefaultSampleRate, float seconds = 8f)
        {
            int length = SampleCount(sampleRate, seconds);
            float[] samples = new float[length];
            float[] chord = { 110f, 164.81f, 220f, 277.18f };

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)sampleRate;
                float slowPan = 0.75f + 0.25f * (float)Math.Sin(time * 0.22f);
                float arpeggio = 0.85f + 0.15f * (float)Math.Sin(time * 1.7f);
                float value = 0f;

                for (int note = 0; note < chord.Length; note++)
                {
                    float amplitude = note == 0 ? 0.32f : 0.18f;
                    value += (float)Math.Sin(time * 2f * Math.PI * chord[note] + note * 0.4f) * amplitude;
                }

                value += (float)Math.Sin(time * 2f * Math.PI * 55f) * 0.12f;
                samples[i] = Clamp(value * slowPan * arpeggio * 0.5f);
            }

            return samples;
        }

        public static float[] CreateStartWhistle(int sampleRate = DefaultSampleRate)
        {
            return CreateWhistle(sampleRate, 0.7f, 1);
        }

        public static float[] CreateFullTimeWhistle(int sampleRate = DefaultSampleRate)
        {
            return CreateWhistle(sampleRate, 1.6f, 3);
        }

        public static float[] CreatePass(int sampleRate = DefaultSampleRate)
        {
            return CreateKick(sampleRate, 0.14f, false);
        }

        public static float[] CreateShot(int sampleRate = DefaultSampleRate)
        {
            return CreateKick(sampleRate, 0.26f, true);
        }

        public static int SampleCount(int sampleRate, float seconds)
        {
            return Math.Max(1, (int)Math.Round(Math.Max(0.01f, seconds) * Math.Max(1, sampleRate)));
        }

        private static float Clamp(float value)
        {
            if (value > 1f)
            {
                return 1f;
            }

            if (value < -1f)
            {
                return -1f;
            }

            return value;
        }
    }
}
