using System.Collections.Generic;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public enum PhysicsMaterialCombine
    {
        Average = 0,
        Minimum = 1,
        Maximum = 2,
        Multiply = 3
    }

    public static class Physics
    {
        public static void IgnoreCollision(Collider collider1, Collider collider2, bool ignore = true)
        {
        }
    }

    public class PhysicsMaterial : Object
    {
        public float bounciness { get; set; }
        public float dynamicFriction { get; set; }
        public float staticFriction { get; set; }
        public PhysicsMaterialCombine bounceCombine { get; set; }
        public PhysicsMaterialCombine frictionCombine { get; set; }

        public PhysicsMaterial()
        {
        }

        public PhysicsMaterial(string name)
        {
            this.name = name;
        }
    }

    public enum ForceMode
    {
        Force = 0,
        Acceleration = 1,
        Impulse = 2,
        VelocityChange = 3
    }

    public enum RigidbodyConstraints
    {
        None = 0,
        FreezeAll = 2
    }

    public enum RigidbodyInterpolation
    {
        None = 0,
        Interpolate = 1,
        Extrapolate = 2
    }

    public enum CollisionDetectionMode
    {
        Discrete = 0,
        Continuous = 1,
        ContinuousDynamic = 2,
        ContinuousSpeculative = 3
    }

    public class Collider : Behaviour
    {
        public bool isTrigger { get; set; }

        public PhysicsMaterial sharedMaterial { get; set; }
    }

    public class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; } = Vector3.one;
    }

    public class SphereCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; }
    }

    public class CapsuleCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; }
        public float height { get; set; }
        public int direction { get; set; }
    }

    public class MeshCollider : Collider
    {
        public Mesh sharedMesh { get; set; }
        public bool convex { get; set; }
    }

    public class Rigidbody : Behaviour
    {
        public float mass { get; set; }
        public float linearDamping { get; set; }
        public float angularDamping { get; set; }
        public float maxAngularVelocity { get; set; }
        public CollisionDetectionMode collisionDetectionMode { get; set; }
        public RigidbodyInterpolation interpolation { get; set; }
        public float sleepThreshold { get; set; }
        public bool useGravity { get; set; }
        public RigidbodyConstraints constraints { get; set; }
        public bool isKinematic { get; set; }
        public Vector3 linearVelocity { get; set; }
        public Vector3 angularVelocity { get; set; }

        public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force)
        {
        }

        public bool IsSleeping()
        {
            return false;
        }

        public void WakeUp()
        {
        }
    }

    public class Collision
    {
        public Vector3 relativeVelocity { get; set; }

        public Collider collider { get; set; }
    }

    public class Mesh : Object
    {
        public Vector3[] vertices { get; set; } = new Vector3[0];

        public Vector2[] uv { get; set; } = new Vector2[0];

        public int[] triangles { get; set; } = new int[0];

        public int subMeshCount { get; set; }

        public BoneWeight[] boneWeights { get; set; } = new BoneWeight[0];

        public Matrix4x4[] bindposes { get; set; } = new Matrix4x4[0];

        public IndexFormat indexFormat { get; set; }

        public void RecalculateNormals()
        {
        }

        public void RecalculateBounds()
        {
        }

        public void SetVertices(List<Vector3> vertices)
        {
        }

        public void SetNormals(List<Vector3> normals)
        {
        }

        public void SetUVs(int channel, List<Vector2> uvs)
        {
        }

        public void SetUVs(int channel, List<Vector3> uvs)
        {
        }

        public void SetTriangles(int[] triangles, int submesh)
        {
        }

        public void SetTriangles(List<int> triangles, int submesh)
        {
        }

        public void Clear()
        {
        }
    }

    public class MeshFilter : Component
    {
        public Mesh sharedMesh { get; set; }
    }

    public class Renderer : Component
    {
        public Material sharedMaterial { get; set; }

        public Material[] materials { get; set; } = new Material[0];

        public ShadowCastingMode shadowCastingMode { get; set; }

        public bool receiveShadows { get; set; }

        public void SetPropertyBlock(MaterialPropertyBlock block)
        {
        }
    }

    public class MeshRenderer : Renderer
    {
    }

    public class SkinnedMeshRenderer : Renderer
    {
        public Transform[] bones { get; set; } = new Transform[0];

        public Mesh sharedMesh { get; set; }

        public Transform rootBone { get; set; }

        public SkinQuality quality { get; set; }

        public bool updateWhenOffscreen { get; set; }

        public Bounds localBounds { get; set; }
    }

    public class Material : Object
    {
        public Material(Shader shader)
        {
            this.shader = shader;
        }

        public Shader shader { get; set; }

        public bool enableInstancing { get; set; }

        public int renderQueue { get; set; }

        public Texture mainTexture { get; set; }

        public void SetColor(string propertyName, Color color)
        {
        }

        public void SetFloat(string propertyName, float value)
        {
        }

        public void SetInt(string propertyName, int value)
        {
        }

        public void SetTexture(string propertyName, Texture texture)
        {
        }

        public void EnableKeyword(string keyword)
        {
        }
    }

    public class Shader : Object
    {
        public static Shader Find(string name)
        {
            return new Shader();
        }
    }

    public class Texture : Object
    {
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
    }

    public class Texture2D : Texture
    {
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain)
        {
        }

        public void SetPixels(Color[] colors)
        {
        }

        public void Apply(bool updateMipmaps, bool makeNoLongerReadable)
        {
        }
    }

    public enum TextureFormat
    {
        Alpha8 = 1,
        RGB24 = 3,
        RGBA32 = 4,
        ARGB32 = 5,
        RGB565 = 7,
        R16 = 9,
        DXT1 = 10,
        DXT5 = 12,
        RGBA4444 = 13,
        BGRA32 = 14,
        RHalf = 15,
        RGHalf = 16,
        RGBAHalf = 17,
        RFloat = 18,
        RGFloat = 19,
        RGBAFloat = 20,
        R8 = 63
    }

    public enum TextureWrapMode
    {
        Repeat = 0,
        Clamp = 1,
        Mirror = 2,
        MirrorOnce = 3
    }

    public enum FilterMode
    {
        Point = 0,
        Bilinear = 1,
        Trilinear = 2
    }

    public class MaterialPropertyBlock
    {
        public void SetColor(string name, Color value)
        {
        }

        public void SetFloat(string name, float value)
        {
        }

        public void SetInt(string name, int value)
        {
        }

        public void SetVectorArray(string name, Vector4[] values)
        {
        }
    }

    public class Camera : Behaviour
    {
        public bool orthographic { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
    }

    public enum CameraClearFlags
    {
        Skybox = 1,
        SolidColor = 2,
        Depth = 3,
        Nothing = 4
    }

    public class AudioListener : Behaviour
    {
    }

    public class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public float range { get; set; }
        public float spotAngle { get; set; }
        public LightShadows shadows { get; set; }
    }

    public enum LightType
    {
        Spot = 0,
        Directional = 1,
        Point = 2,
        Rectangle = 3
    }

    public enum LightShadows
    {
        None = 0,
        Hard = 1,
        Soft = 2
    }

    public class Font : Object
    {
    }

    public enum TextAnchor
    {
        UpperLeft = 0,
        UpperCenter = 1,
        UpperRight = 2,
        MiddleLeft = 3,
        MiddleCenter = 4,
        MiddleRight = 5,
        LowerLeft = 6,
        LowerCenter = 7,
        LowerRight = 8
    }

    public enum FontStyle
    {
        Normal = 0,
        Bold = 1,
        Italic = 2,
        BoldAndItalic = 3
    }

    public enum HorizontalWrapMode
    {
        Wrap = 0,
        Overflow = 1
    }

    public enum VerticalWrapMode
    {
        Truncate = 0,
        Overflow = 1
    }

    public enum RenderMode
    {
        ScreenSpaceOverlay = 0,
        ScreenSpaceCamera = 1,
        WorldSpace = 2
    }

    public class Canvas : MonoBehaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public bool overrideSorting { get; set; }
    }

    public class CanvasGroup : MonoBehaviour
    {
        public float alpha { get; set; } = 1f;
    }

    public static class Graphics
    {
        public static void DrawMeshInstanced(
            Mesh mesh,
            int submeshIndex,
            Material material,
            Matrix4x4[] matrices,
            int count,
            MaterialPropertyBlock properties,
            ShadowCastingMode castShadows,
            bool receiveShadows)
        {
        }
    }

    public enum AmbientMode
    {
        Skybox = 0,
        Trilight = 1,
        Flat = 3,
        Custom = 4
    }

    public enum FogMode
    {
        Linear = 1,
        Exponential = 2,
        ExponentialSquared = 3
    }

    public static class RenderSettings
    {
        public static AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
        public static bool fog { get; set; }
        public static FogMode fogMode { get; set; }
        public static float fogDensity { get; set; }
        public static Color fogColor { get; set; }
    }
}
