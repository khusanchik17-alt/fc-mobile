using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UF.Presentation
{
    /// <summary>
    /// Draws every spectator in a few GPU instanced draw calls. Colours are supplied per instance
    /// through a MaterialPropertyBlock so the crowd mixes both kits without extra materials.
    /// </summary>
    public sealed class CrowdRenderer : MonoBehaviour
    {
        private const int BatchSize = 1000;
        private const string ColorProperty = "_BaseColor";

        private readonly List<Batch> batches = new List<Batch>();

        public int InstanceCount { get; private set; }

        public void Setup(List<Matrix4x4> matrices, List<Color> colors, Material material)
        {
            batches.Clear();
            InstanceCount = matrices != null ? matrices.Count : 0;

            Mesh mesh = BuildPersonMesh();
            for (int start = 0; start < matrices.Count; start += BatchSize)
            {
                int count = Mathf.Min(BatchSize, matrices.Count - start);
                Matrix4x4[] batchMatrices = new Matrix4x4[count];
                Vector4[] batchColors = new Vector4[count];

                for (int i = 0; i < count; i++)
                {
                    batchMatrices[i] = matrices[start + i];
                    Color color = colors[start + i];
                    batchColors[i] = new Vector4(color.r, color.g, color.b, color.a);
                }

                MaterialPropertyBlock properties = new MaterialPropertyBlock();
                properties.SetVectorArray(ColorProperty, batchColors);
                batches.Add(new Batch(mesh, material, batchMatrices, properties));
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < batches.Count; i++)
            {
                Batch batch = batches[i];
                Graphics.DrawMeshInstanced(
                    batch.Mesh,
                    0,
                    batch.Material,
                    batch.Matrices,
                    batch.Matrices.Length,
                    batch.Properties,
                    ShadowCastingMode.Off,
                    false);
            }
        }

        private static Mesh BuildPersonMesh()
        {
            List<Vector3> vertices = new List<Vector3>(48);
            List<Vector3> normals = new List<Vector3>(48);
            List<Vector2> uvs = new List<Vector2>(48);
            List<int> triangles = new List<int>(36);

            AddBox(vertices, normals, uvs, triangles, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.62f, 0.24f));
            AddBox(vertices, normals, uvs, triangles, new Vector3(0f, 0.76f, 0f), new Vector3(0.18f, 0.18f, 0.18f));

            Mesh mesh = new Mesh
            {
                name = "CrowdPerson"
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBox(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector3 center,
            Vector3 size)
        {
            Vector3 half = size * 0.5f;
            Vector3 min = center - half;
            Vector3 max = center + half;

            AddFace(vertices, normals, uvs, triangles,
                new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z), new Vector3(max.x, min.y, max.z), Vector3.right);
            AddFace(vertices, normals, uvs, triangles,
                new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(min.x, min.y, min.z), Vector3.left);
            AddFace(vertices, normals, uvs, triangles,
                new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), Vector3.up);
            AddFace(vertices, normals, uvs, triangles,
                new Vector3(min.x, min.y, max.z), new Vector3(min.x, min.y, min.z),
                new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), Vector3.down);
            AddFace(vertices, normals, uvs, triangles,
                new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z), Vector3.forward);
            AddFace(vertices, normals, uvs, triangles,
                new Vector3(max.x, min.y, min.z), new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), Vector3.back);
        }

        private static void AddFace(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            Vector3 normal)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);

            for (int i = 0; i < 4; i++)
            {
                normals.Add(normal);
                uvs.Add(Vector2.zero);
            }

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private sealed class Batch
        {
            public readonly Mesh Mesh;
            public readonly Material Material;
            public readonly Matrix4x4[] Matrices;
            public readonly MaterialPropertyBlock Properties;

            public Batch(Mesh mesh, Material material, Matrix4x4[] matrices, MaterialPropertyBlock properties)
            {
                Mesh = mesh;
                Material = material;
                Matrices = matrices;
                Properties = properties;
            }
        }
    }
}
