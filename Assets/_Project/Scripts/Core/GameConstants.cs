using UnityEngine;

namespace UF.Core
{
    /// <summary>
    /// Central pitch and simulation constants. Units are metres, so 1 Unity unit == 1 metre.
    /// Pitch origin is the centre spot, +X points towards the away goal, +Z points to the right touchline.
    /// </summary>
    public static class GameConstants
    {
        public const float PitchLength = 105f;
        public const float PitchWidth = 68f;
        public const float HalfLength = PitchLength * 0.5f;
        public const float HalfWidth = PitchWidth * 0.5f;

        public const float GoalWidth = 7.32f;
        public const float GoalHalfWidth = GoalWidth * 0.5f;
        public const float GoalHeight = 2.44f;
        public const float GoalDepth = 2.2f;
        public const float PostRadius = 0.06f;

        public const float PenaltyAreaDepth = 16.5f;
        public const float PenaltyAreaHalfWidth = 20.16f;
        public const float SixYardDepth = 5.5f;
        public const float SixYardHalfWidth = 9.16f;
        public const float PenaltySpotDistance = 11f;
        public const float CenterCircleRadius = 9.15f;

        public const float BallRadius = 0.11f;
        public const float BallMass = 0.43f;

        public const float PlayerRadius = 0.38f;
        public const float PlayerHeight = 1.82f;
        public const float ControlRadius = 1.15f;
        public const float TackleRadius = 1.55f;

        public const float MatchDurationMinutes = 90f;
        public const float HalfTimeMinutes = 45f;

        /// <summary>Vertical offset applied to every object sitting on the pitch.</summary>
        public const float GroundY = 0f;
    }

    public enum TeamSide
    {
        Home = 0,
        Away = 1
    }

    public enum PitchThird
    {
        Defensive = 0,
        Middle = 1,
        Attacking = 2
    }

    public enum MatchPhase
    {
        Idle,
        PreMatch,
        KickOff,
        InPlay,
        OutOfPlay,
        GoalCelebration,
        HalfTime,
        FullTime,
        PenaltyShootout
    }

    public enum Difficulty
    {
        Amateur = 0,
        SemiPro = 1,
        Professional = 2,
        WorldClass = 3,
        Legend = 4
    }

    public enum OneVsOneDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public enum QualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum MatchMode
    {
        FullMatch,
        OneVsOne,
        Training,
        PenaltyShootout
    }

    public enum GameMode
    {
        QuickMatch,
        OneVsOne,
        Career,
        Tournament,
        Online
    }

    public enum CardType
    {
        None = 0,
        Yellow = 1,
        Red = 2
    }
}
