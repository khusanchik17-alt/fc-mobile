using UnityEngine;
using UF.Core;
using UF.Data;

namespace UF.Simulation
{
    /// <summary>
    /// One footballer on the pitch: identity, locomotion, stamina and the visual rig.
    /// Decision making lives in <see cref="UF.AI.PlayerBrain"/>, this class only executes movement
    /// and animation so the two stay independently testable.
    /// </summary>
    public sealed class PlayerAgent : MonoBehaviour
    {
        public PlayerDefinition Definition { get; private set; }
        public int TeamIndex { get; private set; }
        public int SlotIndex { get; private set; }
        public FormationSlot Slot { get; private set; }
        public bool IsGoalkeeper { get; private set; }

        public Vector3 Position => transform.position;
        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;
        public float Speed01 => Mathf.Clamp01(Speed / 8.4f);
        public float Stamina { get; private set; } = 1f;

        public bool HasBall { get; set; }
        public bool IsUserControlled { get; set; }
        public bool IsActive { get; private set; } = true;
        public bool IsStunned { get; private set; }
        public CardType Card { get; private set; }
        public bool SentOff => Card == CardType.Red;

        public PlayerAnimator Animator { get; private set; }
        public PlayerRig Rig { get; private set; }
        public AI.PlayerBrain Brain { get; set; }

        public float ActionCooldown { get; set; }
        public float KickCharge { get; set; }
        public bool IsChargingShot { get; set; }
        public bool OffsideFlag { get; set; }
        public float SpeedBoost { get; set; }
        public float SkillTimer { get; set; }

        private float stunTimer;
        private GameObject selectionRing;
        private float distanceTravelled;

        public float DistanceTravelled => distanceTravelled;

        public void Initialize(PlayerDefinition definition, int teamIndex, int slotIndex, FormationSlot slot, TeamDefinition team, Material[] materials)
        {
            Definition = definition;
            TeamIndex = teamIndex;
            SlotIndex = slotIndex;
            Slot = slot;
            IsGoalkeeper = definition.position == PlayerPosition.GK || (slot != null && slot.position == PlayerPosition.GK);

            Rig = PlayerRig.Create(transform, team, definition, materials);
            Animator = new PlayerAnimator(Rig);
            gameObject.name = definition.playerName;
            gameObject.layer = LayerMask.NameToLayer("Player") >= 0 ? LayerMask.NameToLayer("Player") : 0;
        }

        public void SetMaterials(Material[] materials)
        {
            if (Rig != null && materials != null)
            {
                Rig.Materials = materials;
                Rig.Renderer.materials = materials;
            }
        }

        public void SetShadows(bool castShadows)
        {
            if (Rig == null || Rig.Renderer == null)
            {
                return;
            }

            Rig.Renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            Rig.Renderer.receiveShadows = castShadows;
        }

        public void SetActive(bool active)
        {
            IsActive = active;
            if (!active)
            {
                Velocity = Vector3.zero;
            }

            if (Rig != null && Rig.Root != null)
            {
                Rig.Root.gameObject.SetActive(active);
            }

            if (selectionRing != null)
            {
                selectionRing.SetActive(active && IsUserControlled);
            }
        }

        public void Teleport(Vector3 position)
        {
            transform.position = position;
            Velocity = Vector3.zero;
        }

        public void FaceDirection(Vector3 direction)
        {
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
        }

        public void FaceTowards(Vector3 point)
        {
            FaceDirection(point - transform.position);
        }

        public void MoveTowards(Vector3 target, bool sprint, float deltaTime, float speedScale = 1f)
        {
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            Vector3 desiredDirection = distance > 0.05f ? toTarget / distance : Vector3.zero;
            float maxSpeed = Definition.MaxSpeed * Mathf.Clamp(speedScale, 0.5f, 1.25f) *
                             (sprint && Stamina > 0.05f ? 1.24f : 1f) * (1f + SpeedBoost);
            float desiredSpeed = Mathf.Min(maxSpeed, distance * 5.5f);

            ApplyVelocity(desiredDirection * desiredSpeed, sprint, deltaTime);
        }

        public void MoveInDirection(Vector3 direction, bool sprint, float deltaTime)
        {
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            float magnitude = flat.magnitude;
            if (magnitude < 0.02f)
            {
                ApplyVelocity(Vector3.zero, false, deltaTime);
                return;
            }

            float maxSpeed = Definition.MaxSpeed * (sprint && Stamina > 0.05f ? 1.24f : 1f) * (1f + SpeedBoost);
            ApplyVelocity(flat.normalized * (maxSpeed * Mathf.Clamp01(magnitude)), sprint, deltaTime);
        }

        public void Stop(float deltaTime)
        {
            ApplyVelocity(Vector3.zero, false, deltaTime);
        }

