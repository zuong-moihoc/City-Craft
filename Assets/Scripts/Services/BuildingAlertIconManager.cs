using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Power;
using AgriSkyline3D.Services;
using AgriSkyline3D.UI;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Services
{
    public class BuildingAlertTarget : MonoBehaviour
    {
        public CityTile Tile;
    }

    public struct BuildingDiagnostic
    {
        public string IconName;
        public string Title;
        public string Cause;
        public string Solution;
        public string FixCategoryId;
        public ZoneType FixZone;
        public string ActionLabel;
        public bool IsCritical;
    }

    /// <summary>
    /// Renders authentic Cities: Skylines floating billboarded status alert bubbles above buildings:
    /// Fire, Deathcare, Sickness, No Power, No Water, Sewage/Pollution, No Road, Crime, Garbage & Education.
    /// Each icon always faces Camera.main and gently bobs!
    /// </summary>
    public class BuildingAlertIconManager : MonoBehaviour
    {
        public static BuildingAlertIconManager Instance { get; private set; }

        private class ActiveIcon
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public string IconName;
            public Vector3 BasePos;
            public float Phase;
        }

        private readonly Dictionary<CityTile, ActiveIcon> _activeMap = new Dictionary<CityTile, ActiveIcon>();
        private readonly Stack<GameObject> _pool = new Stack<GameObject>();
        private readonly HashSet<CityTile> _seenBuffer = new HashSet<CityTile>();
        private readonly List<CityTile> _toRemoveBuffer = new List<CityTile>();
        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private Transform _iconRoot;
        private float _refreshTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "AlertIconsRoot" || child.name.StartsWith("Alert_"))
                    Destroy(child.gameObject);
            }
            _iconRoot = null;
            _activeMap.Clear();
            _pool.Clear();
        }

        private Transform EnsureIconRoot()
        {
            if (_iconRoot == null)
            {
                var r = new GameObject("AlertIconsRoot");
                r.transform.SetParent(transform);
                _iconRoot = r.transform;
            }
            return _iconRoot;
        }

        private void Update()
        {
            if (CityGridManager.Instance == null) return;

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer >= 1.5f)
            {
                _refreshTimer = 0f;
                RebuildIcons();
            }

            Camera cam = Camera.main;
            float t = Time.unscaledTime;
            foreach (var ic in _activeMap.Values)
            {
                if (ic.Go == null) continue;
                float bob = Mathf.Sin(t * 2.8f + ic.Phase) * 0.10f;
                ic.Go.transform.position = ic.BasePos + Vector3.up * bob;
                if (cam != null)
                {
                    ic.Go.transform.rotation = cam.transform.rotation;
                    float dist = Vector3.Distance(cam.transform.position, ic.Go.transform.position);
                    float sc = Mathf.Clamp(dist * 0.032f, 0.42f, 0.86f);
                    ic.Go.transform.localScale = Vector3.one * sc;
                }
            }
        }

        private Sprite GetAlertSprite(string iconName)
        {
            if (_spriteCache.TryGetValue(iconName, out var sp) && sp != null) return sp;
            Texture2D tex = CSIcons.Get(iconName);
            if (tex == null) return null;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 256f);
            _spriteCache[iconName] = sp;
            return sp;
        }

        public void RebuildIcons()
        {
            var grid = CityGridManager.Instance;
            var sim = CitySimulationManager.Instance;
            if (grid == null) return;

            _seenBuffer.Clear();
            float ts = grid.TileSize;
            float waterPoll = sim != null ? sim.WaterPollutionPercent : 0f;
            float edu = sim != null ? sim.EducationLevel : 50f;

            foreach (var tile in grid.AllTiles())
            {
                if (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver || tile.Terrain == TerrainKind.Mountain)
                    continue;

                string icon = PickPriorityIcon(tile, grid, waterPoll, edu, out Color tint);
                if (icon == null) continue;

                Sprite sp = GetAlertSprite(icon);
                if (sp == null) continue;

                _seenBuffer.Add(tile);
                float topY = tile.ElevationY + GetBuildingTopOffset(tile);
                Vector3 basePos = new Vector3(tile.GridPos.x * ts, topY, tile.GridPos.y * ts);

                if (_activeMap.TryGetValue(tile, out var existing) && existing.Go != null)
                {
                    if (existing.IconName != icon)
                    {
                        existing.IconName = icon;
                        existing.Sr.sprite = sp;
                        existing.Go.name = "Alert_" + icon;
                    }
                    if (existing.Sr.color != tint)
                        existing.Sr.color = tint;
                    existing.Go.layer = 2;
                    var existingTarget = existing.Go.GetComponent<BuildingAlertTarget>() ?? existing.Go.AddComponent<BuildingAlertTarget>();
                    existingTarget.Tile = tile;
                    existing.BasePos = basePos;
                }
                else
                {
                    GameObject go = null;
                    while (_pool.Count > 0 && go == null)
                        go = _pool.Pop();

                    SpriteRenderer sr;
                    if (go == null)
                    {
                        go = new GameObject("Alert_" + icon);
                        go.layer = 2; // Ignore Raycast (Edit Mode passes through; View Mode explicitly checks 1 << 2)
                        go.transform.SetParent(EnsureIconRoot());
                        go.transform.localScale = Vector3.one * 0.78f;
                        sr = go.AddComponent<SpriteRenderer>();
                        sr.sortingOrder = 20;
                        var col = go.AddComponent<SphereCollider>();
                        col.radius = 0.50f;
                        col.isTrigger = true;
                        go.AddComponent<BuildingAlertTarget>();
                    }
                    else
                    {
                        go.name = "Alert_" + icon;
                        go.layer = 2;
                        go.SetActive(true);
                        sr = go.GetComponent<SpriteRenderer>();
                    }

                    var target = go.GetComponent<BuildingAlertTarget>() ?? go.AddComponent<BuildingAlertTarget>();
                    target.Tile = tile;

                    go.transform.position = basePos;
                    sr.sprite = sp;
                    sr.color = tint;

                    _activeMap[tile] = new ActiveIcon
                    {
                        Go = go,
                        Sr = sr,
                        IconName = icon,
                        BasePos = basePos,
                        Phase = (tile.GridPos.x * 1.3f + tile.GridPos.y * 0.9f)
                    };
                }
            }

            _toRemoveBuffer.Clear();
            foreach (var kv in _activeMap)
            {
                if (!_seenBuffer.Contains(kv.Key))
                    _toRemoveBuffer.Add(kv.Key);
            }

            foreach (var tile in _toRemoveBuffer)
            {
                var ic = _activeMap[tile];
                _activeMap.Remove(tile);
                if (ic.Go != null)
                {
                    ic.Go.SetActive(false);
                    _pool.Push(ic.Go);
                }
            }
        }

        private string PickPriorityIcon(CityTile t, CityGridManager grid, float waterPoll, float edu, out Color tint)
        {
            tint = Color.white;

            // 1. Emergencies (always highest priority!)
            if (t.IsOnFire) return "warn_fire";
            if (t.IsAbandoned) return "warn_abandoned";
            if (t.HasDeceased) return "warn_dead";
            if (t.IsSick) return "warn_sick";

            bool isUrban = t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket ||
                           t.Zone == ZoneType.FoodFactory || t.Zone == ZoneType.CargoTerminal ||
                           t.Zone == ZoneType.OfficeBuilding;
            bool isPowerConsumer = PowerGridManager.Instance != null && PowerGridManager.Instance.IsConsumer(t);
            bool isWaterConsumer = WaterSewageManager.Instance != null && WaterSewageManager.Instance.IsWaterConsumer(t);

            // 2. Utilities
            float effectiveWaterPoll = t.Zone == ZoneType.FarmPlot
                ? Mathf.Max(t.WaterPollution * 100f, WaterSewageManager.Instance != null ? WaterSewageManager.Instance.RiverIntakePollutionPercent : 0f)
                : waterPoll;
            if (isPowerConsumer && t.PowerState == PowerStatus.Unpowered) return "warn_power";
            if (isPowerConsumer && t.PowerState == PowerStatus.Brownout)
            {
                tint = new Color(1.0f, 0.88f, 0.45f);
                return "warn_power";
            }
            if (isWaterConsumer && effectiveWaterPoll > 35f) return "warn_sewage";
            if (isWaterConsumer && !t.HasCleanWater) return "warn_water";

            // 3. Road Access
            if (isUrban && !HasAdjacentRoad(grid, t.GridPos.x, t.GridPos.y))
                return "warn_road";

            // 4. Safety, Garbage & Education
            if (t.CrimeLevel >= 55f) return "warn_crime";
            if (t.GarbageLevel >= 55f) return "warn_garbage";
            if (t.Zone == ZoneType.FoodFactory && edu < 35f) return "warn_education";

            return null;
        }

        private bool HasAdjacentRoad(CityGridManager grid, int x, int y)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = grid.GetTile(x + d.x, y + d.y);
                if (n != null && n.IsRoad) return true;
            }
            return false;
        }

        private float GetBuildingTopOffset(CityTile t)
        {
            if (t.Zone == ZoneType.Residential)
                return t.Level >= 5 ? 6.6f : (t.Level == 4 ? 5.6f : (t.Level == 3 ? 4.8f : (t.Level == 2 ? 2.8f : 1.9f)));
            if (t.Zone == ZoneType.OfficeBuilding) return 5.0f;
            if (t.Zone == ZoneType.TouristHotel) return 3.8f;
            if (t.Zone == ZoneType.Hospital) return 3.5f;
            if (t.Zone == ZoneType.HighSchool) return 2.8f;
            if (t.Zone == ZoneType.ElementarySchool) return 2.4f;
            if (t.Zone == ZoneType.Crematorium) return 2.7f;
            if (t.Zone == ZoneType.FarmPlot) return 1.3f;
            if (t.Zone == ZoneType.WaterTower) return 2.9f;
            if (t.Zone == ZoneType.ClockTower) return 3.8f;
            return 2.5f;
        }

        private static bool HasAdjacentRoadStatic(CityGridManager grid, int x, int y)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = grid.GetTile(x + d.x, y + d.y);
                if (n != null && n.IsRoad) return true;
            }
            return false;
        }

        public static List<BuildingDiagnostic> DiagnoseTile(CityTile t)
        {
            var list = new List<BuildingDiagnostic>();
            if (t == null || t.Zone == ZoneType.EmptyGrass || t.IsRoad || t.IsWaterRiver || t.Terrain == TerrainKind.Mountain)
                return list;

            var grid = CityGridManager.Instance;
            var sim = CitySimulationManager.Instance;
            float waterPoll = sim != null ? sim.WaterPollutionPercent : 0f;
            float edu = sim != null ? sim.EducationLevel : 50f;
            int pop = sim != null ? sim.Population : 0;

            string UnlockHint(ZoneType z)
            {
                int req = MilestoneSystem.GetRequiredPop(z);
                return req > pop ? $" (Mở khóa ở {req} dân — hoặc vào Luật → 'Mở Tất Cả')" : "";
            }

            bool isUrban = t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket ||
                           t.Zone == ZoneType.FoodFactory || t.Zone == ZoneType.CargoTerminal ||
                           t.Zone == ZoneType.OfficeBuilding;
            bool isPowerConsumer = PowerGridManager.Instance != null && PowerGridManager.Instance.IsConsumer(t);
            bool isWaterConsumer = WaterSewageManager.Instance != null && WaterSewageManager.Instance.IsWaterConsumer(t);

            // 1. Fire
            if (t.IsOnFire)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_fire",
                    Title = "Đang cháy!",
                    Cause = "Chưa có xe cứu hỏa tới.",
                    Solution = $"Xây Trạm Cứu Hỏa gần đây.{UnlockHint(ZoneType.FireStation)}",
                    FixCategoryId = "catServices",
                    FixZone = ZoneType.FireStation,
                    ActionLabel = "Mở Cứu Hỏa →",
                    IsCritical = true
                });
            }

            // 2. Abandoned
            if (t.IsAbandoned)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_abandoned",
                    Title = "Bị bỏ hoang",
                    Cause = "Thiếu dịch vụ quá lâu.",
                    Solution = "Dùng Xe Ủi (B) dọn mặt bằng.",
                    FixCategoryId = "bulldoze",
                    FixZone = ZoneType.EmptyGrass,
                    ActionLabel = "Bật Xe Ủi (B)",
                    IsCritical = true
                });
            }

            // 3. Deceased
            if (t.HasDeceased)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_dead",
                    Title = "Chờ xe tang",
                    Cause = "Chờ mai táng cư dân.",
                    Solution = $"Xây Nghĩa Trang / Lò Hỏa Táng.{UnlockHint(ZoneType.Cemetery)}",
                    FixCategoryId = "catServices",
                    FixZone = ZoneType.Cemetery,
                    ActionLabel = "Mở Nghĩa Trang →",
                    IsCritical = true
                });
            }

            // 4. Sick
            if (t.IsSick)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_sick",
                    Title = "Cư dân bị bệnh",
                    Cause = $"Ô nhiễm / rác cao ({t.GarbageLevel:0}%).",
                    Solution = $"Xây Phòng Khám & dọn rác/nước bẩn.{UnlockHint(ZoneType.Clinic)}",
                    FixCategoryId = "catServices",
                    FixZone = ZoneType.Clinic,
                    ActionLabel = "Mở Phòng Khám →",
                    IsCritical = true
                });
            }

            // 5. Power
            if (isPowerConsumer && (t.PowerState == PowerStatus.Unpowered || t.PowerState == PowerStatus.Brownout))
            {
                bool unpowered = t.PowerState == PowerStatus.Unpowered;
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_power",
                    Title = unpowered ? "Mất điện 220V" : "Điện yếu",
                    Cause = unpowered
                        ? "Chưa nối Trạm Hạ Áp / Dây 220V."
                        : $"Quá tải trạm ({t.DeliveredVoltage:0}V).",
                    Solution = unpowered
                        ? "Đặt Trạm Hạ Áp hoặc kéo Dây 220V vào nhà."
                        : "Xây thêm Tua-bin hoặc Trạm Hạ Áp.",
                    FixCategoryId = "catPower",
                    FixZone = ZoneType.Substation,
                    ActionLabel = "Mở Mục Điện →",
                    IsCritical = false
                });
            }

            // 6. Sewage / Water Pollution
            float effectiveWaterPoll = t.Zone == ZoneType.FarmPlot
                ? Mathf.Max(t.WaterPollution * 100f, WaterSewageManager.Instance != null ? WaterSewageManager.Instance.RiverIntakePollutionPercent : 0f)
                : waterPoll;
            if (isWaterConsumer && effectiveWaterPoll > 35f)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_sewage",
                    Title = "Nước bị ô nhiễm!",
                    Cause = $"Nước bẩn {effectiveWaterPoll:0}% (Cống xả gần Trạm bơm).",
                    Solution = $"Dời Cống Xả xuống cuối sông / xây XLNT.{UnlockHint(ZoneType.WaterTreatment)}",
                    FixCategoryId = "catWater",
                    FixZone = ZoneType.WaterTreatment,
                    ActionLabel = "Mở Xử Lý Nước →",
                    IsCritical = true
                });
            }

            // 7. Missing Clean Water
            if (isWaterConsumer && !t.HasCleanWater)
            {
                if (t.Zone == ZoneType.FarmPlot)
                {
                    list.Add(new BuildingDiagnostic
                    {
                        IconName = "warn_water",
                        Title = "Ruộng thiếu nước",
                        Cause = "Chưa nối Kênh Tưới vào ruộng.",
                        Solution = "Kéo [Kênh Tưới] ($25) từ Sông/Tháp Nước.",
                        FixCategoryId = "catWater",
                        FixZone = ZoneType.IrrigationCanal,
                        ActionLabel = "Mở Kênh Tưới →",
                        IsCritical = false
                    });
                }
                else
                {
                    list.Add(new BuildingDiagnostic
                    {
                        IconName = "warn_water",
                        Title = "Thiếu nước sạch",
                        Cause = "Chưa nối Ống Ngầm hoặc thiếu nước.",
                        Solution = "Xây Tháp Nước / kéo Ống Ngầm tới đây.",
                        FixCategoryId = "catWater",
                        FixZone = ZoneType.WaterTower,
                        ActionLabel = "Mở Mục Nước →",
                        IsCritical = false
                    });
                }
            }

            // 8. Missing Road Access
            if (isUrban && grid != null && !HasAdjacentRoadStatic(grid, t.GridPos.x, t.GridPos.y))
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_road",
                    Title = "Chưa nối đường",
                    Cause = "Không giáp đường bộ.",
                    Solution = "Kéo đường chạm vào cạnh ô này.",
                    FixCategoryId = "catRoads",
                    FixZone = ZoneType.SmallRoad,
                    ActionLabel = "Mở Mục Đường →",
                    IsCritical = false
                });
            }

            // 9. High Crime
            if (t.CrimeLevel >= 55f)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_crime",
                    Title = "Tội phạm cao",
                    Cause = $"Tội phạm {t.CrimeLevel:0}%, thiếu tuần tra.",
                    Solution = $"Xây Đồn Cảnh Sát gần đây.{UnlockHint(ZoneType.PoliceStation)}",
                    FixCategoryId = "catServices",
                    FixZone = ZoneType.PoliceStation,
                    ActionLabel = "Mở Cảnh Sát →",
                    IsCritical = false
                });
            }

            // 10. Garbage
            if (t.GarbageLevel >= 55f)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_garbage",
                    Title = "Rác ùn ứ",
                    Cause = $"Rác {t.GarbageLevel:0}%, xe rác chưa gom kịp.",
                    Solution = $"Xây Bãi Rác / Ủ Phân nối đường tới.{UnlockHint(ZoneType.Landfill)}",
                    FixCategoryId = "catGarbage",
                    FixZone = ZoneType.Landfill,
                    ActionLabel = "Mở Mục Rác →",
                    IsCritical = false
                });
            }

            // 11. Low Education for FoodFactory
            if (t.Zone == ZoneType.FoodFactory && edu < 35f)
            {
                list.Add(new BuildingDiagnostic
                {
                    IconName = "warn_education",
                    Title = "Thiếu thợ lành nghề",
                    Cause = $"Dân trí thấp ({edu:0}%).",
                    Solution = $"Xây Trường học / Đại học.{UnlockHint(ZoneType.ElementarySchool)}",
                    FixCategoryId = "catServices",
                    FixZone = ZoneType.AgriUniversity,
                    ActionLabel = "Mở Đại Học →",
                    IsCritical = false
                });
            }

            return list;
        }
    }
}
