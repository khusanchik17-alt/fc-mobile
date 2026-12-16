using System;
using System.Collections.Generic;
using UnityEngine;

namespace UF.Data
{
    /// <summary>
    /// A club: identity, colours, formation and squad. All player names and crests in this project
    /// are original — no licensed likenesses, badges or kit designs are included.
    /// </summary>
    [Serializable]
    public class TeamDefinition
    {
        public string id;
        public string teamName;
        public string shortName;
        public string city;
        public string stadiumName;
        public int rating = 80;
        public FormationId formation = FormationId.F433;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.black;
        public Color shortsColor = Color.white;
        public Color sockColor = Color.white;
        public string starPlayerName;
        public List<PlayerDefinition> squad = new List<PlayerDefinition>();

        public PlayerDefinition StarPlayer
        {
            get
            {
                PlayerDefinition best = null;
                for (int i = 0; i < squad.Count; i++)
                {
                    if (best == null || squad[i].rating > best.rating)
                    {
                        best = squad[i];
                    }
                }

                return best;
            }
        }

        public Color KitGoalkeeper => new Color(0.13f, 0.55f, 0.35f);

        public string RatingLabel => rating.ToString();

        public PlayerDefinition GetPlayer(int index)
        {
            if (index < 0 || index >= squad.Count)
            {
                return null;
            }

            return squad[index];
        }

        /// <summary>Colour used for UI accents that must contrast with the primary colour.</summary>
        public Color AccentColor
        {
            get
            {
                float luminance = 0.299f * primaryColor.r + 0.587f * primaryColor.g + 0.114f * primaryColor.b;
                return luminance > 0.55f ? new Color(0.06f, 0.08f, 0.12f) : Color.white;
            }
        }
    }
}
