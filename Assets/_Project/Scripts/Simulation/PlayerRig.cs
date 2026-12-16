using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UnityEngine;

namespace UF.Simulation
{
    /// <summary>
    /// Builds a low-poly footballer as a single skinned mesh driven by a 14-bone hierarchy.
    /// One skinned renderer per player keeps the Android draw-call budget healthy while still
    /// allowing fully procedural animation (run cycle, kicks, dives, celebrations).
    /// </summary>
    public sealed class PlayerRig
    {
        public const int SubSkin = 0;
        public const int SubJersey = 1;
        public const int SubShorts = 2;
        public const int SubSocks = 3;
        public const int SubDark = 4;
        public const int SubMeshCount = 5;

        public Transform Root { get; private set; }
        public Transform Hips { get; private set; }
        public Transform Spine { get; private set; }
        public Transform Chest { get; private set; }
        public Transform Head { get; private set; }
        public Transform ShoulderLeft { get; private set; }
        public Transform ElbowLeft { get; private set; }
        public Transform ShoulderRight { get; private set; }
        public Transform ElbowRight { get; private set; }
        public Transform ThighLeft { get; private set; }
        public Transform ShinLeft { get; private set; }
        public Transform FootLeft { get; private set; }
        public Transform ThighRight { get; private set; }
        public Transform ShinRight { get; private set; }
        public Transform FootRight { get; private set; }

        public SkinnedMeshRenderer Renderer { get; private set; }
        public Rigidbody Body { get; private set; }
        public CapsuleCollider BodyCollider { get; private set; }
        public Material[] Materials { get; internal set; }

        private readonly List<Transform> bones = new List<Transform>(14);
        private float hipsHeight;

        public static PlayerRig Create(Transform parent, TeamDefinition team, PlayerDefinition player, Material[] materials)
        {
            PlayerRig rig = new PlayerRig();
            rig.Materials = materials;
            rig.Build(parent, team, player);
            return rig;
        }

        private void Build(Transform parent, TeamDefinition team, PlayerDefinition player)
        {
            GameObject rigObject = new GameObject("Rig");
            rigObject.layer = LayerMask.NameToLayer("Player") >= 0 ? LayerMask.NameToLayer("Player") : 0;
            Root = rigObject.transform;
            Root.SetParent(parent, false);
            Root.localPosition = Vector3.zero;
            Root.localRotation = Quaternion.identity;

            float bodyScale = Mathf.Clamp(player.height / 1.8f, 0.92f, 1.08f);
            Body = rigObject.AddComponent<Rigidbody>();
            Body.isKinematic = true;
            Body.useGravity = false;
            Body.collisionDetectionMode = CollisionDetectionMode.Discrete;

            BodyCollider = rigObject.AddComponent<CapsuleCollider>();
            BodyCollider.center = new Vector3(0f, 0.9f * bodyScale, 0f);
            BodyCollider.radius = 0.32f * bodyScale;
            BodyCollider.height = 1.8f * bodyScale;
            BodyCollider.direction = 1;
            BodyCollider.isTrigger = false;

            hipsHeight = 0.95f * bodyScale;

            Hips = CreateBone("Hips", Root, new Vector3(0f, hipsHeight, 0f));
            Spine = CreateBone("Spine", Hips, new Vector3(0f, 0.13f, 0f));
            Chest = CreateBone("Chest", Spine, new Vector3(0f, 0.16f, 0f));
            Head = CreateBone("Head", Chest, new Vector3(0f, 0.28f, 0f));

            ShoulderLeft = CreateBone("ShoulderL", Chest, new Vector3(-0.23f, 0.18f, 0f));
            ElbowLeft = CreateBone("ElbowL", ShoulderLeft, new Vector3(0f, -0.28f, 0f));
            ShoulderRight = CreateBone("ShoulderR", Chest, new Vector3(0.23f, 0.18f, 0f));
            ElbowRight = CreateBone("ElbowR", ShoulderRight, new Vector3(0f, -0.28f, 0f));

            ThighLeft = CreateBone("ThighL", Hips, new Vector3(-0.115f, -0.03f, 0f));
            ShinLeft = CreateBone("ShinL", ThighLeft, new Vector3(0f, -0.42f, 0f));
            FootLeft = CreateBone("FootL", ShinLeft, new Vector3(0f, -0.42f, 0f));

            ThighRight = CreateBone("ThighR", Hips, new Vector3(0.115f, -0.03f, 0f));
            ShinRight = CreateBone("ShinR", ThighRight, new Vector3(0f, -0.42f, 0f));
            FootRight = CreateBone("FootR", ShinRight, new Vector3(0f, -0.42f, 0f));

            bones.Clear();
            bones.Add(Hips);
            bones.Add(Spine);
            bones.Add(Chest);
            bones.Add(Head);
            bones.Add(ShoulderLeft);
            bones.Add(ElbowLeft);
            bones.Add(ShoulderRight);
            bones.Add(ElbowRight);
            bones.Add(ThighLeft);
            bones.Add(ShinLeft);
            bones.Add(FootLeft);
            bones.Add(ThighRight);
            bones.Add(ShinRight);
            bones.Add(FootRight);

            Mesh mesh = BuildMesh(player);
            mesh.name = "PlayerMesh";

            GameObject meshObject = new GameObject("Body");
            meshObject.transform.SetParent(Root, false);
            meshObject.layer = rigObject.layer;

            Renderer = meshObject.AddComponent<SkinnedMeshRenderer>();
            Renderer.bones = bones.ToArray();
            Renderer.sharedMesh = mesh;
            Renderer.rootBone = Hips;
            Renderer.materials = Materials;
            Renderer.quality = SkinQuality.Bone1;
            Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Renderer.receiveShadows = true;
            Renderer.updateWhenOffscreen = false;
            Renderer.localBounds = new Bounds(new Vector3(0f, 1.0f, 0f), new Vector3(1.4f, 2.2f, 1.4f));
        }

