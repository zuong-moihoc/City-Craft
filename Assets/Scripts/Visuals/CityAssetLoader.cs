using System.Collections.Generic;
using UnityEngine;

namespace AgriSkyline3D.Visuals
{
    /// <summary>
    /// Loads either a custom Prefab from CityPrefabCatalog or the built-in Low-Poly 3D OBJ from Resources/Models,
    /// and applies a cohesive, warm commercial palette (Synty/Kenney style) on URP Lit materials.
    /// </summary>
    public static class CityAssetLoader
    {
        private static Shader _litShader;
        private static readonly Dictionary<string, Material> _paletteCache = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _litShader = null;
            _paletteCache.Clear();
        }

        public static GameObject SpawnModel(GameObject customOverride, string fallbackResourcePath, Transform parent, Vector3 worldPos, float yawDegrees = 0f, Color? bodyTint = null)
        {
            bool usingCustom = customOverride != null;
            GameObject src = usingCustom ? customOverride : Resources.Load<GameObject>(fallbackResourcePath);
            if (src == null) return null;

            GameObject inst = Object.Instantiate(src, worldPos, Quaternion.Euler(0f, yawDegrees, 0f), parent);
            // Strip sub-colliders so tile raycasting hits only CityTile
            foreach (var col in inst.GetComponentsInChildren<Collider>())
                Object.Destroy(col);

            if (!usingCustom)
                ApplyPaletteMaterials(inst, bodyTint);
            else
                FitExternalPrefabToTile(inst, worldPos, src.name.StartsWith("Vehicle_") ? 0.78f : 1.68f);

            return inst;
        }

        private static void FitExternalPrefabToTile(GameObject inst, Vector3 worldPos, float targetMaxXZ)
        {
            var renderers = inst.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            float maxXZ = Mathf.Max(b.size.x, b.size.z);
            if (maxXZ > 0.001f)
            {
                float scaleFactor = targetMaxXZ / maxXZ;
                inst.transform.localScale *= scaleFactor;

                // Recompute bounds after uniform scaling and snap XZ center + Y bottom flush onto tile
                b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    b.Encapsulate(renderers[i].bounds);

                Vector3 shift = new Vector3(
                    worldPos.x - b.center.x,
                    worldPos.y - b.min.y,
                    worldPos.z - b.center.z);
                inst.transform.position += shift;
            }
        }

        public static Material GetPaletteMaterial(string key, Color color, float smoothness = 0.25f, float metallic = 0f, bool emissive = false)
        {
            if (_litShader == null)
            {
                _litShader = Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                          ?? Shader.Find("Standard");
            }

            if (_paletteCache.TryGetValue(key, out Material mat) && mat != null)
                return mat;

            mat = new Material(_litShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 0.75f);
            }

