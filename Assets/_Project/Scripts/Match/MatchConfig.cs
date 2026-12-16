using System;
using UF.Core;
using UF.Data;

namespace UF.Match
{
    [Serializable]
    public class MatchSettings
    {
        /// <summary>Real-world minutes for a full 90 minute match.</summary>
        public float realMinutes = 6f;
        public Difficulty difficulty = Difficulty.Professional;
        public OneVsOneDifficulty oneVsOneDifficulty = OneVsOneDifficulty.Medium;
        public bool autoSwitch = true;
        public bool autoSubs = true;
        public bool showRadar = true;
        public float cameraHeight = 1f;
        public bool nightMatch = true;
        public QualityTier qualityTier = QualityTier.High;
        public float masterVolume = 0.8f;
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.9f;

        public int TargetFrameRate => qualityTier == QualityTier.Low ? 30 : 60;

        public float TimeScale => realMinutes <= 0.1f ? 0.25f : MatchDuration / (realMinutes * 60f);
        public float MatchDuration => 90f;
    }

    public sealed class MatchConfig
    {
        public TeamDefinition Home;
        public TeamDefinition Away;
        /// <summary>0 = user controls the home team, 1 = away team, -1 = spectator.</summary>
        public int UserTeamIndex = 0;
        public MatchSettings Settings = new MatchSettings();
        public MatchMode Mode = MatchMode.FullMatch;
        public string StadiumName = "Ultimate Arena";
        public bool AllowDraws = true;
        public bool IsOneVsOne => Mode == MatchMode.OneVsOne;

        public static MatchConfig QuickMatch(TeamDefinition home, TeamDefinition away, int userTeam, Difficulty difficulty)
        {
            return new MatchConfig
            {
                Home = home,
                Away = away,
                UserTeamIndex = userTeam,
                Settings = new MatchSettings { difficulty = difficulty },
                Mode = MatchMode.FullMatch
            };
        }

        public static MatchConfig OneVsOne(TeamDefinition home, TeamDefinition away, int userTeam, OneVsOneDifficulty difficulty)
        {
            return new MatchConfig
            {
                Home = home,
                Away = away,
                UserTeamIndex = userTeam,
                Settings = new MatchSettings { oneVsOneDifficulty = difficulty },
                Mode = MatchMode.OneVsOne,
                AllowDraws = true
            };
        }
    }
}
