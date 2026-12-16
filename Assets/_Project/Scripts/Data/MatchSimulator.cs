using System;
using UnityEngine;

namespace UF.Data
{
    /// <summary>
    /// Instant-result simulator used for every fixture the player does not take part in. Goals
    /// follow a Poisson distribution around a rating-derived expected value, with a small home
    /// advantage, so simulated seasons produce believable tables without running the match engine.
    /// </summary>
    public static class MatchSimulator
    {
        public static void Simulate(TeamDefinition home, TeamDefinition away, System.Random rng, out int homeGoals, out int awayGoals)
        {
            float ratingDifference = (home.rating + 3f) - away.rating;
            float homeExpected = Mathf.Clamp(1.32f + ratingDifference * 0.055f, 0.25f, 4.5f);
            float awayExpected = Mathf.Clamp(1.12f - ratingDifference * 0.055f, 0.2f, 4.0f);

            homeGoals = Poisson(homeExpected, rng);
            awayGoals = Poisson(awayExpected, rng);
        }

        public static void Simulate(TournamentTie tie, System.Random rng)
        {
            TeamDefinition home = TeamCatalog.Find(tie.homeId);
            TeamDefinition away = TeamCatalog.Find(tie.awayId);
            if (home == null || away == null)
            {
                tie.played = true;
                return;
            }

            Simulate(home, away, rng, out int homeGoals, out int awayGoals);
            tie.homeGoals = homeGoals;
            tie.awayGoals = awayGoals;

            if (homeGoals == awayGoals)
            {
                tie.homePenalties = rng.Next(1, 6);
                do
                {
                    tie.awayPenalties = rng.Next(1, 6);
                }
                while (tie.awayPenalties == tie.homePenalties);

                tie.decidedByPenalties = true;
            }

            tie.played = true;
        }

        private static int Poisson(float expected, System.Random rng)
        {
            double limit = Math.Exp(-expected);
            double product = 1.0;
            int goals = 0;

            do
            {
                goals++;
                product *= rng.NextDouble();
            }
            while (product > limit && goals < 12);

            return goals - 1;
        }
    }
}
