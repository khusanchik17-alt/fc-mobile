using System;
using UnityEngine;

namespace UF.Data
{
    public enum PlayerPosition
    {
        GK,
        CB,
        LB,
        RB,
        CDM,
        CM,
        CAM,
        LW,
        RW,
        ST,
        CF
    }

    /// <summary>
    /// Pure data for one footballer. Stats are 0..100 and map to simulation values through the
    /// derived properties so tuning happens in a single place.
    /// </summary>
    [Serializable]
    public class PlayerDefinition
    {
        public string playerName = "Player";
        public int number = 1;
        public PlayerPosition position = PlayerPosition.CM;
        public int rating = 75;
        public int pace = 70;
        public int shooting = 70;
        public int passing = 70;
        public int dribbling = 70;
        public int defending = 70;
        public int physical = 70;
        public int goalkeeping = 10;
        public float height = 1.8f;

        public float NormalizedRating => Mathf.Clamp01(rating / 100f);

        /// <summary>Sprint speed in m/s. A 99-pace winger tops out just above 9 m/s.</summary>
        public float MaxSpeed => 5.55f + (pace / 100f) * 2.55f;

        /// <summary>Acceleration in m/s^2.</summary>
        public float Acceleration => 14f + (pace / 100f) * 9f;

        public float TurnRate => 6.5f + (dribbling / 100f) * 5.5f;

        public float PassingAccuracy => 0.62f + (passing / 100f) * 0.36f;

        public float ShootingAccuracy => 0.58f + (shooting / 100f) * 0.4f;

        public float TackleSkill => 0.45f + (defending / 100f) * 0.5f;

        public float ControlSkill => 0.6f + (dribbling / 100f) * 0.38f;

        public bool IsGoalkeeper => position == PlayerPosition.GK;

        public string DisplayName => string.Format("{0}. {1}", number, playerName);

        public string PositionLabel
        {
            get
            {
                switch (position)
                {
                    case PlayerPosition.GK: return "GK";
                    case PlayerPosition.CB: return "CB";
                    case PlayerPosition.LB: return "LB";
                    case PlayerPosition.RB: return "RB";
                    case PlayerPosition.CDM: return "CDM";
                    case PlayerPosition.CM: return "CM";
                    case PlayerPosition.CAM: return "CAM";
                    case PlayerPosition.LW: return "LW";
                    case PlayerPosition.RW: return "RW";
                    case PlayerPosition.ST: return "ST";
                    case PlayerPosition.CF: return "CF";
                    default: return position.ToString();
                }
            }
        }

        public static PlayerPosition[] DefensivePositions =>
            new[] { PlayerPosition.CB, PlayerPosition.LB, PlayerPosition.RB, PlayerPosition.CDM };

        public static PlayerPosition[] MidfieldPositions =>
            new[] { PlayerPosition.CM, PlayerPosition.CAM, PlayerPosition.CDM };

        public static PlayerPosition[] AttackingPositions =>
            new[] { PlayerPosition.LW, PlayerPosition.RW, PlayerPosition.ST, PlayerPosition.CF };
    }
}