        private Transform CreateBone(string name, Transform parent, Vector3 localPosition)
        {
            GameObject bone = new GameObject(name);
            bone.transform.SetParent(parent, false);
            bone.transform.localPosition = localPosition;
            bone.transform.localRotation = Quaternion.identity;
            return bone.transform;
        }

        private Mesh BuildMesh(PlayerDefinition player)
        {
            MeshBuilder builder = new MeshBuilder(SubMeshCount);

            float scale = Mathf.Clamp(player.height / 1.8f, 0.92f, 1.08f);
            float hipY = hipsHeight;

            // Torso: lower half follows the spine, upper half follows the chest.
            builder.AddBox(SubJersey, 1, new Vector3(0f, hipY + 0.08f, 0f), new Vector3(0.36f, 0.20f, 0.22f));
            builder.AddBox(SubJersey, 2, new Vector3(0f, hipY + 0.29f, 0f), new Vector3(0.40f, 0.26f, 0.24f));
            builder.AddBox(SubJersey, 2, new Vector3(0f, hipY + 0.43f, 0f), new Vector3(0.34f, 0.08f, 0.22f));

            // Shorts.
            builder.AddBox(SubShorts, 0, new Vector3(0f, hipY - 0.04f, 0f), new Vector3(0.36f, 0.20f, 0.25f));
            builder.AddBox(SubShorts, 8, new Vector3(-0.115f, hipY - 0.20f, 0f), new Vector3(0.17f, 0.20f, 0.20f));
            builder.AddBox(SubShorts, 11, new Vector3(0.115f, hipY - 0.20f, 0f), new Vector3(0.17f, 0.20f, 0.20f));

            // Thighs (skin) and shins (socks).
            builder.AddBox(SubSkin, 8, new Vector3(-0.115f, hipY - 0.40f, 0f), new Vector3(0.145f, 0.26f, 0.155f));
            builder.AddBox(SubSkin, 11, new Vector3(0.115f, hipY - 0.40f, 0f), new Vector3(0.145f, 0.26f, 0.155f));
            builder.AddBox(SubSocks, 9, new Vector3(-0.115f, hipY - 0.72f, 0f), new Vector3(0.115f, 0.40f, 0.125f));
            builder.AddBox(SubSocks, 12, new Vector3(0.115f, hipY - 0.72f, 0f), new Vector3(0.115f, 0.40f, 0.125f));

            // Boots.
            builder.AddBox(SubDark, 10, new Vector3(-0.115f, 0.045f, 0.055f), new Vector3(0.105f, 0.09f, 0.25f));
            builder.AddBox(SubDark, 13, new Vector3(0.115f, 0.045f, 0.055f), new Vector3(0.105f, 0.09f, 0.25f));

            // Arms: short sleeves over the upper arm, bare forearms.
            builder.AddBox(SubJersey, 4, new Vector3(-0.235f, hipY + 0.46f, 0f), new Vector3(0.105f, 0.20f, 0.115f));
            builder.AddBox(SubJersey, 6, new Vector3(0.235f, hipY + 0.46f, 0f), new Vector3(0.105f, 0.20f, 0.115f));
            builder.AddBox(SubSkin, 5, new Vector3(-0.235f, hipY + 0.24f, 0f), new Vector3(0.085f, 0.26f, 0.095f));
            builder.AddBox(SubSkin, 7, new Vector3(0.235f, hipY + 0.24f, 0f), new Vector3(0.085f, 0.26f, 0.095f));
            builder.AddBox(SubSkin, 5, new Vector3(-0.235f, hipY + 0.09f, 0f), new Vector3(0.08f, 0.09f, 0.09f));
            builder.AddBox(SubSkin, 7, new Vector3(0.235f, hipY + 0.09f, 0f), new Vector3(0.08f, 0.09f, 0.09f));

            // Neck and head.
            builder.AddBox(SubSkin, 3, new Vector3(0f, hipY + 0.62f, 0f), new Vector3(0.09f, 0.09f, 0.09f));
            builder.AddSphere(SubSkin, 3, new Vector3(0f, hipY + 0.75f, 0f), 0.115f * scale, 10, 7);
            builder.AddBox(SubDark, 3, new Vector3(0f, hipY + 0.815f, -0.01f), new Vector3(0.205f, 0.075f, 0.21f));

            Mesh mesh = new Mesh
            {
                name = "PlayerMesh",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt16
            };

            builder.ApplyTo(mesh);
            mesh.RecalculateBounds();

            Matrix4x4[] bindPoses = new Matrix4x4[bones.Count];
            Matrix4x4 rootToWorld = Root.localToWorldMatrix;
            for (int i = 0; i < bones.Count; i++)
            {
                bindPoses[i] = bones[i].worldToLocalMatrix * rootToWorld;
            }

            mesh.bindposes = bindPoses;
            return mesh;
        }

