using System;
using UF.Core;
using UF.Data;
using UF.Rendering;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    /// <summary>
    /// Substitution rules: three per side, a replaced player cannot return, and a goalkeeper may
    /// only be replaced by another goalkeeper. AI sides rotate tired outfielders automatically
    /// after the hour mark, while the user can request a change for the controlled player.
    /// </summary>
    public sealed partial class MatchEngine
    {
        private float substitutionCheckTimer;

        public bool SubstitutePlayer(PlayerAgent outgoing, PlayerDefinition incoming)
        {
            if (outgoing == null || incoming == null || !outgoing.IsActive || outgoing.SentOff)
            {
                return false;
            }

            if (IsPenaltyActive || shootoutMode)
            {
                return false;
            }

            if (Restarts != null && Restarts.IsPending && (outgoing == Restarts.Taker || outgoing == Restarts.PenaltyTaker))
            {
                return false;
            }

            TeamState team = teams[outgoing.TeamIndex];
            if (team == null || team.SubsLeft <= 0 || !team.Bench.Contains(incoming))
            {
                return false;
            }

            if (outgoing.IsGoalkeeper != incoming.IsGoalkeeper)
            {
                return false;
            }

            for (int i = 0; i < team.Players.Count; i++)
            {
                if (team.Players[i] != null && team.Players[i].Definition == incoming)
                {
                    return false;
                }
            }

            team.SubsLeft--;
            team.Bench.Remove(incoming);

            GameObject playerObject = new GameObject("Player_" + incoming.number);
            playerObject.transform.SetParent(transform, false);
            PlayerAgent replacement = playerObject.AddComponent<PlayerAgent>();
            Material[] materials = MaterialLibrary.Instance.GetPlayerMaterials(team.Definition);
            replacement.Initialize(incoming, outgoing.TeamIndex, outgoing.SlotIndex, outgoing.Slot, team.Definition, materials);
            replacement.Teleport(outgoing.Position);
            replacement.FaceDirection(outgoing.transform.forward);
            replacement.Rest();

            int teamIndex = team.Players.IndexOf(outgoing);
            if (teamIndex >= 0)
            {
                team.Players[teamIndex] = replacement;
            }

            int globalIndex = players.IndexOf(outgoing);
            if (globalIndex >= 0)
            {
                players[globalIndex] = replacement;
            }

            replacement.Brain = new UF.AI.PlayerBrain(replacement, team.Brain);
            if (outgoing.IsGoalkeeper)
            {
                team.Goalkeeper = replacement;
            }

            bool hadBall = BallOwner == outgoing;
            outgoing.HasBall = false;
            outgoing.IsUserControlled = false;
            outgoing.SetActive(false);

            if (hadBall)
            {
                BallOwner = null;
                TakePossession(replacement);
            }

            if (controlledPlayer == outgoing)
            {
                SetControlledPlayer(replacement);
            }

            RaiseNotice("Substitution - " + team.Name + ": " + incoming.playerName + " replaces " + outgoing.Definition.playerName);
            PlayerSubstituted?.Invoke(outgoing.TeamIndex, replacement, incoming);
            return true;
        }

        public void RequestSubstitution()
        {
            if (!HasUserTeam || controlledPlayer == null)
            {
                return;
            }

            PlayerDefinition replacement = FindBenchReplacement(teams[UserTeamIndex], controlledPlayer);
            if (replacement == null)
            {
                RaiseNotice("No substitution available");
                return;
            }

            SubstitutePlayer(controlledPlayer, replacement);
        }

        private void UpdateSubstitutions(float deltaTime)
        {
            substitutionCheckTimer -= deltaTime;
            if (substitutionCheckTimer > 0f)
            {
                return;
            }

            substitutionCheckTimer = 2f;
            if (Clock == null || Clock.MatchMinutes < 55f || Phase == MatchPhase.GoalCelebration)
            {
                return;
            }

            if (IsPenaltyActive || shootoutMode)
            {
                return;
            }

            for (int side = 0; side < 2; side++)
            {
                TeamState team = teams[side];
                if (team == null || team.SubsLeft <= 0 || team.Bench.Count == 0)
                {
                    continue;
                }

                if (IsUserTeam(side) && (!Config.Settings.autoSubs || controlledPlayer == null))
                {
                    continue;
                }

                PlayerAgent tired = FindTiredPlayer(team);
                if (tired == null && team.Goalkeeper != null && team.Goalkeeper.Stamina < 0.3f)
                {
                    tired = team.Goalkeeper;
                }

                if (tired == null)
                {
                    continue;
                }

                if (Restarts != null && Restarts.IsPending && (tired == Restarts.Taker || tired == Restarts.PenaltyTaker))
                {
                    continue;
                }

                if (IsUserTeam(side) && tired == controlledPlayer && tired.Stamina > 0.25f)
                {
                    continue;
                }

                PlayerDefinition replacement = FindBenchReplacement(team, tired);
                if (replacement != null)
                {
                    SubstitutePlayer(tired, replacement);
                }
            }
        }

        private PlayerAgent FindTiredPlayer(TeamState team)
        {
            PlayerAgent best = null;
            float lowestStamina = 0.58f;

            for (int i = 0; i < team.Players.Count; i++)
            {
                PlayerAgent agent = team.Players[i];
                if (!agent.IsActive || agent.SentOff || agent.IsGoalkeeper)
                {
                    continue;
                }

                if (agent.Stamina < lowestStamina)
                {
                    lowestStamina = agent.Stamina;
                    best = agent;
                }
            }

            return best;
        }

        private PlayerDefinition FindBenchReplacement(TeamState team, PlayerAgent outgoing)
        {
            PlayerDefinition best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < team.Bench.Count; i++)
            {
                PlayerDefinition candidate = team.Bench[i];
                if (candidate == null || candidate.IsGoalkeeper != outgoing.IsGoalkeeper)
                {
                    continue;
                }

                float score = SquadSelector.FitScore(candidate, outgoing.Slot.position) * 100f + candidate.rating;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
