using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using AgriSkyline3D.Audio;
using AgriSkyline3D.CameraControl;
using AgriSkyline3D.Core;
using AgriSkyline3D.Environment;
using AgriSkyline3D.Map;
using AgriSkyline3D.Planning;
using AgriSkyline3D.Power;
using AgriSkyline3D.Roads;
using AgriSkyline3D.Services;
using AgriSkyline3D.Soul;
using AgriSkyline3D.Traffic;
using AgriSkyline3D.Transit;
using AgriSkyline3D.UI;
using AgriSkyline3D.Visuals;
using AgriSkyline3D.Water;

namespace AgriSkyline3D
{
    /// <summary>
    /// Drop this single script onto an Empty GameObject in a Unity 3D (URP) Scene and press Play!
    /// Automatically initializes:
    /// - 3D Cities: Skylines Camera (WASD + Q/E/Right-Drag Orbit + Scroll Zoom)
    /// - 3D Directional Sun Light (Day/Night cycle)
    /// - 20x20 City Grid with Citizen-owned village
    /// - Real BFS Traffic & Congestion Simulation
    /// - Land Compensation (Eminent Domain) System
    /// - Modern Unity UI Toolkit HUD (CityHUD.uxml + CityHUD.uss)
    /// </summary>
    public class City3DBootstrapper : MonoBehaviour
    {
        private void Start()
        {
            if (GetComponent<CityPrefabCatalog>() == null)
                gameObject.AddComponent<CityPrefabCatalog>();

            Light sun = EnsureSunLight();
            SetupCommercialAtmosphere();
            CreateSurroundingValley();
            EnsureSkylineCamera();

            GameObject systems = new GameObject("CitySystems3D");
            var sim = systems.AddComponent<CitySimulationManager>();
            sim.SunLight = sun;
            systems.AddComponent<CityUndoManager>();

            systems.AddComponent<CompensationSystem>();

            var power = systems.AddComponent<PowerGridManager>();
            var water = systems.AddComponent<WaterSewageManager>();
            systems.AddComponent<CityServiceManager>();

            var grid = systems.AddComponent<CityGridManager>();
            systems.AddComponent<SmoothTerrainMesh>();
            grid.GenerateInitialCity();

            power.MarkDirty();
            water.MarkDirty();

            systems.AddComponent<TrafficManager>();
            systems.AddComponent<MegaTransitManager>();
            systems.AddComponent<SplineRoadGraph>();
            systems.AddComponent<DayNightSeasonManager>();
            systems.AddComponent<CityAudioManager>();
            systems.AddComponent<CitizenVoiceManager>();
            systems.AddComponent<CityPedestrianManager>();
            systems.AddComponent<DistrictLabelManager>();
            systems.AddComponent<BuildingAlertIconManager>();

            SetupUIToolkitHUD(systems);
        }

        private Light EnsureSunLight()
        {
            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                GameObject go = new GameObject("SunLight");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.intensity = 0.95f;
            sun.color = new Color(1.0f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            return sun;
        }

        private void SetupCommercialAtmosphere()
        {
            // 4x MSAA eliminates jagged stair-stepped edges on 3D buildings & roads
            if (QualitySettings.antiAliasing < 4)
                QualitySettings.antiAliasing = 4;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.48f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.36f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.20f, 0.14f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.78f, 0.90f);
            RenderSettings.fogStartDistance = 75f;
            RenderSettings.fogEndDistance = 210f;
        }

        private void CreateSurroundingValley()
        {
            GameObject valley = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valley.name = "SurroundingValleyFloor";
            valley.transform.position = new Vector3(55f, -0.48f, 55f);
            valley.transform.localScale = new Vector3(360f, 0.1f, 360f);
            Destroy(valley.GetComponent<Collider>());
            valley.GetComponent<Renderer>().sharedMaterial = CityAssetLoader.GetPaletteMaterial("SkylinesOliveGrass", new Color(0.28f, 0.36f, 0.16f), 0.05f);
        }

        private void EnsureSkylineCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = false;
            cam.fieldOfView = 48f;
            cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.Skybox;

            var ctrl = cam.GetComponent<SkylineCameraController>();
            if (ctrl == null) ctrl = cam.gameObject.AddComponent<SkylineCameraController>();
            ctrl.SetInitialFocus(new Vector3(54f, 0f, 54f));
        }

        private void SetupUIToolkitHUD(GameObject systems)
        {
            var uxml = Resources.Load<VisualTreeAsset>("UI/CityHUD");
            var uss = Resources.Load<StyleSheet>("UI/CityHUD");

            if (uxml == null)
            {
                Debug.LogError("Missing Resources/UI/CityHUD.uxml!");
                return;
            }

            GameObject uiGo = new GameObject("CityHUD_UIToolkit");
            var doc = uiGo.AddComponent<UIDocument>();

            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            // 1:1 native pixel mapping (no fractional ScaleWithScreenSize blur/pixelation!)
            ps.scaleMode = PanelScaleMode.ConstantPixelSize;
            ps.scale = Screen.height >= 1800 ? 1.5f : 1.0f;
            ps.textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();

            var theme = Resources.Load<ThemeStyleSheet>("UI/CityTheme");
            ps.themeStyleSheet = theme != null ? theme : ScriptableObject.CreateInstance<ThemeStyleSheet>();

            doc.panelSettings = ps;
            doc.visualTreeAsset = uxml;

            if (doc.rootVisualElement != null)
            {
                doc.rootVisualElement.style.flexGrow = 1f;
                doc.rootVisualElement.style.width = Length.Percent(100);
                doc.rootVisualElement.style.height = Length.Percent(100);

                if (uss != null) doc.rootVisualElement.styleSheets.Add(uss);

                // Load primary expressive Vietnamese UI font (Bricolage Grotesque); CityHUDController layers Display & Telemetry voices
                Font uiFont = Resources.Load<Font>("Fonts/BricolageGrotesque-SemiBold")
                           ?? Resources.Load<Font>("Fonts/BricolageGrotesque-Bold")
                           ?? Resources.Load<Font>("Fonts/BeVietnamPro-SemiBold")
                           ?? Font.CreateDynamicFontFromOSFont("Segoe UI", 48)
                           ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (uiFont != null)
                {
                    FontAsset sdfFont = FontAsset.CreateFontAsset(uiFont, 52, 5, GlyphRenderMode.SDFAA, 2048, 2048);
                    if (sdfFont != null)
                        doc.rootVisualElement.style.unityFontDefinition = FontDefinition.FromSDFFont(sdfFont);
                    else
                        doc.rootVisualElement.style.unityFontDefinition = FontDefinition.FromFont(uiFont);
                }
            }

            var hudCtrl = uiGo.AddComponent<CityHUDController>();
            hudCtrl.Init(doc);
        }
    }
}
