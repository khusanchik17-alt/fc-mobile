using System;
using System.Collections;
using System.Collections.Generic;
using UF.AI;
using UF.Core;
using UF.Data;
using UF.Rendering;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    /// <summary>
    /// Owns the simulation: players, ball, possession, clock and rules. Split across partial files
    /// so the core loop, officiating and restart logic stay readable.
    /// </summary>
    public sealed partial class MatchEngine : MonoBehaviour
    {
        private static readonly FormationSlot[] OneVsOneSlots =
        {
            new FormationSlot(PlayerPosition.GK, 0.045f, 0f),
            new FormationSlot(PlayerPosition.ST, 0.52f, 0f)
        };

        private readonly List<PlayerAgent> players = new List<PlayerAgent>(22);
        private readonly TeamState[] teams = new TeamState[2];
        private readonly int[] shootoutScore = new int[2];
        private readonly int[] shootoutTaken = new int[2];

        private PlayerAgent controlledPlayer;
        private PlayerAgent lastTouchPlayer;
        private int lastTouchTeam = -1;
        private Vector3 userInput = Vector3.zero;
        private bool userSprint;
        private float switchCooldown;
        private float penaltyCountdown;
        private bool shootoutMode;
        private int shootoutNextTeam;

        public MatchConfig Config { get; private set; }
        public Ball Ball { get; private set; }
        public PlayerAgent BallOwner { get; private set; }
        public int OwnerTeam => BallOwner != null ? BallOwner.TeamIndex : -1;
        public MatchPhase Phase { get; private set; } = MatchPhase.Idle;
        public MatchClock Clock { get; private set; }
        public RestartManager Restarts { get; private set; }
        public IReadOnlyList<PlayerAgent> Players => players;
        public TeamState[] Teams => teams;
        public int[] Score { get; } = new int[2];
        public PlayerAgent ControlledPlayer => controlledPlayer;
        public PlayerAgent LastTouchPlayer => lastTouchPlayer;
        public int LastTouchTeam => lastTouchTeam;
        public int UserTeamIndex => Config != null ? Config.UserTeamIndex : -1;
        public bool IsShootout => shootoutMode;
        public int[] ShootoutScore => shootoutScore;
        public int[] ShootoutTaken => shootoutTaken;
        public bool IsPenaltyActive { get; private set; }
        public bool IsNetworkSimulated { get; private set; }
        public Vector3 PenaltyAim { get; set; }
        public float MatchMinute => Clock != null ? Clock.MatchMinutes : 0f;
        public bool HasUserTeam => UserTeamIndex >= 0;
        public bool IsOneVsOne => Config != null && Config.IsOneVsOne;

        public event Action<int, PlayerAgent, bool> GoalScored;
        public event Action<MatchPhase> PhaseChanged;
        public event Action<int, int> ScoreChanged;
        public event Action<PlayerAgent, CardType> CardIssued;
        public event Action<string> NoticeRaised;
        public event Action<int> PossessionChanged;
        public event Action MatchFinished;
        public event Action<int, bool> ShootoutKickResolved;
        public event Action<int, PlayerAgent, PlayerDefinition> PlayerSubstituted;

        public void SetNetworkSimulated(bool enabled)
        {
            IsNetworkSimulated = enabled;
        }

        public void Initialize(MatchConfig config, Ball ball)
        {
            Config = config;
            if (Ball != null)
            {
                Ball.Deflected -= OnBallDeflected;
            }

            Ball = ball;
            if (Ball != null)
            {
                Ball.Deflected += OnBallDeflected;
            }

            players.Clear();
            ResetNetworkState();
            Score[0] = 0;
            Score[1] = 0;
            shootoutScore[0] = 0;
            shootoutScore[1] = 0;
            shootoutTaken[0] = 0;
            shootoutTaken[1] = 0;
            shootoutMode = false;
            IsPenaltyActive = false;
            BallOwner = null;
            controlledPlayer = null;
            lastTouchPlayer = null;
            lastTouchTeam = -1;
            for (int side = 0; side < savePending.Length; side++)
            {
                savePending[side] = false;
                saveTimer[side] = 0f;
            }

            for (int side = 0; side < 2; side++)
            {
                TeamDefinition definition = side == 0 ? config.Home : config.Away;
                TeamState team = new TeamState { Definition = definition, Side = side };
                teams[side] = team;
                List<PlayerDefinition> fullLineup = SquadSelector.PickLineup(definition, definition.formation);
                if (config.IsOneVsOne)
                {
                    team.Lineup.Add(fullLineup[0]);
                    team.Lineup.Add(SelectOneVsOneOutfield(fullLineup));
                    team.Bench.Clear();
                    team.SubsLeft = 0;
                }
                else
                {
                    team.Lineup.AddRange(fullLineup);
                    team.Bench.Clear();
                    team.Bench.AddRange(SquadSelector.PickBench(definition, team.Lineup, 7));
                    team.SubsLeft = 3;
                }
            }

            CreatePlayers();
            Clock = new MatchClock(config.Settings);
            Clock.HalfChanged += OnHalfChanged;
            Clock.FullTimeReached += OnFullTimeReached;
            Restarts = new RestartManager(this);
            SetPhase(MatchPhase.PreMatch);
        }

        private static PlayerDefinition SelectOneVsOneOutfield(List<PlayerDefinition> lineup)
        {
            PlayerDefinition best = null;
            int bestScore = int.MinValue;
            PlayerPosition[] attackingPositions = PlayerDefinition.AttackingPositions;

            for (int i = 0; i < lineup.Count; i++)
            {
                PlayerDefinition candidate = lineup[i];
                if (candidate == null || candidate.IsGoalkeeper)
                {
                    continue;
                }

                int score = candidate.rating * 2 + candidate.shooting + candidate.pace;
                if (Array.IndexOf(attackingPositions, candidate.position) >= 0)
                {
                    score += 80;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private void CreatePlayers()
        {
            for (int side = 0; side < 2; side++)
            {
                TeamState team = teams[side];
                IReadOnlyList<FormationSlot> slots = IsOneVsOne
                    ? OneVsOneSlots
                    : FormationCatalog.Get(team.Definition.formation);
                Material[] materials = MaterialLibrary.Instance.GetPlayerMaterials(team.Definition);

                for (int i = 0; i < slots.Count && i < team.Lineup.Count; i++)
                {
                    GameObject playerObject = new GameObject("Player_" + team.Lineup[i].number);
                    playerObject.transform.SetParent(transform, false);
                    PlayerAgent agent = playerObject.AddComponent<PlayerAgent>();
                    agent.Initialize(team.Lineup[i], side, i, slots[i], team.Definition, materials);
                    agent.SetShadows(Config.Settings == null || Config.Settings.qualityTier != QualityTier.Low);

                    Vector3 spawn = FormationCatalog.ToWorld(slots[i], side);
                    spawn.y = 0f;
                    agent.Teleport(spawn);

                    team.Players.Add(agent);
                    players.Add(agent);

                    if (slots[i].position == PlayerPosition.GK || team.Lineup[i].IsGoalkeeper)
                    {
                        team.Goalkeeper = agent;
                    }
                }

                team.Brain = new TeamBrain(team);
                for (int i = 0; i < team.Players.Count; i++)
                {
                    team.Players[i].Brain = new PlayerBrain(team.Players[i], team.Brain);
                }
            }

            if (HasUserTeam && teams[UserTeamIndex].Players.Count > 0)
            {
                PlayerAgent initialPlayer = IsOneVsOne
                    ? FindOutfieldPlayer(teams[UserTeamIndex])
                    : teams[UserTeamIndex].Players[Mathf.Min(9, teams[UserTeamIndex].Players.Count - 1)];
                SetControlledPlayer(initialPlayer);
            }
        }

        private static PlayerAgent FindOutfieldPlayer(TeamState team)
        {
            for (int i = 0; i < team.Players.Count; i++)
            {
                if (!team.Players[i].IsGoalkeeper)
                {
                    return team.Players[i];
                }
            }

            return team.Players.Count > 0 ? team.Players[0] : null;
        }

        public void StartMatch()
        {
            if (Config == null)
            {
                return;
            }

            Ball.ResetTo(new Vector3(0f, GameConstants.BallRadius, 0f));
            Clock.Start();
            SetPhase(MatchPhase.KickOff);
            Restarts.KickOff(0);
        }

        private void FixedUpdate()
        {
            if (IsNetworkSimulated)
            {
                return;
            }

            TickSimulation(Time.fixedDeltaTime);
        }

        public void TickSimulation(float deltaTime)
        {
            if (Config == null || Phase == MatchPhase.Idle || Phase == MatchPhase.FullTime)
            {
                return;
            }

            if (Clock != null)
            {
                Clock.Tick(deltaTime);
            }

            bool simulating = Phase == MatchPhase.InPlay || Phase == MatchPhase.OutOfPlay || Phase == MatchPhase.KickOff;
            if (simulating)
            {
                UpdateTeamAI(deltaTime);
                UpdateSubstitutions(deltaTime);
                UpdatePossession(deltaTime);
                ResolvePlayerOverlaps(deltaTime);
                UpdateShotResolution(deltaTime);
                CheckBoundaries();
                UpdateStatistics(deltaTime);
                UpdateControlledPlayer(deltaTime);
            }

            if (Restarts != null)
            {
                Restarts.Tick(deltaTime);
            }

            TickPenalty(deltaTime);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerAgent agent = players[i];
                if (agent != null && agent.IsActive)
                {
                    agent.UpdateVisuals(deltaTime, Ball != null ? Ball.Position : Vector3.zero, true);
                }
            }
        }

        private void UpdateTeamAI(float deltaTime)
        {
            for (int side = 0; side < 2; side++)
            {
                TeamState team = teams[side];
                if (team == null || team.Brain == null)
                {
                    continue;
                }

                team.Brain.RefreshRoles(this, deltaTime);

                for (int i = 0; i < team.Players.Count; i++)
                {
                    PlayerAgent agent = team.Players[i];
                    if (agent.Brain != null)
                    {
                        agent.Brain.Tick(this, deltaTime);
                    }
                }
            }
        }

        private void UpdatePossession(float deltaTime)
        {
            if (Ball == null)
            {
                return;
            }

            if (BallOwner != null)
            {
                if (!BallOwner.IsActive || BallOwner.SentOff)
                {
                    BallOwner.HasBall = false;
                    BallOwner = null;
                    return;
                }

                Vector3 forward = BallOwner.transform.forward;
                float speed = BallOwner.Speed;
                Vector3 dribbleTarget = BallOwner.Position + forward * ((0.55f + speed * 0.06f) * (1f + BallOwner.SkillTimer * 1.3f));
                dribbleTarget.y = GameConstants.BallRadius;
                Ball.UpdateHeldPosition(dribbleTarget, deltaTime);
                BallOwner.HasBall = true;
                return;
            }

            if (Ball.IsHeld || Phase != MatchPhase.InPlay)
            {
                return;
            }

            Vector3 ballPosition = Ball.Position;
            if (ballPosition.y > 1.35f || Ball.Speed > 17f)
            {
                return;
            }

            PlayerAgent best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerAgent agent = players[i];
                if (!agent.IsActive || agent.SentOff || agent.IsStunned || agent.ActionCooldown > 0f)
                {
                    continue;
                }

                if (shootoutMode && !agent.IsGoalkeeper)
                {
                    continue;
                }

                float radius = agent.IsGoalkeeper && IsInsidePenaltyArea(ballPosition, agent.TeamIndex)
                    ? 1.9f
                    : GameConstants.ControlRadius;

                float distance = Vector3.Distance(agent.Position, ballPosition);
                if (distance < radius && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = agent;
                }
            }

            if (best != null)
            {
                if (lastTouchTeam == best.TeamIndex && best.OffsideFlag)
                {
                    CommitOffside(best);
                    return;
                }

                TakePossession(best);
            }
        }

        private void ResolvePlayerOverlaps(float deltaTime)
        {
            const float MinimumDistance = 0.85f;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerAgent first = players[i];
                if (!first.IsActive)
                {
                    continue;
                }

                for (int j = i + 1; j < players.Count; j++)
                {
                    PlayerAgent second = players[j];
                    if (!second.IsActive)
                    {
                        continue;
                    }

                    Vector3 delta = second.Position - first.Position;
                    delta.y = 0f;
                    float distance = delta.magnitude;

                    if (distance > MinimumDistance || distance < 0.0001f)
                    {
                        continue;
                    }

                    Vector3 push = delta / distance * (MinimumDistance - distance) * 0.5f;
                    first.transform.position -= push;
                    second.transform.position += push;
                }
            }
        }

        private void UpdateStatistics(float deltaTime)
        {
            if (BallOwner != null)
            {
                teams[BallOwner.TeamIndex].PossessionSeconds += deltaTime;
            }
        }

        private void UpdateControlledPlayer(float deltaTime)
        {
            if (!HasUserTeam)
            {
                return;
            }

            if (shootoutMode)
            {
                return;
            }

            TickShotCharge(deltaTime);
            switchCooldown -= deltaTime;

            if (BallOwner != null && BallOwner.TeamIndex == UserTeamIndex)
            {
                SetControlledPlayer(BallOwner);
            }
            else if (Config.Settings.autoSwitch && switchCooldown <= 0f &&
                     !(IsOneVsOne && controlledPlayer != null && controlledPlayer.IsGoalkeeper))
            {
                PlayerAgent nearest = NearestPlayerToBall(UserTeamIndex, false);
                if (nearest != null && nearest != controlledPlayer)
                {
                    SetControlledPlayer(nearest);
                    switchCooldown = 0.45f;
                }
            }

            if (controlledPlayer == null || !controlledPlayer.IsActive)
            {
                PlayerAgent fallback = NearestPlayerToBall(UserTeamIndex, IsOneVsOne);
                if (fallback != null)
                {
                    SetControlledPlayer(fallback);
                }

                return;
            }

            if (IsPenaltyActive)
            {
                return;
            }

            if (controlledPlayer.IsUserControlled)
            {
                if (userInput.sqrMagnitude > 0.01f)
                {
                    controlledPlayer.MoveInDirection(userInput, userSprint, deltaTime);
                }
                else
                {
                    controlledPlayer.Stop(deltaTime);
                }
            }
        }

        public void SetControlledPlayer(PlayerAgent agent)
        {
            if (agent == null || agent == controlledPlayer)
            {
                return;
            }

            if (controlledPlayer != null)
            {
                controlledPlayer.IsUserControlled = false;
                controlledPlayer.SetSelected(false);
            }

            controlledPlayer = agent;
            agent.IsUserControlled = true;
            agent.CreateSelectionRing(MaterialLibrary.Instance.RingMaterial, new Color(0.27f, 0.85f, 1f, 0.9f));
            agent.SetSelected(true);
        }

        public void SwitchPlayer()
        {
            if (!HasUserTeam)
            {
                return;
            }

            PlayerAgent best = null;
            float bestDistance = float.MaxValue;
            Vector3 ballPosition = Ball.Position;

            for (int i = 0; i < teams[UserTeamIndex].Players.Count; i++)
            {
                PlayerAgent agent = teams[UserTeamIndex].Players[i];
                if (!agent.IsActive || agent == controlledPlayer || (agent.IsGoalkeeper && !IsOneVsOne))
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(agent.Position - ballPosition);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = agent;
                }
            }

            if (best != null)
            {
                SetControlledPlayer(best);
                switchCooldown = 0.6f;
            }
        }

        public void SetUserInput(Vector3 direction, bool sprint)
        {
            userInput = direction;
            userSprint = sprint;
        }

        public void SetPhase(MatchPhase phase)
        {
            if (Phase == phase)
            {
                return;
            }

            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        public void RaiseNotice(string message)
        {
            NoticeRaised?.Invoke(message);
        }

        public TeamState GetTeam(int side)
        {
            return side < 0 || side > 1 ? null : teams[side];
        }

        public bool IsUserTeam(int teamIndex)
        {
            return HasUserTeam && teamIndex == UserTeamIndex;
        }

        /// <summary>Normalised difficulty used to scale AI reactions and accuracy.</summary>
        public float AiDifficulty01(int teamIndex)
        {
            if (Config == null || IsUserTeam(teamIndex))
            {
                return 0.5f;
            }

            if (IsOneVsOne)
            {
                switch (Config.Settings.oneVsOneDifficulty)
                {
                    case OneVsOneDifficulty.Easy:
                        return 0.2f;
                    case OneVsOneDifficulty.Hard:
                        return 0.85f;
                    default:
                        return 0.5f;
                }
            }

            return Mathf.Clamp01((int)Config.Settings.difficulty / 4f);
        }

        public float AiDecisionScale(int teamIndex)
        {
            return IsUserTeam(teamIndex) ? 1f : Mathf.Lerp(1.25f, 0.8f, AiDifficulty01(teamIndex));
        }

        public float AiAccuracyBonus(int teamIndex)
        {
            if (IsOneVsOne && !IsUserTeam(teamIndex))
            {
                switch (Config.Settings.oneVsOneDifficulty)
                {
                    case OneVsOneDifficulty.Easy:
                        return -0.025f;
                    case OneVsOneDifficulty.Hard:
                        return 0.03f;
                    default:
                        return 0f;
                }
            }

            return IsUserTeam(teamIndex) ? 0f : Mathf.Lerp(-0.01f, 0.05f, AiDifficulty01(teamIndex));
        }

        public float AiSpeedScale(int teamIndex)
        {
            if (!IsOneVsOne || IsUserTeam(teamIndex))
            {
                return 1f;
            }

            switch (Config.Settings.oneVsOneDifficulty)
            {
                case OneVsOneDifficulty.Easy:
                    return 0.9f;
                case OneVsOneDifficulty.Hard:
                    return 1f;
                default:
                    return 0.97f;
            }
        }

        public Vector3 AttackGoal(int teamIndex)
        {
            return teamIndex == 0
                ? new Vector3(GameConstants.HalfLength, 0f, 0f)
                : new Vector3(-GameConstants.HalfLength, 0f, 0f);
        }

        public Vector3 OwnGoal(int teamIndex)
        {
            return teamIndex == 0
                ? new Vector3(-GameConstants.HalfLength, 0f, 0f)
                : new Vector3(GameConstants.HalfLength, 0f, 0f);
        }

        public Vector3 GoalCenter(int teamIndex)
        {
            Vector3 goal = AttackGoal(teamIndex);
            return new Vector3(goal.x, GameConstants.GoalHeight * 0.5f, 0f);
        }

        public bool IsInsidePenaltyArea(Vector3 position, int defendingTeam)
        {
            float goalLine = defendingTeam == 0 ? -GameConstants.HalfLength : GameConstants.HalfLength;
            float depth = Mathf.Abs(position.x - goalLine);
            return depth <= GameConstants.PenaltyAreaDepth && Mathf.Abs(position.z) <= GameConstants.PenaltyAreaHalfWidth;
        }

        public PlayerAgent NearestPlayerToBall(int teamIndex, bool includeGoalkeeper)
        {
            Vector3 ballPosition = Ball.Position;
            PlayerAgent best = null;
            float bestDistance = float.MaxValue;

            List<PlayerAgent> list = teamIndex < 0 ? players : teams[teamIndex].Players;
            for (int i = 0; i < list.Count; i++)
            {
                PlayerAgent agent = list[i];
                if (!agent.IsActive || agent.SentOff)
                {
                    continue;
                }

                if (!includeGoalkeeper && agent.IsGoalkeeper)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(agent.Position - ballPosition);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = agent;
                }
            }

            return best;
        }

        public PlayerAgent NearestOpponent(Vector3 point, int teamIndex)
        {
            TeamState opponent = teams[1 - teamIndex];
            PlayerAgent best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < opponent.Players.Count; i++)
            {
                PlayerAgent agent = opponent.Players[i];
                if (!agent.IsActive || agent.SentOff)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(agent.Position - point);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = agent;
                }
            }

            return best;
        }

        public float NearestOpponentDistance(Vector3 point, int teamIndex)
        {
            PlayerAgent opponent = NearestOpponent(point, teamIndex);
            return opponent != null ? Vector3.Distance(opponent.Position, point) : 99f;
        }

        public bool IsPassLaneClear(Vector3 from, Vector3 to, float radius)
        {
            int passingTeam = BallOwner != null ? BallOwner.TeamIndex : 0;
            return IsPassLaneClear(from, to, radius, passingTeam);
        }

        public bool IsPassLaneClear(Vector3 from, Vector3 to, float radius, int passingTeam)
        {
            Vector3 segment = to - from;
            segment.y = 0f;
            float length = segment.magnitude;
            if (length < 0.5f)
            {
                return true;
            }

            Vector3 direction = segment / length;
            TeamState opponent = teams[1 - passingTeam];

            for (int i = 0; i < opponent.Players.Count; i++)
            {
                PlayerAgent agent = opponent.Players[i];
                if (!agent.IsActive)
                {
                    continue;
                }

                Vector3 toAgent = agent.Position - from;
                toAgent.y = 0f;
                float projection = Vector3.Dot(toAgent, direction);
                if (projection < 0.5f || projection > length - 0.5f)
                {
                    continue;
                }

                float perpendicular = (toAgent - direction * projection).magnitude;
                if (perpendicular < radius)
                {
                    return false;
                }
            }

            return true;
        }

        public float OffsideLine(int teamIndex)
        {
            TeamState opponent = teams[1 - teamIndex];
            float direction = teamIndex == 0 ? 1f : -1f;
            float best = -GameConstants.HalfLength;
            float second = -GameConstants.HalfLength;

            for (int i = 0; i < opponent.Players.Count; i++)
            {
                PlayerAgent agent = opponent.Players[i];
                if (!agent.IsActive)
                {
                    continue;
                }

                float depth = agent.Position.x * direction;
                if (depth > best)
                {
                    second = best;
                    best = depth;
                }
                else if (depth > second)
                {
                    second = depth;
                }
            }

            float ballDepth = Ball.Position.x * direction;
            return Mathf.Max(second, ballDepth, 0f);
        }

        public float SpaceBehind(PlayerAgent receiver, int teamIndex)
        {
            float direction = teamIndex == 0 ? 1f : -1f;
            float line = OffsideLine(teamIndex);
            float receiverDepth = receiver.Position.x * direction;
            float behind = Mathf.Max(0f, line - receiverDepth);
            float toGoal = Mathf.Max(0f, GameConstants.HalfLength - line);
            return behind * 0.7f + toGoal * 0.3f;
        }

        public void TakePossession(PlayerAgent agent)
        {
            if (agent == null || Ball == null)
            {
                return;
            }

            if (BallOwner != null && BallOwner != agent)
            {
                BallOwner.HasBall = false;
            }

            BallOwner = agent;
            agent.HasBall = true;
            agent.KickCharge = 0f;
            goalkeeperDistributionTimer = 0f;
            Ball.TakePossession();
            lastTouchPlayer = agent;
            lastTouchTeam = agent.TeamIndex;
            PossessionChanged?.Invoke(agent.TeamIndex);
        }

        public void ReleaseBall(PlayerAgent agent, Vector3 velocity, Vector3 spin)
        {
            if (agent != null)
            {
                agent.HasBall = false;
            }

            if (BallOwner == agent)
            {
                BallOwner = null;
            }

            Ball.ReleasePossession(velocity, spin, agent != null && agent.Rig != null ? agent.Rig.BodyCollider : null);
            lastTouchPlayer = agent;
            lastTouchTeam = agent != null ? agent.TeamIndex : lastTouchTeam;
        }

        private void OnBallDeflected(Collision collision)
        {
            if (Ball == null || Ball.IsHeld || BallOwner != null || collision == null || collision.collider == null)
            {
                return;
            }

            PlayerAgent agent = collision.collider.GetComponentInParent<PlayerAgent>();
            if (agent != null && agent.IsActive)
            {
                lastTouchPlayer = agent;
                lastTouchTeam = agent.TeamIndex;
            }
        }

        private void OnHalfChanged(int half)
        {
            SetPhase(MatchPhase.HalfTime);
            RaiseNotice("Half Time");
            StartCoroutine(HalfTimeRoutine());
        }

        private IEnumerator HalfTimeRoutine()
        {
            yield return new WaitForSeconds(3.5f);
            if (Clock != null)
            {
                Clock.BeginSecondHalf();
            }

            Restarts.KickOff(1);
        }

        private void OnFullTimeReached()
        {
            if (shootoutMode)
            {
                return;
            }

            if (Config != null && !Config.AllowDraws && Score[0] == Score[1])
            {
                StartShootout();
                return;
            }

            SetPhase(MatchPhase.FullTime);
            Clock.Pause();
            RaiseNotice(Score[0] == Score[1] ? "Full Time - Draw" : "Full Time");
            MatchFinished?.Invoke();
        }

        public void FinishMatch()
        {
            if (Clock != null)
            {
                Clock.Pause();
            }

            SetPhase(MatchPhase.FullTime);
            MatchFinished?.Invoke();
        }

        public void DestroyMatch()
        {
            StopAllCoroutines();

            if (Ball != null)
            {
                Ball.Deflected -= OnBallDeflected;
            }

            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null)
                {
                    Destroy(players[i].gameObject);
                }
            }

            players.Clear();
            BallOwner = null;
            controlledPlayer = null;
        }
    }
}