            _paletteCache[key] = mat;
            return mat;
        }

        private static void ApplyPaletteMaterials(GameObject root, Color? bodyTint)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            foreach (var mr in renderers)
            {
                string n = mr.gameObject.name;
                if (n.StartsWith("WindowGlow_Lamp"))
                {
                    mr.sharedMaterial = GetPaletteMaterial("StreetLampGlow", new Color(1.0f, 0.86f, 0.56f), 0.7f, 0f, emissive: true);
                    var mf = mr.GetComponent<MeshFilter>();
                    Vector3 bulbPos = (mf != null && mf.sharedMesh != null)
                        ? mr.transform.TransformPoint(mf.sharedMesh.bounds.center)
                        : mr.bounds.center;
                    Vector3 roadCenter = root.transform.position;
                    Vector3 poolPos = new Vector3(
                        Mathf.Lerp(bulbPos.x, roadCenter.x, 0.55f),
                        roadCenter.y + 0.115f,
                        Mathf.Lerp(bulbPos.z, roadCenter.z, 0.55f));
                    int gx = Mathf.RoundToInt(roadCenter.x * 0.5f);
                    int gy = Mathf.RoundToInt(roadCenter.z * 0.5f);
                    bool usePointLight = ((gx + gy) & 1) == 0;
                    StreetLampGlowFx.AttachToLamp(root.transform, bulbPos, poolPos,
                        withPointLight: usePointLight, haloScale: 1.35f, poolScale: 3.5f);
                }
                else
                {
                    Material resolved = ResolveGroupMaterial(n, bodyTint);
                    if (mr.sharedMaterial != null && resolved == GetPaletteMaterial("DefaultWhite", new Color(0.9f, 0.9f, 0.9f)))
                    {
                        string matName = mr.sharedMaterial.name.Replace(" (Instance)", "");
                        resolved = ResolveGroupMaterial(matName + "_", bodyTint);
                    }
                    mr.sharedMaterial = resolved;
                }
            }
        }

        private static Material ResolveGroupMaterial(string groupName, Color? bodyTint)
        {
            if (groupName.StartsWith("Asphalt_"))
                return GetPaletteMaterial("Asphalt", new Color(0.20f, 0.22f, 0.26f), 0.15f);
            if (groupName.StartsWith("Sidewalk_"))
                return GetPaletteMaterial("Sidewalk", new Color(0.76f, 0.78f, 0.80f), 0.2f);
            if (groupName.StartsWith("MarkWhite_"))
                return GetPaletteMaterial("MarkWhite", new Color(0.95f, 0.96f, 0.98f), 0.3f);
            if (groupName.StartsWith("MarkYellow_"))
                return GetPaletteMaterial("MarkYellow", new Color(0.98f, 0.80f, 0.18f), 0.3f);
            if (groupName.StartsWith("MetalDark_"))
                return GetPaletteMaterial("MetalDark", new Color(0.24f, 0.27f, 0.32f), 0.55f, 0.6f);
            if (groupName.StartsWith("TrafficRed_"))
                return GetPaletteMaterial("TrafficRed", new Color(0.98f, 0.22f, 0.22f), 0.5f, 0f, emissive: true);
            if (groupName.StartsWith("TrafficGreen_"))
                return GetPaletteMaterial("TrafficGreen", new Color(0.20f, 0.95f, 0.42f), 0.5f, 0f, emissive: true);
            if (groupName.StartsWith("WindowGlow_"))
                return GetPaletteMaterial("WindowGlow", new Color(1.0f, 0.88f, 0.48f), 0.7f, 0f, emissive: true);
            if (groupName.StartsWith("Soil_"))
                return GetPaletteMaterial("Soil", new Color(0.46f, 0.31f, 0.19f), 0.1f);
            if (groupName.StartsWith("SoilDark_"))
                return GetPaletteMaterial("SoilDark", new Color(0.35f, 0.23f, 0.14f), 0.1f);
            if (groupName.StartsWith("Leaf_"))
                return GetPaletteMaterial("Leaf", new Color(0.22f, 0.62f, 0.26f), 0.2f);
            if (groupName.StartsWith("LeafBright_"))
                return GetPaletteMaterial("LeafBright", new Color(0.38f, 0.78f, 0.30f), 0.25f);
            if (groupName.StartsWith("WheatStem_"))
                return GetPaletteMaterial("WheatStem", new Color(0.76f, 0.68f, 0.25f), 0.2f);
            if (groupName.StartsWith("WheatGold_"))
                return GetPaletteMaterial("WheatGold", new Color(0.96f, 0.76f, 0.18f), 0.3f);
            if (groupName.StartsWith("Wood_"))
                return GetPaletteMaterial("Wood", new Color(0.54f, 0.35f, 0.20f), 0.18f);
            if (groupName.StartsWith("GrassYard_"))
                return GetPaletteMaterial("GrassYard", new Color(0.36f, 0.70f, 0.34f), 0.15f);
            if (groupName.StartsWith("WallCream_"))
                return GetPaletteMaterial("WallCream", new Color(0.95f, 0.91f, 0.83f), 0.2f);
            if (groupName.StartsWith("WallSand_"))
                return GetPaletteMaterial("WallSand", new Color(0.90f, 0.83f, 0.72f), 0.25f);
            if (groupName.StartsWith("RoofRed_"))
                return GetPaletteMaterial("RoofRed", new Color(0.84f, 0.30f, 0.24f), 0.25f);
            if (groupName.StartsWith("Brick_"))
                return GetPaletteMaterial("Brick", new Color(0.64f, 0.28f, 0.22f), 0.15f);
            if (groupName.StartsWith("RockGrey_"))
                return GetPaletteMaterial("RockGrey", new Color(0.46f, 0.49f, 0.52f), 0.12f);
            if (groupName.StartsWith("RockDark_"))
                return GetPaletteMaterial("RockDark", new Color(0.32f, 0.35f, 0.38f), 0.10f);
            if (groupName.StartsWith("SnowWhite_"))
                return GetPaletteMaterial("SnowWhite", new Color(0.94f, 0.96f, 0.99f), 0.35f);
            if (groupName.StartsWith("Insulator_"))
                return GetPaletteMaterial("Insulator", new Color(0.84f, 0.94f, 0.98f), 0.85f, 0.10f);
            if (groupName.StartsWith("Copper_"))
                return GetPaletteMaterial("Copper", new Color(0.86f, 0.50f, 0.24f), 0.72f, 0.85f);
            if (groupName.StartsWith("SteelBlue_"))
                return GetPaletteMaterial("SteelBlue", new Color(0.52f, 0.63f, 0.74f), 0.6f, 0.5f);
            if (groupName.StartsWith("PipeBlue_"))
                return GetPaletteMaterial("PipeBlue", new Color(0.14f, 0.62f, 0.88f), 0.55f, 0.35f);
            if (groupName.StartsWith("SewageBrown_"))
                return GetPaletteMaterial("SewageBrown", new Color(0.42f, 0.28f, 0.16f), 0.35f, 0.05f);
            if (groupName.StartsWith("HazardOrange_"))
                return GetPaletteMaterial("HazardOrange", new Color(0.96f, 0.50f, 0.10f), 0.35f, 0.10f);
            if (groupName.StartsWith("BusYellow_"))
                return GetPaletteMaterial("BusYellow", new Color(0.98f, 0.78f, 0.12f), 0.55f, 0.15f);
            if (groupName.StartsWith("FireRed_"))
                return GetPaletteMaterial("FireRed", new Color(0.86f, 0.16f, 0.16f), 0.55f, 0.20f);
            if (groupName.StartsWith("ClinicWhite_"))
                return GetPaletteMaterial("ClinicWhite", new Color(0.96f, 0.98f, 1.00f), 0.40f, 0.05f);
            if (groupName.StartsWith("CompostGreen_"))
                return GetPaletteMaterial("CompostGreen", new Color(0.24f, 0.68f, 0.38f), 0.30f, 0.08f);
            if (groupName.StartsWith("RailSteel_"))
                return GetPaletteMaterial("RailSteel", new Color(0.44f, 0.47f, 0.52f), 0.68f, 0.75f);
            if (groupName.StartsWith("TrashGrey_"))
                return GetPaletteMaterial("TrashGrey", new Color(0.46f, 0.44f, 0.40f), 0.12f, 0.05f);
            if (groupName.StartsWith("HillGrass_"))
                return GetPaletteMaterial("HillGrass", new Color(0.37f, 0.64f, 0.26f), 0.15f);
            if (groupName.StartsWith("HillMeadow_"))
                return GetPaletteMaterial("HillMeadow", new Color(0.27f, 0.48f, 0.19f), 0.14f);
            if (groupName.StartsWith("MossRock_"))
                return GetPaletteMaterial("MossRock", new Color(0.35f, 0.40f, 0.32f), 0.12f);
            if (groupName.StartsWith("AlpineRock_"))
                return GetPaletteMaterial("AlpineRock", new Color(0.45f, 0.47f, 0.50f), 0.12f);
            if (groupName.StartsWith("AlpineSlate_"))
                return GetPaletteMaterial("AlpineSlate", new Color(0.31f, 0.34f, 0.37f), 0.10f);
            if (groupName.StartsWith("StoneWall_"))
                return GetPaletteMaterial("StoneWall", new Color(0.49f, 0.47f, 0.43f), 0.14f);
            if (groupName.StartsWith("StoneDark_"))
                return GetPaletteMaterial("StoneDark", new Color(0.33f, 0.31f, 0.28f), 0.12f);
            if (groupName.StartsWith("MeadowSun_"))
                return GetPaletteMaterial("MeadowSun", new Color(0.46f, 0.75f, 0.30f), 0.16f);
            if (groupName.StartsWith("PineDark_"))
                return GetPaletteMaterial("PineDark", new Color(0.14f, 0.38f, 0.22f), 0.18f);
            if (groupName.StartsWith("PineBright_"))
                return GetPaletteMaterial("PineBright", new Color(0.24f, 0.54f, 0.28f), 0.20f);
            if (groupName.StartsWith("TrunkBark_"))
                return GetPaletteMaterial("TrunkBark", new Color(0.38f, 0.25f, 0.16f), 0.12f);
            if (groupName.StartsWith("CliffSun_"))
                return GetPaletteMaterial("CliffSun", new Color(0.62f, 0.64f, 0.67f), 0.14f);
            if (groupName.StartsWith("CliffShadow_"))
                return GetPaletteMaterial("CliffShadow", new Color(0.31f, 0.36f, 0.43f), 0.12f);
            if (groupName.StartsWith("CliffWarm_"))
                return GetPaletteMaterial("CliffWarm", new Color(0.56f, 0.44f, 0.33f), 0.13f);
            if (groupName.StartsWith("RidgeFrost_"))
                return GetPaletteMaterial("RidgeFrost", new Color(0.86f, 0.90f, 0.94f), 0.28f);
            if (groupName.StartsWith("StoneLight_"))
                return GetPaletteMaterial("StoneLight", new Color(0.64f, 0.61f, 0.56f), 0.15f);
            if (groupName.StartsWith("HazardYellow_"))
                return GetPaletteMaterial("HazardYellow", new Color(0.98f, 0.78f, 0.12f), 0.35f);

            if (groupName.StartsWith("GlassSky_"))
            {
                if (bodyTint.HasValue)
                    return GetPaletteMaterial("CarBody_" + ColorUtility.ToHtmlStringRGB(bodyTint.Value), bodyTint.Value, 0.65f, 0.2f);
                return GetPaletteMaterial("GlassSky", new Color(0.28f, 0.68f, 0.92f), 0.8f, 0.35f);
            }

            return GetPaletteMaterial("DefaultWhite", new Color(0.9f, 0.9f, 0.9f));
        }
    }
}