        /// <summary>Applies a vertical offset to the hips bone so the run cycle can bob naturally.</summary>
        public void SetHipsOffset(float offset)
        {
            Vector3 position = Hips.localPosition;
            position.y = hipsHeight + offset;
            Hips.localPosition = position;
        }

        public void ResetPose()
        {
            Root.localRotation = Quaternion.identity;
            Root.localPosition = Vector3.zero;

            for (int i = 0; i < bones.Count; i++)
            {
                bones[i].localRotation = Quaternion.identity;
            }

            SetHipsOffset(0f);
        }

        public void Destroy()
        {
            if (Root != null)
            {
                Object.Destroy(Root.gameObject);
            }
        }

        /// <summary>Accumulates boxes and spheres into a single mesh split across sub-meshes.</summary>
        private sealed class MeshBuilder
        {
            private readonly List<Vector3>[] vertices;
            private readonly List<Vector3>[] normals;
            private readonly List<int>[] triangles;
            private readonly List<BoneWeight>[] weights;

            public MeshBuilder(int subMeshCount)
            {
                vertices = new List<Vector3>[subMeshCount];
                normals = new List<Vector3>[subMeshCount];
                triangles = new List<int>[subMeshCount];
                weights = new List<BoneWeight>[subMeshCount];

                for (int i = 0; i < subMeshCount; i++)
                {
                    vertices[i] = new List<Vector3>(96);
                    normals[i] = new List<Vector3>(96);
                    triangles[i] = new List<int>(120);
                    weights[i] = new List<BoneWeight>(96);
                }
            }

