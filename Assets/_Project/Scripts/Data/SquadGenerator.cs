using System;
using System.Collections.Generic;

namespace UF.Data
{
    /// <summary>
    /// Deterministic squad builder. Every club gets a unique, reproducible 20-man squad so that
    /// career saves and tournament brackets stay consistent between sessions.
    /// </summary>
    public static class SquadGenerator
    {
        private static readonly string[] FirstNames =
        {
            "Lucas", "Mateo", "Rafael", "Thiago", "Bruno", "Diego", "Andres", "Pablo", "Iker", "Sergio",
            "Marco", "Nico", "Adrian", "Hugo", "Leo", "Dani", "Javier", "Alvaro", "Mario", "Enzo",
            "Julian", "Gabriel", "Tomas", "Alex", "Sam", "Jack", "Harry", "Oliver", "Noah", "Liam",
            "Ethan", "Ryan", "Kyle", "Marcus", "Tariq", "Youssef", "Karim", "Amine", "Moussa", "Ibrahim",
            "Sofian", "Nabil", "Erik", "Lars", "Finn", "Jonas", "Karl", "Milan", "Nikola", "Luka",
            "Ivan", "Petar", "Andrej", "Emil", "Oscar", "Adrian", "Rui", "Joao", "Pedro", "Tiago"
        };

        private static readonly string[] LastNames =
        {
            "Silva", "Costa", "Moreau", "Laurent", "Garcia", "Martinez", "Lopez", "Sanchez", "Romero", "Diaz",
            "Fernandez", "Pereira", "Souza", "Almeida", "Ribeiro", "Kovac", "Novak", "Horvat", "Jovic", "Petrov",
            "Ivanov", "Muller", "Schmidt", "Wagner", "Becker", "Fischer", "Weber", "Meyer", "Schulz", "Keller",
            "Bauer", "Richter", "Klein", "Wolf", "Neumann", "Braun", "Kruger", "Hoffmann", "Zimmermann", "Fontaine",
            "Dubois", "Girard", "Chevalier", "Roux", "Fournier", "Bonnet", "Lambert", "Rousseau", "Blanc", "Garnier",
            "Kane", "Walker", "Turner", "Carter", "Hughes", "Bennett", "Wood", "Clarke", "Foster", "Hayes",
            "Palmer", "Reed", "Watson", "Brooks", "Gray", "James", "Lewis", "Mason", "Mitchell", "Bell",
            "Campbell", "Shaw", "Murphy", "Cook", "Bailey", "Rivera", "Ramos", "Castillo", "Vargas", "Mendoza",
            "Aguilar", "Rojas", "Ortega", "Navarro", "Herrera", "Medina", "Ito", "Tanaka", "Sato", "Kim"
        };

        private static readonly PlayerPosition[] Template =
        {
            PlayerPosition.GK, PlayerPosition.GK,
            PlayerPosition.CB, PlayerPosition.CB, PlayerPosition.CB, PlayerPosition.CB,
            PlayerPosition.LB, PlayerPosition.RB,
            PlayerPosition.CDM,
            PlayerPosition.CM, PlayerPosition.CM, PlayerPosition.CM, PlayerPosition.CAM,
            PlayerPosition.LW, PlayerPosition.LW, PlayerPosition.RW, PlayerPosition.RW,
            PlayerPosition.ST, PlayerPosition.ST, PlayerPosition.CF
        };

        public static List<PlayerDefinition> Build(TeamDefinition team)
        {
            int seed = 17;
            for (int i = 0; i < team.id.Length; i++)
            {
                seed = seed * 31 + team.id[i];
            }

            Random rng = new Random(seed);
            List<PlayerDefinition> squad = new List<PlayerDefinition>(Template.Length);
            HashSet<int> usedNumbers = new HashSet<int>();
            HashSet<string> usedNames = new HashSet<string>();

            for (int i = 0; i < Template.Length; i++)
            {
                PlayerDefinition player = new PlayerDefinition
                {
                    position = Template[i],
                    number = NextNumber(rng, Template[i], usedNumbers),
                    height = 1.72f + (float)rng.NextDouble() * 0.2f
                };

                player.playerName = UniqueName(rng, usedNames);
                ApplyProfile(player, team.rating, rng, Template[i]);
                squad.Add(player);
            }

            PromoteStarPlayer(team, squad, rng, usedNames);
            return squad;
        }

