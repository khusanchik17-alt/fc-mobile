using System.Collections;
using UF.Core;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    public sealed partial class MatchEngine
    {
        private float shootoutKickTimer;
        private bool shootoutKickResolved;

        /// <summary>Detects goals, corners, goal kicks and throw-ins from the ball position.</summary>
        private void CheckBoundaries()
        {
            if (Phase != MatchPhase.InPlay || Ball == null)
            {
                return;
            }

            Vector3 position = Ball.Position;

            if (Mathf.Abs(position.x) > GameConstants.HalfLength + Ball.Radius)
            {
                bool inGoal = Mathf.Abs(position.z) < GameConstants.GoalHalfWidth - 0.03f &&
                              position.y < GameConstants.GoalHeight - 0.03f;

                if (inGoal)
                {
                    int scoringTeam = position.x > 0 ? 0 : 1;

                    if (shootoutMode)
                    {
                        ResolveShootoutKick(true);
                        return;
                    }

                    PlayerAgent scorer = lastTouchPlayer;
                    bool ownGoal = scorer != null && scorer.TeamIndex != scoringTeam;
                    CommitGoal(scoringTeam, scorer, ownGoal);
                    return;
                }

                if (shootoutMode)
                {
                    ResolveShootoutKick(false);
                    return;
                }

                bool defenderTouchedLast = lastTouchTeam == (position.x > 0 ? 1 : 0);
                if (defenderTouchedLast)
                {
                    int attackingTeam = position.x > 0 ? 0 : 1;
                    teams[attackingTeam].Corners++;
                    Restarts.RequestCorner(attackingTeam, position.z);
                }
                else
                {
                    Restarts.RequestGoalKick(position.x > 0 ? 1 : 0);
                }

                return;
            }

            if (Mathf.Abs(position.z) > GameConstants.HalfWidth + Ball.Radius)
            {
                if (shootoutMode)
                {
                    ResolveShootoutKick(false);
                    return;
                }

                int throwInTeam = lastTouchTeam == 0 ? 1 : 0;
                Vector3 spot = new Vector3(
                    Mathf.Clamp(position.x, -GameConstants.HalfLength + 1.5f, GameConstants.HalfLength - 1.5f),
                    0f,
                    Mathf.Sign(position.z) * (GameConstants.HalfWidth - 0.25f));

                Restarts.RequestThrowIn(spot, throwInTeam);
            }
        }

        private void TickPenalty(float deltaTime)
        {
            if (IsPenaltyActive)
            {
                penaltyCountdown -= deltaTime;
                if (penaltyCountdown <= 0f)
                {
                    TakePenaltyKick();
                }
            }

            if (shootoutMode && shootoutKickTimer > 0f)
            {
                shootoutKickTimer -= deltaTime;
                if (shootoutKickTimer <= 0f)
                {
                    ResolveShootoutKick(false);
                }
            }
        }

        public void BeginPenalty(PlayerAgent taker, bool shootout)
        {
            IsPenaltyActive = true;
            penaltyCountdown = shootout ? 2.6f : 2.2f;
            shootoutKickResolved = false;

            if (shootout)
            {
                shootoutKickTimer = 0f;
            }

            RaiseNotice("Penalty - " + (taker != null ? teams[taker.TeamIndex].Name : string.Empty));
        }

        public void StartShootout()
        {
            if (Config == null)
            {
                return;
            }

            shootoutMode = true;
            shootoutScore[0] = 0;
            shootoutScore[1] = 0;
            shootoutTaken[0] = 0;
            shootoutTaken[1] = 0;
            shootoutKickResolved = false;
            shootoutKickTimer = 0f;
            Clock.Pause();
            SetPhase(MatchPhase.PenaltyShootout);
            BeginShootoutKick(0);
        }

        private void BeginShootoutKick(int team)
        {
            shootoutNextTeam = team;
            shootoutKickResolved = false;
            shootoutKickTimer = 0f;
            Restarts.RequestPenalty(team, true);
        }

        private void ResolveShootoutKick(bool scored)
        {
            if (!shootoutMode || shootoutKickResolved)
            {
                return;
            }

            shootoutKickResolved = true;
            shootoutKickTimer = 0f;
            IsPenaltyActive = false;

            if (scored)
            {
                shootoutScore[shootoutNextTeam]++;
            }

            shootoutTaken[shootoutNextTeam]++;
            ShootoutKickResolved?.Invoke(shootoutNextTeam, scored);
            RaiseNotice(scored ? "Penalty scored!" : "Penalty missed!");

            if (scored && lastTouchPlayer != null)
            {
                lastTouchPlayer.PlayAction(PlayerAction.Celebrate, 1.6f);
            }

            StartCoroutine(AdvanceShootoutRoutine());
        }

        private IEnumerator AdvanceShootoutRoutine()
        {
            yield return new WaitForSeconds(1.9f);

            if (IsShootoutDecided())
            {
                EndShootout();
                yield break;
            }

            BeginShootoutKick(1 - shootoutNextTeam);
        }

        private bool IsShootoutDecided()
        {
            int home = shootoutScore[0];
            int away = shootoutScore[1];
            int homeTaken = shootoutTaken[0];
            int awayTaken = shootoutTaken[1];

            if (homeTaken < 5 || awayTaken < 5)
            {
                int homeRemaining = 5 - homeTaken;
                int awayRemaining = 5 - awayTaken;

                if (home > away + awayRemaining || away > home + homeRemaining)
                {
                    return true;
                }

                return false;
            }

            return home != away;
        }

        private void EndShootout()
        {
            SetPhase(MatchPhase.FullTime);
            Clock.Pause();
            RaiseNotice("Shootout complete");
            MatchFinished?.Invoke();
        }

        public int ShootoutWinner()
        {
            if (!shootoutMode)
            {
                return -1;
            }

            if (shootoutScore[0] == shootoutScore[1])
            {
                return -1;
            }

            return shootoutScore[0] > shootoutScore[1] ? 0 : 1;
        }
    }
}