            public void AddBox(int subMesh, int boneIndex, Vector3 center, Vector3 size)
            {
                Vector3 half = size * 0.5f;
                Vector3 min = center - half;
                Vector3 max = center + half;

                // +X, -X, +Y, -Y, +Z, -Z faces.
                AddFace(subMesh, boneIndex, new Vector3(max.x, min.y, max.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z), Vector3.right);
                AddFace(subMesh, boneIndex, new Vector3(min.x, min.y, min.z), new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z), new Vector3(min.x, max.y, min.z), Vector3.left);
                AddFace(subMesh, boneIndex, new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z), Vector3.up);
                AddFace(subMesh, boneIndex, new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z), Vector3.down);
                AddFace(subMesh, boneIndex, new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z), Vector3.forward);
                AddFace(subMesh, boneIndex, new Vector3(max.x, min.y, min.z), new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), Vector3.back);
            }

            public void AddSphere(int subMesh, int boneIndex, Vector3 center, float radius, int segments, int rings)
            {
                int vertexStart = vertices[subMesh].Count;

                for (int ring = 0; ring <= rings; ring++)
                {
                    float v = ring / (float)rings;
                    float phi = v * Mathf.PI;
                    float sinPhi = Mathf.Sin(phi);
                    float cosPhi = Mathf.Cos(phi);

                    for (int segment = 0; segment <= segments; segment++)
                    {
                        float u = segment / (float)segments;
                        float theta = u * Mathf.PI * 2f;

                        Vector3 normal = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta));
                        vertices[subMesh].Add(center + normal * radius);
                        normals[subMesh].Add(normal);
                        weights[subMesh].Add(Bone(boneIndex));
                    }
                }

                for (int ring = 0; ring < rings; ring++)
                {
                    for (int segment = 0; segment < segments; segment++)
                    {
                        int current = vertexStart + ring * (segments + 1) + segment;
                        int next = current + segments + 1;

                        triangles[subMesh].Add(current);
                        triangles[subMesh].Add(next);
                        triangles[subMesh].Add(current + 1);

                        triangles[subMesh].Add(current + 1);
                        triangles[subMesh].Add(next);
                        triangles[subMesh].Add(next + 1);
                    }
                }
            }

            public void ApplyTo(Mesh mesh)
            {
                List<Vector3> allVertices = new List<Vector3>();
                List<Vector3> allNormals = new List<Vector3>();
                List<BoneWeight> allWeights = new List<BoneWeight>();
                int subMeshCount = vertices.Length;

                mesh.subMeshCount = subMeshCount;
                int vertexOffset = 0;

                for (int sub = 0; sub < subMeshCount; sub++)
                {
                    allVertices.AddRange(vertices[sub]);
                    allNormals.AddRange(normals[sub]);
                    allWeights.AddRange(weights[sub]);
                }

                mesh.SetVertices(allVertices);
                mesh.SetNormals(allNormals);
                mesh.boneWeights = allWeights.ToArray();

                vertexOffset = 0;
                for (int sub = 0; sub < subMeshCount; sub++)
                {
                    int count = vertices[sub].Count;
                    int[] indices = new int[triangles[sub].Count];
                    for (int i = 0; i < triangles[sub].Count; i++)
                    {
                        indices[i] = triangles[sub][i] + vertexOffset;
                    }

                    mesh.SetTriangles(indices, sub);
                    vertexOffset += count;
                }
            }

            private void AddFace(int subMesh, int boneIndex, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int start = vertices[subMesh].Count;
                vertices[subMesh].Add(a);
                vertices[subMesh].Add(b);
                vertices[subMesh].Add(c);
                vertices[subMesh].Add(d);

                for (int i = 0; i < 4; i++)
                {
                    normals[subMesh].Add(normal);
                    weights[subMesh].Add(Bone(boneIndex));
                }

                triangles[subMesh].Add(start);
                triangles[subMesh].Add(start + 1);
                triangles[subMesh].Add(start + 2);
                triangles[subMesh].Add(start);
                triangles[subMesh].Add(start + 2);
                triangles[subMesh].Add(start + 3);
            }

            private static BoneWeight Bone(int index)
            {
                return new BoneWeight
                {
                    boneIndex0 = index,
                    weight0 = 1f,
                    boneIndex1 = 0,
                    weight1 = 0f,
                    boneIndex2 = 0,
                    weight2 = 0f,
                    boneIndex3 = 0,
                    weight3 = 0f
                };
            }
        }
    }
}