        private static void PromoteStarPlayer(TeamDefinition team, List<PlayerDefinition> squad, Random rng, HashSet<string> usedNames)
        {
            PlayerDefinition star = null;
            for (int i = 0; i < squad.Count; i++)
            {
                bool attacker = squad[i].position == PlayerPosition.ST || squad[i].position == PlayerPosition.CF ||
                                squad[i].position == PlayerPosition.LW || squad[i].position == PlayerPosition.RW;
                if (attacker && (star == null || squad[i].rating > star.rating))
                {
                    star = squad[i];
                }
            }

            if (star == null)
            {
                star = squad[squad.Count - 1];
            }

            star.rating = UnityEngine.Mathf.Clamp(team.rating + 4, 60, 94);
            star.pace = UnityEngine.Mathf.Clamp(star.pace + 4, 40, 96);
            star.shooting = UnityEngine.Mathf.Clamp(star.shooting + 6, 40, 97);
            star.dribbling = UnityEngine.Mathf.Clamp(star.dribbling + 5, 40, 97);

            if (!string.IsNullOrEmpty(team.starPlayerName) && usedNames.Add(team.starPlayerName))
            {
                star.playerName = team.starPlayerName;
            }
        }

        private static int NextNumber(Random rng, PlayerPosition position, HashSet<int> used)
        {
            int[] pool;
            switch (position)
            {
                case PlayerPosition.GK: pool = new[] { 1, 13, 25, 31 }; break;
                case PlayerPosition.CB: pool = new[] { 2, 3, 4, 5, 15, 22, 24 }; break;
                case PlayerPosition.LB: pool = new[] { 3, 12, 16, 18, 23 }; break;
                case PlayerPosition.RB: pool = new[] { 2, 14, 17, 19, 21 }; break;
                case PlayerPosition.CDM: pool = new[] { 5, 6, 8, 16, 25 }; break;
                case PlayerPosition.CM: pool = new[] { 6, 8, 10, 14, 18, 20 }; break;
                case PlayerPosition.CAM: pool = new[] { 7, 10, 11, 17, 21 }; break;
                case PlayerPosition.LW: pool = new[] { 7, 11, 17, 19, 27 }; break;
                case PlayerPosition.RW: pool = new[] { 7, 11, 17, 19, 29 }; break;
                case PlayerPosition.ST: pool = new[] { 9, 19, 21, 27, 29 }; break;
                default: pool = new[] { 9, 10, 11, 18, 19 }; break;
            }

            for (int attempt = 0; attempt < pool.Length; attempt++)
            {
                int candidate = pool[rng.Next(pool.Length)];
                if (used.Add(candidate))
                {
                    return candidate;
                }
            }

            for (int fallback = 26; fallback < 60; fallback++)
            {
                if (used.Add(fallback))
                {
                    return fallback;
                }
            }

            return 99;
        }

        private static string UniqueName(Random rng, HashSet<string> used)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                string candidate = FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)];
                if (used.Add(candidate))
                {
                    return candidate;
                }
            }

            return FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)];
        }

        private static void ApplyProfile(PlayerDefinition player, int teamRating, Random rng, PlayerPosition position)
        {
            int variance = rng.Next(-4, 5);
            int rating = UnityEngine.Mathf.Clamp(teamRating + variance, 52, 93);
            int pace = rating;
            int shooting = rating;
            int passing = rating;
            int dribbling = rating;
            int defending = rating;
            int physical = rating;
            int goalkeeping = 10;

            switch (position)
            {
                case PlayerPosition.GK:
                    goalkeeping = rating + 4;
                    pace -= 28;
                    shooting -= 40;
                    passing -= 16;
                    dribbling -= 30;
                    defending -= 12;
                    break;
                case PlayerPosition.CB:
                    defending += 5;
                    physical += 5;
                    pace -= 10;
                    shooting -= 28;
                    dribbling -= 14;
                    break;
                case PlayerPosition.LB:
                case PlayerPosition.RB:
                    pace += 6;
                    defending += 2;
                    passing += 1;
                    dribbling -= 2;
                    shooting -= 20;
                    break;
                case PlayerPosition.CDM:
                    defending += 4;
                    passing += 4;
                    physical += 2;
                    pace -= 6;
                    shooting -= 10;
                    break;
                case PlayerPosition.CM:
                    passing += 6;
                    dribbling += 2;
                    defending -= 6;
                    shooting -= 2;
                    break;
                case PlayerPosition.CAM:
                    passing += 7;
                    dribbling += 7;
                    shooting += 3;
                    defending -= 22;
                    break;
                case PlayerPosition.LW:
                case PlayerPosition.RW:
                    pace += 8;
                    dribbling += 8;
                    passing += 2;
                    defending -= 26;
                    break;
                case PlayerPosition.ST:
                    shooting += 9;
                    pace += 4;
                    dribbling += 1;
                    defending -= 32;
                    break;
                case PlayerPosition.CF:
                    shooting += 6;
                    dribbling += 6;
                    passing += 4;
                    defending -= 24;
                    break;
            }

            player.rating = rating;
            player.pace = Clamp(pace);
            player.shooting = Clamp(shooting);
            player.passing = Clamp(passing);
            player.dribbling = Clamp(dribbling);
            player.defending = Clamp(defending);
            player.physical = Clamp(physical);
            player.goalkeeping = Clamp(goalkeeping);
        }

        private static int Clamp(int value)
        {
            return UnityEngine.Mathf.Clamp(value, 30, 99);
        }
    }
}
