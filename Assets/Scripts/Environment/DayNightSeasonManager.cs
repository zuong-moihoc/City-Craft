using System;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Environment
{
    public enum SeasonType
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3
    }

    public enum WeatherType
    {
        Sunny = 0,
        Rain = 1,
        Drought = 2
    }

    public enum LuminaPreset
    {
        Standard = 0,
        Cinematic = 1,
        GoldenWarm = 2,
        Vibrant = 3
    }

    /// <summary>
    /// Controls the 24-hour Day/Night lighting & WindowGlow emission cycle,
    /// the 4-season agricultural multiplier cycle, and dynamic weather with a
    /// lightweight camera-following falling rain ParticleSystem.
    /// </summary>
    public class DayNightSeasonManager : MonoBehaviour
    {
        public static DayNightSeasonManager Instance { get; private set; }

        [Header("Cycle State")]
        public SeasonType CurrentSeason = SeasonType.Spring;
        public WeatherType CurrentWeather = WeatherType.Sunny;
        public LuminaPreset CurrentLumina = LuminaPreset.Standard;
        public bool FastDayNight = false;
        public float NightGlowFactor { get; private set; }
        private int _seasonOffset = 0;
        private SeasonType _lastAppliedVisualSeason = (SeasonType)(-1);

        [Header("Weather Timing")]
        [SerializeField] private float _weatherChangeInterval = 25f;
        private float _weatherTimer = 0f;

        [Header("Lighting References")]
        private Light _cachedSunLight;
        private Material _windowGlowMat;
        private bool _windowGlowInitialized = false;
        private Material _streetLampGlowMat;
        private bool _streetLampInitialized = false;
        private int _snapLightingFrames = 0;

        [Header("Flood Disaster State")]
        public bool IsFlooding { get; private set; }
        private float _floodTimer = 0f;
        private GameObject _floodPlane;

        [Header("Rain & Snow VFX")]
        private GameObject _rainObj;
        private ParticleSystem _rainParticles;
        private GameObject _snowObj;
        private ParticleSystem _snowParticles;

        private static readonly Color WindowGlowBaseColor = new Color(1.0f, 0.88f, 0.48f);

        // 4-Phase Day / Night color palettes (Sáng / Trưa / Chiều Hoàng Hôn / Tối)
        private static readonly Color DawnSunColor = new Color(1.00f, 0.72f, 0.50f);
        private static readonly Color NoonSunColor = new Color(1.00f, 0.97f, 0.90f);
        private static readonly Color SunsetSunColor = new Color(1.00f, 0.50f, 0.22f);
        private static readonly Color NightMoonColor = new Color(0.48f, 0.64f, 0.96f);

        private static readonly Color DawnAmbientSky = new Color(0.78f, 0.62f, 0.64f);
        private static readonly Color DayAmbientSky = new Color(0.54f, 0.74f, 0.94f);
        private static readonly Color SunsetAmbientSky = new Color(0.84f, 0.44f, 0.34f);
        private static readonly Color NightAmbientSky = new Color(0.08f, 0.12f, 0.24f);

        private static readonly Color DawnAmbientEquator = new Color(0.70f, 0.54f, 0.46f);
        private static readonly Color DayAmbientEquator = new Color(0.48f, 0.56f, 0.50f);
        private static readonly Color SunsetAmbientEquator = new Color(0.76f, 0.42f, 0.28f);
        private static readonly Color NightAmbientEquator = new Color(0.07f, 0.10f, 0.18f);

        private static readonly Color DawnAmbientGround = new Color(0.34f, 0.28f, 0.24f);
        private static readonly Color DayAmbientGround = new Color(0.22f, 0.28f, 0.20f);
        private static readonly Color SunsetAmbientGround = new Color(0.36f, 0.22f, 0.16f);
        private static readonly Color NightAmbientGround = new Color(0.05f, 0.07f, 0.12f);

        private static readonly Color DawnFogColor = new Color(0.82f, 0.66f, 0.60f);
        private static readonly Color DayFogColor = new Color(0.68f, 0.80f, 0.92f);
        private static readonly Color SunsetFogColor = new Color(0.86f, 0.52f, 0.36f);
        private static readonly Color NightFogColor = new Color(0.07f, 0.10f, 0.19f);

        private static readonly Color RainFogTint = new Color(0.45f, 0.50f, 0.56f);
        private static readonly Color DroughtFogTint = new Color(0.86f, 0.74f, 0.54f);

        public string CurrentSeasonLabel
        {
            get
            {
                switch (CurrentSeason)
                {
                    case SeasonType.Spring: return "Xuân";
                    case SeasonType.Summer: return "Hạ";
                    case SeasonType.Autumn: return "Thu";
                    case SeasonType.Winter: return "Đông";
                    default: return "Xuân";
                }
            }
        }

        public float CropSeasonMultiplier
        {
            get
            {
                switch (CurrentSeason)
                {
                    case SeasonType.Spring: return 1.25f;
                    case SeasonType.Summer: return 1.15f;
                    case SeasonType.Autumn: return 1.35f;
                    case SeasonType.Winter: return 0.65f;
                    default: return 1.0f;
                }
            }
        }

        public string CurrentWeatherLabel
        {
            get
            {
                switch (CurrentWeather)
                {
                    case WeatherType.Sunny: return "Nắng";
                    case WeatherType.Rain: return "Mưa";
                    case WeatherType.Drought: return "Hạn hán";
                    default: return "Nắng";
                }
            }
        }

        public bool IsRaining => CurrentWeather == WeatherType.Rain;

        public float CropWeatherMultiplier
        {
            get
            {
                switch (CurrentWeather)
                {
                    case WeatherType.Rain: return 1.45f;
                    case WeatherType.Drought: return 0.55f;
                    case WeatherType.Sunny:
                    default: return 1.0f;
                }
            }
        }

        public float TotalCropMultiplier => CropSeasonMultiplier * CropWeatherMultiplier;

        public int CurrentTimePhaseIndex
        {
            get
            {
                float t = CitySimulationManager.Instance != null ? CitySimulationManager.Instance.TimeOfDay : 10.5f;
                if (t >= 5.0f && t < 9.0f) return 0;   // Sáng
                if (t >= 9.0f && t < 15.5f) return 1;  // Trưa
                if (t >= 15.5f && t < 19.2f) return 2; // Chiều
                return 3;                              // Tối
            }
        }

        public string CurrentTimePhaseLabel
        {
            get
            {
                switch (CurrentTimePhaseIndex)
                {
                    case 0: return "Sáng";
                    case 1: return "Trưa";
                    case 2: return "Chiều";
                    default: return "Tối";
                }
            }
        }

        public string CurrentLuminaLabel
        {
            get
            {
                switch (CurrentLumina)
                {
                    case LuminaPreset.Cinematic: return "Điện ảnh";
                    case LuminaPreset.GoldenWarm: return "Ấm áp";
                    case LuminaPreset.Vibrant: return "Rực rỡ";
                    default: return "Chuẩn";
                }
            }
        }

        public void CycleLuminaPreset()
        {
            CurrentLumina = (LuminaPreset)(((int)CurrentLumina + 1) % 4);
            _snapLightingFrames = 2;
            CitySimulationManager.Instance?.Notify($"Bộ lọc màu Lumina: [{CurrentLuminaLabel}]!");
        }

        public void CycleWeatherManual()
        {
            CurrentWeather = (WeatherType)(((int)CurrentWeather + 1) % 3);
            OnWeatherChanged?.Invoke(CurrentWeather);
            _snapLightingFrames = 2;
            CitySimulationManager.Instance?.Notify($"Thời tiết: [{CurrentWeatherLabel}] (Năng suất cây x{CropWeatherMultiplier:0.00})");
        }

        public void CycleSeasonManual()
        {
            _seasonOffset = (_seasonOffset + 1) % 4;
            var sim = CitySimulationManager.Instance;
            int baseIdx = sim != null ? (sim.CurrentDate.DayOfYear % 40) / 10 : 0;
            CurrentSeason = (SeasonType)((baseIdx + _seasonOffset) % 4);
            OnSeasonChanged?.Invoke(CurrentSeason);
            ApplySeasonVisuals(CurrentSeason);
            _snapLightingFrames = 2;
            sim?.Notify($"Chuyển sang mùa [{CurrentSeasonLabel}] (Năng suất cây trồng x{CropSeasonMultiplier:0.00})");
        }

        public void CycleTimePreset()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;
            int next = (CurrentTimePhaseIndex + 1) % 4;
            float[] presetHours = { 6.5f, 12.0f, 17.5f, 21.5f };
            string[] presetLabels = { "Sáng (Bình minh)", "Trưa", "Chiều (Hoàng hôn)", "Tối (Ban đêm)" };
            sim.TimeOfDay = presetHours[next];
            _snapLightingFrames = 2;
            ApplyDayNightLighting(sim.TimeOfDay, sim);
            int h = Mathf.FloorToInt(sim.TimeOfDay);
            int m = Mathf.FloorToInt((sim.TimeOfDay - h) * 60f);
            sim.Notify($"Chuyển ánh sáng: {presetLabels[next]} ({h:00}:{m:00})");
        }

        public event Action<SeasonType> OnSeasonChanged;
        public event Action<WeatherType> OnWeatherChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureRainSystem();
            EnsureSnowSystem();
        }

        private void OnEnable()
        {
            if (Instance == null)
                Instance = this;
            EnsureRainSystem();
            EnsureSnowSystem();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (_floodPlane != null) { Destroy(_floodPlane); _floodPlane = null; }
            if (_rainObj != null)
            {
                Destroy(_rainObj);
                _rainObj = null;
                _rainParticles = null;
            }
            if (_snowObj != null)
            {
                Destroy(_snowObj);
                _snowObj = null;
                _snowParticles = null;
            }
        }

        public void ToggleDayNightFast()
        {
            FastDayNight = !FastDayNight;
            var sim = CitySimulationManager.Instance;
            if (sim != null)
            {
                sim.Notify(FastDayNight
                    ? "Đã bật tua nhanh Ngày/Đêm!"
                    : "Đã trở về tốc độ Ngày/Đêm bình thường.");
            }
        }

        public void TriggerFlood(float duration = 20f)
        {
            IsFlooding = true;
            _floodTimer = Mathf.Max(_floodTimer, duration);
            if (_floodPlane == null)
            {
                _floodPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _floodPlane.name = "FloodWaterPlane";
                _floodPlane.transform.position = new Vector3(55f, -0.35f, 55f);
                _floodPlane.transform.localScale = new Vector3(120f, 0.12f, 120f);
                Destroy(_floodPlane.GetComponent<Collider>());
                _floodPlane.GetComponent<Renderer>().sharedMaterial =
                    CityAssetLoader.GetPaletteMaterial("FloodBrownBlue", new Color(0.24f, 0.42f, 0.48f), 0.72f, 0.15f);
            }
            _floodPlane.SetActive(true);
            CitySimulationManager.Instance?.Notify("LŨ SÔNG DÂNG! Nước đang ngập ven sông — xây Bờ Kè (tab Xanh) để bảo vệ ruộng & nhà!");
        }

        private void Update()
        {
            var sim = CitySimulationManager.Instance;
            float timeOfDay = sim != null ? sim.TimeOfDay : 10.5f;
            float dt = sim != null ? Time.deltaTime * sim.EffectiveSpeed : Time.deltaTime;

            // Optional fast day/night preview progression
            if (FastDayNight && sim != null)
            {
                sim.TimeOfDay = (sim.TimeOfDay + Time.deltaTime * 2.8f) % 24f;
                timeOfDay = sim.TimeOfDay;
            }

            // 1. Update Season from CurrentDate.DayOfYear % 40 / 10 + manual offset
            if (sim != null)
            {
                int seasonIdx = ((sim.CurrentDate.DayOfYear % 40) / 10 + _seasonOffset) % 4;
                SeasonType nextSeason = (SeasonType)seasonIdx;
                if (nextSeason != CurrentSeason)
                {
                    CurrentSeason = nextSeason;
                    OnSeasonChanged?.Invoke(CurrentSeason);
                }
            }
            if (_lastAppliedVisualSeason != CurrentSeason)
                ApplySeasonVisuals(CurrentSeason);

            // 2. Dynamic Weather changing gently every ~25 game seconds
            if (dt > 0f)
            {
                _weatherTimer += dt;
                if (_weatherTimer >= _weatherChangeInterval)
                {
                    _weatherTimer = 0f;
                    AdvanceWeather();
                }
            }

            // 3. Apply Day/Night Lighting & WindowGlow emission
            ApplyDayNightLighting(timeOfDay, sim);

            // 4. Update Rain & Winter Snow ParticleSystems following main camera
            UpdateRainSystem();
            UpdateSnowSystem();

            // 5. Update rising/receding Flood water plane
            if (_floodPlane != null)
            {
                if (IsFlooding)
                {
                    if (dt > 0f)
                    {
                        _floodTimer -= dt;
                        if (_floodTimer <= 0f) IsFlooding = false;
                    }
                    Vector3 p = _floodPlane.transform.position;
                    p.y = Mathf.MoveTowards(p.y, 0.18f, Time.deltaTime * 0.25f);
                    _floodPlane.transform.position = p;
                }
                else
                {
                    Vector3 p = _floodPlane.transform.position;
                    p.y = Mathf.MoveTowards(p.y, -0.45f, Time.deltaTime * 0.22f);
                    _floodPlane.transform.position = p;
                    if (p.y <= -0.40f) _floodPlane.SetActive(false);
                }
            }
        }

        private void AdvanceWeather()
        {
            float roll = UnityEngine.Random.value;
            WeatherType nextWeather;

            // Slightly season-flavored probabilities
            switch (CurrentSeason)
            {
                case SeasonType.Spring:
                    nextWeather = roll < 0.55f ? WeatherType.Sunny : (roll < 0.90f ? WeatherType.Rain : WeatherType.Drought);
                    break;
                case SeasonType.Summer:
                    nextWeather = roll < 0.45f ? WeatherType.Sunny : (roll < 0.70f ? WeatherType.Rain : WeatherType.Drought);
                    break;
                case SeasonType.Autumn:
                    nextWeather = roll < 0.55f ? WeatherType.Sunny : (roll < 0.85f ? WeatherType.Rain : WeatherType.Drought);
                    break;
                case SeasonType.Winter:
                default:
                    nextWeather = roll < 0.60f ? WeatherType.Sunny : (roll < 0.90f ? WeatherType.Rain : WeatherType.Drought);
                    break;
            }

            if (nextWeather == CurrentWeather)
            {
                // Nudge to a different state occasionally so weather visibly transitions
                nextWeather = (WeatherType)(((int)CurrentWeather + 1) % 3);
            }

            CurrentWeather = nextWeather;
            OnWeatherChanged?.Invoke(CurrentWeather);

            var sim = CitySimulationManager.Instance;
            if (sim != null)
            {
                sim.Notify($"Thời tiết chuyển sang: {CurrentWeatherLabel} (Năng suất cây trồng x{CropWeatherMultiplier:0.00})");
            }
        }

        private void ApplyDayNightLighting(float timeOfDay, CitySimulationManager sim)
        {
            float tNorm = Mathf.Repeat(timeOfDay, 24f);

            // Smooth 4-phase weights across 24h: Sáng (06:30), Trưa (12:00), Chiều (17:30), Tối (21:30..04:30)
            float dawnW = Mathf.Clamp01(1f - Mathf.Abs(tNorm - 6.5f) / 2.6f);
            dawnW = dawnW * dawnW * (3f - 2f * dawnW);

            float sunsetW = Mathf.Clamp01(1f - Mathf.Abs(tNorm - 17.5f) / 2.4f);
            sunsetW = sunsetW * sunsetW * (3f - 2f * sunsetW);

            float noonW = 0f;
            if (tNorm >= 6.5f && tNorm <= 17.5f)
            {
                float u = Mathf.InverseLerp(6.5f, 12.0f, Mathf.Min(tNorm, 12.0f));
                float d = Mathf.InverseLerp(17.5f, 12.0f, Mathf.Max(tNorm, 12.0f));
                noonW = Mathf.Clamp01(Mathf.Min(u, d) * 1.45f);
                noonW = noonW * noonW * (3f - 2f * noonW);
            }

            float sumDay = dawnW + noonW + sunsetW;
            float nightW = Mathf.Clamp01(1f - sumDay);
            float totalW = sumDay + nightW;
            if (totalW > 0.0001f)
            {
                dawnW /= totalW;
                noonW /= totalW;
                sunsetW /= totalW;
                nightW /= totalW;
            }

            float dayFactor = 1f - nightW;

            // True East -> South -> West solar arc during daylight, cool moonlight at night
            bool isSunUp = tNorm >= 5.5f && tNorm <= 18.75f;
            Quaternion targetRot;
            if (isSunUp)
            {
                float arcT = Mathf.InverseLerp(5.5f, 18.75f, tNorm);
                float pitch = Mathf.Sin(arcT * Mathf.PI) * 54f + 8f;
                float yaw = Mathf.Lerp(-108f, 108f, arcT);
                targetRot = Quaternion.Euler(pitch, yaw, 0f);
            }
            else
            {
                targetRot = Quaternion.Euler(38f, -42f, 0f);
            }

            float targetIntensity = dawnW * 0.92f + noonW * 1.22f + sunsetW * 0.98f + nightW * 0.26f;
            if (CurrentWeather == WeatherType.Rain)
                targetIntensity *= 0.62f;
            else if (CurrentWeather == WeatherType.Drought)
                targetIntensity *= 1.08f;

            Color baseSunColor = DawnSunColor * dawnW + NoonSunColor * noonW + SunsetSunColor * sunsetW + NightMoonColor * nightW;
            if (CurrentWeather == WeatherType.Rain)
                baseSunColor = Color.Lerp(baseSunColor, new Color(0.68f, 0.74f, 0.82f), 0.45f);
            else if (CurrentWeather == WeatherType.Drought)
                baseSunColor = Color.Lerp(baseSunColor, new Color(1.0f, 0.88f, 0.66f), 0.30f);

            Color targetSky = DawnAmbientSky * dawnW + DayAmbientSky * noonW + SunsetAmbientSky * sunsetW + NightAmbientSky * nightW;
            Color targetEquator = DawnAmbientEquator * dawnW + DayAmbientEquator * noonW + SunsetAmbientEquator * sunsetW + NightAmbientEquator * nightW;
            Color targetGround = DawnAmbientGround * dawnW + DayAmbientGround * noonW + SunsetAmbientGround * sunsetW + NightAmbientGround * nightW;
            Color targetFog = DawnFogColor * dawnW + DayFogColor * noonW + SunsetFogColor * sunsetW + NightFogColor * nightW;

            // Lumina Color Grading Presets
            switch (CurrentLumina)
            {
                case LuminaPreset.Cinematic:
                    targetIntensity *= 1.08f;
                    baseSunColor = Color.Lerp(baseSunColor, new Color(0.95f, 0.88f, 0.80f), 0.25f);
                    targetSky = Color.Lerp(targetSky, new Color(0.24f, 0.36f, 0.52f), 0.26f);
                    targetFog = Color.Lerp(targetFog, new Color(0.26f, 0.34f, 0.44f), 0.22f);
                    break;
                case LuminaPreset.GoldenWarm:
                    targetIntensity *= 1.04f;
                    baseSunColor = Color.Lerp(baseSunColor, new Color(1.00f, 0.78f, 0.48f), 0.32f);
                    targetSky = Color.Lerp(targetSky, new Color(0.88f, 0.66f, 0.44f), 0.24f);
                    targetFog = Color.Lerp(targetFog, new Color(0.88f, 0.70f, 0.50f), 0.25f);
                    break;
                case LuminaPreset.Vibrant:
                    targetIntensity *= 1.18f;
                    baseSunColor = Color.Lerp(baseSunColor, Color.white, 0.22f);
                    targetSky = Color.Lerp(targetSky, new Color(0.42f, 0.76f, 1.00f), 0.25f);
                    targetEquator = Color.Lerp(targetEquator, new Color(0.52f, 0.72f, 0.56f), 0.20f);
                    break;
            }

            if (CurrentWeather == WeatherType.Rain)
            {
                targetSky = Color.Lerp(targetSky, RainFogTint, 0.45f);
                targetFog = Color.Lerp(targetFog, RainFogTint, 0.55f);
            }
            else if (CurrentWeather == WeatherType.Drought)
            {
                targetFog = Color.Lerp(targetFog, DroughtFogTint, 0.28f);
            }

            if (CurrentSeason == SeasonType.Autumn)
            {
                baseSunColor = Color.Lerp(baseSunColor, new Color(1.0f, 0.78f, 0.48f), 0.16f);
                targetFog = Color.Lerp(targetFog, new Color(0.86f, 0.68f, 0.48f), 0.12f);
            }
            else if (CurrentSeason == SeasonType.Winter)
            {
                baseSunColor = Color.Lerp(baseSunColor, new Color(0.82f, 0.90f, 1.0f), 0.20f);
                targetSky = Color.Lerp(targetSky, new Color(0.70f, 0.78f, 0.88f), 0.16f);
                targetFog = Color.Lerp(targetFog, new Color(0.78f, 0.84f, 0.92f), 0.18f);
            }

            bool snap = _snapLightingFrames > 0;
            if (snap) _snapLightingFrames--;
            float lerpRate = snap ? 1f : Mathf.Clamp01(Time.deltaTime * 2.5f);

            Light sun = ResolveSunLight(sim);
            if (sun != null)
            {
                RenderSettings.sun = sun;
                sun.transform.rotation = snap ? targetRot : Quaternion.Slerp(sun.transform.rotation, targetRot, lerpRate);
                sun.intensity = Mathf.Lerp(sun.intensity, targetIntensity, lerpRate);
                sun.color = Color.Lerp(sun.color, baseSunColor, lerpRate);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, targetSky, lerpRate);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, targetEquator, lerpRate);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, targetGround, lerpRate);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFog, lerpRate);

            if (Camera.main != null)
                Camera.main.backgroundColor = Color.Lerp(Camera.main.backgroundColor, targetSky, lerpRate);

            // WindowGlow & StreetLampGlow emission: OFF during daylight (06:15..17:30), warm glow at dusk & night!
            UpdateWindowGlowEmission(tNorm);
        }

        private Light ResolveSunLight(CitySimulationManager sim)
        {
            if (sim != null && sim.SunLight != null)
            {
                _cachedSunLight = sim.SunLight;
                return _cachedSunLight;
            }
            if (_cachedSunLight != null)
                return _cachedSunLight;

            _cachedSunLight = RenderSettings.sun;
            if (_cachedSunLight == null)
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        _cachedSunLight = lights[i];
                        break;
                    }
                }
            }
            return _cachedSunLight;
        }

        private void UpdateWindowGlowEmission(float timeOfDay)
        {
            float tNorm = Mathf.Repeat(timeOfDay, 24f);
            float lampGlow;
            if (tNorm >= 6.25f && tNorm <= 17.5f)
                lampGlow = 0f; // Daylight: lights completely OFF!
            else if (tNorm > 17.5f && tNorm < 18.75f)
                lampGlow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17.5f, 18.75f, tNorm));
            else if (tNorm > 5.25f && tNorm < 6.25f)
                lampGlow = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(5.25f, 6.25f, tNorm));
            else
                lampGlow = 1f;

            NightGlowFactor = lampGlow;
            StreetLampGlowFx.UpdateGlobalIntensity(NightGlowFactor);

            if (!_windowGlowInitialized || _windowGlowMat == null)
            {
                _windowGlowMat = CityAssetLoader.GetPaletteMaterial("WindowGlow", WindowGlowBaseColor, 0.7f, 0f, emissive: true);
                _windowGlowInitialized = _windowGlowMat != null;
            }
            if (_windowGlowMat != null)
            {
                Color winBase = Color.Lerp(new Color(0.34f, 0.52f, 0.68f), WindowGlowBaseColor, lampGlow);
                _windowGlowMat.color = winBase;
                if (_windowGlowMat.HasProperty("_BaseColor")) _windowGlowMat.SetColor("_BaseColor", winBase);
                if (_windowGlowMat.HasProperty("_EmissionColor"))
                {
                    if (lampGlow > 0.01f)
                    {
                        _windowGlowMat.EnableKeyword("_EMISSION");
                        _windowGlowMat.SetColor("_EmissionColor", WindowGlowBaseColor * (2.25f * lampGlow));
                    }
                    else
                    {
                        _windowGlowMat.SetColor("_EmissionColor", Color.black);
                    }
                }
            }

            if (!_streetLampInitialized || _streetLampGlowMat == null)
            {
                _streetLampGlowMat = CityAssetLoader.GetPaletteMaterial("StreetLampGlow", new Color(1.0f, 0.86f, 0.56f), 0.7f, 0f, emissive: true);
                _streetLampInitialized = _streetLampGlowMat != null;
            }
            if (_streetLampGlowMat != null)
            {
                Color bulbBase = Color.Lerp(new Color(0.52f, 0.56f, 0.60f), new Color(1.0f, 0.88f, 0.58f), lampGlow);
                _streetLampGlowMat.color = bulbBase;
                if (_streetLampGlowMat.HasProperty("_BaseColor")) _streetLampGlowMat.SetColor("_BaseColor", bulbBase);
                if (_streetLampGlowMat.HasProperty("_EmissionColor"))
                {
                    if (lampGlow > 0.01f)
                    {
                        _streetLampGlowMat.EnableKeyword("_EMISSION");
                        _streetLampGlowMat.SetColor("_EmissionColor", new Color(1.0f, 0.86f, 0.56f) * (2.40f * lampGlow));
                    }
                    else
                    {
                        _streetLampGlowMat.SetColor("_EmissionColor", Color.black);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            StreetLampGlowFx.UpdateBillboards(Camera.main);
        }

        private void EnsureRainSystem()
        {
            if (_rainObj != null && _rainParticles != null)
                return;

            _rainObj = new GameObject("DynamicRainVFX");
            _rainObj.transform.SetParent(transform, false);

            _rainParticles = _rainObj.AddComponent<ParticleSystem>();
            var main = _rainParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 450;
            main.startLifetime = 0.85f;
            main.startSpeed = 24f;
            main.startSize = 0.028f;
            main.startColor = new Color(0.76f, 0.86f, 0.98f, 0.32f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;

            var emission = _rainParticles.emission;
            emission.rateOverTime = 260f;

            var shape = _rainParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            float weatherSpan = AgriSkyline3D.Map.CityGridManager.Instance != null
                ? AgriSkyline3D.Map.CityGridManager.Instance.Width * AgriSkyline3D.Map.CityGridManager.Instance.TileSize
                : 168f;
            shape.scale = new Vector3(weatherSpan, 1f, weatherSpan);
            shape.rotation = new Vector3(90f, 0f, 0f); // Emit straight down

            var psRenderer = _rainObj.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            psRenderer.velocityScale = 0.045f;
            psRenderer.lengthScale = 1.4f;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;

            // Built-in Render Pipeline compatible soft alpha-blended raindrop texture (no solid sticks!)
            Texture2D rainTex = CreateSoftRainTexture(16, 64);
            Shader particleShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                                 ?? Shader.Find("Sprites/Default")
                                 ?? Shader.Find("Particles/Standard Unlit");
            if (particleShader != null)
            {
                Material rainMat = new Material(particleShader);
                rainMat.mainTexture = rainTex;
                if (rainMat.HasProperty("_MainTex"))
                    rainMat.SetTexture("_MainTex", rainTex);
                Color matColor = new Color(0.78f, 0.88f, 1.0f, 0.32f);
                rainMat.color = matColor;
                if (rainMat.HasProperty("_TintColor"))
                    rainMat.SetColor("_TintColor", matColor);
                if (rainMat.HasProperty("_Color"))
                    rainMat.SetColor("_Color", matColor);
                rainMat.renderQueue = 3000;
                psRenderer.sharedMaterial = rainMat;
            }

            _rainObj.transform.rotation = Quaternion.Euler(8f, 0f, 4f);
            _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static Texture2D CreateSoftRainTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] px = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float vy = Mathf.Sin(v * Mathf.PI);
                vy = vy * vy;
                for (int x = 0; x < width; x++)
                {
                    float u = ((x + 0.5f) / width - 0.5f) * 2f;
                    float vx = Mathf.Exp(-u * u * 5.2f);
                    float a = Mathf.Clamp01(vx * vy);
                    px[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private void UpdateRainSystem()
        {
            if (_rainParticles == null || _rainObj == null)
                return;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 camPos = mainCam.transform.position;
                Vector3 forwardFlat = mainCam.transform.forward;
                forwardFlat.y = 0f;
                if (forwardFlat.sqrMagnitude > 0.001f)
                    forwardFlat.Normalize();

                Vector3 targetPos = camPos + forwardFlat * 10f + Vector3.up * 16f;
                _rainObj.transform.position = targetPos;
            }

            if (IsRaining)
            {
                if (!_rainParticles.isPlaying)
                    _rainParticles.Play();
            }
            else
            {
                if (_rainParticles.isPlaying)
                    _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void ApplySeasonVisuals(SeasonType season)
        {
            _lastAppliedVisualSeason = season;

            Color leaf, leafBright, grass, fertile, hill, mtnGround, sidewalk, asphalt;
            switch (season)
            {
                case SeasonType.Summer:
                    leaf       = new Color(0.16f, 0.54f, 0.20f);
                    leafBright = new Color(0.34f, 0.72f, 0.24f);
                    grass      = new Color(0.34f, 0.44f, 0.16f);
                    fertile    = new Color(0.38f, 0.44f, 0.14f);
                    hill       = new Color(0.28f, 0.40f, 0.16f);
                    mtnGround  = new Color(0.32f, 0.42f, 0.20f);
                    sidewalk   = new Color(0.76f, 0.78f, 0.80f);
                    asphalt    = new Color(0.20f, 0.22f, 0.26f);
                    break;
                case SeasonType.Autumn:
                    leaf       = new Color(0.84f, 0.42f, 0.14f);
                    leafBright = new Color(0.94f, 0.68f, 0.16f);
                    grass      = new Color(0.46f, 0.42f, 0.18f);
                    fertile    = new Color(0.48f, 0.38f, 0.16f);
                    hill       = new Color(0.44f, 0.36f, 0.16f);
                    mtnGround  = new Color(0.42f, 0.40f, 0.20f);
                    sidewalk   = new Color(0.76f, 0.74f, 0.70f);
                    asphalt    = new Color(0.20f, 0.22f, 0.25f);
                    break;
                case SeasonType.Winter:
                    leaf       = new Color(0.48f, 0.62f, 0.64f);
                    leafBright = new Color(0.82f, 0.90f, 0.94f);
                    grass      = new Color(0.80f, 0.86f, 0.92f);
                    fertile    = new Color(0.58f, 0.64f, 0.68f);
                    hill       = new Color(0.74f, 0.80f, 0.88f);
                    mtnGround  = new Color(0.78f, 0.84f, 0.90f);
                    sidewalk   = new Color(0.86f, 0.90f, 0.94f);
                    asphalt    = new Color(0.17f, 0.19f, 0.23f);
                    break;
                case SeasonType.Spring:
                default:
                    leaf       = new Color(0.24f, 0.66f, 0.28f);
                    leafBright = new Color(0.42f, 0.82f, 0.32f);
                    grass      = new Color(0.31f, 0.55f, 0.23f);
                    fertile    = new Color(0.26f, 0.52f, 0.20f);
                    hill       = new Color(0.35f, 0.62f, 0.24f);
                    mtnGround  = new Color(0.26f, 0.46f, 0.19f);
                    sidewalk   = new Color(0.76f, 0.78f, 0.80f);
                    asphalt    = new Color(0.20f, 0.22f, 0.26f);
                    break;
            }

            TintSharedPalette("Leaf", leaf);
            TintSharedPalette("LeafBright", leafBright);
            TintSharedPalette("GrassYard", Color.Lerp(grass, leafBright, 0.28f));
            TintSharedPalette("SkylinesOliveGrass", grass);
            // Keep custom 3D hill/mountain skirts & pines 100% color-matched to the seasonal ground!
            TintSharedPalette("HillMeadow", mtnGround);
            TintSharedPalette("HillGrass", hill);
            TintSharedPalette("MeadowSun", Color.Lerp(hill, leafBright, 0.45f));
            TintSharedPalette("PineDark", season == SeasonType.Winter ? new Color(0.48f, 0.60f, 0.64f) : Color.Lerp(leaf, new Color(0.10f, 0.28f, 0.18f), 0.55f));
            TintSharedPalette("PineBright", season == SeasonType.Winter ? new Color(0.76f, 0.84f, 0.90f) : Color.Lerp(leafBright, new Color(0.18f, 0.46f, 0.24f), 0.45f));
            TintSharedPalette("MossRock", season == SeasonType.Winter ? new Color(0.78f, 0.84f, 0.90f) : Color.Lerp(mtnGround, new Color(0.42f, 0.45f, 0.42f), 0.50f));
            TintSharedPalette("PlainTrop", Color.Lerp(grass, new Color(0.24f, 0.50f, 0.22f), 0.35f));
            TintSharedPalette("PlainAlpine", Color.Lerp(grass, new Color(0.30f, 0.40f, 0.28f), 0.35f));
            TintSharedPalette("PlainAutumn", Color.Lerp(grass, new Color(0.48f, 0.42f, 0.18f), 0.35f));
            TintSharedPalette("TerrainFertile", fertile);
            TintSharedPalette("FertileTrop", fertile);
            TintSharedPalette("TerrainHill", hill);
            TintSharedPalette("HillAlpine", hill);
            TintSharedPalette("HillAutumn", hill);
            TintSharedPalette("MtnGroundAlpine", mtnGround);
            TintSharedPalette("MtnGroundAutumn", mtnGround);
            TintSharedPalette("Sidewalk", sidewalk);
            TintSharedPalette("Asphalt", asphalt);

            CityMapSmoothRefresh();
        }

        private static void CityMapSmoothRefresh()
        {
            AgriSkyline3D.Map.SmoothTerrainMesh.Instance?.MarkDirty();
        }

        private static void TintSharedPalette(string key, Color col)
        {
            Material mat = CityAssetLoader.GetPaletteMaterial(key, col);
            if (mat == null) return;
            mat.color = col;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", col);
        }

        private void EnsureSnowSystem()
        {
            if (_snowObj != null && _snowParticles != null)
                return;

            _snowObj = new GameObject("WinterSnowVFX");
            _snowObj.transform.SetParent(transform, false);

            _snowParticles = _snowObj.AddComponent<ParticleSystem>();
            var main = _snowParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 420;
            main.startLifetime = 4.2f;
            main.startSpeed = 3.2f;
            main.startSize = 0.09f;
            main.startColor = new Color(0.96f, 0.98f, 1.0f, 0.78f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.04f;

            var emission = _snowParticles.emission;
            emission.rateOverTime = 110f;

            var shape = _snowParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            float snowSpan = AgriSkyline3D.Map.CityGridManager.Instance != null
                ? AgriSkyline3D.Map.CityGridManager.Instance.Width * AgriSkyline3D.Map.CityGridManager.Instance.TileSize
                : 168f;
            shape.scale = new Vector3(snowSpan, 1f, snowSpan);
            shape.rotation = new Vector3(90f, 0f, 0f);

            var psRenderer = _snowObj.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;

            Texture2D snowTex = CreateSoftSnowTexture(32);
            Shader snowShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                             ?? Shader.Find("Sprites/Default")
                             ?? Shader.Find("Particles/Standard Unlit");
            if (snowShader != null)
            {
                Material snowMat = new Material(snowShader);
                snowMat.mainTexture = snowTex;
                if (snowMat.HasProperty("_MainTex"))
                    snowMat.SetTexture("_MainTex", snowTex);
                Color col = new Color(0.96f, 0.98f, 1.0f, 0.78f);
                snowMat.color = col;
                if (snowMat.HasProperty("_TintColor")) snowMat.SetColor("_TintColor", col);
                if (snowMat.HasProperty("_Color")) snowMat.SetColor("_Color", col);
                snowMat.renderQueue = 3000;
                psRenderer.sharedMaterial = snowMat;
            }

            _snowObj.transform.rotation = Quaternion.Euler(10f, 0f, -6f);
            _snowParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static Texture2D CreateSoftSnowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 1.8f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private void UpdateSnowSystem()
        {
            if (_snowParticles == null || _snowObj == null)
                return;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 camPos = mainCam.transform.position;
                Vector3 forwardFlat = mainCam.transform.forward;
                forwardFlat.y = 0f;
                if (forwardFlat.sqrMagnitude > 0.001f)
                    forwardFlat.Normalize();

                _snowObj.transform.position = camPos + forwardFlat * 10f + Vector3.up * 14f;
            }

            bool winter = CurrentSeason == SeasonType.Winter;
            if (winter)
            {
                if (!_snowParticles.isPlaying)
                    _snowParticles.Play();
            }
            else
            {
                if (_snowParticles.isPlaying)
                    _snowParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
