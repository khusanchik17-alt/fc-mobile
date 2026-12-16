using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace UF.Rendering
{
    /// <summary>
    /// Builds and caches every runtime material. Materials are also baked into Resources by the
    /// editor setup step so their shaders survive build stripping.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private static MaterialLibrary instance;
        private readonly Dictionary<string, Material[]> kitCache = new Dictionary<string, Material[]>();

        public Material RingMaterial { get; }
        public Material BallMaterial { get; }
        public Material LineMaterial { get; }
        public Material GoalMaterial { get; }
        public Material NetMaterial { get; }
        public Material StandMaterial { get; }
        public Material RoofMaterial { get; }
        public Material CrowdMaterial { get; }
        public Material AdBoardMaterial { get; }
        public Material SkyMaterial { get; }
        public Material SkinMaterial { get; }
        public Material DarkMaterial { get; }
        public Material LightPanelMaterial { get; }
        public Material FlagMaterial { get; }

        public static MaterialLibrary Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new MaterialLibrary();
                }

                return instance;
            }
        }

        private MaterialLibrary()
        {
            RingMaterial = LoadOrCreate("Materials/SelectionRing", "Universal Render Pipeline/Unlit", false);
            if (RingMaterial != null)
            {
                RingMaterial.enableInstancing = false;
            }
            BallMaterial = LoadOrCreate("Materials/Ball", "Universal Render Pipeline/Lit", true);
            LineMaterial = LoadOrCreate("Materials/PitchLines", "Universal Render Pipeline/Unlit", false);
            GoalMaterial = LoadOrCreate("Materials/Goal", "Universal Render Pipeline/Lit", true);
            NetMaterial = LoadOrCreate("Materials/Net", "Universal Render Pipeline/Unlit", false);
            StandMaterial = LoadOrCreate("Materials/Stand", "Universal Render Pipeline/Lit", true);
            RoofMaterial = LoadOrCreate("Materials/Roof", "Universal Render Pipeline/Lit", true);
            CrowdMaterial = LoadOrCreate("Materials/Crowd", "UF/Crowd", true);
            AdBoardMaterial = LoadOrCreate("Materials/AdBoard", "Universal Render Pipeline/Unlit", false);
            SkyMaterial = LoadOrCreate("Materials/Sky", "UF/Sky", false);
            SkinMaterial = LoadOrCreate("Materials/Skin", "Universal Render Pipeline/Lit", true);
            DarkMaterial = LoadOrCreate("Materials/DarkKit", "Universal Render Pipeline/Lit", true);
            LightPanelMaterial = LoadOrCreate("Materials/LightPanel", "Universal Render Pipeline/Unlit", false);
            FlagMaterial = LoadOrCreate("Materials/Flag", "Universal Render Pipeline/Lit", true);

            ConfigureMaterial(BallMaterial, new Color(0.96f, 0.96f, 0.96f), 0.55f);
            ConfigureMaterial(LineMaterial, new Color(0.92f, 0.95f, 0.94f), 0f);
            ConfigureMaterial(GoalMaterial, new Color(0.95f, 0.96f, 0.97f), 0.6f);
            ConfigureMaterial(NetMaterial, new Color(0.85f, 0.88f, 0.9f, 0.35f), 0f);
            ConfigureMaterial(StandMaterial, new Color(0.16f, 0.18f, 0.22f), 0.2f);
            ConfigureMaterial(RoofMaterial, new Color(0.11f, 0.13f, 0.17f), 0.35f);
            ConfigureMaterial(AdBoardMaterial, new Color(0.09f, 0.35f, 0.62f), 0f);
            ConfigureMaterial(SkinMaterial, new Color(0.72f, 0.53f, 0.4f), 0.45f);
            ConfigureMaterial(DarkMaterial, new Color(0.08f, 0.08f, 0.09f), 0.3f);
            ConfigureMaterial(LightPanelMaterial, new Color(0.95f, 0.97f, 1f), 0f);
            ConfigureMaterial(FlagMaterial, new Color(0.95f, 0.8f, 0.2f), 0.4f);

            if (NetMaterial != null)
            {
                NetMaterial.SetFloat("_Surface", 1f);
                NetMaterial.renderQueue = 3000;
                NetMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                NetMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                NetMaterial.SetInt("_ZWrite", 0);
            }

            if (LightPanelMaterial != null)
            {
                LightPanelMaterial.SetColor("_EmissionColor", new Color(0.85f, 0.92f, 1f) * 3f);
                LightPanelMaterial.EnableKeyword("_EMISSION");
            }

            if (CrowdMaterial != null)
            {
                CrowdMaterial.enableInstancing = true;
            }
        }

        public Material[] GetPlayerMaterials(TeamDefinition team)
        {
            if (team == null)
            {
                return GetPlayerMaterials(Color.white, Color.white);
            }

            string key = team.id;
            Material[] cached;
            if (kitCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            Material[] materials = GetPlayerMaterials(team.primaryColor, team.sockColor, team.shortsColor);
            kitCache[key] = materials;
            return materials;
        }

        public Material[] GetPlayerMaterials(Color jersey, Color socks)
        {
            return GetPlayerMaterials(jersey, socks, jersey);
        }

        private Material[] GetPlayerMaterials(Color jersey, Color socks, Color shorts)
        {
            Material[] materials = new Material[PlayerRig.SubMeshCount];
            materials[PlayerRig.SubSkin] = SkinMaterial;
            materials[PlayerRig.SubJersey] = CreateLit(jersey, 0.35f);
            materials[PlayerRig.SubShorts] = CreateLit(shorts, 0.35f);
            materials[PlayerRig.SubSocks] = CreateLit(socks, 0.35f);
            materials[PlayerRig.SubDark] = DarkMaterial;
            return materials;
        }

        public Material CreateLit(Color color, float smoothness, Shader shader = null)
        {
            Shader lit = ResolveShader(shader, "Universal Render Pipeline/Lit", "Sprites/Default");
            if (lit == null)
            {
                return null;
            }

            Material material = new Material(lit);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        public Material CreateUnlit(Color color)
        {
            Shader shader = ResolveShader(LineMaterial != null ? LineMaterial.shader : null, "Universal Render Pipeline/Unlit", "Sprites/Default");
            if (shader == null)
            {
                return null;
            }

            Material material = new Material(shader);
            material.SetColor("_BaseColor", color);
            return material;
        }

        public Material CreatePitchMaterial(Texture2D texture)
        {
            Shader shader = ResolveShader(StandMaterial != null ? StandMaterial.shader : null, "Universal Render Pipeline/Lit", "Sprites/Default");
            if (shader == null)
            {
                return null;
            }

            Material material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.08f);
            material.SetFloat("_Metallic", 0f);
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        private static void ConfigureMaterial(Material material, Color color, float smoothness)
        {
            if (material == null)
            {
                return;
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
        }

        private static Material LoadOrCreate(string resourcePath, string shaderName, bool receiveShadows)
        {
            Material material = Resources.Load<Material>(resourcePath);
            if (material != null)
            {
                return material;
            }

            Shader shader = ResolveShader(null, shaderName, "Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                Debug.LogError("Runtime material shader is unavailable: " + shaderName);
                return null;
            }

            return new Material(shader);
        }

        private static Shader ResolveShader(Shader preferred, string shaderName, string fallbackName)
        {
            Shader shader = preferred;
            if (shader == null)
            {
                shader = Shader.Find(shaderName);
            }

            if (shader == null)
            {
                shader = Shader.Find(fallbackName);
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                shader = Shader.Find("UI/Default");
            }

            if (shader == null)
            {
                Debug.LogError("No usable shader for " + shaderName + ".");
            }

            return shader;
        }
    }
}
