using System.Collections.Generic;
using UnityEngine;

namespace UF.Data
{
    /// <summary>
    /// Authoritative list of clubs. Names are real-world club names (facts), while every badge,
    /// kit and player in this project is an original creation.
    /// </summary>
    public static class TeamCatalog
    {
        private static List<TeamDefinition> cache;

        public static IReadOnlyList<TeamDefinition> All
        {
            get
            {
                if (cache == null)
                {
                    cache = Build();
                }

                return cache;
            }
        }

        public static int Count => All.Count;

        public static TeamDefinition Get(int index)
        {
            return index < 0 || index >= All.Count ? null : All[index];
        }

        public static TeamDefinition Find(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].id == id)
                {
                    return All[i];
                }
            }

            return null;
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private static List<TeamDefinition> Build()
        {
            List<TeamDefinition> teams = new List<TeamDefinition>(10);

            teams.Add(Create("rma", "Real Madrid", "RMA", "Madrid", "Santiago Bernabeu", 89, FormationId.F433,
                new Color(0.98f, 0.98f, 0.98f), new Color(0.99f, 0.75f, 0.06f),
                new Color(0.98f, 0.98f, 0.98f), new Color(0.98f, 0.98f, 0.98f), "Alvaro Reyes"));

            teams.Add(Create("bar", "FC Barcelona", "BAR", "Barcelona", "Spotify Camp Nou", 88, FormationId.F433,
                new Color(0.65f, 0.00f, 0.27f), new Color(0.00f, 0.30f, 0.60f),
                new Color(0.00f, 0.30f, 0.60f), new Color(0.00f, 0.30f, 0.60f), "Thiago Marques"));

            teams.Add(Create("mci", "Manchester City", "MCI", "Manchester", "Etihad Stadium", 89, FormationId.F4231,
                new Color(0.42f, 0.67f, 0.87f), new Color(0.11f, 0.17f, 0.36f),
                new Color(0.98f, 0.98f, 0.98f), new Color(0.42f, 0.67f, 0.87f), "Oliver Bennett"));

            teams.Add(Create("liv", "Liverpool", "LIV", "Liverpool", "Anfield", 87, FormationId.F433,
                new Color(0.78f, 0.06f, 0.18f), new Color(0.00f, 0.70f, 0.66f),
                new Color(0.78f, 0.06f, 0.18f), new Color(0.78f, 0.06f, 0.18f), "Harvey Cole"));

            teams.Add(Create("ars", "Arsenal", "ARS", "London", "Emirates Stadium", 85, FormationId.F433,
                new Color(0.94f, 0.00f, 0.03f), new Color(0.98f, 0.98f, 0.98f),
                new Color(0.98f, 0.98f, 0.98f), new Color(0.94f, 0.00f, 0.03f), "Ethan Walker"));

            teams.Add(Create("psg", "Paris Saint-Germain", "PSG", "Paris", "Parc des Princes", 86, FormationId.F433,
                new Color(0.00f, 0.25f, 0.44f), new Color(0.85f, 0.16f, 0.11f),
                new Color(0.00f, 0.25f, 0.44f), new Color(0.00f, 0.25f, 0.44f), "Karim Benali"));

            teams.Add(Create("bay", "Bayern Munich", "BAY", "Munich", "Allianz Arena", 87, FormationId.F4231,
                new Color(0.86f, 0.02f, 0.18f), new Color(0.98f, 0.98f, 0.98f),
                new Color(0.86f, 0.02f, 0.18f), new Color(0.86f, 0.02f, 0.18f), "Lukas Vogel"));

            teams.Add(Create("juv", "Juventus", "JUV", "Turin", "Allianz Stadium", 84, FormationId.F352,
                new Color(0.05f, 0.05f, 0.05f), new Color(0.98f, 0.98f, 0.98f),
                new Color(0.98f, 0.98f, 0.98f), new Color(0.05f, 0.05f, 0.05f), "Matteo Ricci"));

            teams.Add(Create("int", "Inter Milan", "INT", "Milan", "San Siro", 85, FormationId.F352,
                new Color(0.00f, 0.41f, 0.66f), new Color(0.05f, 0.05f, 0.05f),
                new Color(0.05f, 0.05f, 0.05f), new Color(0.00f, 0.41f, 0.66f), "Nicolò Ferri"));

            teams.Add(Create("mil", "AC Milan", "MIL", "Milan", "San Siro", 84, FormationId.F4231,
                new Color(0.98f, 0.04f, 0.04f), new Color(0.05f, 0.05f, 0.05f),
                new Color(0.98f, 0.98f, 0.98f), new Color(0.05f, 0.05f, 0.05f), "Alessandro Conti"));

            for (int i = 0; i < teams.Count; i++)
            {
                teams[i].squad = SquadGenerator.Build(teams[i]);
            }

            return teams;
        }

        private static TeamDefinition Create(
            string id,
            string name,
            string shortName,
            string city,
            string stadium,
            int rating,
            FormationId formation,
            Color primary,
            Color secondary,
            Color shorts,
            Color socks,
            string star)
        {
            return new TeamDefinition
            {
                id = id,
                teamName = name,
                shortName = shortName,
                city = city,
                stadiumName = stadium,
                rating = rating,
                formation = formation,
                primaryColor = primary,
                secondaryColor = secondary,
                shortsColor = shorts,
                sockColor = socks,
                starPlayerName = star
            };
        }
    }

    /// <summary>Chooses the strongest available XI for a formation, then the bench.</summary>
    public static class SquadSelector
    {
        public static List<PlayerDefinition> PickLineup(TeamDefinition team, FormationId formation)
        {
            IReadOnlyList<FormationSlot> slots = FormationCatalog.Get(formation);
            List<PlayerDefinition> available = new List<PlayerDefinition>(team.squad);
            List<PlayerDefinition> lineup = new List<PlayerDefinition>(slots.Count);

            for (int i = 0; i < slots.Count; i++)
            {
                PlayerDefinition best = null;
                float bestScore = float.MinValue;

                for (int p = 0; p < available.Count; p++)
                {
                    float score = FitScore(available[p], slots[i].position) * 100f + available[p].rating;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = available[p];
                    }
                }

                if (best != null)
                {
                    available.Remove(best);
                }

                lineup.Add(best);
            }

            return lineup;
        }

        public static List<PlayerDefinition> PickBench(TeamDefinition team, List<PlayerDefinition> lineup, int count)
        {
            List<PlayerDefinition> bench = new List<PlayerDefinition>();
            for (int i = 0; i < team.squad.Count && bench.Count < count; i++)
            {
                if (!lineup.Contains(team.squad[i]))
                {
                    bench.Add(team.squad[i]);
                }
            }

            return bench;
        }

        public static float FitScore(PlayerDefinition player, PlayerPosition slotPosition)
        {
            if (player.position == slotPosition)
            {
                return 1.2f;
            }

            int playerGroup = Group(player.position);
            int slotGroup = Group(slotPosition);

            if (playerGroup == slotGroup)
            {
                return 0.85f;
            }

            if (playerGroup == 0 || slotGroup == 0)
            {
                return 0.1f;
            }

            return 0.45f;
        }

        private static int Group(PlayerPosition position)
        {
            switch (position)
            {
                case PlayerPosition.GK:
                    return 0;
                case PlayerPosition.CB:
                case PlayerPosition.LB:
                case PlayerPosition.RB:
                case PlayerPosition.CDM:
                    return 1;
                case PlayerPosition.CM:
                case PlayerPosition.CAM:
                    return 2;
                default:
                    return 3;
            }
        }
    }
}
