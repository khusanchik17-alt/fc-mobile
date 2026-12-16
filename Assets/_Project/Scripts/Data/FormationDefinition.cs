using System;
using System.Collections.Generic;
using UF.Core;
using UnityEngine;

namespace UF.Data
{
    public enum FormationId
    {
        F433,
        F442,
        F4231,
        F352,
        F4141
    }

    [Serializable]
    public class FormationSlot
    {
        public PlayerPosition position;
        /// <summary>0 = own goal line, 1 = opponent goal line.</summary>
        public float depth;
        /// <summary>-1 = left touchline, 1 = right touchline.</summary>
        public float width;

        public FormationSlot(PlayerPosition position, float depth, float width)
        {
            this.position = position;
            this.depth = depth;
            this.width = width;
        }
    }

    /// <summary>
    /// Formation geometry plus helpers to convert a slot into a world position for either side.
    /// </summary>
    public static class FormationCatalog
    {
        private static readonly Dictionary<FormationId, List<FormationSlot>> Cache =
            new Dictionary<FormationId, List<FormationSlot>>();

        public static readonly FormationId[] All =
        {
            FormationId.F433,
            FormationId.F442,
            FormationId.F4231,
            FormationId.F352,
            FormationId.F4141
        };

        public static IReadOnlyList<FormationSlot> Get(FormationId id)
        {
            if (Cache.TryGetValue(id, out List<FormationSlot> cached))
            {
                return cached;
            }

            List<FormationSlot> slots = Build(id);
            Cache[id] = slots;
            return slots;
        }

        private static List<FormationSlot> Build(FormationId id)
        {
            List<FormationSlot> slots = new List<FormationSlot>(11);
            slots.Add(new FormationSlot(PlayerPosition.GK, 0.045f, 0f));

            switch (id)
            {
                case FormationId.F433:
                    slots.Add(new FormationSlot(PlayerPosition.LB, 0.19f, -0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, -0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, 0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.RB, 0.19f, 0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CDM, 0.33f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.41f, -0.36f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.41f, 0.36f));
                    slots.Add(new FormationSlot(PlayerPosition.LW, 0.63f, -0.74f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.68f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.RW, 0.63f, 0.74f));
                    break;

                case FormationId.F442:
                    slots.Add(new FormationSlot(PlayerPosition.LB, 0.19f, -0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, -0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, 0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.RB, 0.19f, 0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.LW, 0.44f, -0.74f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.40f, -0.25f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.40f, 0.25f));
                    slots.Add(new FormationSlot(PlayerPosition.RW, 0.44f, 0.74f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.66f, -0.18f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.66f, 0.18f));
                    break;

                case FormationId.F4231:
                    slots.Add(new FormationSlot(PlayerPosition.LB, 0.19f, -0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, -0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, 0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.RB, 0.19f, 0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CDM, 0.31f, -0.2f));
                    slots.Add(new FormationSlot(PlayerPosition.CDM, 0.31f, 0.2f));
                    slots.Add(new FormationSlot(PlayerPosition.CAM, 0.52f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.LW, 0.58f, -0.68f));
                    slots.Add(new FormationSlot(PlayerPosition.RW, 0.58f, 0.68f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.69f, 0f));
                    break;

                case FormationId.F352:
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.15f, -0.32f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.14f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.15f, 0.32f));
                    slots.Add(new FormationSlot(PlayerPosition.LB, 0.3f, -0.78f));
                    slots.Add(new FormationSlot(PlayerPosition.RB, 0.3f, 0.78f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.36f, -0.3f));
                    slots.Add(new FormationSlot(PlayerPosition.CDM, 0.3f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.36f, 0.3f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.68f, -0.16f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.68f, 0.16f));
                    break;

                case FormationId.F4141:
                    slots.Add(new FormationSlot(PlayerPosition.LB, 0.19f, -0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, -0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.CB, 0.155f, 0.26f));
                    slots.Add(new FormationSlot(PlayerPosition.RB, 0.19f, 0.72f));
                    slots.Add(new FormationSlot(PlayerPosition.CDM, 0.28f, 0f));
                    slots.Add(new FormationSlot(PlayerPosition.LW, 0.46f, -0.7f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.42f, -0.24f));
                    slots.Add(new FormationSlot(PlayerPosition.CM, 0.42f, 0.24f));
                    slots.Add(new FormationSlot(PlayerPosition.RW, 0.46f, 0.7f));
                    slots.Add(new FormationSlot(PlayerPosition.ST, 0.68f, 0f));
                    break;
            }

            return slots;
        }

        public static string DisplayName(FormationId id)
        {
            switch (id)
            {
                case FormationId.F433: return "4-3-3";
                case FormationId.F442: return "4-4-2";
                case FormationId.F4231: return "4-2-3-1";
                case FormationId.F352: return "3-5-2";
                case FormationId.F4141: return "4-1-4-1";
                default: return id.ToString();
            }
        }

        /// <summary>
        /// Converts a formation slot into a world position. Team side 0 attacks +X, team side 1 attacks -X,
        /// so the away side mirrors both axes.
        /// </summary>
        public static Vector3 ToWorld(FormationSlot slot, int teamSide, float depthOffset = 0f, float widthScale = 1f)
        {
            float depth = Mathf.Clamp01(slot.depth + depthOffset);
            float width = slot.width * widthScale;

            float x = -GameConstants.HalfLength + depth * GameConstants.PitchLength;
            float z = width * GameConstants.HalfWidth;

            return teamSide == 0 ? new Vector3(x, 0f, z) : new Vector3(-x, 0f, -z);
        }
    }
}
