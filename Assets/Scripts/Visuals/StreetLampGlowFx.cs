using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AgriSkyline3D.Visuals
{
    /// <summary>
    /// Realistic 3-layer Streetlamp Glow & Light Spill system for Built-in Render Pipeline
    /// (works without URP Bloom):
    /// 1. Soft radial billboard halo around each lamp bulb.
    /// 2. Soft warm golden light pool spilling across the asphalt & curb below.
    /// 3. Dynamic PointLight illumination (budgeted via checkerboard / alternating lamps).
    /// All layers smoothly fade ON at dusk/night and OFF during midday.
    /// </summary>
    public static class StreetLampGlowFx
    {
        private static Texture2D _haloTex;
        private static Texture2D _poolTex;
        private static Material _haloMat;
        private static Material _poolMat;
        private static float _lastNightFactor = 0f;

        private static readonly List<Transform> _halos = new List<Transform>();
        private static readonly List<Renderer> _glowRenderers = new List<Renderer>();
        private static readonly List<Light> _pointLights = new List<Light>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _haloTex = null;
            _poolTex = null;
            _haloMat = null;
            _poolMat = null;
            _lastNightFactor = 0f;
            _halos.Clear();
            _glowRenderers.Clear();
            _pointLights.Clear();
        }

        private static void EnsureAssets()
        {
            if (_haloTex == null)
            {
                _haloTex = CreateRadialGlowTexture(128, isHalo: true);
            }
            if (_poolTex == null)
            {
                _poolTex = CreateRadialGlowTexture(128, isHalo: false);
            }

            if (_haloMat == null || _poolMat == null)
            {
                Shader addShader = Shader.Find("Legacy Shaders/Particles/Additive")
                                ?? Shader.Find("Particles/Standard Unlit")
                                ?? Shader.Find("Sprites/Default");

                if (_haloMat == null)
                {
                    _haloMat = CreateAdditiveMaterial(addShader, _haloTex);
                }
                if (_poolMat == null)
                {
                    _poolMat = CreateAdditiveMaterial(addShader, _poolTex);
                }
                ApplyMaterialColors(_lastNightFactor);
            }
        }

        private static Material CreateAdditiveMaterial(Shader shader, Texture2D tex)
        {
            var mat = new Material(shader);
            mat.mainTexture = tex;
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", tex);

            if (shader != null && shader.name == "Particles/Standard Unlit")
            {
                if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 4f); // Additive
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = 3000;
            }
            return mat;
        }

        private static Texture2D CreateRadialGlowTexture(int size, bool isHalo)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1f)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }

                    float a;
                    if (isHalo)
                    {
                        // Bright inner core + smooth atmospheric halo falloff
                        float core = Mathf.Exp(-r * r * 14f);
                        float haze = Mathf.Pow(1f - r, 2.6f) * 0.72f;
                        a = Mathf.Clamp01(core + haze);
                    }
                    else
                    {
                        // Soft wide ground light pool spilling across asphalt & curbs
                        float c = Mathf.Cos(r * Mathf.PI * 0.5f);
                        a = Mathf.Pow(Mathf.Max(0f, c), 2.2f);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static void ApplyMaterialColors(float glow)
        {
            Color haloCol = new Color(1.0f, 0.86f, 0.54f, 0.56f * glow);
            Color poolCol = new Color(1.0f, 0.74f, 0.36f, 0.42f * glow);

            SetMatColor(_haloMat, haloCol);
            SetMatColor(_poolMat, poolCol);
        }

        private static void SetMatColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        }

        public static void AttachToLamp(Transform parent, Vector3 bulbWorldPos, Vector3 poolWorldPos,
            bool withPointLight = true, float haloScale = 1.45f, float poolScale = 3.6f)
        {
            if (parent == null) return;
            EnsureAssets();

            float glow = Mathf.SmoothStep(0.02f, 0.95f, _lastNightFactor);
            bool visible = glow > 0.01f;

            // 1. Soft radial billboard halo around bulb
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "LampHalo";
            halo.transform.SetParent(parent, true);
            halo.transform.position = bulbWorldPos;
            halo.transform.localScale = Vector3.one * haloScale;
            var hCol = halo.GetComponent<Collider>();
            if (hCol != null) Object.Destroy(hCol);
            var hRen = halo.GetComponent<Renderer>();
            if (hRen != null)
            {
                hRen.shadowCastingMode = ShadowCastingMode.Off;
                hRen.receiveShadows = false;
                hRen.sharedMaterial = _haloMat;
                hRen.enabled = visible;
                _glowRenderers.Add(hRen);
            }
            if (Camera.main != null)
                halo.transform.rotation = Camera.main.transform.rotation;
            _halos.Add(halo.transform);

            // 2. Soft warm golden light pool spilling onto the road below
            var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pool.name = "LampLightPool";
            pool.transform.SetParent(parent, true);
            pool.transform.position = poolWorldPos;
            pool.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pool.transform.localScale = Vector3.one * poolScale;
            var pCol = pool.GetComponent<Collider>();
            if (pCol != null) Object.Destroy(pCol);
            var pRen = pool.GetComponent<Renderer>();
            if (pRen != null)
            {
                pRen.shadowCastingMode = ShadowCastingMode.Off;
                pRen.receiveShadows = false;
                pRen.sharedMaterial = _poolMat;
                pRen.enabled = visible;
                _glowRenderers.Add(pRen);
            }

            // 3. Real dynamic PointLight illuminating road, cars & sidewalks
            if (withPointLight)
            {
                var lightGo = new GameObject("LampPointLight");
                lightGo.transform.SetParent(parent, true);
                lightGo.transform.position = bulbWorldPos + Vector3.down * 0.08f;
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.78f, 0.44f);
                l.range = 5.8f;
                l.intensity = 2.6f * glow;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.Auto;
                l.enabled = visible;
                _pointLights.Add(l);
            }
        }

        public static void UpdateGlobalIntensity(float nightFactor)
        {
            _lastNightFactor = Mathf.Clamp01(nightFactor);
            EnsureAssets();

            float glow = Mathf.SmoothStep(0.02f, 0.95f, _lastNightFactor);
            bool visible = glow > 0.01f;

            ApplyMaterialColors(glow);

            for (int i = _glowRenderers.Count - 1; i >= 0; i--)
            {
                var r = _glowRenderers[i];
                if (r == null) { _glowRenderers.RemoveAt(i); continue; }
                r.enabled = visible;
            }

            for (int i = _pointLights.Count - 1; i >= 0; i--)
            {
                var l = _pointLights[i];
                if (l == null) { _pointLights.RemoveAt(i); continue; }
                l.enabled = visible;
                l.intensity = 2.6f * glow;
            }
        }

        public static void UpdateBillboards(Camera cam)
        {
            if (cam == null || _lastNightFactor <= 0.02f) return;
            Quaternion rot = cam.transform.rotation;
            for (int i = _halos.Count - 1; i >= 0; i--)
            {
                var h = _halos[i];
                if (h == null) { _halos.RemoveAt(i); continue; }
                h.rotation = rot;
            }
        }
    }
}
