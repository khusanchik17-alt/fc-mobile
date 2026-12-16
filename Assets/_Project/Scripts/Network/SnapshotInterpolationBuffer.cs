using System.Collections.Generic;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Holds authoritative snapshots and renders the state a fixed delay behind server time. This
    /// hides jitter and keeps movement smooth on slow mobile connections.
    /// </summary>
    public sealed class SnapshotInterpolationBuffer
    {
        private readonly List<MatchSnapshot> snapshots = new List<MatchSnapshot>(32);
        private const int MaxSnapshots = 64;

        public int Count => snapshots.Count;
        public double InterpolationDelay { get; set; } = 0.1;
        public MatchSnapshot? Latest => snapshots.Count > 0 ? snapshots[snapshots.Count - 1] : (MatchSnapshot?)null;

        public void Add(MatchSnapshot snapshot)
        {
            double cutoff = snapshot.ServerTime - 1.5;
            for (int i = snapshots.Count - 1; i >= 0; i--)
            {
                if (snapshots[i].ServerTime < cutoff)
                {
                    snapshots.RemoveAt(i);
                }
            }

            int insertIndex = snapshots.Count;
            for (int i = 0; i < snapshots.Count; i++)
            {
                if (snapshots[i].ServerTime > snapshot.ServerTime)
                {
                    insertIndex = i;
                    break;
                }
            }

            snapshots.Insert(insertIndex, snapshot);
            while (snapshots.Count > MaxSnapshots)
            {
                snapshots.RemoveAt(0);
            }
        }

        public bool TrySample(double renderServerTime, out MatchSnapshot result)
        {
            result = default;
            if (snapshots.Count == 0)
            {
                return false;
            }

            if (renderServerTime <= snapshots[0].ServerTime)
            {
                result = snapshots[0];
                return true;
            }

            int lastIndex = snapshots.Count - 1;
            if (renderServerTime >= snapshots[lastIndex].ServerTime)
            {
                result = snapshots[lastIndex];
                return true;
            }

            for (int i = 0; i < lastIndex; i++)
            {
                MatchSnapshot start = snapshots[i];
                MatchSnapshot end = snapshots[i + 1];
                if (renderServerTime < start.ServerTime || renderServerTime > end.ServerTime)
                {
                    continue;
                }

                double span = end.ServerTime - start.ServerTime;
                float time = span > 0.0001 ? (float)((renderServerTime - start.ServerTime) / span) : 1f;
                result = Interpolate(start, end, Mathf.Clamp01(time));
                return true;
            }

            result = snapshots[lastIndex];
            return true;
        }

        public bool TrySampleLatest(out MatchSnapshot result)
        {
            result = default;
            if (snapshots.Count == 0)
            {
                return false;
            }

            result = snapshots[snapshots.Count - 1];
            return true;
        }

        public void Clear()
        {
            snapshots.Clear();
        }

        public static MatchSnapshot Interpolate(MatchSnapshot start, MatchSnapshot end, float time)
        {
            MatchSnapshot result = end;
            result.Frame = end.Frame;
            result.ServerTime = end.ServerTime;
            result.HomeScore = end.HomeScore;
            result.AwayScore = end.AwayScore;
            result.MatchMinutes = Mathf.Lerp(start.MatchMinutes, end.MatchMinutes, time);
            result.Half = end.Half;
            result.Phase = end.Phase;
            result.ShotCharge = Mathf.Lerp(start.ShotCharge, end.ShotCharge, time);

            result.Ball.Position = Vector3.Lerp(start.Ball.Position, end.Ball.Position, time);
            result.Ball.Velocity = Vector3.Lerp(start.Ball.Velocity, end.Ball.Velocity, time);
            result.Ball.Spin = Vector3.Lerp(start.Ball.Spin, end.Ball.Spin, time);
            result.Ball.Held = end.Ball.Held;

            int playerCount = end.Players != null ? end.Players.Length : 0;
            result.Players = new NetworkPlayerSnapshot[playerCount];
            for (int i = 0; i < playerCount; i++)
            {
                NetworkPlayerSnapshot target = end.Players[i];
                NetworkPlayerSnapshot source = start.Players != null && i < start.Players.Length ? start.Players[i] : target;
                target.Position = Vector3.Lerp(source.Position, target.Position, time);
                target.Rotation = Quaternion.Slerp(source.Rotation, target.Rotation, time);
                target.Speed = Mathf.Lerp(source.Speed, target.Speed, time);
                result.Players[i] = target;
            }

            return result;
        }
    }
}
