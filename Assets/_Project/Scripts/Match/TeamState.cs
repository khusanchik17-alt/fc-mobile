using System.Collections.Generic;
using UF.AI;
using UF.Data;
using UF.Simulation;

namespace UF.Match
{
    /// <summary>Runtime state for one side: squad, agents, AI and match statistics.</summary>
    public sealed class TeamState
    {
        public TeamDefinition Definition;
        public int Side;
        public readonly List<PlayerAgent> Players = new List<PlayerAgent>(11);
        public readonly List<PlayerDefinition> Lineup = new List<PlayerDefinition>(11);
        public readonly List<PlayerDefinition> Bench = new List<PlayerDefinition>(7);
        public PlayerAgent Goalkeeper;
        public TeamBrain Brain;
        public int SubsLeft = 3;

        public int Score;
        public int Shots;
        public int ShotsOnTarget;
        public int Fouls;
        public int Corners;
        public int Offsides;
        public int Passes;
        public int Crosses;
        public int Tackles;
        public float PossessionSeconds;
        public int YellowCards;
        public int RedCards;

        public string Name => Definition != null ? Definition.teamName : "Team";
        public int PlayerCount => Players.Count;

        public void ResetStatistics()
        {
            Shots = 0;
            ShotsOnTarget = 0;
            Fouls = 0;
            Corners = 0;
            Offsides = 0;
            Passes = 0;
            Crosses = 0;
            Tackles = 0;
            PossessionSeconds = 0f;
            YellowCards = 0;
            RedCards = 0;
        }

        public PlayerAgent FindPlayer(PlayerDefinition definition)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].Definition == definition)
                {
                    return Players[i];
                }
            }

            return null;
        }
    }
}
