using System.Collections.Generic;
using NUnit.Framework;
using UF.Core;
using UF.Data;

namespace UF.Tests
{
    public class GameplayDataTests
    {
        [Test]
        public void EveryFormationHasElevenSlotsAndOneGoalkeeper()
        {
            foreach (FormationId formation in FormationCatalog.All)
            {
                IReadOnlyList<FormationSlot> slots = FormationCatalog.Get(formation);
                Assert.AreEqual(11, slots.Count, formation.ToString());

                int goalkeepers = 0;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i].position == PlayerPosition.GK)
                    {
                        goalkeepers++;
                    }
                }

                Assert.AreEqual(1, goalkeepers, formation.ToString());
            }
        }

        [Test]
        public void EveryClubCanFieldElevenPlayersInEveryFormation()
        {
            for (int teamIndex = 0; teamIndex < TeamCatalog.Count; teamIndex++)
            {
                TeamDefinition team = TeamCatalog.Get(teamIndex);
                foreach (FormationId formation in FormationCatalog.All)
                {
                    List<PlayerDefinition> lineup = SquadSelector.PickLineup(team, formation);
                    Assert.AreEqual(11, lineup.Count, team.id + " " + formation);

                    int goalkeepers = 0;
                    for (int playerIndex = 0; playerIndex < lineup.Count; playerIndex++)
                    {
                        Assert.IsNotNull(lineup[playerIndex], team.id + " " + formation);
                        if (lineup[playerIndex].position == PlayerPosition.GK)
                        {
                            goalkeepers++;
                        }
                    }

                    Assert.AreEqual(1, goalkeepers, team.id + " " + formation);
                }
            }
        }

        [Test]
        public void MatchSimulatorProducesPlausibleScores()
        {
            int totalGoals = 0;
            const int SampleCount = 100;

            for (int matchIndex = 0; matchIndex < SampleCount; matchIndex++)
            {
                TeamDefinition home = TeamCatalog.Get(matchIndex % TeamCatalog.Count);
                TeamDefinition away = TeamCatalog.Get((matchIndex * 3 + 1) % TeamCatalog.Count);
                MatchSimulator.Simulate(home, away, new System.Random(1000 + matchIndex), out int homeGoals, out int awayGoals);

                Assert.GreaterOrEqual(homeGoals, 0);
                Assert.LessOrEqual(homeGoals, 12);
                Assert.GreaterOrEqual(awayGoals, 0);
                Assert.LessOrEqual(awayGoals, 12);
                totalGoals += homeGoals + awayGoals;
            }

            float average = totalGoals / (float)SampleCount;
            Assert.Greater(average, 0.5f);
            Assert.Less(average, 6f);
        }
    }
}
