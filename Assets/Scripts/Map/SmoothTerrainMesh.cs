using UnityEngine;
using AgriSkyline3D.Environment;
using AgriSkyline3D.Power;
using AgriSkyline3D.Visuals;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Map
{
    /// <summary>
    /// Replaces blocky per-tile Minecraft cubes in normal view with a continuous
    /// subdivided heightmap mesh, a 256x256 smoothly-blended terrain texture,
    /// and a continuous glossy water plane that carves curved riverbanks naturally.
    /// Per-tile BoxColliders remain intact for 100% exact grid raycasting & building.
    /// </summary>
    public class SmoothTerrainMesh : MonoBehaviour
    {
        public static SmoothTerrainMesh Instance { get; private set; }

        private GameObject _terrainGO;
        private MeshFilter _terrainMF;
        private MeshRenderer _terrainMR;
        private Texture2D _terrainTex;
        private Material _terrainMat;

        private GameObject _waterGO;
        private MeshRenderer _waterMR;
        private GameObject _zoningGridGO;

        private bool _isDirty = true;
        private bool _lastOverlayActive = false;
        private bool _lastZoningVisible = false;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            _isDirty = true;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_terrainMF != null && _terrainMF.sharedMesh != null) Destroy(_terrainMF.sharedMesh);
            if (_terrainTex != null) Destroy(_terrainTex);
            if (_terrainMat != null) Destroy(_terrainMat);
        }

        public void MarkDirty() => _isDirty = true;

        private void LateUpdate()
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return;

            bool overlayActive = IsAnyOverlayActive(grid);
            bool zoningVisible = grid.ShowZoningOverlay && !overlayActive;
            if (overlayActive != _lastOverlayActive)
            {
                _lastOverlayActive = overlayActive;
                _isDirty = true;
            }

            if (_isDirty)
            {
                _isDirty = false;
                Rebuild(grid);
                _lastZoningVisible = zoningVisible;
            }
            else if (zoningVisible != _lastZoningVisible)
            {
                _lastZoningVisible = zoningVisible;
                RebuildZoningGridOverlay(grid, zoningVisible);
            }
        }

        private static bool IsAnyOverlayActive(CityGridManager grid)
        {
            // Keep SmoothTerrainMesh ON during Zoning so Cities: Skylines road-side grid overlays float over smooth ground!
            if (grid.ShowTrafficHeatmap || (grid.ActiveOverlay != InfoOverlayKind.None && grid.ActiveOverlay != InfoOverlayKind.Zoning))
                return true;
            if (PowerGridManager.Instance != null && PowerGridManager.Instance.ShowPowerOverlay)
                return true;
            if (WaterSewageManager.Instance != null && WaterSewageManager.Instance.ShowWaterOverlay)
                return true;
            return false;
        }

        private void UpdateVisibility(CityGridManager grid, bool overlayActive)
        {
            // ALWAYS keep smooth terrain & curved river active — render overlays right onto the smooth texture!
            if (_terrainGO != null) _terrainGO.SetActive(true);
            if (_waterGO != null) _waterGO.SetActive(true);

            foreach (var t in grid.AllTiles())
            {
                if (t == null || t.GroundRenderer == null) continue;
                bool keepTileCube = t.Zone == ZoneType.DirtRoad || t.Zone == ZoneType.OneWayRoad;
                t.GroundRenderer.enabled = keepTileCube;
            }
        }

        public void Rebuild(CityGridManager grid)
        {
            EnsureObjects(grid);
            RebuildHeightMesh(grid);
            RebuildBlendedTexture(grid);

            bool overlayActive = IsAnyOverlayActive(grid);
            _lastOverlayActive = overlayActive;
            UpdateVisibility(grid, overlayActive);

            bool zoningVisible = grid.ShowZoningOverlay && !overlayActive;
            _lastZoningVisible = zoningVisible;
            RebuildZoningGridOverlay(grid, zoningVisible);
        }

        private void EnsureObjects(CityGridManager grid)
        {
            if (_terrainGO == null)
            {
                _terrainGO = new GameObject("SmoothTerrainSurface");
                _terrainGO.transform.SetParent(transform, false);
                _terrainMF = _terrainGO.AddComponent<MeshFilter>();
                _terrainMR = _terrainGO.AddComponent<MeshRenderer>();
                _terrainMR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _terrainMR.receiveShadows = true;

                Shader std = Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("Standard");
                _terrainMat = new Material(std);
                if (_terrainMat.HasProperty("_Smoothness")) _terrainMat.SetFloat("_Smoothness", 0.08f);
                if (_terrainMat.HasProperty("_Glossiness")) _terrainMat.SetFloat("_Glossiness", 0.08f);
                if (_terrainMat.HasProperty("_Metallic")) _terrainMat.SetFloat("_Metallic", 0f);
                _terrainMR.sharedMaterial = _terrainMat;
            }

            if (_waterGO == null)
            {
                _waterGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _waterGO.name = "ContinuousRiverSurface";
                _waterGO.transform.SetParent(transform, false);
                var col = _waterGO.GetComponent<Collider>();
                if (col != null) Destroy(col);

                _waterGO.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _waterMR = _waterGO.GetComponent<MeshRenderer>();
                _waterMR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _waterMR.receiveShadows = true;
                _waterMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("SmoothRiverWater", new Color(0.14f, 0.46f, 0.68f), 0.86f, 0.22f);
            }

            // Always sync water plane size/position so map size changes (56/84/112) stay aligned
            float mapW = grid.Width * grid.TileSize;
            float mapH = grid.Height * grid.TileSize;
            _waterGO.transform.position = new Vector3((grid.Width - 1) * 0.5f * grid.TileSize, -0.10f, (grid.Height - 1) * 0.5f * grid.TileSize);
            _waterGO.transform.localScale = new Vector3(mapW, mapH, 1f);
        }

        private void RebuildHeightMesh(CityGridManager grid)
        {
            int sub = 2; // 2x2 subdivisions per tile -> smooth slopes & curved riverbanks
            int vxCount = grid.Width * sub + 1;
            int vzCount = grid.Height * sub + 1;
            float ts = grid.TileSize;
            float minX = -0.5f * ts;
            float minZ = -0.5f * ts;

            Vector3[] verts = new Vector3[vxCount * vzCount];
            Vector2[] uvs = new Vector2[vxCount * vzCount];
            int[] tris = new int[(vxCount - 1) * (vzCount - 1) * 6];

            for (int iz = 0; iz < vzCount; iz++)
            {
                float vz = iz / (float)(vzCount - 1);
                float gz = iz / (float)sub - 0.5f;
                float wz = minZ + vz * (grid.Height * ts);

                for (int ix = 0; ix < vxCount; ix++)
                {
                    float vx = ix / (float)(vxCount - 1);
                    float gx = ix / (float)sub - 0.5f;
                    float wx = minX + vx * (grid.Width * ts);

                    float y = SampleSmoothHeight(grid, gx, gz);
                    int idx = iz * vxCount + ix;
                    verts[idx] = new Vector3(wx, y, wz);
                    uvs[idx] = new Vector2(vx, vz);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < vzCount - 1; iz++)
            {
                for (int ix = 0; ix < vxCount - 1; ix++)
                {
                    int a = iz * vxCount + ix;
                    int b = a + 1;
                    int c = a + vxCount;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh();
            m.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();

            if (_terrainMF.sharedMesh != null) Destroy(_terrainMF.sharedMesh);
            _terrainMF.sharedMesh = m;
        }

        private float SampleSmoothHeight(CityGridManager grid, float gx, float gz)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, grid.Width - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(gz), 0, grid.Height - 1);
            int x1 = Mathf.Clamp(x0 + 1, 0, grid.Width - 1);
            int z1 = Mathf.Clamp(z0 + 1, 0, grid.Height - 1);
            float tx = Mathf.Clamp01(gx - x0);
            float tz = Mathf.Clamp01(gz - z0);

            // Smoothstep removes linear facets at tile centers
            tx = tx * tx * (3f - 2f * tx);
            tz = tz * tz * (3f - 2f * tz);

            float h00 = GetEffectiveTileHeight(grid.GetTile(x0, z0));
            float h10 = GetEffectiveTileHeight(grid.GetTile(x1, z0));
            float h01 = GetEffectiveTileHeight(grid.GetTile(x0, z1));
            float h11 = GetEffectiveTileHeight(grid.GetTile(x1, z1));

            float h = Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);

            // Keep built/road tiles completely flat so buildings & roads never float or clip
            var centerTile = grid.GetTile(Mathf.Clamp(Mathf.RoundToInt(gx), 0, grid.Width - 1), Mathf.Clamp(Mathf.RoundToInt(gz), 0, grid.Height - 1));
            bool nearRoad = false;
            if (centerTile != null)
            {
                for (int dz = -1; dz <= 1 && !nearRoad; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var nt = grid.GetTile(centerTile.GridPos.x + dx, centerTile.GridPos.y + dz);
                        if (nt != null && (nt.IsRoad || nt.SplineRoadCount > 0)) { nearRoad = true; break; }
                    }
                }
            }
            if (centerTile != null && centerTile.Zone == ZoneType.EmptyGrass && !centerTile.IsWaterRiver && !nearRoad)
            {
                if (centerTile.Terrain == TerrainKind.Mountain)
                {
                    // Gentle organic mountain undulation (smooth green/rock ridges, no sharp spikes!)
                    float r1 = Mathf.PerlinNoise(gx * 0.22f + 4.1f, gz * 0.22f + 8.7f) - 0.5f;
                    float r2 = Mathf.PerlinNoise(gx * 0.52f + 17.3f, gz * 0.52f + 3.9f) - 0.5f;
                    h += r1 * 0.52f + r2 * 0.22f;
                }
                else if (centerTile.Terrain == TerrainKind.Hill)
                {
                    // Soft rolling grassy hillock undulations
                    float roll = Mathf.PerlinNoise(gx * 0.26f + 9.2f, gz * 0.26f + 2.4f) - 0.48f;
                    float fine = (Mathf.PerlinNoise(gx * 0.72f + 13.1f, gz * 0.72f + 6.3f) - 0.5f) * 0.16f;
                    h += roll * 0.48f + fine;
                }
                else
                {
                    float micro = (Mathf.PerlinNoise(gx * 0.55f + 11.3f, gz * 0.55f + 5.7f) - 0.5f) * 0.14f;
                    h += micro;
                }
            }
            return h;
        }

        private static float GetEffectiveTileHeight(CityTile t)
        {
            if (t == null) return 0f;
            if (t.IsWaterRiver) return -0.26f;
            return t.ElevationY;
        }

        private void RebuildBlendedTexture(CityGridManager grid)
        {
            const int texSize = 512;
            if (_terrainTex == null)
            {
                _terrainTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, mipChain: true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    anisoLevel = 8
                };
            }

            SeasonType season = DayNightSeasonManager.Instance != null ? DayNightSeasonManager.Instance.CurrentSeason : SeasonType.Spring;
            bool overlayActive = IsAnyOverlayActive(grid);
            Color[] px = new Color[texSize * texSize];

            for (int py = 0; py < texSize; py++)
            {
                float gz = (py / (float)(texSize - 1)) * grid.Height - 0.5f;
                int z0 = Mathf.Clamp(Mathf.FloorToInt(gz), 0, grid.Height - 1);
                int z1 = Mathf.Clamp(z0 + 1, 0, grid.Height - 1);
                float tz = Mathf.Clamp01(gz - z0);
                tz = tz * tz * (3f - 2f * tz);

                for (int pxIdx = 0; pxIdx < texSize; pxIdx++)
                {
                    float gx = (pxIdx / (float)(texSize - 1)) * grid.Width - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, grid.Width - 1);
                    int x1 = Mathf.Clamp(x0 + 1, 0, grid.Width - 1);
                    float tx = Mathf.Clamp01(gx - x0);
                    tx = tx * tx * (3f - 2f * tx);

                    Color c00 = GetTileSurfaceColor(grid.GetTile(x0, z0), season, overlayActive);
                    Color c10 = GetTileSurfaceColor(grid.GetTile(x1, z0), season, overlayActive);
                    Color c01 = GetTileSurfaceColor(grid.GetTile(x0, z1), season, overlayActive);
                    Color c11 = GetTileSurfaceColor(grid.GetTile(x1, z1), season, overlayActive);

                    Color c = Color.Lerp(Color.Lerp(c00, c10, tx), Color.Lerp(c01, c11, tx), tz);

                    // Slope-based cliff rock, sunlit grassy crests & snow-capped peaks!
                    float hC = SampleSmoothHeight(grid, gx, gz);
                    float hX = SampleSmoothHeight(grid, gx + 0.45f, gz);
                    float hZ = SampleSmoothHeight(grid, gx, gz + 0.45f);
                    float slope = Mathf.Sqrt((hX - hC) * (hX - hC) + (hZ - hC) * (hZ - hC)) / 0.45f;

                    var ct = grid.GetTile(Mathf.Clamp(Mathf.RoundToInt(gx), 0, grid.Width - 1), Mathf.Clamp(Mathf.RoundToInt(gz), 0, grid.Height - 1));
                    bool isDry = ct != null && ct.Biome == BiomeKind.DryCanyon;

                    if (hC > 0.35f)
                    {
                        // Sunlit emerald crest tint on rolling grassy hills (gentle slopes)
                        if (slope < 0.7f && hC < 4.4f && season != SeasonType.Winter)
                        {
                            float meadowT = Mathf.Clamp01((hC - 0.35f) / 2.2f) * (1f - slope / 0.7f);
                            Color meadow = season == SeasonType.Autumn
                                ? new Color(0.56f, 0.48f, 0.20f)
                                : (isDry ? new Color(0.68f, 0.54f, 0.30f) : new Color(0.36f, 0.54f, 0.22f));
                            c = Color.Lerp(c, meadow, meadowT * 0.52f);
                        }

                        // Steep cliff faces turn layered granite/slate rock (or terracotta sandstone in DryCanyon)
                        if (slope > 0.48f)
                        {
                            float rockT = Mathf.Clamp01((slope - 0.48f) / 0.65f);
                            float strata = 0.88f + 0.14f * Mathf.Sin(hC * 3.1f + Mathf.PerlinNoise(gx * 0.8f, gz * 0.8f) * 2.2f);
                            Color cliff = isDry
                                ? new Color(0.54f, 0.36f, 0.23f) * strata
                                : new Color(0.42f, 0.45f, 0.49f) * strata;
                            c = Color.Lerp(c, cliff, rockT * 0.88f);
                        }

                        // High mountain ridge caps: warm mossy stone (snow only in Winter!)
                        if (!isDry && hC >= 3.6f)
                        {
                            float peakNoise = (Mathf.PerlinNoise(gx * 0.8f + 2.7f, gz * 0.8f + 13.4f) - 0.5f) * 0.6f;
                            float peakT = Mathf.Clamp01((hC + peakNoise - 3.6f) / 1.6f) * Mathf.Clamp01(1.35f - slope * 0.45f);
                            Color capColor = season == SeasonType.Winter
                                ? new Color(0.90f, 0.93f, 0.97f)
                                : new Color(0.42f, 0.49f, 0.36f);
                            c = Color.Lerp(c, capColor, peakT * 0.75f);
                        }
                    }

                    // Subtle sunlit meadow dappling + fine grass grain (no muddy flat olive!)
                    float dapple = (Mathf.PerlinNoise(gx * 0.24f + 7.2f, gz * 0.24f + 3.9f) - 0.5f);
                    if (season != SeasonType.Winter && !isDry && ct != null && !ct.IsWaterRiver && ct.Terrain != TerrainKind.SandBank)
                    {
                        c.r = Mathf.Clamp01(c.r + dapple * 0.06f);
                        c.g = Mathf.Clamp01(c.g + dapple * 0.09f);
                        c.b = Mathf.Clamp01(c.b + dapple * 0.02f);
                    }
                    float grain = (Mathf.PerlinNoise(gx * 2.6f + 3.1f, gz * 2.6f + 9.4f) - 0.5f) * 0.055f;
                    c.r = Mathf.Clamp01(c.r + grain);
                    c.g = Mathf.Clamp01(c.g + grain);
                    c.b = Mathf.Clamp01(c.b + grain * 0.7f);
                    c.a = 1f;

                    px[py * texSize + pxIdx] = c;
                }
            }

            _terrainTex.SetPixels(px);
            _terrainTex.Apply(true, false);

            if (_terrainMat != null)
            {
                _terrainMat.mainTexture = _terrainTex;
                if (_terrainMat.HasProperty("_BaseMap")) _terrainMat.SetTexture("_BaseMap", _terrainTex);
                if (_terrainMat.HasProperty("_MainTex")) _terrainMat.SetTexture("_MainTex", _terrainTex);
                _terrainMat.color = Color.white;
                if (_terrainMat.HasProperty("_BaseColor")) _terrainMat.SetColor("_BaseColor", Color.white);
            }
        }

        private static Color GetTileSurfaceColor(CityTile t, SeasonType season, bool overlayActive = false)
        {
            if (t == null) return new Color(0.30f, 0.53f, 0.22f);

            if (overlayActive && !t.IsWaterRiver && t.GroundRenderer != null && t.GroundRenderer.sharedMaterial != null)
                return t.GroundRenderer.sharedMaterial.color;

            if (t.IsWaterRiver)
                return new Color(0.46f, 0.42f, 0.30f); // Submerged sandy riverbed

            if (t.Terrain == TerrainKind.SandBank)
                return season == SeasonType.Winter
                    ? new Color(0.76f, 0.80f, 0.84f)
                    : (t.Biome == BiomeKind.DryCanyon ? new Color(0.78f, 0.60f, 0.36f) : new Color(0.76f, 0.67f, 0.44f));

            if (season == SeasonType.Winter)
            {
                if (t.Terrain == TerrainKind.FertileLoam) return new Color(0.72f, 0.78f, 0.84f);
                if (t.Terrain == TerrainKind.Hill || t.Terrain == TerrainKind.Mountain) return new Color(0.82f, 0.88f, 0.94f);
                return new Color(0.86f, 0.91f, 0.96f);
            }

            if (season == SeasonType.Autumn)
            {
                if (t.Terrain == TerrainKind.FertileLoam) return new Color(0.50f, 0.40f, 0.17f);
                if (t.Terrain == TerrainKind.Hill || t.Terrain == TerrainKind.Mountain) return new Color(0.46f, 0.38f, 0.18f);
                return new Color(0.50f, 0.45f, 0.20f);
            }

            if (t.Terrain == TerrainKind.FertileLoam)
                return t.Biome == BiomeKind.TropicalDelta ? new Color(0.24f, 0.54f, 0.19f) : new Color(0.26f, 0.52f, 0.20f);

            if (t.Terrain == TerrainKind.Mountain)
            {
                if (t.Biome == BiomeKind.DryCanyon)
                    return t.ElevationY >= 4.2f ? new Color(0.68f, 0.49f, 0.34f) : new Color(0.54f, 0.36f, 0.22f);
                if (t.ElevationY >= 4.2f) return new Color(0.46f, 0.49f, 0.53f); // Matches AlpineRock
                return new Color(0.26f, 0.46f, 0.19f);                           // Matches HillMeadow 1:1!
            }

            if (t.Terrain == TerrainKind.Hill)
                return t.Biome == BiomeKind.DryCanyon ? new Color(0.62f, 0.46f, 0.25f) : new Color(0.35f, 0.62f, 0.24f); // Matches HillGrass 1:1!

            switch (t.Biome)
            {
                case BiomeKind.TropicalDelta:   return new Color(0.28f, 0.58f, 0.23f);
                case BiomeKind.AlpineHighlands: return new Color(0.30f, 0.49f, 0.26f);
                case BiomeKind.DryCanyon:       return new Color(0.66f, 0.54f, 0.29f);
                case BiomeKind.AutumnForest:    return new Color(0.50f, 0.45f, 0.20f);
                case BiomeKind.HighlandPlateau: return t.ElevationY >= 0.8f ? new Color(0.36f, 0.56f, 0.26f) : new Color(0.31f, 0.55f, 0.23f);
                default:                        return new Color(0.31f, 0.55f, 0.23f);
            }
        }

        private void RebuildZoningGridOverlay(CityGridManager grid, bool visible)
        {
            if (_zoningGridGO != null) Destroy(_zoningGridGO);
            if (!visible) return;

            _zoningGridGO = new GameObject("ZoningGridOverlay3D");
            _zoningGridGO.transform.SetParent(transform, false);

            Material wireMat = CityAssetLoader.GetPaletteMaterial("CSZoneWire", new Color(0.84f, 0.92f, 1.0f), 0.2f, 0f, emissive: true);
            float ts = grid.TileSize;
            float half = ts * 0.46f;
            float thick = 0.06f;

            foreach (var t in grid.AllTiles())
            {
                if (t == null || t.IsWaterRiver || t.Terrain == TerrainKind.Mountain || t.IsRoad) continue;
                float cx = t.GridPos.x * ts;
                float cz = t.GridPos.y * ts;
                float y = t.ElevationY + 0.045f;

                if (t.LandUse != LandUseType.Unzoned)
                {
                    Color zc;
                    switch (t.LandUse)
                    {
                        case LandUseType.Residential:     zc = new Color(0.28f, 0.82f, 0.38f); break;
                        case LandUseType.ResidentialHigh: zc = new Color(0.14f, 0.64f, 0.26f); break;
                        case LandUseType.Shophouse:       zc = new Color(0.96f, 0.62f, 0.22f); break;
                        case LandUseType.Commercial:      zc = new Color(0.22f, 0.60f, 0.96f); break;
                        case LandUseType.Office:          zc = new Color(0.14f, 0.78f, 0.84f); break;
                        case LandUseType.Industrial:      zc = new Color(0.66f, 0.36f, 0.90f); break;
                        default:                          zc = new Color(0.94f, 0.78f, 0.20f); break;
                    }
                    var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    fill.transform.SetParent(_zoningGridGO.transform, false);
                    fill.transform.position = new Vector3(cx, y, cz);
                    fill.transform.localScale = new Vector3(ts * 0.92f, 0.03f, ts * 0.92f);
                    Destroy(fill.GetComponent<Collider>());
                    fill.GetComponent<Renderer>().sharedMaterial = CityAssetLoader.GetPaletteMaterial("ZGrid_" + t.LandUse, zc, 0.3f, 0f, emissive: true);
                }
                else if (grid.HasNeighborRoadPublic(t.GridPos.x, t.GridPos.y) && grid.IsInsideCityLimits(t.GridPos.x, t.GridPos.y))
                {
                    // Cities: Skylines crisp wireframe buildable slot outline along roads!
                    SpawnEdge(cx, y, cz + half, ts * 0.94f, thick, wireMat);
                    SpawnEdge(cx, y, cz - half, ts * 0.94f, thick, wireMat);
                    SpawnEdge(cx + half, y, cz, thick, ts * 0.94f, wireMat);
                    SpawnEdge(cx - half, y, cz, thick, ts * 0.94f, wireMat);
                }
            }
        }

        private void SpawnEdge(float x, float y, float z, float sx, float sz, Material mat)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Cube);
            e.transform.SetParent(_zoningGridGO.transform, false);
            e.transform.position = new Vector3(x, y, z);
            e.transform.localScale = new Vector3(sx, 0.025f, sz);
            Destroy(e.GetComponent<Collider>());
            e.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
