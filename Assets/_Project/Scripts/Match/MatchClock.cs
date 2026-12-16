using System;
using UnityEngine;

namespace UF.Match
{
    /// <summary>
    /// Match clock. A 90 minute match is compressed into the configured real duration, with a
    /// short added-time window at the end of each half.
    /// </summary>
    public sealed class MatchClock
    {
        private readonly MatchSettings settings;
        private bool addedTimeAnnounced;

        public MatchClock(MatchSettings settings)
        {
            this.settings = settings ?? new MatchSettings();
        }

        public float MatchMinutes { get; private set; }
        public int Half { get; private set; } = 1;
        public float AddedTime { get; private set; }
        public bool IsRunning { get; set; }
        public bool IsFinished { get; private set; }
        public float TimeScale => settings.TimeScale;

        public event Action<int> HalfChanged;
        public event Action FullTimeReached;

        public string DisplayTime
        {
            get
            {
                float minutes = Mathf.Floor(MatchMinutes);
                float baseLimit = Half == 1 ? 45f : 90f;

                if (minutes > baseLimit)
                {
                    return string.Format("{0}+{1}'", (int)baseLimit, Mathf.Max(1, Mathf.CeilToInt(minutes - baseLimit)));
                }

                return string.Format("{0}'", (int)minutes);
            }
        }

        public void Start()
        {
            IsRunning = true;
        }

        public void Pause()
        {
            IsRunning = false;
        }

        public void BeginSecondHalf()
        {
            Half = 2;
            MatchMinutes = 45f;
            AddedTime = 0f;
            addedTimeAnnounced = false;
            IsRunning = true;
        }

        public void SetNetworkTime(float minutes, int half)
        {
            MatchMinutes = Mathf.Max(0f, minutes);
            Half = Mathf.Clamp(half, 1, 2);
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning || IsFinished)
            {
                return;
            }

            MatchMinutes += deltaTime * TimeScale;

            float baseLimit = Half == 1 ? 45f : 90f;
            if (!addedTimeAnnounced && MatchMinutes >= baseLimit - 1f)
            {
                addedTimeAnnounced = true;
                AddedTime = 1f + Mathf.FloorToInt(UnityEngine.Random.value * 2.99f);
            }

            float limit = baseLimit + AddedTime;
            if (MatchMinutes < limit)
            {
                return;
            }

            if (Half == 1)
            {
                MatchMinutes = baseLimit;
                IsRunning = false;
                HalfChanged?.Invoke(2);
            }
            else
            {
                MatchMinutes = limit;
                IsFinished = true;
                IsRunning = false;
                FullTimeReached?.Invoke();
            }
        }
    }
}