        private void ApplyVelocity(Vector3 desiredVelocity, bool sprint, float deltaTime)
        {
            if (IsStunned)
            {
                desiredVelocity = Vector3.zero;
            }

            float acceleration = Definition.Acceleration * (sprint ? 1.08f : 1f);
            bool reversing = desiredVelocity.sqrMagnitude > 0.01f && Velocity.sqrMagnitude > 0.01f &&
                             Vector3.Dot(desiredVelocity.normalized, Velocity.normalized) < -0.2f;

            float rate = reversing ? acceleration * 1.6f : acceleration;
            Velocity = Vector3.MoveTowards(Velocity, desiredVelocity, rate * deltaTime);

            Vector3 previous = transform.position;
            transform.position += Velocity * deltaTime;
            distanceTravelled += Vector3.Distance(previous, transform.position);

            if (Velocity.sqrMagnitude > 0.04f)
            {
                Quaternion target = Quaternion.LookRotation(Velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, Definition.TurnRate * 57.29578f * deltaTime);
            }

            UpdateStamina(sprint, deltaTime);
        }

        private void UpdateStamina(bool sprint, float deltaTime)
        {
            if (sprint && Speed > 2f)
            {
                Stamina -= deltaTime * 0.075f;
            }
            else
            {
                Stamina += deltaTime * (Speed < 1f ? 0.055f : 0.028f);
            }

            Stamina = Mathf.Clamp01(Stamina);
        }

        public void Rest()
        {
            Stamina = 1f;
        }

        public void Stun(float duration)
        {
            IsStunned = true;
            stunTimer = Mathf.Max(stunTimer, duration);
            Animator.PlayAction(PlayerAction.Stunned, duration);
        }

        public void PlayAction(PlayerAction action, float duration, float direction = 0f)
        {
            Animator.PlayAction(action, duration, direction);
        }

        public void GiveCard(CardType card)
        {
            if (card == CardType.Yellow && Card == CardType.Yellow)
            {
                Card = CardType.Red;
            }
            else if (card == CardType.Red || card == CardType.Yellow)
            {
                Card = card;
            }
        }

        public void UpdateVisuals(float deltaTime, Vector3 ballPosition, bool lookAtBall)
        {
            if (Rig == null || Animator == null)
            {
                return;
            }

            if (IsStunned)
            {
                stunTimer -= deltaTime;
                if (stunTimer <= 0f)
                {
                    IsStunned = false;
                }
            }

            SpeedBoost = Mathf.Max(0f, SpeedBoost - deltaTime * 1.1f);
            SkillTimer = Mathf.Max(0f, SkillTimer - deltaTime);

            Vector3 localBall = transform.InverseTransformDirection(ballPosition - transform.position);
            Animator.Update(deltaTime, Speed, Stamina, lookAtBall, localBall);
        }

        public void CreateSelectionRing(Material material, Color color)
        {
            if (selectionRing != null)
            {
                return;
            }

            selectionRing = new GameObject("SelectionRing");
            selectionRing.transform.SetParent(transform, false);
            selectionRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);

            MeshFilter filter = selectionRing.AddComponent<MeshFilter>();
            MeshRenderer renderer = selectionRing.AddComponent<MeshRenderer>();
            filter.sharedMesh = CreateRingMesh();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }

        public void SetSelected(bool selected)
        {
            if (selectionRing != null)
            {
                selectionRing.SetActive(selected && IsActive);
            }
        }

        private static Mesh CreateRingMesh()
        {
            const int segments = 32;
            const float inner = 0.62f;
            const float outer = 0.78f;

            Vector3[] vertices = new Vector3[segments * 2];
            Vector2[] uv = new Vector2[segments * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                vertices[i * 2] = new Vector3(cos * inner, 0f, sin * inner);
                vertices[i * 2 + 1] = new Vector3(cos * outer, 0f, sin * outer);
                uv[i * 2] = new Vector2(0f, i / (float)segments);
                uv[i * 2 + 1] = new Vector2(1f, i / (float)segments);

                int next = (i + 1) % segments;
                int baseIndex = i * 6;
                triangles[baseIndex] = i * 2;
                triangles[baseIndex + 1] = next * 2;
                triangles[baseIndex + 2] = i * 2 + 1;
                triangles[baseIndex + 3] = i * 2 + 1;
                triangles[baseIndex + 4] = next * 2;
                triangles[baseIndex + 5] = next * 2 + 1;
            }

            Mesh mesh = new Mesh
            {
                name = "SelectionRing",
                vertices = vertices,
                uv = uv,
                triangles = triangles
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (Rig != null)
            {
                Rig.Destroy();
            }
        }
    }
}
