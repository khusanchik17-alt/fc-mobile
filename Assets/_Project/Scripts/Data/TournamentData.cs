using System;
using System.Collections.Generic;

namespace UF.Data
{
    public enum TournamentStage
    {
        QuarterFinal = 0,
        SemiFinal = 1,
        Final = 2
    }

    [Serializable]
    public class TournamentTie
    {
        public int stage;
        public string homeId;
        public string awayId;
        public int homeGoals;
        public int awayGoals;
        public int homePenalties;
        public int awayPenalties;
        public bool played;
        public bool decidedByPenalties;

        public TournamentTie()
        {
        }

        public TournamentTie(int stage, string homeId, string awayId)
        {
            this.stage = stage;
            this.homeId = homeId;
            this.awayId = awayId;
        }

        public string WinnerId
        {
            get
            {
                if (!played)
                {
                    return null;
                }

                if (decidedByPenalties)
                {
                    return homePenalties > awayPenalties ? homeId : awayId;
                }

                if (homeGoals == awayGoals)
                {
                    return null;
                }

                return homeGoals > awayGoals ? homeId : awayId;
            }
        }
    }

    /// <summary>Eight-club knockout bracket: quarter-finals, semi-finals and the final.</summary>
    [Serializable]
    public class TournamentState
    {
        public string playerTeamId;
        public List<TournamentTie> ties = new List<TournamentTie>();
        public bool finished;
        public string championId;
        public int playerStageReached;
        public int difficulty = 2;

        public int StageCount => 3;

        public static TournamentState CreateNew(string playerTeamId, int seed, int difficulty = 2)
        {
            TournamentState state = new TournamentState { playerTeamId = playerTeamId, difficulty = difficulty };
            List<TeamDefinition> pool = new List<TeamDefinition>();
            for (int i = 0; i < TeamCatalog.Count; i++)
            {
                if (TeamCatalog.Get(i).id != playerTeamId)
                {
                    pool.Add(TeamCatalog.Get(i));
                }
            }

            Shuffle(pool, seed);

            List<TeamDefinition> clubs = new List<TeamDefinition> { TeamCatalog.Find(playerTeamId) };
            for (int i = 0; i < 7; i++)
            {
                clubs.Add(pool[i]);
            }

            Shuffle(clubs, seed + 13);

            for (int i = 0; i < 4; i++)
            {
                state.ties.Add(new TournamentTie((int)TournamentStage.QuarterFinal, clubs[i * 2].id, clubs[i * 2 + 1].id));
            }

            return state;
        }

        public List<TournamentTie> TiesForStage(TournamentStage stage)
        {
            List<TournamentTie> result = new List<TournamentTie>();
            for (int i = 0; i < ties.Count; i++)
            {
                if (ties[i].stage == (int)stage)
                {
                    result.Add(ties[i]);
                }
            }

            return result;
        }

        public TournamentTie NextUnplayedTie()
        {
            for (int i = 0; i < ties.Count; i++)
            {
                if (!ties[i].played)
                {
                    return ties[i];
                }
            }

            return null;
        }

        public bool StageComplete(TournamentStage stage)
        {
            List<TournamentTie> stageTies = TiesForStage(stage);
            if (stageTies.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < stageTies.Count; i++)
            {
                if (!stageTies[i].played)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Creates the next round from the winners of the round that has just been completed.
        /// When the final has been played this finalises the tournament and records the champion.
        /// </summary>
        public void AdvanceStage()
        {
            int stage = CurrentStage();
            if (stage <= 0)
            {
                return;
            }

            List<TournamentTie> previous = TiesForStage((TournamentStage)(stage - 1));
            List<string> winners = new List<string>();
            for (int i = 0; i < previous.Count; i++)
            {
                string winner = previous[i].WinnerId;
                if (winner != null)
                {
                    winners.Add(winner);
                }
            }

            if (winners.Count < 2)
            {
                finished = true;
                championId = winners.Count == 1 ? winners[0] : null;
                return;
            }

            for (int i = 0; i + 1 < winners.Count; i += 2)
            {
                ties.Add(new TournamentTie(stage, winners[i], winners[i + 1]));
            }
        }

        /// <summary>
        /// The stage currently being played. Returns the next stage index when every tie in the
        /// bracket has been decided, which lets <see cref="AdvanceStage"/> finalise the tournament.
        /// </summary>
        public int CurrentStage()
        {
            int highest = 0;
            bool anyUnplayed = false;

            for (int i = 0; i < ties.Count; i++)
            {
                if (ties[i].stage > highest)
                {
                    highest = ties[i].stage;
                }

                if (!ties[i].played)
                {
                    anyUnplayed = true;
                }
            }

            if (!anyUnplayed)
            {
                return highest + 1;
            }

            for (int stage = 0; stage <= highest; stage++)
            {
                List<TournamentTie> stageTies = TiesForStage((TournamentStage)stage);
                for (int i = 0; i < stageTies.Count; i++)
                {
                    if (!stageTies[i].played)
                    {
                        return stage;
                    }
                }
            }

            return highest;
        }

        public static string StageName(TournamentStage stage)
        {
            switch (stage)
            {
                case TournamentStage.QuarterFinal: return "QUARTER-FINAL";
                case TournamentStage.SemiFinal: return "SEMI-FINAL";
                case TournamentStage.Final: return "FINAL";
                default: return stage.ToString();
            }
        }

        private static void Shuffle(List<TeamDefinition> list, int seed)
        {
            System.Random rng = new System.Random(seed);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                TeamDefinition temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
