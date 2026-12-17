using UF.Core;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Broadcast touchline camera with an FC Mobile-style ball follow, a goal impact shot and a
    /// short cinematic replay camera. The camera only observes the engine; it never mutates it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MatchCamera : MonoBehaviour
    {
        private const float BaseFieldOfView = 40f;
        private const float OneVsOneFieldOfView = 34f;
        private const float OneVsOneWideFieldOfView = 42f;
        private const float GoalFieldOfView = 33f;
        private const float ReplayFieldOfView = 30f;
        private const float GoalEffectDuration = 1.5f;

        private MatchEngine engine;
        private Camera view;
        private Vector3 positionVelocity;
        private Vector3 focus;
        private Vector3 focusVelocity;
        private float goalEffectTimer;
        private float goalShake;
        private Vector3 goalFocus;
        private Vector3 replayFocus;
        private float replayTimer;
        private bool replayActive;

        public bool GoalEffectActive => goalEffectTimer > 0f;
        public bool IsReplaying => replayActive;
        public float ReplayTimeRemaining => replayTimer;
        public Vector3 GoalFocus => goalFocus;
        public Vector3 ReplayFocus => replayFocus;
        public Vector3 FollowFocus => focus;
        public float CurrentFieldOfView => view != null ? view.fieldOfView : 0f;

        private float DefaultFieldOfView => engine != null && engine.IsOneVsOne
            ? OneVsOneFieldOfView
            : BaseFieldOfView;

        public void Bind(MatchEngine match)
        {
            if (engine != null)
            {
                engine.GoalScored -= OnGoalScored;
            }

            engine = match;
            view = GetComponent<Camera>();
            if (view == null)
            {
                view = gameObject.AddComponent<Camera>();
            }

            // Force a perspective projection on mobile. This keeps the stadium, players and ball
            // visibly three-dimensional even if a device restores unusual camera defaults.
            view.orthographic = false;
            view.fieldOfView = DefaultFieldOfView;
            view.nearClipPlane = 0.3f;
            ApplyQuality(engine != null && engine.Config != null && engine.Config.Settings != null
                ? engine.Config.Settings.qualityTier
                : QualityTier.High);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.012f, 0.02f, 0.04f);

            focus = new Vector3(0f, 0.8f, 0f);
            goalEffectTimer = 0f;
            goalShake = 0f;
            replayActive = false;
            replayTimer = 0f;

            if (engine != null)
            {
                engine.GoalScored += OnGoalScored;
            }

            enabled = true;
        }

        public void Unbind()
        {
            if (engine != null)
            {
                engine.GoalScored -= OnGoalScored;
            }

            engine = null;
            goalEffectTimer = 0f;
            replayActive = false;
            replayTimer = 0f;
        }

        private void OnGoalScored(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            Vector3 goal = new Vector3((teamIndex == 0 ? 1f : -1f) * GameConstants.HalfLength, 1.1f, 0f);
            RegisterGoal(teamIndex, scorer != null ? scorer.Position : goal);
        }

        /// <summary>Starts the low goal-line shot used after a goal, regardless of who scored.</summary>
        public void RegisterGoal(int teamIndex, Vector3 focusPoint)
        {
            goalFocus = focusPoint;
            goalFocus.y = Mathf.Max(goalFocus.y, 0.4f);
            goalEffectTimer = GoalEffectDuration;
            goalShake = 1f;
            replayActive = false;
            replayTimer = 0f;
            positionVelocity = Vector3.zero;
            focusVelocity = Vector3.zero;
            if (view != null)
            {
                view.fieldOfView = GoalFieldOfView;
            }
        }

        /// <summary>Begins a cinematic replay look at a moment on the pitch.</summary>
        public void BeginReplay(Vector3 focusPoint, float duration = 4f)
        {
            replayFocus = focusPoint;
            replayTimer = Mathf.Max(0.1f, duration);
            replayActive = true;
            goalEffectTimer = 0f;
            positionVelocity = Vector3.zero;
            focusVelocity = Vector3.zero;
            if (view != null)
            {
                view.fieldOfView = ReplayFieldOfView;
            }
        }

        public void ApplyQuality(QualityTier tier)
        {
            if (view == null)
            {
                view = GetComponent<Camera>();
            }

            if (view != null)
            {
                view.farClipPlane = GraphicsQuality.CameraFarClip(tier);
            }
        }

        public void EndReplay()
        {
            replayActive = false;
            replayTimer = 0f;
            if (view != null)
            {
                view.fieldOfView = DefaultFieldOfView;
            }
        }

        private void LateUpdate()
        {
            if (engine == null || engine.Ball == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;

            if (replayActive)
            {
                TickReplay(deltaTime);
                return;
            }

            if (goalEffectTimer > 0f)
            {
                TickGoalEffect(deltaTime);
                return;
            }

            TickMatchCamera(deltaTime);
        }

        private void TickMatchCamera(float deltaTime)
        {
            if (engine.IsOneVsOne)
            {
                TickOneVsOneCamera(deltaTime);
                return;
            }

            Vector3 ballPosition = engine.Ball.Position;

            float followX = Mathf.Clamp(ballPosition.x * 0.62f, -30f, 30f);
            float followZ = Mathf.Clamp(ballPosition.z * 0.14f, -4f, 4f);
            float heightScale = Mathf.Clamp(engine.Config != null ? engine.Config.Settings.cameraHeight : 1f, 0.75f, 1.5f);
            Vector3 targetPosition = new Vector3(followX, (23.5f + Mathf.Abs(ballPosition.x) * 0.05f) * heightScale, -45f + followZ);

            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, 0.65f);

            Vector3 targetFocus = new Vector3(ballPosition.x * 0.78f, 0.7f, ballPosition.z * 0.28f);
            focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, 0.4f);

            Quaternion targetRotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-7f * deltaTime));
        }

        private void TickOneVsOneCamera(float deltaTime)
        {
            Vector3 ballPosition = engine.Ball.Position;
            PlayerAgent controlled = engine.ControlledPlayer;
            Vector3 followPoint = ballPosition;
            float separation = 0f;

            if (controlled != null)
            {
                followPoint = Vector3.Lerp(ballPosition, controlled.Position, 0.35f);
                separation = Vector3.Distance(ballPosition, controlled.Position);
            }

            followPoint.y = 0.7f;
            float followX = Mathf.Clamp(followPoint.x * 0.66f, -31f, 31f);
            float followZ = Mathf.Clamp(followPoint.z * 0.2f, -5f, 5f);
            float heightScale = Mathf.Clamp(engine.Config.Settings.cameraHeight, 0.75f, 1.5f);
            Vector3 targetPosition = new Vector3(
                followX,
                (20.5f + Mathf.Abs(followPoint.x) * 0.04f) * heightScale,
                -38f + followZ);

            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, 0.55f);
            focus = Vector3.SmoothDamp(focus, followPoint, ref focusVelocity, 0.35f);

            Quaternion targetRotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-8f * deltaTime));

            float separation01 = Mathf.InverseLerp(14f, 42f, separation);
            float targetFov = Mathf.Lerp(OneVsOneFieldOfView, OneVsOneWideFieldOfView, separation01);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, targetFov, 1f - Mathf.Exp(-4f * deltaTime));
        }

        private void TickGoalEffect(float deltaTime)
        {
            goalEffectTimer -= deltaTime;
            goalShake = Mathf.Max(0f, goalShake - deltaTime * 0.7f);

            float side = goalFocus.x >= 0f ? 1f : -1f;
            Vector3 targetPosition = new Vector3(goalFocus.x - side * 8f, 7.5f, 17f);
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, 0.35f);

            Vector3 targetFocus = new Vector3(goalFocus.x, 1.1f, goalFocus.z * 0.4f);
            focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, 0.25f);

            Quaternion targetRotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-9f * deltaTime));

            if (goalShake > 0.01f)
            {
                transform.position += new Vector3(
                    UnityEngine.Random.Range(-1f, 1f) * 0.18f * goalShake,
                    UnityEngine.Random.Range(-1f, 1f) * 0.12f * goalShake,
                    0f);
            }

            if (goalEffectTimer <= 0f && view != null)
            {
                view.fieldOfView = DefaultFieldOfView;
            }
        }

        private void TickReplay(float deltaTime)
        {
            replayTimer -= deltaTime;
            if (replayTimer <= 0f)
            {
                EndReplay();
                return;
            }

            float side = replayFocus.x >= 0f ? 1f : -1f;
            Vector3 targetPosition = new Vector3(replayFocus.x - side * 13f, 8.5f, 19f);
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, 0.5f);

            Vector3 targetFocus = Vector3.Lerp(replayFocus, engine.Ball.Position, 0.3f);
            targetFocus.y = 0.8f;
            focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, 0.3f);

            Quaternion targetRotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-5f * deltaTime));

            if (view != null)
            {
                view.fieldOfView = Mathf.Lerp(view.fieldOfView, ReplayFieldOfView, 1f - Mathf.Exp(-3f * deltaTime));
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
