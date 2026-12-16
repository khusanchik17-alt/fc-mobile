using System;
using UF.Core;
using UnityEngine;

namespace UF.Simulation
{
    /// <summary>
    /// Match ball. Uses a Rigidbody for collisions and bouncing, with a custom aerodynamics pass
    /// (quadratic air drag, Magnus lift from spin, rolling friction) applied every physics step.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class Ball : MonoBehaviour
    {
        private const float AirDragCoefficient = 0.0042f;
        private const float MagnusCoefficient = 0.0055f;
        private const float RollingFriction = 3.4f;
        private const float SpinDecay = 0.55f;
        private const float ReleaseIgnoreDuration = 0.35f;

        public Rigidbody Body { get; private set; }
        public SphereCollider Sphere { get; private set; }

        /// <summary>Ball spin in radians per second, used for curl and dip.</summary>
        public Vector3 Spin { get; set; }
        public Collider IgnoredCollider => ignoredCollider;

        public bool IsHeld { get; private set; }

        private Collider ignoredCollider;
        private float ignoreTimer;

        public Vector3 Position => transform.position;
        public Vector3 Velocity => Body != null ? Body.linearVelocity : Vector3.zero;
        public float Speed => Velocity.magnitude;
        public float Radius => GameConstants.BallRadius;

        public event Action<Vector3> Launched;
        public event Action<float> Bounced;
        public event Action<Collision> Deflected;
        public event Action<Vector3> Kicked;

        public void Configure()
        {
            Body = GetComponent<Rigidbody>();
            Sphere = GetComponent<SphereCollider>();

            Body.mass = GameConstants.BallMass;
            Body.linearDamping = 0.08f;
            Body.angularDamping = 0.35f;
            Body.maxAngularVelocity = 55f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.sleepThreshold = 0.008f;
            Body.useGravity = true;
            Body.constraints = RigidbodyConstraints.None;

            Sphere.radius = GameConstants.BallRadius;
            Sphere.center = Vector3.zero;

            PhysicsMaterial surface = new PhysicsMaterial("BallSurface")
            {
                bounciness = 0.58f,
                dynamicFriction = 0.52f,
                staticFriction = 0.62f,
                bouncinessCombine = PhysicsMaterialCombine.Maximum,
                frictionCombine = PhysicsMaterialCombine.Average
            };

            Sphere.sharedMaterial = surface;
            gameObject.layer = LayerMask.NameToLayer("Ball") >= 0 ? LayerMask.NameToLayer("Ball") : 0;
        }

        public void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            TickIgnoredCollider(deltaTime);

            if (IsHeld || Body == null || Body.IsSleeping())
            {
                return;
            }
            Vector3 velocity = Body.linearVelocity;
            float speed = velocity.magnitude;

            if (speed > 0.05f)
            {
                Vector3 drag = -velocity.normalized * (AirDragCoefficient * speed * speed);
                Body.AddForce(drag, ForceMode.Acceleration);

                if (Spin.sqrMagnitude > 0.01f)
                {
                    Vector3 magnus = Vector3.Cross(Spin, velocity) * MagnusCoefficient;
                    Body.AddForce(magnus, ForceMode.Acceleration);
                }
            }

            Spin *= Mathf.Exp(-SpinDecay * deltaTime);

            bool onGround = transform.position.y <= GameConstants.BallRadius + 0.03f;
            if (onGround && Mathf.Abs(velocity.y) < 0.4f)
            {
                Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
                float horizontalSpeed = horizontal.magnitude;
                if (horizontalSpeed > 0.02f)
                {
                    Vector3 friction = -horizontal.normalized * Mathf.Min(RollingFriction, horizontalSpeed / deltaTime);
                    Body.AddForce(friction, ForceMode.Acceleration);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsHeld)
            {
                return;
            }

            float impact = collision.relativeVelocity.magnitude;
            if (impact > 1.2f)
            {
                Bounced?.Invoke(impact);
                Deflected?.Invoke(collision);
            }
        }

        public void ResetTo(Vector3 position)
        {
            ReleasePossessionInternal(Vector3.zero);
            Body.isKinematic = true;

            Vector3 grounded = position;
            grounded.y = Mathf.Max(grounded.y, GameConstants.BallRadius);
            transform.position = grounded;

            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Spin = Vector3.zero;
            Body.isKinematic = false;
            Body.WakeUp();
        }

        public void TakePossession()
        {
            ClearIgnoredCollider();
            IsHeld = true;
            Body.isKinematic = true;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Spin = Vector3.zero;
            if (Sphere != null)
            {
                Sphere.enabled = false;
            }
        }

        /// <summary>Moves a possessed ball to the dribble point with light smoothing.</summary>
        public void ApplyNetworkState(Vector3 position, Vector3 velocity, Vector3 spin, bool held)
        {
            transform.position = position;
            if (held)
            {
                TakePossession();
                return;
            }

            ReleasePossessionInternal(velocity);
            transform.position = position;
            Spin = spin;
            Body.angularVelocity = spin;
        }

        public void UpdateHeldPosition(Vector3 target, float deltaTime)
        {
            if (!IsHeld)
            {
                return;
            }

            float smoothing = 1f - Mathf.Exp(-26f * deltaTime);
            Vector3 next = Vector3.Lerp(transform.position, target, smoothing);
            next.y = GameConstants.BallRadius;
            transform.position = next;
        }

        public void ReleasePossession(Vector3 velocity, Vector3 spin, Collider ignored = null)
        {
            ReleasePossessionInternal(velocity);
            Spin = spin;
            Body.angularVelocity = spin;
            SetIgnoredCollider(ignored);
            Launched?.Invoke(velocity);
        }

        private void ReleasePossessionInternal(Vector3 velocity)
        {
            ClearIgnoredCollider();
            IsHeld = false;
            Body.isKinematic = false;
            if (Sphere != null)
            {
                Sphere.enabled = true;
            }

            Body.linearVelocity = velocity;
            Body.angularVelocity = Vector3.zero;
            Body.WakeUp();
        }

        private void SetIgnoredCollider(Collider collider)
        {
            if (ignoredCollider != null && ignoredCollider != collider && Sphere != null)
            {
                Physics.IgnoreCollision(Sphere, ignoredCollider, false);
            }

            ignoredCollider = collider;
            ignoreTimer = collider != null ? ReleaseIgnoreDuration : 0f;
            if (collider != null && Sphere != null)
            {
                Physics.IgnoreCollision(Sphere, collider, true);
            }
        }

        private void TickIgnoredCollider(float deltaTime)
        {
            if (ignoreTimer <= 0f)
            {
                return;
            }

            ignoreTimer -= deltaTime;
            if (ignoreTimer <= 0f)
            {
                ClearIgnoredCollider();
            }
        }

        private void ClearIgnoredCollider()
        {
            if (ignoredCollider != null && Sphere != null)
            {
                Physics.IgnoreCollision(Sphere, ignoredCollider, false);
            }

            ignoredCollider = null;
            ignoreTimer = 0f;
        }

        public void Kick(Vector3 velocity, Vector3 spin, float kickPower)
        {
            ReleasePossession(velocity, spin);
            Kicked?.Invoke(velocity * Mathf.Clamp01(kickPower));
        }

        /// <summary>Free kick / penalty style strike: places the ball, then launches it.</summary>
        public void StrikeFromRest(Vector3 position, Vector3 velocity, Vector3 spin)
        {
            transform.position = position;
            ReleasePossession(velocity, spin);
            Kicked?.Invoke(velocity);
        }

        public bool IsMoving => Speed > 0.35f;

        public bool IsInAir => transform.position.y > GameConstants.BallRadius + 0.35f;

        public float Height => transform.position.y;
    }
}
