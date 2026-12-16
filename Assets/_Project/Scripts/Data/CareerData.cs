using System;
using System.Collections.Generic;

namespace UF.Data
{
    [Serializable]
    public class CareerFixture
    {
        public int round;
        public string homeId;
        public string awayId;
        public int homeGoals;
        public int awayGoals;
        public bool played;

        public CareerFixture()
        {
        }

        public CareerFixture(int round, string homeId, string awayId)
        {
            this.round = round;
            this.homeId = homeId;
            this.awayId = awayId;
        }
    }

    [Serializable]
    public class CareerTableRow
    {
        public string teamId;
        public int played;
        public int won;
        public int drawn;
        public int lost;
        public int goalsFor;
        public int goalsAgainst;
        public int points;

        public int GoalDifference => goalsFor - goalsAgainst;

        public CareerTableRow()
        {
        }

        public CareerTableRow(string teamId)
        {
            this.teamId = teamId;
        }

        public void Apply(int scored, int conceded)
        {
            played++;
            goalsFor += scored;
            goalsAgainst += conceded;

            if (scored > conceded)
            {
                won++;
                points += 3;
            }
            else if (scored == conceded)
            {
                drawn++;
                points += 1;
            }
            else
            {
                lost++;
            }
        }
    }

    /// <summary>Persisted career state: a full double round-robin season across all clubs.</summary>
    [Serializable]
    public class CareerSave
    {
        public string version = "1";
        public string playerTeamId;
        public int season = 1;
        public int roundIndex;
        public int trophies;
        public int difficulty = 2;
        public List<CareerFixture> fixtures = new List<CareerFixture>();
        public List<CareerTableRow> table = new List<CareerTableRow>();

        public int TotalRounds => fixtures.Count == 0 ? 0 : fixtures[fixtures.Count - 1].round + 1;

        public bool SeasonComplete => roundIndex >= TotalRounds;

        public CareerFixture NextPlayerFixture()
        {
            for (int i = 0; i < fixtures.Count; i++)
            {
                CareerFixture fixture = fixtures[i];
                if (!fixture.played && (fixture.homeId == playerTeamId || fixture.awayId == playerTeamId))
                {
                    return fixture;
                }
            }

            return null;
        }

        public List<CareerFixture> FixturesForRound(int round)
        {
            List<CareerFixture> result = new List<CareerFixture>();
            for (int i = 0; i < fixtures.Count; i++)
            {
                if (fixtures[i].round == round)
                {
                    result.Add(fixtures[i]);
                }
            }

            return result;
        }

        public List<CareerTableRow> Standings()
        {
            List<CareerTableRow> sorted = new List<CareerTableRow>(table);
            sorted.Sort((a, b) =>
            {
                if (a.points != b.points) return b.points.CompareTo(a.points);
                if (a.GoalDifference != b.GoalDifference) return b.GoalDifference.CompareTo(a.GoalDifference);
                return b.goalsFor.CompareTo(a.goalsFor);
            });
            return sorted;
        }

        public CareerTableRow RowFor(string teamId)
        {
            for (int i = 0; i < table.Count; i++)
            {
                if (table[i].teamId == teamId)
                {
                    return table[i];
                }
            }

            return null;
        }

        public static CareerSave CreateNew(string playerTeamId, int season, int difficulty = 2)
        {
            CareerSave save = new CareerSave
            {
                playerTeamId = playerTeamId,
                season = season,
                difficulty = difficulty
            };

            for (int i = 0; i < TeamCatalog.Count; i++)
            {
                save.table.Add(new CareerTableRow(TeamCatalog.Get(i).id));
            }

            save.fixtures = GenerateRoundRobin();
            return save;
        }

        /// <summary>Circle method: every club hosts every other club once per half season.</summary>
        private static List<CareerFixture> GenerateRoundRobin()
        {
            int count = TeamCatalog.Count;
            int rounds = count - 1;
            int matchesPerRound = count / 2;
            List<CareerFixture> fixtures = new List<CareerFixture>(count * (count - 1));

            int[] rotation = new int[count];
            for (int i = 0; i < count; i++)
            {
                rotation[i] = i;
            }

            for (int round = 0; round < rounds; round++)
            {
                for (int m = 0; m < matchesPerRound; m++)
                {
                    int home = rotation[m];
                    int away = rotation[count - 1 - m];
                    fixtures.Add(new CareerFixture(round, TeamCatalog.Get(home).id, TeamCatalog.Get(away).id));
                }

                int last = rotation[count - 1];
                for (int i = count - 1; i > 1; i--)
                {
                    rotation[i] = rotation[i - 1];
                }

                rotation[1] = last;
            }

            int baseRound = rounds;
            for (int round = 0; round < rounds; round++)
            {
                for (int m = 0; m < matchesPerRound; m++)
                {
                    int home = rotation[m];
                    int away = rotation[count - 1 - m];
                    fixtures.Add(new CareerFixture(baseRound + round, TeamCatalog.Get(away).id, TeamCatalog.Get(home).id));
                }

                int last = rotation[count - 1];
                for (int i = count - 1; i > 1; i--)
                {
                    rotation[i] = rotation[i - 1];
                }

                rotation[1] = last;
            }

            return fixtures;
        }
    }
}
