using System.Collections.Generic;
using UF.Audio;
using UF.Core;
using UF.Data;
using UF.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace UF.Presentation
{
    /// <summary>
    /// Procedurally assembles the whole stadium: sky, pitch, markings, goals, advertising boards,
    /// stands, floodlights and the instanced crowd. Everything is derived from
    /// <see cref="GameConstants"/> so the visuals can never drift away from the simulation.
    /// </summary>
    public static class StadiumBuilder
    {
        private const float LineWidth = 0.12f;
        private const float LineHeight = 0.015f;

        public static GameObject Build(
            TeamDefinition home,
            TeamDefinition away,
            bool nightMatch = true,
            QualityTier qualityTier = QualityTier.High)
        {
            GameObject root = new GameObject("Stadium");
            MaterialLibrary materials = MaterialLibrary.Instance;

            CreateSky(root.transform, materials, nightMatch);
            CreateGround(root.transform, materials);
            CreatePitch(root.transform, materials);
            CreatePitchLines(root.transform, materials);
            CreateGoal(root.transform, materials, 1f);
            CreateGoal(root.transform, materials, -1f);
            CreateAdBoards(root.transform, materials);
            CreateStands(root.transform, materials);
            CreateFloodlights(root.transform, materials, nightMatch);
            CreateCornerFlags(root.transform, materials);
            CreateCrowd(root, home, away, materials, qualityTier);
            ConfigureLighting(root.transform, nightMatch);

            return root;
        }

        private static void CreateSky(Transform parent, MaterialLibrary materials, bool nightMatch)
        {
            GameObject sky = new GameObject("Sky");
            sky.transform.SetParent(parent, false);
            MeshFilter filter = sky.AddComponent<MeshFilter>();
            filter.sharedMesh = GetBuiltinMesh("Sphere.fbx");
            MeshRenderer renderer = sky.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials.SkyMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            sky.transform.localScale = Vector3.one * 700f;

            if (materials.SkyMaterial != null)
            {
                materials.SkyMaterial.SetColor("_TopColor", nightMatch
                    ? new Color(0.015f, 0.035f, 0.09f)
                    : new Color(0.18f, 0.38f, 0.75f));
                materials.SkyMaterial.SetColor("_HorizonColor", nightMatch
                    ? new Color(0.10f, 0.16f, 0.30f)
                    : new Color(0.65f, 0.78f, 0.95f));
                materials.SkyMaterial.SetColor("_GroundColor", nightMatch
                    ? new Color(0.03f, 0.04f, 0.06f)
                    : new Color(0.25f, 0.32f, 0.28f));
            }
        }

        private static void CreateGround(Transform parent, MaterialLibrary materials)
        {
            AddBox("Ground", parent, new Vector3(0f, -0.16f, 0f), new Vector3(420f, 0.3f, 420f),
                materials.CreateLit(new Color(0.055f, 0.075f, 0.06f), 0.05f));
        }

        private static void CreatePitch(Transform parent, MaterialLibrary materials)
        {
            Mesh mesh = new Mesh
            {
                name = "PitchMesh"
            };

            float halfLength = GameConstants.HalfLength;
            float halfWidth = GameConstants.HalfWidth;

            mesh.vertices = new[]
            {
                new Vector3(-halfLength, 0f, -halfWidth),
                new Vector3(halfLength, 0f, -halfWidth),
                new Vector3(halfLength, 0f, halfWidth),
                new Vector3(-halfLength, 0f, halfWidth)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Material material = materials.CreateLit(Color.white, 0.06f);
            Texture2D texture = CreatePitchTexture();
            material.SetTexture("_BaseMap", texture);
            material.mainTexture = texture;

            GameObject pitch = new GameObject("Pitch");
            pitch.transform.SetParent(parent, false);
            pitch.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = pitch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            BoxCollider pitchCollider = pitch.AddComponent<BoxCollider>();
            pitchCollider.center = new Vector3(0f, -0.05f, 0f);
            pitchCollider.size = new Vector3(GameConstants.PitchLength, 0.1f, GameConstants.PitchWidth);
        }

        private static Texture2D CreatePitchTexture()
        {
            const int Size = 1024;
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "PitchTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };

            Color[] pixels = new Color[Size * Size];
            Color dark = new Color(0.10f, 0.34f, 0.12f);
            Color light = new Color(0.15f, 0.44f, 0.16f);

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)(Size - 1);
                    float v = y / (float)(Size - 1);
                    int stripe = (int)(u * 16f) % 2;
                    Color color = stripe == 0 ? dark : light;
                    float noise = Mathf.PerlinNoise(x * 0.015f, y * 0.015f) * 0.05f - 0.025f;
                    float wear = Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 0.35f);

                    pixels[y * Size + x] = new Color(
                        Mathf.Clamp01(color.r + noise * wear),
                        Mathf.Clamp01(color.g + noise * wear),
                        Mathf.Clamp01(color.b + noise * wear));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void CreatePitchLines(Transform parent, MaterialLibrary materials)
        {
            float halfLength = GameConstants.HalfLength;
            float halfWidth = GameConstants.HalfWidth;
            LineMesh lines = new LineMesh();

            lines.Segment(new Vector3(-halfLength, 0f, -halfWidth), new Vector3(halfLength, 0f, -halfWidth), LineWidth);
            lines.Segment(new Vector3(-halfLength, 0f, halfWidth), new Vector3(halfLength, 0f, halfWidth), LineWidth);
            lines.Segment(new Vector3(-halfLength, 0f, -halfWidth), new Vector3(-halfLength, 0f, halfWidth), LineWidth);
            lines.Segment(new Vector3(halfLength, 0f, -halfWidth), new Vector3(halfLength, 0f, halfWidth), LineWidth);
            lines.Segment(new Vector3(0f, 0f, -halfWidth), new Vector3(0f, 0f, halfWidth), LineWidth);
            lines.Arc(Vector3.zero, GameConstants.CenterCircleRadius, 0f, Mathf.PI * 2f, LineWidth, 72);
            lines.Segment(new Vector3(-0.18f, 0f, 0f), new Vector3(0.18f, 0f, 0f), 0.36f);

            for (int side = -1; side <= 1; side += 2)
            {
                float goalLine = side * halfLength;
                float areaFront = goalLine - side * GameConstants.PenaltyAreaDepth;
                float sixFront = goalLine - side * GameConstants.SixYardDepth;

                lines.Segment(new Vector3(areaFront, 0f, -GameConstants.PenaltyAreaHalfWidth), new Vector3(areaFront, 0f, GameConstants.PenaltyAreaHalfWidth), LineWidth);
                lines.Segment(new Vector3(areaFront, 0f, -GameConstants.PenaltyAreaHalfWidth), new Vector3(goalLine, 0f, -GameConstants.PenaltyAreaHalfWidth), LineWidth);
                lines.Segment(new Vector3(areaFront, 0f, GameConstants.PenaltyAreaHalfWidth), new Vector3(goalLine, 0f, GameConstants.PenaltyAreaHalfWidth), LineWidth);

                lines.Segment(new Vector3(sixFront, 0f, -GameConstants.SixYardHalfWidth), new Vector3(sixFront, 0f, GameConstants.SixYardHalfWidth), LineWidth);
                lines.Segment(new Vector3(sixFront, 0f, -GameConstants.SixYardHalfWidth), new Vector3(goalLine, 0f, -GameConstants.SixYardHalfWidth), LineWidth);
                lines.Segment(new Vector3(sixFront, 0f, GameConstants.SixYardHalfWidth), new Vector3(goalLine, 0f, GameConstants.SixYardHalfWidth), LineWidth);

                float spotX = goalLine - side * GameConstants.PenaltySpotDistance;
                lines.Segment(new Vector3(spotX - 0.18f, 0f, 0f), new Vector3(spotX + 0.18f, 0f, 0f), 0.36f);

                float arcOffset = Mathf.Acos((GameConstants.PenaltyAreaDepth - GameConstants.PenaltySpotDistance) / GameConstants.CenterCircleRadius);
                if (side < 0)
                {
                    lines.Arc(new Vector3(spotX, 0f, 0f), GameConstants.CenterCircleRadius, -arcOffset, arcOffset, LineWidth, 24);
                }
                else
                {
                    lines.Arc(new Vector3(spotX, 0f, 0f), GameConstants.CenterCircleRadius, Mathf.PI - arcOffset, Mathf.PI + arcOffset, LineWidth, 24);
                }
            }

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int zSide = -1; zSide <= 1; zSide += 2)
                {
                    Vector3 corner = new Vector3(xSide * halfLength, 0f, zSide * halfWidth);
                    float startAngle = 0f;
                    if (xSide > 0 && zSide > 0)
                    {
                        startAngle = Mathf.PI;
                    }
                    else if (xSide > 0)
                    {
                        startAngle = Mathf.PI * 0.5f;
                    }
                    else if (zSide > 0)
                    {
                        startAngle = Mathf.PI * 1.5f;
                    }

                    lines.Arc(corner, 1f, startAngle, startAngle + Mathf.PI * 0.5f, LineWidth, 10);
                }
            }

            GameObject linesObject = new GameObject("PitchLines");
            linesObject.transform.SetParent(parent, false);
            linesObject.AddComponent<MeshFilter>().sharedMesh = lines.Build();
            MeshRenderer renderer = linesObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials.LineMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void CreateGoal(Transform parent, MaterialLibrary materials, float side)
        {
            float halfLength = GameConstants.HalfLength;
            float halfGoalWidth = GameConstants.GoalHalfWidth;
            float height = GameConstants.GoalHeight;

            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                GameObject post = AddCylinder("GoalPost", parent,
                    new Vector3(side * halfLength, height * 0.5f, zSide * halfGoalWidth),
                    new Vector3(GameConstants.PostRadius * 2f, height * 0.5f, GameConstants.PostRadius * 2f),
                    Quaternion.identity, materials.GoalMaterial);
                post.AddComponent<StadiumAudioTag>().Kind = StadiumAudioKind.GoalPost;
            }

            GameObject crossbar = AddCylinder("Crossbar", parent,
                new Vector3(side * halfLength, height, 0f),
                new Vector3(GameConstants.PostRadius * 2f, GameConstants.GoalWidth * 0.5f, GameConstants.PostRadius * 2f),
                Quaternion.Euler(90f, 0f, 0f), materials.GoalMaterial);
            crossbar.AddComponent<StadiumAudioTag>().Kind = StadiumAudioKind.GoalPost;

            Texture2D netTexture = CreateNetTexture();
            Material netMaterial = materials.NetMaterial;
            netMaterial.SetTexture("_BaseMap", netTexture);
            netMaterial.mainTexture = netTexture;
            netMaterial.SetFloat("_Cull", 0f);

            float backX = side * (halfLength + GameConstants.GoalDepth);

            TagNet(AddNetPlane("NetBack", parent, netMaterial,
                new Vector3(backX, 0f, -halfGoalWidth), new Vector3(backX, 0f, halfGoalWidth),
                new Vector3(backX, height, halfGoalWidth), new Vector3(backX, height, -halfGoalWidth), true));
            TagNet(AddNetPlane("NetTop", parent, netMaterial,
                new Vector3(side * halfLength, height, -halfGoalWidth), new Vector3(side * halfLength, height, halfGoalWidth),
                new Vector3(backX, height, halfGoalWidth), new Vector3(backX, height, -halfGoalWidth), true));

            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                float z = zSide * halfGoalWidth;
                TagNet(AddNetPlane("NetSide", parent, netMaterial,
                    new Vector3(side * halfLength, 0f, z), new Vector3(side * halfLength, height, z),
                    new Vector3(backX, height, z), new Vector3(backX, 0f, z), true));
            }
        }

        private static Texture2D CreateNetTexture()
        {
            const int Size = 64;
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "NetTexture",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool thread = x % 8 < 2 || y % 8 < 2;
                    pixels[y * Size + x] = thread ? new Color(0.92f, 0.95f, 1f, 0.85f) : new Color(0f, 0f, 0f, 0f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static GameObject AddNetPlane(string name, Transform parent, Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool addCollider)
        {
            Mesh mesh = new Mesh
            {
                name = name + "Mesh",
                vertices = new[] { a, b, c, d },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };

            float repeatX = Mathf.Max(1f, Vector3.Distance(a, b) / 0.14f);
            float repeatY = Mathf.Max(1f, Vector3.Distance(b, c) / 0.14f);
            mesh.uv = new[]
            {
                Vector2.zero,
                new Vector2(repeatX, 0f),
                new Vector2(repeatX, repeatY),
                new Vector2(0f, repeatY)
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject netObject = new GameObject(name);
            netObject.transform.SetParent(parent, false);
            netObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = netObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            if (addCollider)
            {
                MeshCollider collider = netObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = false;
            }

            return netObject;
        }

        private static void TagNet(GameObject netObject)
        {
            netObject.AddComponent<StadiumAudioTag>().Kind = StadiumAudioKind.Net;
        }

        private static void CreateAdBoards(Transform parent, MaterialLibrary materials)
        {
            float halfWidth = GameConstants.HalfWidth;
            float halfLength = GameConstants.HalfLength;

            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                for (int x = -45; x <= 45; x += 10)
                {
                    AddBox("AdBoard", parent,
                        new Vector3(x, 0.45f, zSide * (halfWidth + 2.5f)),
                        new Vector3(9.4f, 0.9f, 0.22f), materials.AdBoardMaterial);
                }
            }

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int z = -27; z <= 27; z += 9)
                {
                    AddBox("AdBoard", parent,
                        new Vector3(xSide * (halfLength + 4f), 0.45f, z),
                        new Vector3(0.22f, 0.9f, 8.4f), materials.AdBoardMaterial);
                }
            }
        }

        private static void CreateStands(Transform parent, MaterialLibrary materials)
        {
            float halfWidth = GameConstants.HalfWidth;
            float halfLength = GameConstants.HalfLength;

            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    float z = zSide * (halfWidth + 5.5f + tier * 3.2f);
                    float y = 1.8f + tier * 2.8f;
                    AddBox("StandTier", parent, new Vector3(0f, y, z),
                        new Vector3(118f, 3.6f, 6.4f), materials.StandMaterial);
                }

                AddBox("Roof", parent, new Vector3(0f, 13.4f, zSide * (halfWidth + 11f)),
                    new Vector3(122f, 0.7f, 11f), materials.RoofMaterial);
            }

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    float x = xSide * (halfLength + 6f + tier * 3.2f);
                    float y = 1.8f + tier * 2.8f;
                    AddBox("StandTier", parent, new Vector3(x, y, 0f),
                        new Vector3(6.4f, 3.6f, 76f), materials.StandMaterial);
                }

                AddBox("Roof", parent, new Vector3(xSide * (halfLength + 12f), 13.4f, 0f),
                    new Vector3(11f, 0.7f, 80f), materials.RoofMaterial);
            }
        }

        private static void CreateFloodlights(Transform parent, MaterialLibrary materials, bool nightMatch)
        {
            float cornerX = GameConstants.HalfLength + 22f;
            float cornerZ = GameConstants.HalfWidth + 18f;

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int zSide = -1; zSide <= 1; zSide += 2)
                {
                    Vector3 pylon = new Vector3(xSide * cornerX, 12f, zSide * cornerZ);
                    AddBox("FloodlightPylon", parent, pylon, new Vector3(0.8f, 24f, 0.8f), materials.StandMaterial);

                    Vector3 headPosition = new Vector3(xSide * cornerX, 24.6f, zSide * cornerZ);
                    GameObject head = AddBox("FloodlightHead", parent, headPosition, new Vector3(9f, 3f, 0.7f), materials.LightPanelMaterial);
                    head.transform.LookAt(new Vector3(0f, 0f, 0f));

                    GameObject lightObject = new GameObject("Floodlight");
                    lightObject.transform.SetParent(parent, false);
                    lightObject.transform.position = headPosition;
                    lightObject.transform.LookAt(new Vector3(0f, 0f, 0f));

                    Light light = lightObject.AddComponent<Light>();
                    light.type = LightType.Spot;
                    light.color = nightMatch ? new Color(0.85f, 0.92f, 1f) : new Color(1f, 0.96f, 0.88f);
                    light.intensity = nightMatch ? 5200f : 900f;
                    light.range = 210f;
                    light.spotAngle = 78f;
                    light.shadows = LightShadows.None;
                }
            }
        }

        private static void CreateCornerFlags(Transform parent, MaterialLibrary materials)
        {
            float halfLength = GameConstants.HalfLength;
            float halfWidth = GameConstants.HalfWidth;

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int zSide = -1; zSide <= 1; zSide += 2)
                {
                    Vector3 corner = new Vector3(xSide * halfLength, 0f, zSide * halfWidth);
                    AddCylinder("CornerFlagPole", parent, corner + Vector3.up * 0.75f,
                        new Vector3(0.05f, 0.75f, 0.05f), Quaternion.identity, materials.GoalMaterial);

                    GameObject flag = new GameObject("CornerFlag");
                    flag.transform.SetParent(parent, false);
                    flag.transform.position = corner + new Vector3(-xSide * 0.28f, 1.38f, 0f);
                    flag.transform.localScale = new Vector3(0.56f, 0.36f, 0.02f);
                    flag.AddComponent<MeshFilter>().sharedMesh = GetBuiltinMesh("Cube.fbx");
                    MeshRenderer renderer = flag.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials.FlagMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private static void CreateCrowd(
            GameObject root,
            TeamDefinition home,
            TeamDefinition away,
            MaterialLibrary materials,
            QualityTier qualityTier)
        {
            List<Matrix4x4> matrices = new List<Matrix4x4>(4096);
            List<Color> colors = new List<Color>(4096);
            float crowdDensity = GraphicsQuality.CrowdDensity(qualityTier);
            int spectatorIndex = 0;
            int spectatorCount = 0;
            Random.State state = Random.state;
            Random.InitState(1337);

            float halfWidth = GameConstants.HalfWidth;
            float halfLength = GameConstants.HalfLength;

            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    float z = zSide * (halfWidth + 5.2f + tier * 3.2f);
                    float y = 3.9f + tier * 2.8f;

                    for (int column = 0; column < 100; column++)
                    {
                        float x = -58f + column * 1.16f + Random.Range(-0.12f, 0.12f);
                        for (int row = 0; row < 2; row++)
                        {
                            bool include = spectatorCount < (spectatorIndex + 1) * crowdDensity;
                            spectatorIndex++;
                            if (!include)
                            {
                                continue;
                            }

                            spectatorCount++;
                            AddSpectator(matrices, colors,
                                new Vector3(x, y, z + zSide * row * 0.72f),
                                home, away, row == 0 && zSide < 0);
                        }
                    }
                }
            }

            for (int xSide = -1; xSide <= 1; xSide += 2)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    float x = xSide * (halfLength + 5.8f + tier * 3.2f);
                    float y = 3.9f + tier * 2.8f;

                    for (int column = 0; column < 60; column++)
                    {
                        float z = -33f + column * 1.14f + Random.Range(-0.12f, 0.12f);
                        for (int row = 0; row < 2; row++)
                        {
                            bool include = spectatorCount < (spectatorIndex + 1) * crowdDensity;
                            spectatorIndex++;
                            if (!include)
                            {
                                continue;
                            }

                            spectatorCount++;
                            AddSpectator(matrices, colors,
                                new Vector3(x + xSide * row * 0.72f, y, z),
                                home, away, xSide < 0);
                        }
                    }
                }
            }

            Random.state = state;

            CrowdRenderer crowd = root.AddComponent<CrowdRenderer>();
            crowd.Setup(matrices, colors, materials.CrowdMaterial);
        }

        private static void AddSpectator(List<Matrix4x4> matrices, List<Color> colors, Vector3 position, TeamDefinition home, TeamDefinition away, bool homeSection)
        {
            Quaternion rotation = Quaternion.Euler(0f, Random.Range(-22f, 22f), 0f);
            matrices.Add(Matrix4x4.TRS(position, rotation, Vector3.one * Random.Range(0.92f, 1.08f)));

            Color color;
            float roll = Random.value;
            if (roll < 0.42f)
            {
                color = homeSection ? home.primaryColor : away.primaryColor;
            }
            else if (roll < 0.62f)
            {
                color = homeSection ? home.secondaryColor : away.secondaryColor;
            }
            else
            {
                float shade = Random.Range(0.08f, 0.22f);
                color = new Color(shade, shade * 1.05f, shade * 1.15f);
            }

            colors.Add(color);
        }

        private static void ConfigureLighting(Transform parent, bool nightMatch)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            GameObject lightObject = new GameObject(nightMatch ? "MoonLight" : "SunLight");
            lightObject.transform.SetParent(parent, false);
            Light keyLight = lightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.shadows = LightShadows.None;

            if (nightMatch)
            {
                RenderSettings.ambientLight = new Color(0.24f, 0.28f, 0.36f);
                RenderSettings.fogDensity = 0.0014f;
                RenderSettings.fogColor = new Color(0.035f, 0.055f, 0.10f);
                keyLight.color = new Color(0.62f, 0.72f, 1f);
                keyLight.intensity = 0.65f;
                keyLight.transform.rotation = Quaternion.Euler(48f, -34f, 0f);
            }
            else
            {
                RenderSettings.ambientLight = new Color(0.56f, 0.60f, 0.68f);
                RenderSettings.fogDensity = 0.0006f;
                RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.85f);
                keyLight.color = new Color(1f, 0.95f, 0.82f);
                keyLight.intensity = 1.15f;
                keyLight.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            }
        }

        private static GameObject AddBox(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = size;
            box.AddComponent<MeshFilter>().sharedMesh = GetBuiltinMesh("Cube.fbx");
            MeshRenderer renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            BoxCollider collider = box.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = Vector3.one;
            return box;
        }

        private static GameObject AddCylinder(string name, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject cylinder = new GameObject(name);
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.position = position;
            cylinder.transform.rotation = rotation;
            cylinder.transform.localScale = scale;
            cylinder.AddComponent<MeshFilter>().sharedMesh = GetBuiltinMesh("Cylinder.fbx");
            MeshRenderer renderer = cylinder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            CapsuleCollider collider = cylinder.AddComponent<CapsuleCollider>();
            collider.center = Vector3.zero;
            collider.radius = 0.5f;
            collider.height = 2f;
            collider.direction = 1;
            return cylinder;
        }

        private static Mesh GetBuiltinMesh(string name)
        {
            Mesh mesh = Resources.GetBuiltinResource<Mesh>(name);
            if (mesh == null)
            {
                Debug.LogWarning("Builtin mesh not found: " + name);
                mesh = new Mesh();
            }

            return mesh;
        }

        /// <summary>Small helper that turns line segments and arcs into a single mesh.</summary>
        private sealed class LineMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>(2048);
            private readonly List<Vector2> uvs = new List<Vector2>(2048);
            private readonly List<int> triangles = new List<int>(4096);

            public void Segment(Vector3 from, Vector3 to, float width)
            {
                Vector3 flatFrom = new Vector3(from.x, 0f, from.z);
                Vector3 flatTo = new Vector3(to.x, 0f, to.z);
                Vector3 direction = flatTo - flatFrom;
                if (direction.sqrMagnitude < 0.000001f)
                {
                    return;
                }

                direction.Normalize();
                Vector3 perpendicular = new Vector3(-direction.z, 0f, direction.x) * (width * 0.5f);
                AddQuad(flatFrom - perpendicular, flatFrom + perpendicular, flatTo + perpendicular, flatTo - perpendicular);
            }

            public void Arc(Vector3 center, float radius, float fromAngle, float toAngle, float width, int segments)
            {
                Vector3 previous = PointOnArc(center, radius, fromAngle);
                for (int i = 1; i <= segments; i++)
                {
                    Vector3 point = PointOnArc(center, radius, Mathf.Lerp(fromAngle, toAngle, i / (float)segments));
                    Segment(previous, point, width);
                    previous = point;
                }
            }

            private static Vector3 PointOnArc(Vector3 center, float radius, float angle)
            {
                return center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int start = vertices.Count;
                vertices.Add(new Vector3(a.x, LineHeight, a.z));
                vertices.Add(new Vector3(b.x, LineHeight, b.z));
                vertices.Add(new Vector3(c.x, LineHeight, c.z));
                vertices.Add(new Vector3(d.x, LineHeight, d.z));
                uvs.Add(Vector2.zero);
                uvs.Add(Vector2.right);
                uvs.Add(Vector2.one);
                uvs.Add(Vector2.up);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }

            public Mesh Build()
            {
                Mesh mesh = new Mesh
                {
                    name = "PitchLinesMesh"
                };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
