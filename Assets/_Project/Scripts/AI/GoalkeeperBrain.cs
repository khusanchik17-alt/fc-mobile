using UF.Core;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.AI
{
    /// <summary>
    /// Goalkeeper behaviour: narrow-angle positioning, rushing loose balls in the box, diving at
    /// shots and distributing after a save.
    /// </summary>
    public static class GoalkeeperBrain
    {
        private const float MaxLateral = 3.1f;
        private const float MinDepth = 0.7f;
        private const float MaxDepth = 5.2f;

        public static void Tick(PlayerAgent goalkeeper, MatchEngine match, float deltaTime)
        {
            Vector3 ownGoal = match.OwnGoal(goalkeeper.TeamIndex);
            Vector3 ball = match.Ball.Position;

            if (goalkeeper.HasBall)
            {
                goalkeeper.Stop(deltaTime);
                goalkeeper.FaceTowards(match.AttackGoal(goalkeeper.TeamIndex));
                if (!match.IsShootout)
                {
                    match.DistributeFromGoalkeeper(goalkeeper, deltaTime);
                }
                return;
            }

            if (match.IsPenaltyActive)
            {
                goalkeeper.Stop(deltaTime);
                goalkeeper.FaceTowards(match.Ball.Position);
                return;
            }

            if (match.TryGetSavePoint(goalkeeper.TeamIndex, out Vector3 savePoint))
            {
                Vector3 toSave = savePoint - goalkeeper.Position;
                toSave.y = 0f;
                goalkeeper.MoveTowards(savePoint, true, deltaTime, match.AiSpeedScale(goalkeeper.TeamIndex));

                if (!goalkeeper.Animator.IsBusy)
                {
                    float direction = toSave.sqrMagnitude > 0.01f ? Mathf.Sign(toSave.z) : 1f;
                    goalkeeper.PlayAction(PlayerAction.Dive, 0.9f, direction);
                }

                return;
            }

            bool ballInBox = match.IsInsidePenaltyArea(ball, goalkeeper.TeamIndex);
            float ballDistance = Vector3.Distance(ball, goalkeeper.Position);
            float ballSpeed = match.Ball.Velocity.magnitude;

            if (ballInBox && match.BallOwner == null && ballSpeed < 7f && ballDistance < 10f)
            {
                goalkeeper.MoveTowards(ball, true, deltaTime, match.AiSpeedScale(goalkeeper.TeamIndex));
                return;
            }

            float inward = goalkeeper.TeamIndex == 0 ? 1f : -1f;
            Vector3 toBall = ball - ownGoal;
            toBall.y = 0f;

            float distanceToGoal = toBall.magnitude;
            float depth = Mathf.Clamp(1.1f + distanceToGoal * 0.055f, MinDepth, MaxDepth);
            Vector3 directionToBall = distanceToGoal > 0.01f ? toBall / distanceToGoal : Vector3.forward;

            Vector3 target = ownGoal + directionToBall * depth;
            target.z = Mathf.Clamp(target.z, -MaxLateral, MaxLateral);
            target.x = ownGoal.x + inward * depth;

            goalkeeper.MoveTowards(target, false, deltaTime, match.AiSpeedScale(goalkeeper.TeamIndex));

            if (distanceToGoal < 22f)
            {
                goalkeeper.FaceTowards(ball);
            }
        }
    }
}
