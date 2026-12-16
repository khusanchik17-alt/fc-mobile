#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace UF.Editor
{
    /// <summary>
    /// Creates the runtime materials in Resources. A material asset keeps its shader in the
    /// player build, so Shader.Find can resolve URP Lit/Unlit on Android instead of returning
    /// null and aborting Bootstrap before the first camera or menu is created.
    /// </summary>
    public static class RuntimeMaterialBaker
    {
        private const string MaterialFolder = "Assets/_Project/Resources/Materials";

        private static readonly string[][] Definitions =
        {
            new[] { "SelectionRing", "Universal Render Pipeline/Unlit" },
            new[] { "Ball", "Universal Render Pipeline/Lit" },
            new[] { "PitchLines", "Universal Render Pipeline/Unlit" },
            new[] { "Goal", "Universal Render Pipeline/Lit" },
            new[] { "Net", "Universal Render Pipeline/Unlit" },
            new[] { "Stand", "Universal Render Pipeline/Lit" },
            new[] { "Roof", "Universal Render Pipeline/Lit" },
            new[] { "Crowd", "UF/Crowd" },
            new[] { "AdBoard", "Universal Render Pipeline/Unlit" },
            new[] { "Sky", "UF/Sky" },
            new[] { "Skin", "Universal Render Pipeline/Lit" },
            new[] { "DarkKit", "Universal Render Pipeline/Lit" },
            new[] { "LightPanel", "Universal Render Pipeline/Unlit" },
            new[] { "Flag", "Universal Render Pipeline/Lit" }
        };

        [MenuItem("UF/Bake Runtime Materials")]
        public static void Bake()
        {
            EnsureFolder();

            int created = 0;
            for (int i = 0; i < Definitions.Length; i++)
            {
                string name = Definitions[i][0];
                string shaderName = Definitions[i][1];
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogWarning("Runtime material shader not found: " + shaderName);
                    continue;
                }

                string path = MaterialFolder + "/" + name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    material.name = name;
                    AssetDatabase.CreateAsset(material, path);
                    created++;
                }
                else
                {
                    material.shader = shader;
                    EditorUtility.SetDirty(material);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Ultimate Football: runtime materials baked (" + created + " created).");
        }

        private static void EnsureFolder()
        {
            const string parent = "Assets/_Project/Resources";
            if (!AssetDatabase.IsValidFolder(parent))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            }

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder(parent, "Materials");
            }
        }
    }
}
#endif
