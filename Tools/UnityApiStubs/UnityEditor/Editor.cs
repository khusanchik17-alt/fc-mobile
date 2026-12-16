namespace UnityEditor
{
    public static class EditorApplication
    {
        public static System.Action delayCall;
    }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object
        {
            return null;
        }

        public static void CreateAsset(UnityEngine.Object asset, string path)
        {
        }

        public static bool IsValidFolder(string path)
        {
            return false;
        }

        public static string CreateFolder(string parentFolder, string newFolderName)
        {
            return string.Empty;
        }

        public static void SaveAssets()
        {
        }

        public static void Refresh()
        {
        }
    }

    [System.AttributeUsage(System.AttributeTargets.Method)]
    public class MenuItemAttribute : System.Attribute
    {
        public MenuItemAttribute(string itemName)
        {
        }
    }

    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class InitializeOnLoadAttribute : System.Attribute
    {
    }

    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object obj)
        {
        }

        public SerializedProperty FindProperty(string propertyPath)
        {
            return null;
        }

        public void ApplyModifiedPropertiesWithoutUndo()
        {
        }
    }

    public class SerializedProperty
    {
        public bool isArray { get; set; }

        public int arraySize { get; set; }

        public UnityEngine.Object objectReferenceValue { get; set; }

        public SerializedProperty GetArrayElementAtIndex(int index)
        {
            return null;
        }
    }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult
    {
        Unknown = 0,
        Succeeded = 1,
        Failed = 2,
        Cancelled = 3
    }

    public class BuildSummary
    {
        public BuildResult result;
    }

    public class BuildReport
    {
        public BuildSummary summary = new BuildSummary();
    }
}

namespace UnityEditor
{
    public enum BuildTarget
    {
        Android = 13,
        StandaloneWindows64 = 19,
        StandaloneLinux64 = 24,
        StandaloneOSX = 2
    }

    public enum BuildTargetGroup
    {
        Standalone = 1,
        Android = 7
    }

    public enum BuildOptions
    {
        None = 0,
        Development = 1,
        AutoRunPlayer = 2
    }

    public enum AndroidBuildSystem
    {
        Gradle = 0,
        Internal = 1
    }

    public enum ScriptingImplementation
    {
        Mono = 0,
        IL2CPP = 1
    }

    public enum AndroidArchitecture
    {
        None = 0,
        ARMv7 = 1,
        ARM64 = 2,
        X86 = 4,
        X86_64 = 8
    }

    public enum AndroidSdkVersions
    {
        AndroidApiLevel26 = 26,
        AndroidApiLevel29 = 29,
        AndroidApiLevel33 = 33
    }

    public enum ManagedStrippingLevel
    {
        Disabled = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Minimal = 4
    }

    public struct BuildPlayerOptions
    {
        public string[] scenes;
        public string locationPathName;
        public BuildTarget target;
        public BuildOptions options;
    }

    public static class BuildPipeline
    {
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options)
        {
            return new Build.Reporting.BuildReport();
        }
    }

    public static class EditorUserBuildSettings
    {
        public static BuildTarget activeBuildTarget { get; set; } = BuildTarget.StandaloneWindows64;

        public static bool buildAppBundle { get; set; }

        public static AndroidBuildSystem androidBuildSystem { get; set; }

        public static bool SwitchActiveBuildTarget(BuildTargetGroup targetGroup, BuildTarget target)
        {
            activeBuildTarget = target;
            return true;
        }
    }

    public enum GraphicsDeviceType
    {
        OpenGLES2 = 0,
        OpenGLES3 = 1,
        Metal = 2,
        Vulkan = 3,
        D3D11 = 4,
        D3D12 = 5
    }

    public static class PlayerSettings
    {
        public static bool mobileMTRendering { get; set; }

        public static void SetGraphicsAPIs(BuildTarget buildTarget, GraphicsDeviceType[] graphicsAPIs)
        {
        }

        public static void SetScriptingBackend(Build.NamedBuildTarget target, ScriptingImplementation backend)
        {
        }

        public static void SetManagedStrippingLevel(Build.NamedBuildTarget target, ManagedStrippingLevel level)
        {
        }

        public static void SetMobileMTRendering(Build.NamedBuildTarget target, bool enable)
        {
        }

        public static class Android
        {
            public static AndroidArchitecture targetArchitectures { get; set; }

            public static AndroidSdkVersions minSdkVersion { get; set; }
        }
    }
}

namespace UnityEditor.Build
{
    public readonly struct NamedBuildTarget
    {
        public static readonly NamedBuildTarget Android = new NamedBuildTarget();
        public static readonly NamedBuildTarget Standalone = new NamedBuildTarget();
    }
}

namespace UnityEditor
{
    public static class EditorUtility
    {
        public static void SetDirty(UnityEngine.Object target)
        {
        }
    }
}
