using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Environment;
using AgriSkyline3D.Planning;
using AgriSkyline3D.Power;
using AgriSkyline3D.Roads;
using AgriSkyline3D.Services;
using AgriSkyline3D.Soul;
using AgriSkyline3D.Visuals;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Map
{
    public enum ZoneType
    {
        EmptyGrass,
        DirtRoad,       // Rural farm dirt road ($60, Cap: 2; builds Wooden Bridge over River!)
        SmallRoad,      // 2-lane road ($120, Cap: 3; builds Steel Arch Bridge over River!)
        AvenueRoad,     // 4-lane avenue ($320, Cap: 9; builds Grand 4-Lane Bridge over River!)
        HighwayRoad,    // High-speed Expressway ($520, Cap: 14!)
        OneWayRoad,     // 1-way arterial road ($140, Cap: 5; enforces directional flow!)
        Roundabout,     // High-capacity 3D Roundabout ($420, Cap: 10!)
        Bridge,         // Dedicated 2-Lane Steel Arch River Bridge ($300, River only!)
        TrafficLightToggle, // Tool: click road intersection to toggle traffic light!
        StopSignToggle,     // Tool: click road intersection to toggle Stop Sign!
        BusDepot,       // Public transit Bus Depot ($520, spawns City Buses cutting car traffic!)
        FarmPlot,       // Agriculture Zone Tier 1 ($180, x1.8 on FertileLoam!)
        AgriSilo,       // Supply Chain Buffer Silo ($360)
        FoodFactory,    // Supply Chain Tier 2 Flour/Food Processor ($620)
        CargoTerminal,  // Export Cargo Terminal ($850, earns foreign export revenue!)
        Residential,    // Residential Zone ($220)
        AgriMarket,     // Commercial / Silo Market ($450)
        WindTurbine,    // Electricity Generator 22 kV ($400, +14 MW / +22 MW on Hills!)
        PowerLine,      // Overhead 3-Phase 22 kV Pylon & Catenary Wires ($45)
        Substation,     // Step-Down Transformer 22 kV -> 0.4 kV / 220 V ($320, 18 MW rated)
        WaterTower,     // Water & Irrigation ($380)
        WaterPump,      // River Freshwater Pump ($460, +28 m3, checks river pollution!)
        SewageOutlet,   // River Sewage Discharge ($340, pollutes downstream!)
        WaterTreatment, // Wastewater Treatment Plant ($760, purifies 85%!)
        WaterPipe,      // Underground Water/Sewage Pipe ($30)
        Landfill,       // Municipal Garbage Landfill ($360)
        CompostPlant,   // Organic Composting Plant ($640, boosts nearby farms +40%!)
        FireStation,    // Fire Station ($540, dispatches Fire Trucks!)
        Clinic,         // Medical Clinic ($560, dispatches Ambulances!)
        PoliceStation,  // Police Station ($580, dispatches Police Cars!)
        Cemetery,       // Cemetery ($480, dispatches Hearses for Death Wave!)
        AgriUniversity, // Agricultural University ($920, boosts Education & unlocks Lv.3-5!)
        Park,           // Park & Fountain ($200)
        PlantForest,    // Landscaping Forest Brush ($40)
        DistrictBrush1, // Paint District 1
        DistrictBrush2, // Paint District 2
        DistrictBrush3, // Paint District 3

        // Player Land-Use Zoning Tools (Citizens auto-build on these!)
        ZoneODT,        // Đất Ở (ODT) — citizens auto-build Residential Lv.1-3
        ZoneSH,         // Đất Shophouse (SH) — requires 2-lane/4-lane road frontage!
        ZoneTMDV,       // Đất Thương Mại Dịch Vụ (TMDV) — citizens auto-build Markets
        ZoneKCN,        // Đất Khu Công Nghiệp (KCN) — auto-builds Silos & Food Factories
        ZoneCNN,        // Đất Nông Nghiệp (CNN) — farmers auto-build Farm Plots
        ZoneClear,      // Xóa quy hoạch đất trống

        // Modern Mega-Transit & Structures
        Airport,        // Regional Airport ($1,600) — spawns 3D Airplanes!
        TrainStation,   // Railway Station ($950) — spawns 3D Trains along RailTrack!
        RailTrack,      // Railway Track ($120)
        MetroStation,   // Underground Metro Station ($1,100) — big traffic relief!
        FerryPier,      // Ferry Pier ($480) — spawns 3D Ferry Boats on river/bay!
        SubmarineDock,  // Submarine Research Dock ($780) — spawns 3D Submarines!
        Overpass,       // Elevated Overpass Deck ($380, Cap: 12!)
        Underpass,      // Subterranean Underpass Portal ($420, Cap: 11!)
        SeaTunnel,      // Underwater Sea/River Tunnel Portal ($620, River only, Cap: 12!)

        // Iconic City Landmarks (Biểu tượng đô thị)
        MayorStatue,    // Tượng Đài Thị Trưởng ($750)
        ClockTower,     // Tháp Đồng Hồ Trung Tâm ($880)
        FloatingMarket, // Chợ Nổi Ven Sông ($680, River only!)
        Pagoda,         // Chùa Cổ Việt Nam ($960)

        // PewPew / Cities: Skylines Expansion (appended for save compatibility!)
        OfficeBuilding, // Khu Văn Phòng xanh lơ ($380, auto-built on ZoneOffice)
        TollBooth,      // Trạm Thu Phí ($420, +$12/vehicle)
        HydroDam,       // Đập Thủy Điện 22 kV ($1,100, +48 MW, River only!)
        NuclearPlant,   // Nhà Máy Điện Hạt Nhân 22 kV ($2,400, +95 MW)
        ZoneODTHigh,    // Đất Ở Cao Tầng ($70, grows up to Lv.5!)
        ZoneOffice,     // Đất Văn Phòng ($65, clean high-ed jobs!)
        TerraformRaise, // Nâng địa hình ($80)
        TerraformLower, // Hạ địa hình / Đào kênh ($80)
        QuayWall,       // Bờ Kè chắn lũ ($90)

        // Gói B & C Expansion (appended for save compatibility!)
        ElementarySchool, // Trường Tiểu Học ($380)
        HighSchool,       // Trường Trung Học ($640)
        Hospital,         // Bệnh Viện Đa Khoa ($1,150)
        Crematorium,      // Lò Hỏa Táng ($680)
        TouristHotel,     // Khách Sạn Du Lịch ($720)
        BusStop,          // Trạm Xe Buýt ($90)
        MoveItTool,       // Di dời công trình (Move It, 20% phí)
        LowVoltageLine,   // Dây hạ áp 220 V nối từ Trạm Hạ Áp vào nhà dân & công trình ($20)
        IrrigationCanal   // Kênh / mương tưới tiêu dẫn nước từ sông, tháp nước, ống ngầm vào ruộng lúa ($25)
    }

    public enum LandUseType
    {
        Unzoned,        // Chưa quy hoạch
        Residential,    // ODT: Đất Ở thấp tầng (Hồng nhạt, tối đa Lv.2)
        Shophouse,      // SH:  Đất Shophouse mặt tiền đường lớn (Cam)
        Commercial,     // TMDV: Đất Thương mại dịch vụ (Xanh dương)
        Industrial,     // KCN: Đất Khu công nghiệp (Tím)
        Agricultural,   // CNN: Đất Nông nghiệp (Vàng)
        ResidentialHigh,// ODT Cao tầng (Đỏ hồng đậm, lên tới Lv.5!)
        Office          // VP: Đất Văn phòng sạch (Xanh lơ)
    }

    public enum InfoOverlayKind
    {
        None,
        Traffic,
        Power,
        Water,
        Zoning,
        LandValue,
        Pollution
    }

    public enum TerrainKind
    {
        Plain,          // Standard green valley plain
        River,          // Winding blue river (Roads auto-build 3D Bridges!)
        SandBank,       // Sandy riverbank
        FertileLoam,    // Rich alluvial soil near river (x1.8 Crop Growth!)
        Hill,           // Elevated rolling hill (+55% Wind Turbine power!)
        RockOutcrop,    // Boulder outcrop (can be cleared with Bulldozer for $250)
        Mountain        // Scenic snow-capped mountain peak (impassable ridge)
    }

    public enum BiomeKind
    {
        TemperateValley, // Thung lũng ôn đới
        TropicalDelta,   // Đồng bằng nhiệt đới (lúa nhanh x2.0!)
        AlpineHighlands, // Cao nguyên núi đá (gió mạnh +65%!)
        DryCanyon,       // Thảo nguyên khô / Hẻm núi
        AutumnForest,    // Rừng thu lá vàng
        HighlandPlateau  // Cao nguyên độ cao / đồi bậc thang
    }

    public enum LandOwner
    {
        PublicCity,
        Citizen
    }

    public class CityTile : MonoBehaviour
    {
        public Vector2Int GridPos;
        public TerrainKind Terrain = TerrainKind.Plain;
        public BiomeKind Biome = BiomeKind.TemperateValley;
        public float ElevationY = 0f;
        public ZoneType Zone = ZoneType.EmptyGrass;
        public LandUseType LandUse = LandUseType.Unzoned;
        public LandOwner Owner = LandOwner.PublicCity;
        public bool HasWildForest = false;
        public int Level = 1;
        public float CropGrowth = 0f;
        public int VisualCropStage = 1;
        public float UpgradeTimer = 0f;
        public int CurrentTrafficCount = 0;

        // 22 kV -> 0.4 kV / 220 V Power Distribution State
        public bool HasPowerLine = false;
        public bool HasLVLine = false;
        public bool IsMVEnergized = false;
        public int MVHopsFromSource = 999;
        public int SubstationLoadMW = 0;
        public float DeliveredVoltage = 0f;
        public PowerStatus PowerState = PowerStatus.None;

        // Water, Sewage & Pollution State
        public bool HasWaterPipe = false;
        public bool HasCleanWater = true;
        public bool HasIrrigation = false;
        public bool HasIrrigationWater = false;
        public float WaterPollution = 0f;

        // Municipal Services, Garbage, Health, Crime, Pollution & Land Value
        public float GarbageLevel = 0f;
        public float GroundPollution = 0f;
        public float NoisePollution = 0f;
        public float CrimeLevel = 0f;
        public bool HasCompostBoost = false;
        public float LandValue = 50f;
        public bool IsOnFire = false;
        public bool IsSick = false;
        public bool HasDeceased = false;
        public bool IsAbandoned = false;
        public float NeglectTimer = 0f;
        public bool HasQuayWall = false;
        public int DistrictId = 0;

        // Free-form Spline Road Overlap State
        public int SplineRoadCount = 0;
        public int SplineRoadCapacity = 0;

        // Advanced Traffic (TM:PE)
        public bool HasTrafficLight = false;
        public bool HasStopSign = false;
        public Vector2Int OneWayDir = Vector2Int.right;

        public GameObject BuildingVisual;
        public Renderer GroundRenderer;

        public bool IsWaterRiver => Terrain == TerrainKind.River;
        public bool IsRoad => Zone == ZoneType.DirtRoad || Zone == ZoneType.SmallRoad || Zone == ZoneType.AvenueRoad ||
                              Zone == ZoneType.HighwayRoad || Zone == ZoneType.Bridge || Zone == ZoneType.OneWayRoad ||
                              Zone == ZoneType.Roundabout || Zone == ZoneType.Overpass || Zone == ZoneType.Underpass ||
                              Zone == ZoneType.SeaTunnel || Zone == ZoneType.TollBooth || SplineRoadCount > 0;

        public int RoadCapacity
        {
            get
            {
                int bonus = (CitySimulationManager.Instance != null && CitySimulationManager.Instance.PolicyTruckPriority) ? 1 : 0;
                if (Zone == ZoneType.HighwayRoad) return 14 + bonus;
                if (Zone == ZoneType.Overpass || Zone == ZoneType.SeaTunnel) return 12 + bonus;
                if (Zone == ZoneType.Underpass) return 11 + bonus;
                if (Zone == ZoneType.Roundabout) return 10 + bonus;
                if (Zone == ZoneType.AvenueRoad) return 9 + bonus;
                if (Zone == ZoneType.TollBooth) return 6 + bonus;
                if (Zone == ZoneType.OneWayRoad) return 5 + bonus;
                if (Zone == ZoneType.Bridge) return 5 + bonus;
                if (Zone == ZoneType.SmallRoad) return (HasTrafficLight ? 4 : 3) + (HasStopSign ? 1 : 0) + bonus;
                if (Zone == ZoneType.DirtRoad) return 2 + bonus;
                if (Zone == ZoneType.EmptyGrass && SplineRoadCount > 0) return Mathf.Max(5, SplineRoadCapacity) + bonus;
                return 0;
            }
        }

        public int GetMarketCompensationValue()
        {
            if (Owner != LandOwner.Citizen || Zone == ZoneType.EmptyGrass) return 0;
            int baseVal = Zone == ZoneType.Residential ? 650 * Level : (Zone == ZoneType.FarmPlot ? 480 : 400);
            int fertileBonus = Terrain == TerrainKind.FertileLoam ? 150 : 0;
            int cropBonus = Zone == ZoneType.FarmPlot ? Mathf.RoundToInt(CropGrowth * 220f) : 0;
            return baseVal + fertileBonus + cropBonus;
        }
    }

    public class CityGridManager : MonoBehaviour
    {
        public static CityGridManager Instance { get; private set; }

        public int Width = 84;
        public int Height = 84;
        public float TileSize = 2.0f;

        public ZoneType SelectedTool = ZoneType.SmallRoad;
        public bool IsEditMode = true;
        public bool IsDraggingPlan => _isLeftDraggingPlan || _isExpandingBorderDrag;
        public bool IsBulldozerMode = false;
        public bool LockCityBorder = false;
        private bool _isExpandingBorderDrag = false;
        public const int CostPerExpandTile = 15;
        public InfoOverlayKind ActiveOverlay = InfoOverlayKind.None;
        public bool ShowTrafficHeatmap
        {
            get => ActiveOverlay == InfoOverlayKind.Traffic;
            set { ActiveOverlay = value ? InfoOverlayKind.Traffic : (ActiveOverlay == InfoOverlayKind.Traffic ? InfoOverlayKind.None : ActiveOverlay); }
        }
        public bool ShowZoningOverlay
        {
            get => ActiveOverlay == InfoOverlayKind.Zoning;
            set { ActiveOverlay = value ? InfoOverlayKind.Zoning : (ActiveOverlay == InfoOverlayKind.Zoning ? InfoOverlayKind.None : ActiveOverlay); }
        }

        private float _autoBuildTimer = 0f;

        public int BorderMinX = 32;
        public int BorderMaxX = 51;
        public int BorderMinY = 32;
        public int BorderMaxY = 51;
        private int _expandPreviewMinX, _expandPreviewMaxX, _expandPreviewMinY, _expandPreviewMaxY;

        private CityTile[,] _tiles;
        private GameObject _borderRoot;
        private GameObject _hoverHighlight;
        private CityTile _dragStartTile;
        private CityTile _dragCurrentTile;
        private CityTile _moveSourceTile;
        private bool _isLeftDraggingPlan;

        public void CancelMoveIt()
        {
            _moveSourceTile = null;
        }
        private int _mapSeed = 42;
        public int MapSeed => _mapSeed;
        public BiomeKind PrimaryBiome { get; private set; } = BiomeKind.TemperateValley;
        public BiomeKind SecondaryBiome { get; private set; } = BiomeKind.AlpineHighlands;
        private readonly List<CityTile> _previewTiles = new List<CityTile>();
        private readonly List<GameObject> _previewGhostPool = new List<GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            RecoverTilesIfReloaded();
        }

        private void RecoverTilesIfReloaded()
        {
            if (_tiles != null) return;
            var children = GetComponentsInChildren<CityTile>();
            if (children == null || children.Length == 0) return;
            _tiles = new CityTile[Width, Height];
            foreach (var ct in children)
            {
                if (ct.GridPos.x >= 0 && ct.GridPos.x < Width && ct.GridPos.y >= 0 && ct.GridPos.y < Height)
                    _tiles[ct.GridPos.x, ct.GridPos.y] = ct;
            }
        }

        public bool IsInsideCityLimits(int x, int y) => x >= BorderMinX && x <= BorderMaxX && y >= BorderMinY && y <= BorderMaxY;

        public void GenerateInitialCity()
        {
            GenerateCityWithSeed(Random.Range(100, 99999));
        }

        public void RegenerateNewSeedMap()
        {
            RegenerateWithBiome(null);
        }

        public void RegenerateWithBiome(BiomeKind? forcedPrimary)
        {
            CityUndoManager.Instance?.ClearHistory();
            SplineRoadGraph.Instance?.ClearAllSegments();
            if (_tiles != null)
            {
                foreach (var t in AllTiles())
                {
                    if (t.BuildingVisual != null) Destroy(t.BuildingVisual);
                    Destroy(t.gameObject);
                }
            }
            int seed = Random.Range(100, 99999);
            if (forcedPrimary.HasValue)
                GenerateCityWithBiome(forcedPrimary.Value, seed);
            else
                GenerateCityWithSeed(seed);
            CitySimulationManager.Instance?.Notify($"Bản đồ Open World {Width}×{Height} · Seed #{_mapSeed}: {GetBiomeLabel(PrimaryBiome)} + {GetBiomeLabel(SecondaryBiome)}!");
        }

        public void SetMapSize(int newSize)
        {
            int clamped = Mathf.Clamp(newSize, 40, 128);
            if (Width == clamped && Height == clamped) return;
            Width = clamped;
            Height = clamped;
            GenerateCityWithBiome(PrimaryBiome, _mapSeed);
            CitySimulationManager.Instance?.Notify($"Đã đổi cỡ bản đồ thành {Width}×{Height} ô!");
        }

        public void ApplyBiomePreviewToExistingMap(BiomeKind primary)
        {
            PrimaryBiome = primary;
            SecondaryBiome = (BiomeKind)(((int)primary + 1) % 6);
            foreach (var t in AllTiles())
            {
                t.Biome = SampleBiomeAt(t.GridPos.x, t.GridPos.y);
                if (t.Zone == ZoneType.EmptyGrass && !t.IsWaterRiver && t.Terrain != TerrainKind.Mountain)
                {
                    ClassifyGeography(t.GridPos.x, t.GridPos.y, out float elevY, out _);
                    t.ElevationY = elevY;
                }
            }
            ApplyBiomeFoliageColors(primary);
            SmoothTerrainMesh.Instance?.Rebuild(this);
        }

        private static void ApplyBiomeFoliageColors(BiomeKind primary)
        {
            Color leaf, leafBright;
            switch (primary)
            {
                case BiomeKind.AutumnForest:
                    leaf       = new Color(0.84f, 0.42f, 0.14f);
                    leafBright = new Color(0.94f, 0.68f, 0.16f);
                    break;
                case BiomeKind.AlpineHighlands:
                    leaf       = new Color(0.18f, 0.42f, 0.34f);
                    leafBright = new Color(0.32f, 0.58f, 0.46f);
                    break;
                case BiomeKind.HighlandPlateau:
                    leaf       = new Color(0.20f, 0.52f, 0.28f);
                    leafBright = new Color(0.36f, 0.70f, 0.34f);
                    break;
                case BiomeKind.DryCanyon:
                    leaf       = new Color(0.42f, 0.48f, 0.20f);
                    leafBright = new Color(0.56f, 0.62f, 0.26f);
                    break;
                case BiomeKind.TropicalDelta:
                    leaf       = new Color(0.14f, 0.58f, 0.24f);
                    leafBright = new Color(0.28f, 0.78f, 0.32f);
                    break;
                default:
                    leaf       = new Color(0.22f, 0.62f, 0.26f);
                    leafBright = new Color(0.38f, 0.78f, 0.30f);
                    break;
            }
            var mLeaf = CityAssetLoader.GetPaletteMaterial("Leaf", leaf, 0.2f);
            mLeaf.color = leaf;
            if (mLeaf.HasProperty("_BaseColor")) mLeaf.SetColor("_BaseColor", leaf);
            var mBright = CityAssetLoader.GetPaletteMaterial("LeafBright", leafBright, 0.25f);
            mBright.color = leafBright;
            if (mBright.HasProperty("_BaseColor")) mBright.SetColor("_BaseColor", leafBright);
        }

        public static string GetBiomeLabel(BiomeKind b)
        {
            switch (b)
            {
                case BiomeKind.TropicalDelta:   return "Nhiệt Đới";
                case BiomeKind.AlpineHighlands: return "Cao Nguyên Đá";
                case BiomeKind.DryCanyon:       return "Thảo Nguyên Khô";
                case BiomeKind.AutumnForest:    return "Rừng Thu";
                case BiomeKind.HighlandPlateau: return "Cao Nguyên Độ Cao";
                default:                        return "Ôn Đới";
            }
        }

        public void GenerateCityWithSeed(int seed)
        {
            GenerateCityWithBiome((BiomeKind)(seed % 6), seed);
        }

        public void GenerateCityWithBiome(BiomeKind primary, int seed)
        {
            _mapSeed = seed;
            int cx = Width / 2;
            int cy = Height / 2;
            BorderMinX = Mathf.Max(1, cx - 10);
            BorderMaxX = Mathf.Min(Width - 2, cx + 9);
            BorderMinY = Mathf.Max(1, cy - 10);
            BorderMaxY = Mathf.Min(Height - 2, cy + 9);
            PrimaryBiome = primary;
            SecondaryBiome = (BiomeKind)((_mapSeed / 7 + 1 + (_mapSeed % 3)) % 5);
            if (SecondaryBiome == PrimaryBiome)
                SecondaryBiome = (BiomeKind)(((int)PrimaryBiome + 1) % 5);

            if (_tiles != null)
            {
                foreach (var old in AllTiles())
                {
                    if (old.BuildingVisual != null) Destroy(old.BuildingVisual);
                    Destroy(old.gameObject);
                }
            }

            ApplyBiomeFoliageColors(primary);

            _tiles = new CityTile[Width, Height];

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    TerrainKind tk = ClassifyGeography(x, y, out float elevY, out bool forest);
                    BiomeKind bk = SampleBiomeAt(x, y);

                    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = $"Tile_{x}_{y}";
                    go.transform.SetParent(transform);

                    float blockHeight = tk == TerrainKind.River ? 0.22f : (0.45f + elevY);
                    float centerY = tk == TerrainKind.River ? -0.26f : (elevY - blockHeight * 0.5f);
                    go.transform.position = new Vector3(x * TileSize, centerY, y * TileSize);
                    go.transform.localScale = new Vector3(TileSize, blockHeight, TileSize);

                    var tile = go.AddComponent<CityTile>();
                    tile.GridPos = new Vector2Int(x, y);
                    tile.Terrain = tk;
                    tile.Biome = bk;
                    tile.ElevationY = elevY;
                    tile.HasWildForest = forest;
                    tile.GroundRenderer = go.GetComponent<Renderer>();
                    if (SmoothTerrainMesh.Instance != null)
                        tile.GroundRenderer.enabled = false;
                    _tiles[x, y] = tile;
                }
            }

            int sx = Width / 2 - 28;
            int sy = Height / 2 - 28;

            // 2-pass 3x3 elevation smoothing blur so hills/mountains rise organically from highways & valley (no cliff steps!)
            float[,] blurBuf = new float[Width, Height];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        var cur = _tiles[x, y];
                        if (cur == null || cur.IsWaterRiver) { blurBuf[x, y] = cur != null ? cur.ElevationY : 0f; continue; }
                        bool lockFlat = (x >= 37 + sx && x <= 39 + sx) || (x >= 18 + sx && x <= 36 + sx && y >= 21 + sy && y <= 35 + sy);
                        if (lockFlat) { blurBuf[x, y] = 0f; continue; }

                        float sum = 0f;
                        int cnt = 0;
                        int[] oxs = { -1, 1, 0, 0 };
                        int[] oys = { 0, 0, -1, 1 };
                        for (int k = 0; k < 4; k++)
                        {
                            var nb = GetTile(x + oxs[k], y + oys[k]);
                            if (nb != null && !nb.IsWaterRiver) { sum += nb.ElevationY; cnt++; }
                        }
                        blurBuf[x, y] = cnt > 0 ? Mathf.Lerp(cur.ElevationY, sum / cnt, 0.52f) : cur.ElevationY;
                    }
                }
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        var cur = _tiles[x, y];
                        if (cur == null || cur.IsWaterRiver) continue;
                        cur.ElevationY = blurBuf[x, y];
                        float bh = 0.45f + cur.ElevationY;
                        cur.transform.position = new Vector3(x * TileSize, cur.ElevationY - bh * 0.5f, y * TileSize);
                        cur.transform.localScale = new Vector3(TileSize, bh, TileSize);
                    }
                }
            }

            // Seed starter town connecting West Agricultural Fertile Bank -> Bridge over River -> East Town Center!
            for (int x = 20 + sx; x <= 33 + sx; x++)
            {
                var t = GetTile(x, 27 + sy);
                if (t != null && t.Terrain != TerrainKind.Mountain)
                {
                    t.HasWildForest = false;
                    if (t.Terrain == TerrainKind.RockOutcrop) t.Terrain = TerrainKind.Plain;
                    t.Zone = ZoneType.SmallRoad;
                    t.Owner = LandOwner.PublicCity;
                }
            }
            for (int y = 22 + sy; y <= 32 + sy; y++)
            {
                var t = GetTile(29 + sx, y);
                if (t != null && !t.IsWaterRiver && t.Terrain != TerrainKind.Mountain)
                {
                    t.HasWildForest = false;
                    if (t.Terrain == TerrainKind.RockOutcrop) t.Terrain = TerrainKind.Plain;
                    t.Zone = ZoneType.SmallRoad;
                    t.Owner = LandOwner.PublicCity;
                }
            }

            // Seed Outside Provincial Highway (North-South along X=38+sx) + Interchange Avenue into East town!
            for (int y = 0; y < Height; y++)
            {
                var hw = GetTile(38 + sx, y);
                if (hw == null) continue;
                hw.Terrain = TerrainKind.Plain;
                hw.ElevationY = 0f;
                hw.HasWildForest = false;
                hw.Zone = ZoneType.HighwayRoad;
                hw.Owner = LandOwner.PublicCity;
            }
            for (int x = 34 + sx; x <= 37 + sx; x++)
            {
                var acc = GetTile(x, 27 + sy);
                if (acc == null) continue;
                acc.Terrain = TerrainKind.Plain;
                acc.ElevationY = 0f;
                acc.HasWildForest = false;
                acc.Zone = x == 34 + sx ? ZoneType.Roundabout : ZoneType.AvenueRoad;
                acc.Owner = LandOwner.PublicCity;
            }

            // West Riverbank Citizen Farms on Fertile Alluvial Soil
            PlaceStarterZone(21 + sx, 28 + sy, ZoneType.FarmPlot, LandOwner.Citizen, 1, 0.82f);
            PlaceStarterZone(22 + sx, 28 + sy, ZoneType.FarmPlot, LandOwner.Citizen, 1, 0.45f);
            PlaceStarterZone(21 + sx, 26 + sy, ZoneType.FarmPlot, LandOwner.Citizen, 1, 0.25f);
            PlaceStarterZone(22 + sx, 26 + sy, ZoneType.WaterTower, LandOwner.PublicCity);

            // East Valley Citizen Cottages & Town Market
            PlaceStarterZone(30 + sx, 28 + sy, ZoneType.Residential, LandOwner.Citizen, 1);
            PlaceStarterZone(31 + sx, 28 + sy, ZoneType.Residential, LandOwner.Citizen, 1);
            PlaceStarterZone(30 + sx, 26 + sy, ZoneType.Residential, LandOwner.PublicCity, 2);
            PlaceStarterZone(31 + sx, 26 + sy, ZoneType.Park, LandOwner.PublicCity);
            PlaceStarterZone(32 + sx, 28 + sy, ZoneType.AgriMarket, LandOwner.PublicCity);

            // Hilltop Wind Turbine (22 kV source) -> Green Corridor 22 kV line -> Step-Down Substation (22/0.4 kV)
            PlaceStarterZone(30 + sx, 32 + sy, ZoneType.WindTurbine, LandOwner.PublicCity);
            SetStarterPowerLine(30 + sx, 31 + sy);
            SetStarterPowerLine(30 + sx, 30 + sy);
            PlaceStarterZone(30 + sx, 29 + sy, ZoneType.Substation, LandOwner.PublicCity);

            BuildHoverCursor();
            RebuildDashedCityBorder();
            RefreshAllVisuals();
            PowerGridManager.Instance?.MarkDirty();
        }

        private void SetStarterPowerLine(int x, int y)
        {
            var t = GetTile(x, y);
            if (t == null || t.Terrain == TerrainKind.Mountain) return;
            t.HasPowerLine = true;
            t.HasWildForest = false;
        }

        private TerrainKind ClassifyGeography(int x, int y, out float elevY, out bool forest)
        {
            elevY = 0f;
            forest = false;

            int sx = Width / 2 - 28;
            int sy = Height / 2 - 28;

            // 1. Winding S-curve River flowing North-to-South across open valley, with a scenic Island!
            float riverCenter = (24.5f + sx) + Mathf.Sin((y - sy) * 0.20f) * 3.4f;
            float riverDist = Mathf.Abs(x - riverCenter);

            // Scenic sand-ringed Island sitting in the widened southern bay!
            if (y >= 14 + sy && y <= 19 + sy && riverDist <= 2.6f)
            {
                if (Mathf.Abs(x - riverCenter) <= 0.95f && y >= 15 + sy && y <= 18 + sy)
                {
                    elevY = 0.22f;
                    forest = true;
                    return TerrainKind.Plain; // Lush Island center!
                }
                if (Mathf.Abs(x - riverCenter) <= 1.40f && y >= 15 + sy && y <= 18 + sy)
                {
                    elevY = 0.0f;
                    return TerrainKind.SandBank;
                }
                elevY = -0.15f;
                return TerrainKind.River;
            }

            if (riverDist <= 1.05f)
            {
                elevY = -0.15f;
                return TerrainKind.River;
            }
            if (riverDist <= 1.80f)
            {
                elevY = 0.0f;
                return TerrainKind.SandBank;
            }

            // 2. Organic Randomized Mountain Clusters & Foothills (uses _mapSeed every Play!)
            float ox = (_mapSeed % 173) * 0.37f;
            float oy = ((_mapSeed / 17) % 199) * 0.41f;
            float distEdge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(Width - 1 - x, Height - 1 - y));

            // Keep Outside Provincial Highway corridor (X=37..39 + sx) unobstructed
            if (x >= 37 + sx && x <= 39 + sx)
            {
                elevY = 0f;
                forest = false;
                return TerrainKind.Plain;
            }

            // Smooth distance feathering from highway corridor, starter valley & river (zero vertical cliff jumps!)
            float hwyDist = Mathf.Abs(x - (38 + sx));
            float hwyFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((hwyDist - 1.5f) / 5.5f));
            float dxStarter = Mathf.Max(0f, Mathf.Max((18 + sx) - x, x - (36 + sx)));
            float dyStarter = Mathf.Max(0f, Mathf.Max((21 + sy) - y, y - (35 + sy)));
            float starterFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sqrt(dxStarter * dxStarter + dyStarter * dyStarter) / 6.0f));
            float riverFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((riverDist - 2.2f) / 3.8f));
            float terrainFade = hwyFade * starterFade * riverFade;

            // Keep starter village & main expansion valley open
            bool nearStarter = (x >= 18 + sx && x <= 36 + sx && y >= 21 + sy && y <= 35 + sy);
            if (!nearStarter && riverDist > 2.4f && terrainFade > 0.05f)
            {
                // Broad, smooth highland mountains (Đà Lạt / Tam Đảo / Hải Vân style — gentle climbable slopes!)
                float mMacro = Mathf.PerlinNoise(x * 0.075f + ox, y * 0.075f + oy);
                float mMid = Mathf.PerlinNoise(x * 0.16f + ox + 19.4f, y * 0.16f + oy + 7.2f);
                float ridge = mMacro * 0.78f + mMid * 0.22f;

                float edgeBias = Mathf.Clamp01((11.0f - distEdge) / 11.0f) * 0.28f;
                float scenicNorth = Mathf.Clamp01((y - (37 + sy)) / 12f) * 0.12f;
                if (ridge + edgeBias + scenicNorth > 0.62f)
                {
                    float mtnBase = PrimaryBiome == BiomeKind.HighlandPlateau ? 1.25f : 0.85f;
                    float tMtn = Mathf.Clamp01((ridge + edgeBias + scenicNorth - 0.62f) / 0.42f);
                    elevY = Mathf.Lerp(mtnBase, mtnBase + 4.3f, Mathf.SmoothStep(0f, 1f, tMtn)) * terrainFade;
                    if (terrainFade > 0.35f && elevY >= 1.15f)
                        return TerrainKind.Mountain;
                    forest = Mathf.PerlinNoise(x * 0.34f + ox, y * 0.34f + oy) > 0.44f;
                    return TerrainKind.Hill;
                }
            }

            // 3. Rolling Green Hills (Đồi cỏ xanh), Highland Plateaus & Scattered Rocky Outcrops
            float hillMacro = Mathf.PerlinNoise(x * 0.09f + ox * 0.7f + 2.2f, y * 0.09f + oy * 0.7f + 8.9f);
            float hillMid = Mathf.PerlinNoise(x * 0.20f + ox * 1.1f + 11.4f, y * 0.20f + oy * 1.1f + 4.3f);
            float hillNoise = hillMacro * 0.76f + hillMid * 0.24f;
            bool isHighland = PrimaryBiome == BiomeKind.HighlandPlateau;
            float hillThresh = isHighland ? 0.40f : 0.54f;
            if (!nearStarter && hillNoise > hillThresh && riverDist > 2.8f && terrainFade > 0.05f)
            {
                float tHill = Mathf.Clamp01((hillNoise - hillThresh) / (1f - hillThresh));
                if (isHighland)
                    elevY = Mathf.Lerp(0.55f, 2.30f, Mathf.SmoothStep(0f, 1f, tHill)) * terrainFade;
                else
                    elevY = Mathf.Lerp(0.35f, 1.75f, Mathf.SmoothStep(0f, 1f, tHill)) * terrainFade;

                if (hillNoise > 0.84f && terrainFade > 0.3f) return TerrainKind.RockOutcrop;
                forest = Mathf.PerlinNoise(x * 0.34f + ox, y * 0.34f + oy) > 0.46f;
                return TerrainKind.Hill;
            }

            // 4. Fertile Alluvial Soil near the West/East river valley
            if (riverDist <= 4.3f && Mathf.PerlinNoise(x * 0.25f + ox * 0.4f + 5f, y * 0.25f + oy * 0.4f + 5f) > 0.38f)
            {
                elevY = 0.0f;
                return TerrainKind.FertileLoam;
            }

            // 5. Standard Plains with natural woodland clusters
            forest = Mathf.PerlinNoise(x * 0.27f + ox * 0.5f + 3.1f, y * 0.27f + oy * 0.5f + 7.4f) > 0.58f;
            return TerrainKind.Plain;
        }

        private void PlaceStarterZone(int x, int y, ZoneType z, LandOwner owner, int lv = 1, float crop = 0f)
        {
            var t = GetTile(x, y);
            if (t == null || t.IsWaterRiver || t.Terrain == TerrainKind.Mountain) return;
            if (t.Terrain == TerrainKind.RockOutcrop) t.Terrain = TerrainKind.Plain;
            t.HasWildForest = false;
            t.Zone = z;
            t.Owner = owner;
            t.Level = lv;
            t.CropGrowth = crop;
            t.VisualCropStage = GetCropStage(crop);
            if (z == ZoneType.FarmPlot) t.LandUse = LandUseType.Agricultural;
            else if (z == ZoneType.Residential) t.LandUse = LandUseType.Residential;
            else if (z == ZoneType.AgriMarket) t.LandUse = LandUseType.Commercial;
            else if (z == ZoneType.AgriSilo || z == ZoneType.FoodFactory || z == ZoneType.CargoTerminal) t.LandUse = LandUseType.Industrial;
        }

        private void BuildHoverCursor()
        {
            _hoverHighlight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _hoverHighlight.name = "HoverCursor";
            _hoverHighlight.transform.localScale = new Vector3(TileSize * 0.96f, 0.06f, TileSize * 0.96f);
            Destroy(_hoverHighlight.GetComponent<Collider>());
            _hoverHighlight.GetComponent<Renderer>().sharedMaterial =
                CityAssetLoader.GetPaletteMaterial("HoverCyan", new Color(0.30f, 0.84f, 1.0f), 0.5f, 0f, emissive: true);
            _hoverHighlight.SetActive(false);
        }

        public void RebuildDashedCityBorder()
        {
            if (_borderRoot != null) Destroy(_borderRoot);
            _borderRoot = new GameObject("CityLimitDashedBorder");
            _borderRoot.transform.SetParent(transform);

            Material dashMat = CityAssetLoader.GetPaletteMaterial("BorderDashWhite", new Color(0.94f, 0.96f, 0.98f), 0.2f);
            float minWX = (BorderMinX - 0.5f) * TileSize;
            float maxWX = (BorderMaxX + 0.5f) * TileSize;
            float minWY = (BorderMinY - 0.5f) * TileSize;
            float maxWY = (BorderMaxY + 0.5f) * TileSize;

            int countX = Mathf.Max(2, (BorderMaxX - BorderMinX + 1) * 2);
            for (int i = 0; i < countX; i++)
            {
                if (i % 2 != 0) continue;
                float t0 = Mathf.Lerp(minWX, maxWX, i / (float)countX);
                float t1 = Mathf.Lerp(minWX, maxWX, (i + 0.82f) / countX);
                float mid = (t0 + t1) * 0.5f;
                float len = Mathf.Abs(t1 - t0);
                SpawnDash(new Vector3(mid, 0.48f, minWY), new Vector3(len, 0.04f, 0.20f), dashMat);
                SpawnDash(new Vector3(mid, 0.48f, maxWY), new Vector3(len, 0.04f, 0.20f), dashMat);
            }

            int countY = Mathf.Max(2, (BorderMaxY - BorderMinY + 1) * 2);
            for (int i = 0; i < countY; i++)
            {
                if (i % 2 != 0) continue;
                float t0 = Mathf.Lerp(minWY, maxWY, i / (float)countY);
                float t1 = Mathf.Lerp(minWY, maxWY, (i + 0.82f) / countY);
                float mid = (t0 + t1) * 0.5f;
                float len = Mathf.Abs(t1 - t0);
                SpawnDash(new Vector3(minWX, 0.48f, mid), new Vector3(0.20f, 0.04f, len), dashMat);
                SpawnDash(new Vector3(maxWX, 0.48f, mid), new Vector3(0.20f, 0.04f, len), dashMat);
            }
        }

        private void SpawnDash(Vector3 pos, Vector3 scale, Material mat)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
            d.transform.SetParent(_borderRoot.transform);
            d.transform.position = pos;
            d.transform.localScale = scale;
            Destroy(d.GetComponent<Collider>());
            d.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public bool TryExpandCityLimits()
        {
            if (BorderMinX <= 1 && BorderMaxX >= Width - 2 && BorderMinY <= 1 && BorderMaxY >= Height - 2)
            {
                CitySimulationManager.Instance?.Notify("Đã mở khóa tối đa toàn bộ thung lũng!");
                return false;
            }
            CityUndoManager.Instance?.BeginBatch("Mở rộng vùng quy hoạch");
            CityUndoManager.Instance?.CaptureBorder(BorderMinX, BorderMaxX, BorderMinY, BorderMaxY);
            try
            {
                int newMinX = Mathf.Max(1, BorderMinX - 2);
                int newMaxX = Mathf.Min(Width - 2, BorderMaxX + 2);
                int newMinY = Mathf.Max(1, BorderMinY - 2);
                int newMaxY = Mathf.Min(Height - 2, BorderMaxY + 2);
                int added = 0;
                for (int x = newMinX; x <= newMaxX; x++)
                    for (int y = newMinY; y <= newMaxY; y++)
                        if (!IsInsideCityLimits(x, y)) added++;
                int cost = added * CostPerExpandTile;
                if (cost > 0 && !CitySimulationManager.Instance.TrySpendBudget(cost)) return false;

                BorderMinX = newMinX;
                BorderMaxX = newMaxX;
                BorderMinY = newMinY;
                BorderMaxY = newMaxY;
                RebuildDashedCityBorder();
                CitySimulationManager.Instance.Notify($"Đã mở rộng +{added} ô quy hoạch! (-${cost:N0})");
                return true;
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        public bool TryShrinkCityLimits()
        {
            int nMinX = BorderMinX + 2;
            int nMaxX = BorderMaxX - 2;
            int nMinY = BorderMinY + 2;
            int nMaxY = BorderMaxY - 2;
            if (nMaxX - nMinX < 11 || nMaxY - nMinY < 11)
            {
                CitySimulationManager.Instance?.Notify("Đã thu hẹp tới giới hạn tối thiểu (12×12 ô)!");
                return false;
            }
            for (int x = BorderMinX; x <= BorderMaxX; x++)
            {
                for (int y = BorderMinY; y <= BorderMaxY; y++)
                {
                    if (x >= nMinX && x <= nMaxX && y >= nMinY && y <= nMaxY) continue;
                    var t = GetTile(x, y);
                    if (t != null && t.Zone != ZoneType.EmptyGrass)
                    {
                        CitySimulationManager.Instance?.Notify("Không thể thu hẹp: có công trình/đường nằm sát viền!");
                        return false;
                    }
                }
            }
            CityUndoManager.Instance?.BeginBatch("Thu hẹp giới hạn vùng quy hoạch");
            CityUndoManager.Instance?.CaptureBorder(BorderMinX, BorderMaxX, BorderMinY, BorderMaxY);
            try
            {
                BorderMinX = nMinX;
                BorderMaxX = nMaxX;
                BorderMinY = nMinY;
                BorderMaxY = nMaxY;
                RebuildDashedCityBorder();
                CitySimulationManager.Instance?.Notify($"Đã thu hẹp viền còn {(BorderMaxX - BorderMinX + 1)}×{(BorderMaxY - BorderMinY + 1)} ô!");
                return true;
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        public CityTile GetTile(int x, int y)
        {
            if (_tiles == null) RecoverTilesIfReloaded();
            if (_tiles == null || x < 0 || y < 0 || x >= _tiles.GetLength(0) || y >= _tiles.GetLength(1)) return null;
            return _tiles[x, y];
        }

        public IEnumerable<CityTile> AllTiles()
        {
            if (_tiles == null) RecoverTilesIfReloaded();
            if (_tiles == null) yield break;
            int wx = _tiles.GetLength(0);
            int wy = _tiles.GetLength(1);
            for (int x = 0; x < wx; x++)
                for (int y = 0; y < wy; y++)
                    if (_tiles[x, y] != null)
                        yield return _tiles[x, y];
        }

        public static int GetBuildCost(ZoneType zone)
        {
            switch (zone)
            {
                case ZoneType.DirtRoad:       return 60;
                case ZoneType.SmallRoad:      return 120;
                case ZoneType.AvenueRoad:     return 320;
                case ZoneType.HighwayRoad:    return 520;
                case ZoneType.OneWayRoad:     return 140;
                case ZoneType.Roundabout:     return 420;
                case ZoneType.Bridge:         return 300;
                case ZoneType.TrafficLightToggle: return 0;
                case ZoneType.StopSignToggle: return 0;
                case ZoneType.BusDepot:       return 520;
                case ZoneType.FarmPlot:       return 180;
                case ZoneType.AgriSilo:       return 360;
                case ZoneType.FoodFactory:    return 620;
                case ZoneType.CargoTerminal:  return 850;
                case ZoneType.Residential:    return 220;
                case ZoneType.AgriMarket:     return 450;
                case ZoneType.WindTurbine:    return 400;
                case ZoneType.PowerLine:      return 45;
                case ZoneType.Substation:     return 320;
                case ZoneType.WaterTower:     return 380;
                case ZoneType.WaterPump:      return 460;
                case ZoneType.SewageOutlet:   return 340;
                case ZoneType.WaterTreatment: return 760;
                case ZoneType.WaterPipe:      return 30;
                case ZoneType.Landfill:       return 360;
                case ZoneType.CompostPlant:   return 640;
                case ZoneType.FireStation:    return 540;
                case ZoneType.Clinic:         return 560;
                case ZoneType.PoliceStation:  return 580;
                case ZoneType.Cemetery:       return 480;
                case ZoneType.AgriUniversity: return 920;
                case ZoneType.Park:           return 200;
                case ZoneType.PlantForest:    return 40;
                case ZoneType.ZoneODT:        return 40;
                case ZoneType.ZoneSH:         return 65;
                case ZoneType.ZoneTMDV:       return 50;
                case ZoneType.ZoneKCN:        return 55;
                case ZoneType.ZoneCNN:        return 25;
                case ZoneType.ZoneClear:      return 0;
                case ZoneType.Airport:        return 1600;
                case ZoneType.TrainStation:   return 950;
                case ZoneType.RailTrack:      return 120;
                case ZoneType.MetroStation:   return 1100;
                case ZoneType.FerryPier:      return 480;
                case ZoneType.SubmarineDock:  return 780;
                case ZoneType.Overpass:       return 380;
                case ZoneType.Underpass:      return 420;
                case ZoneType.SeaTunnel:      return 620;
                case ZoneType.MayorStatue:    return 750;
                case ZoneType.ClockTower:     return 880;
                case ZoneType.FloatingMarket: return 680;
                case ZoneType.Pagoda:         return 960;
                case ZoneType.OfficeBuilding: return 380;
                case ZoneType.TollBooth:      return 420;
                case ZoneType.HydroDam:       return 1100;
                case ZoneType.NuclearPlant:   return 2400;
                case ZoneType.ZoneODTHigh:    return 70;
                case ZoneType.ZoneOffice:     return 65;
                case ZoneType.TerraformRaise: return 80;
                case ZoneType.TerraformLower: return 80;
                case ZoneType.QuayWall:       return 90;
                case ZoneType.ElementarySchool: return 380;
                case ZoneType.HighSchool:     return 640;
                case ZoneType.Hospital:       return 1150;
                case ZoneType.Crematorium:    return 680;
                case ZoneType.TouristHotel:   return 720;
                case ZoneType.BusStop:        return 90;
                case ZoneType.MoveItTool:     return 0;
                case ZoneType.LowVoltageLine:  return 20;
                case ZoneType.IrrigationCanal: return 25;
                default: return 0;
            }
        }

        private void Update()
        {
            if (_tiles == null) RecoverTilesIfReloaded();
            if (_tiles == null) return;

            UpdateHoverAndClick();

            float dt = Time.deltaTime * (CitySimulationManager.Instance != null ? CitySimulationManager.Instance.EffectiveSpeed : 1f);
            if (dt <= 0f) return;

            float protestMult = (CitySimulationManager.Instance != null && CitySimulationManager.Instance.IsProtesting) ? 0.5f : 1f;

            // Citizens & businesses automatically develop buildings on player-zoned land!
            _autoBuildTimer += dt;
            if (_autoBuildTimer >= 2.2f)
            {
                _autoBuildTimer = 0f;
                StepCitizenAutoDevelopment();
            }

            if (_tiles == null) return;
            int wx = _tiles.GetLength(0);
            int wy = _tiles.GetLength(1);
            for (int x = 0; x < wx; x++)
            {
                for (int y = 0; y < wy; y++)
                {
                    var t = _tiles[x, y];
                    if (t == null) continue;

                    if (t.Zone == ZoneType.FarmPlot)
                    {
                        float waterBoost = t.HasIrrigationWater ? 1.85f : ((t.HasCleanWater || HasNearbyZone(x, y, ZoneType.WaterTower, 3)) ? 1.45f : 0.75f);
                        float farmWaterPoll = Mathf.Max(t.WaterPollution * 100f, WaterSewageManager.Instance != null ? WaterSewageManager.Instance.RiverIntakePollutionPercent : 0f);
                        if (farmWaterPoll > 35f)
                            waterBoost *= 0.45f; // Polluted river irrigation slows crops badly!
                        float fertileBoost = t.Terrain == TerrainKind.FertileLoam ? 1.8f : 1.0f;
                        float compostBoost = t.HasCompostBoost ? 1.4f : 1.0f;
                        float policyBoost = (CitySimulationManager.Instance != null && CitySimulationManager.Instance.PolicyAgriSubsidy) ? 1.4f : 1.0f;
                        if (CitySimulationManager.Instance != null && t.DistrictId > 0 && CitySimulationManager.Instance.DistrictSpec[t.DistrictId] == 1)
                            policyBoost *= 1.25f; // Chuyên biệt Nông nghiệp sạch (+25%)
                        float envBoost = DayNightSeasonManager.Instance != null ? DayNightSeasonManager.Instance.TotalCropMultiplier : 1.0f;
                        if (DayNightSeasonManager.Instance != null && DayNightSeasonManager.Instance.IsFlooding && !t.HasQuayWall && t.ElevationY <= 0.1f)
                            envBoost *= 0.45f; // Flooding slows unprotected lowland crops!
                        float powerBoost = t.PowerState == PowerStatus.Powered ? 1.25f : (t.PowerState == PowerStatus.Brownout ? 0.90f : 0.65f);
                        t.CropGrowth += dt * 0.055f * protestMult * waterBoost * fertileBoost * compostBoost * policyBoost * envBoost * powerBoost;
                        if (t.CropGrowth >= 1f)
                        {
                            t.CropGrowth = 0f;
                            int yield = t.Terrain == TerrainKind.FertileLoam ? 3 : 2;
                            if (HasNearbyZone(x, y, ZoneType.AgriSilo, 4)) yield += 1;
                            CitySimulationManager.Instance?.AddWheat(yield);
                        }
                        int stage = GetCropStage(t.CropGrowth);
                        if (stage != t.VisualCropStage)
                        {
                            t.VisualCropStage = stage;
                            RefreshTileVisual(t);
                        }
                    }

                    // Tier 2 Food Processing Factory turns Raw Wheat -> Processed Food + High-value Export Goods!
                    if (t.Zone == ZoneType.FoodFactory && t.PowerState != PowerStatus.Unpowered)
                    {
                        t.UpgradeTimer += dt * ((CityServiceManager.Instance != null && CityServiceManager.Instance.EducationLevel >= 50f) ? 1.5f : 1.0f);
                        if (t.UpgradeTimer >= 5.5f && CitySimulationManager.Instance != null && CitySimulationManager.Instance.WheatStock >= 2)
                        {
                            t.UpgradeTimer = 0f;
                            CitySimulationManager.Instance.AddWheat(-2);
                            CitySimulationManager.Instance.AddProcessedFood(2);
                            CitySimulationManager.Instance.AddExportGoods(1);
                        }
                    }

                    // Abandoned building simulation due to prolonged severe neglect
                    if (t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket || t.Zone == ZoneType.OfficeBuilding || t.Zone == ZoneType.FoodFactory)
                    {
                        if (!t.IsAbandoned)
                        {
                            bool neglected = t.PowerState == PowerStatus.Unpowered || t.GarbageLevel > 85f || t.IsOnFire || t.HasDeceased;
                            if (neglected)
                            {
                                t.NeglectTimer += dt;
                                if (t.NeglectTimer >= 35f)
                                {
                                    t.IsAbandoned = true;
                                    TintAbandonedVisual(t);
                                    CitySimulationManager.Instance?.Notify($"Công trình tại ({x}, {y}) bị BỎ HOANG! Hãy dùng Xe Ủi (B) dọn bỏ.");
                                }
                            }
                            else
                            {
                                t.NeglectTimer = Mathf.Max(0f, t.NeglectTimer - dt * 1.5f);
                            }
                        }
                        else
                        {
                            continue;
                        }
                    }

                    int maxResLv = t.LandUse == LandUseType.Residential ? 2 : 5;
                    if (t.Zone == ZoneType.Residential && t.Level < maxResLv)
                    {
                        if (t.PowerState == PowerStatus.Unpowered) continue; // Requires safe 220 V power from Substation!
                        if (t.GarbageLevel > 75f || t.IsOnFire || t.IsSick || t.HasDeceased) continue;
                        float vMult = t.PowerState == PowerStatus.Brownout ? 0.5f : 1.0f;
                        t.UpgradeTimer += dt * vMult;
                        if (t.UpgradeTimer >= 16f && CitySimulationManager.Instance != null && CitySimulationManager.Instance.ProcessedFood >= 2)
                        {
                            t.UpgradeTimer = 0f;
                            bool hasRoad = HasNeighborRoad(x, y);
                            bool hasPark = HasNearbyZone(x, y, ZoneType.Park, 3);
                            bool eduOK = t.Level < 2 || (CityServiceManager.Instance == null || CityServiceManager.Instance.EducationLevel >= (t.Level >= 4 ? 65f : 40f) || hasPark);
                            bool valOK = t.Level < 3 || t.LandValue >= (t.Level == 4 ? 72f : 58f);
                            if (hasRoad && (t.Level == 1 || (hasPark && eduOK && valOK)))
                            {
                                CitySimulationManager.Instance.AddProcessedFood(-2);
                                t.Level++;
                                RefreshTileVisual(t);
                                PowerGridManager.Instance?.MarkDirty();
                                CitySimulationManager.Instance.Notify(t.Level >= 4
                                    ? $"Siêu cao ốc Lv.{t.Level} mọc lên tại ({x}, {y})!"
                                    : (t.Level == 3 ? $"Cao ốc kính vừa mọc lên tại ({x}, {y})!" : $"Nhà dân ({x}, {y}) vừa lên cấp Chung Cư!"));
                            }
                        }
                    }

                    if (ShowTrafficHeatmap && t.IsRoad)
                    {
                        float ratio = t.RoadCapacity > 0 ? (float)t.CurrentTrafficCount / t.RoadCapacity : 0f;
                        string key = ratio >= 1f ? "HeatRed" : (ratio >= 0.6f ? "HeatYellow" : "HeatGreen");
                        Color heat = ratio >= 1f ? new Color(0.95f, 0.20f, 0.20f) :
                                     ratio >= 0.6f ? new Color(0.98f, 0.78f, 0.16f) :
                                     new Color(0.22f, 0.85f, 0.36f);
                        t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial(key, heat);
                    }
                }
            }
        }

        private void UpdateHoverAndClick()
        {
            // When no build tool / drawer / bulldozer is active:
            // - Clicking a building/alert inside the border opens the Diagnostic Inspector.
            // - Dragging outside the white border seamlessly previews & buys land ($15/tile)!
            bool hasActiveTool = IsBulldozerMode ||
                                 (SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsActive) ||
                                 (AgriSkyline3D.UI.CityHUDController.Instance != null && AgriSkyline3D.UI.CityHUDController.Instance.HasActiveGridTool);
            if (!IsEditMode || !hasActiveTool)
            {
                if (_isLeftDraggingPlan) { _isLeftDraggingPlan = false; HidePreviewGhosts(); }
                if (_hoverHighlight != null) _hoverHighlight.SetActive(false);

                if (_isExpandingBorderDrag)
                {
                    if (AgriInput.GetMouseButtonDown(1))
                    {
                        _isExpandingBorderDrag = false;
                        HidePreviewGhosts();
                        _previewTiles.Clear();
                        _dragStartTile = null;
                        _dragCurrentTile = null;
                        return;
                    }
                    if (AgriInput.GetMouseButtonUp(0))
                    {
                        CommitExpandLandDrag();
                        return;
                    }
                    if (AgriInput.GetMouseButton(0) && !IsPointerBlockedByHUD())
                    {
                        Ray dr = Camera.main.ScreenPointToRay(AgriInput.MousePosition);
                        if (Physics.Raycast(dr, out RaycastHit dhit, 340f))
                        {
                            var dt = dhit.collider.GetComponentInParent<CityTile>();
                            if (dt != null && dt != _dragCurrentTile)
                            {
                                _dragCurrentTile = dt;
                                RebuildExpandLandPreview();
                            }
                        }
                    }
                    return;
                }

                // Click alert/building to inspect, OR drag outside white border to buy land seamlessly!
                if (AgriInput.GetMouseButtonDown(0) && !IsPointerBlockedByHUD())
                {
                    Ray vr = Camera.main.ScreenPointToRay(AgriInput.MousePosition);
                    CityTile clicked = null;
                    if (Physics.Raycast(vr, out RaycastHit alertHit, 340f, 1 << 2))
                    {
                        var target = alertHit.collider.GetComponent<AgriSkyline3D.Services.BuildingAlertTarget>();
                        if (target != null) clicked = target.Tile;
                    }
                    if (clicked == null && Physics.Raycast(vr, out RaycastHit vhit, 340f))
                    {
                        clicked = vhit.collider.GetComponentInParent<CityTile>();
                    }
                    if (clicked != null && !IsInsideCityLimits(clicked.GridPos.x, clicked.GridPos.y))
                    {
                        AgriSkyline3D.UI.CityHUDController.Instance?.HideBuildingInspector();
                        _isExpandingBorderDrag = true;
                        _dragStartTile = clicked;
                        _dragCurrentTile = clicked;
                        RebuildExpandLandPreview();
                    }
                    else if (clicked != null && (clicked.Zone != ZoneType.EmptyGrass || clicked.LandUse != LandUseType.Unzoned))
                    {
                        AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildingInspector(clicked);
                    }
                    else
                    {
                        AgriSkyline3D.UI.CityHUDController.Instance?.HideBuildingInspector();
                    }
                }
                return;
            }
            if (SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsActive && !IsBulldozerMode)
            {
                if (_isLeftDraggingPlan) { _isLeftDraggingPlan = false; HidePreviewGhosts(); }
                if (_hoverHighlight != null) _hoverHighlight.SetActive(false);
                return;
            }
            if (_moveSourceTile != null && AgriInput.GetMouseButtonDown(1))
            {
                _moveSourceTile = null;
                CitySimulationManager.Instance?.Notify("Đã hủy Move It (di dời công trình).");
                return;
            }

            // Finish drag even if cursor moved slightly near HUD
            if (_isLeftDraggingPlan && AgriInput.GetMouseButtonUp(0))
            {
                CommitPreviewDrag();
                return;
            }

            if (IsPointerBlockedByHUD())
            {
                if (_hoverHighlight != null) _hoverHighlight.SetActive(false);
                if (!_isLeftDraggingPlan) HidePreviewGhosts();
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(AgriInput.MousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 340f))
            {
                var tile = hit.collider.GetComponentInParent<CityTile>();
                if (tile != null)
                {
                    if (_hoverHighlight != null)
                    {
                        _hoverHighlight.SetActive(!_isLeftDraggingPlan);
                        float hy = tile.IsWaterRiver ? 0.05f : (tile.ElevationY + 0.04f);
                        _hoverHighlight.transform.position = new Vector3(tile.GridPos.x * TileSize, hy, tile.GridPos.y * TileSize);
                        _hoverHighlight.GetComponent<Renderer>().sharedMaterial = (IsBulldozerMode || SelectedTool == ZoneType.ZoneClear)
                            ? CityAssetLoader.GetPaletteMaterial("HoverRed", new Color(1.0f, 0.24f, 0.20f), 0.5f, 0f, emissive: true)
                            : CityAssetLoader.GetPaletteMaterial("HoverCyan", new Color(0.30f, 0.84f, 1.0f), 0.5f, 0f, emissive: true);
                    }

                    ZoneType target = IsBulldozerMode ? ZoneType.EmptyGrass : SelectedTool;
                    bool isRoadTool = !IsBulldozerMode && (target == ZoneType.DirtRoad || target == ZoneType.SmallRoad || target == ZoneType.AvenueRoad || target == ZoneType.OneWayRoad || target == ZoneType.Bridge || target == ZoneType.PowerLine || target == ZoneType.LowVoltageLine || target == ZoneType.WaterPipe || target == ZoneType.IrrigationCanal);
                    bool isAreaTool = IsBulldozerMode || target == ZoneType.Residential || target == ZoneType.FarmPlot || target == ZoneType.PlantForest || target == ZoneType.EmptyGrass ||
                                      target == ZoneType.ZoneODT || target == ZoneType.ZoneSH || target == ZoneType.ZoneTMDV || target == ZoneType.ZoneKCN || target == ZoneType.ZoneCNN || target == ZoneType.ZoneClear;

                    if (AgriInput.GetMouseButtonDown(0))
                    {
                        if (isRoadTool || isAreaTool)
                        {
                            _isLeftDraggingPlan = true;
                            _dragStartTile = tile;
                            _dragCurrentTile = tile;
                            RebuildPreviewPath(target, isRoadTool);
                        }
                        else
                        {
                            // Single-plop buildings (Market, Wind Turbine, Water Tower, Park)
                            RequestPlanTile(tile, target);
                        }
                    }
                    else if (_isLeftDraggingPlan && AgriInput.GetMouseButton(0) && tile != _dragCurrentTile)
                    {
                        _dragCurrentTile = tile;
                        RebuildPreviewPath(target, isRoadTool);
                    }
                    return;
                }
            }
            if (_hoverHighlight != null) _hoverHighlight.SetActive(false);
        }

        private void RebuildPreviewPath(ZoneType target, bool isRoadTool)
        {
            _previewTiles.Clear();
            if (_dragStartTile == null || _dragCurrentTile == null) return;

            int x0 = _dragStartTile.GridPos.x, y0 = _dragStartTile.GridPos.y;
            int x1 = _dragCurrentTile.GridPos.x, y1 = _dragCurrentTile.GridPos.y;

            if (isRoadTool)
            {
                // Smooth Cities: Skylines L-shaped continuous road stroke (never skips a tile!)
                bool horizFirst = Mathf.Abs(x1 - x0) >= Mathf.Abs(y1 - y0);
                if (horizFirst)
                {
                    int stepX = x1 >= x0 ? 1 : -1;
                    for (int x = x0; x != x1 + stepX; x += stepX) AddPreviewTile(x, y0);
                    int stepY = y1 >= y0 ? 1 : -1;
                    for (int y = y0 + stepY; y0 != y1 && y != y1 + stepY; y += stepY) AddPreviewTile(x1, y);
                }
                else
                {
                    int stepY = y1 >= y0 ? 1 : -1;
                    for (int y = y0; y != y1 + stepY; y += stepY) AddPreviewTile(x0, y);
                    int stepX = x1 >= x0 ? 1 : -1;
                    for (int x = x0 + stepX; x0 != x1 && x != x1 + stepX; x += stepX) AddPreviewTile(x, y1);
                }
            }
            else
            {
                // Smooth Cities: Skylines Rectangular Marquee Zoning (clamped to 6x6 per stroke)
                int minX = Mathf.Max(x0 - 5, Mathf.Min(x0, x1));
                int maxX = Mathf.Min(x0 + 5, Mathf.Max(x0, x1));
                int minY = Mathf.Max(y0 - 5, Mathf.Min(y0, y1));
                int maxY = Mathf.Min(y0 + 5, Mathf.Max(y0, y1));
                for (int x = minX; x <= maxX; x++)
                    for (int y = minY; y <= maxY; y++)
                        AddPreviewTile(x, y);
            }

            RenderPreviewGhosts(target);
        }

        private void AddPreviewTile(int x, int y)
        {
            var t = GetTile(x, y);
            if (t != null && !_previewTiles.Contains(t)) _previewTiles.Add(t);
        }

        private void RenderPreviewGhosts(ZoneType target)
        {
            Material okMat = CityAssetLoader.GetPaletteMaterial("GhostCyan", new Color(0.22f, 0.86f, 1.0f), 0.6f, 0f, emissive: true);
            Material warnMat = CityAssetLoader.GetPaletteMaterial("GhostAmber", new Color(1.0f, 0.65f, 0.15f), 0.6f, 0f, emissive: true);
            Material blockRedMat = CityAssetLoader.GetPaletteMaterial("HoverRed", new Color(1.0f, 0.24f, 0.20f), 0.5f, 0f, emissive: true);

            while (_previewGhostPool.Count < _previewTiles.Count)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "DragPreviewGhost";
                g.transform.SetParent(transform);
                g.transform.localScale = new Vector3(TileSize * 0.92f, 0.10f, TileSize * 0.92f);
                Destroy(g.GetComponent<Collider>());
                _previewGhostPool.Add(g);
            }

            int estCost = 0;
            int citizenHits = 0;
            for (int i = 0; i < _previewGhostPool.Count; i++)
            {
                if (i < _previewTiles.Count)
                {
                    var t = _previewTiles[i];
                    var g = _previewGhostPool[i];
                    g.SetActive(true);
                    float gy = t.IsWaterRiver ? 0.12f : (t.ElevationY + 0.08f);
                    g.transform.position = new Vector3(t.GridPos.x * TileSize, gy, t.GridPos.y * TileSize);

                    bool isUtilityOverlayTool = target == ZoneType.PowerLine || target == ZoneType.LowVoltageLine ||
                                                target == ZoneType.WaterPipe || target == ZoneType.IrrigationCanal;
                    bool isCitizen = !isUtilityOverlayTool && t.Owner == LandOwner.Citizen && t.Zone != ZoneType.EmptyGrass;
                    bool riverNeedsBridge = target == ZoneType.PowerLine && t.IsWaterRiver && !t.IsRoad;
                    bool invalidPowerTile = target == ZoneType.PowerLine &&
                        (t.Owner == LandOwner.Citizen ||
                         (t.Zone != ZoneType.EmptyGrass && !t.IsRoad) ||
                         (t.Zone == ZoneType.EmptyGrass && t.LandUse != LandUseType.Unzoned));
                    if (isCitizen) citizenHits++;
                    g.GetComponent<Renderer>().sharedMaterial = (invalidPowerTile || riverNeedsBridge)
                        ? blockRedMat
                        : ((IsBulldozerMode || target == ZoneType.ZoneClear || isCitizen) ? warnMat : okMat);

                    if (t.Zone != target)
                    {
                        int bridgeExtra = (t.IsWaterRiver && target != ZoneType.Bridge && target != ZoneType.PowerLine && target != ZoneType.LowVoltageLine)
                            ? (target == ZoneType.AvenueRoad ? 280 : (target == ZoneType.SmallRoad ? 180 : (target == ZoneType.DirtRoad ? 120 : 0)))
                            : 0;
                        estCost += GetBuildCost(target) + bridgeExtra;
                    }
                }
                else
                {
                    _previewGhostPool[i].SetActive(false);
                }
            }

            if (_previewTiles.Count > 0 && estCost > 0)
            {
                bool affordable = CitySimulationManager.Instance == null || CitySimulationManager.Instance.Budget >= estCost;
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill($"Quy hoạch {_previewTiles.Count} ô · -${estCost:N0}", affordable);
            }
            if (target == ZoneType.PowerLine)
            {
                if (_previewTiles.Count > 1)
                {
                    float estDrop = (_previewTiles.Count - 1) * PowerGridManager.DropPerSpan * 100f;
                    CitySimulationManager.Instance?.Notify($"Kéo dây 22 kV ({_previewTiles.Count} nhịp) · Dự kiến: ${estCost:N0} · Sụt áp tuyến ≈ {estDrop:0.1f}%");
                }
            }
            else if (target == ZoneType.IrrigationCanal)
            {
                if (_previewTiles.Count > 1)
                {
                    CitySimulationManager.Instance?.Notify($"Kéo Kênh Tưới ({_previewTiles.Count} ô) · Dự kiến: ${estCost:N0} · Dẫn nước từ Sông / Tháp Nước / Ống Ngầm vào ruộng (+85% tốc độ lúa)");
                }
            }
            else if (_previewTiles.Count > 1)
            {
                string citNote = citizenHits > 0 ? $" · {citizenHits} lô đất dân cần Đền Bù!" : "";
                CitySimulationManager.Instance?.Notify($"Đang quy hoạch {_previewTiles.Count} ô · Dự kiến: ${estCost:N0}{citNote}");
            }
        }

        private void HidePreviewGhosts()
        {
            foreach (var g in _previewGhostPool)
                if (g != null) g.SetActive(false);
            AgriSkyline3D.UI.CityHUDController.Instance?.HideBuildCostPill();
        }

        private void RebuildExpandLandPreview()
        {
            _previewTiles.Clear();
            if (_dragStartTile == null || _dragCurrentTile == null) return;

            int x0 = _dragStartTile.GridPos.x, y0 = _dragStartTile.GridPos.y;
            int x1 = _dragCurrentTile.GridPos.x, y1 = _dragCurrentTile.GridPos.y;
            _expandPreviewMinX = Mathf.Min(BorderMinX, Mathf.Clamp(Mathf.Min(x0, x1), 1, Width - 2));
            _expandPreviewMaxX = Mathf.Max(BorderMaxX, Mathf.Clamp(Mathf.Max(x0, x1), 1, Width - 2));
            _expandPreviewMinY = Mathf.Min(BorderMinY, Mathf.Clamp(Mathf.Min(y0, y1), 1, Height - 2));
            _expandPreviewMaxY = Mathf.Max(BorderMaxY, Mathf.Clamp(Mathf.Max(y0, y1), 1, Height - 2));

            for (int x = _expandPreviewMinX; x <= _expandPreviewMaxX; x++)
            {
                for (int y = _expandPreviewMinY; y <= _expandPreviewMaxY; y++)
                {
                    if (!IsInsideCityLimits(x, y))
                        AddPreviewTile(x, y);
                }
            }

            while (_previewGhostPool.Count < _previewTiles.Count)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "DragPreviewGhost";
                g.transform.SetParent(transform);
                g.transform.localScale = new Vector3(TileSize * 0.92f, 0.10f, TileSize * 0.92f);
                Destroy(g.GetComponent<Collider>());
                _previewGhostPool.Add(g);
            }

            int cost = _previewTiles.Count * CostPerExpandTile;
            bool affordable = CitySimulationManager.Instance == null || CitySimulationManager.Instance.Budget >= cost;
            Material okMat = CityAssetLoader.GetPaletteMaterial("ExpandGreen", new Color(0.18f, 0.88f, 0.48f), 0.55f, 0f, emissive: true);
            Material badMat = CityAssetLoader.GetPaletteMaterial("HoverRed", new Color(1.0f, 0.24f, 0.20f), 0.5f, 0f, emissive: true);

            for (int i = 0; i < _previewGhostPool.Count; i++)
            {
                if (i < _previewTiles.Count)
                {
                    var t = _previewTiles[i];
                    var g = _previewGhostPool[i];
                    g.SetActive(true);
                    float gy = t.IsWaterRiver ? 0.12f : (t.ElevationY + 0.08f);
                    g.transform.position = new Vector3(t.GridPos.x * TileSize, gy, t.GridPos.y * TileSize);
                    g.GetComponent<Renderer>().sharedMaterial = affordable ? okMat : badMat;
                }
                else
                {
                    _previewGhostPool[i].SetActive(false);
                }
            }

            if (_previewTiles.Count > 0)
            {
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill($"Mở rộng +{_previewTiles.Count} ô · -${cost:N0}", affordable);
                CitySimulationManager.Instance?.Notify($"Kéo mở rộng đất: +{_previewTiles.Count} ô × ${CostPerExpandTile} = -${cost:N0}");
            }
            else
            {
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill("Kéo chuột ra ngoài đường viền trắng!", true);
            }
        }

        private void CommitExpandLandDrag()
        {
            _isExpandingBorderDrag = false;
            _isLeftDraggingPlan = false;
            int added = _previewTiles.Count;
            HidePreviewGhosts();
            _previewTiles.Clear();
            _dragStartTile = null;
            _dragCurrentTile = null;

            if (added <= 0)
            {
                CitySimulationManager.Instance?.Notify("Hãy kéo chuột vượt ra ngoài đường viền trắng để mua thêm đất!");
                return;
            }

            int cost = added * CostPerExpandTile;
            CityUndoManager.Instance?.BeginBatch($"Mở rộng +{added} ô đất");
            CityUndoManager.Instance?.CaptureBorder(BorderMinX, BorderMaxX, BorderMinY, BorderMaxY);
            try
            {
                if (CitySimulationManager.Instance != null && !CitySimulationManager.Instance.TrySpendBudget(cost))
                    return;

                BorderMinX = _expandPreviewMinX;
                BorderMaxX = _expandPreviewMaxX;
                BorderMinY = _expandPreviewMinY;
                BorderMaxY = _expandPreviewMaxY;
                RebuildDashedCityBorder();
                CitySimulationManager.Instance?.Notify($"Đã mua mở rộng +{added} ô đất! (-${cost:N0})");
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        private void CommitPreviewDrag()
        {
            _isLeftDraggingPlan = false;
            HidePreviewGhosts();

            ZoneType target = IsBulldozerMode ? ZoneType.EmptyGrass : SelectedTool;
            CityTile firstCitizenConflict = null;

            CityUndoManager.Instance?.BeginBatch(IsBulldozerMode ? "Xe ủi phá dỡ" : $"Quy hoạch ({target})");
            try
            {
                foreach (var t in _previewTiles)
                {
                    if (t == null) continue;
                    bool isOverlayLine = target == ZoneType.PowerLine || target == ZoneType.LowVoltageLine ||
                                         target == ZoneType.WaterPipe || target == ZoneType.IrrigationCanal;
                    if (!isOverlayLine && t.Owner == LandOwner.Citizen && t.Zone != ZoneType.EmptyGrass && t.Zone != target)
                    {
                        if (firstCitizenConflict == null) firstCitizenConflict = t;
                        continue; // Build public tiles smoothly without interrupting mid-stroke; prompt citizen tile right after!
                    }
                    RequestPlanTile(t, target);
                }
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }

            _previewTiles.Clear();
            _dragStartTile = null;
            _dragCurrentTile = null;

            if (firstCitizenConflict != null)
            {
                CompensationSystem.Instance?.OpenCompensationDialog(firstCitizenConflict, target);
            }
        }

        private bool IsPointerBlockedByHUD()
        {
            if (CompensationSystem.Instance != null && CompensationSystem.Instance.HasPendingRequest) return true;
            return AgriSkyline3D.UI.CityHUDController.Instance != null && AgriSkyline3D.UI.CityHUDController.Instance.IsPointerOverUI();
        }

        public void RequestPlanTile(CityTile tile, ZoneType targetZone)
        {
            if (tile.Terrain == TerrainKind.Mountain)
            {
                CitySimulationManager.Instance?.Notify("Núi đá cao hiểm trở — không thể xây dựng trực tiếp!");
                return;
            }

            // Seamlessly auto-expand city border ($15/tile) when building outside the white dashed border (unless LockCityBorder is ON)!
            if (!IsInsideCityLimits(tile.GridPos.x, tile.GridPos.y))
            {
                if (IsBulldozerMode) return;
                if (LockCityBorder)
                {
                    CitySimulationManager.Instance?.Notify("Viền quy hoạch đang KHÓA! Mở khóa trong Cài đặt hoặc dùng công cụ Mua đất.");
                    return;
                }
                int tx = Mathf.Clamp(tile.GridPos.x, 1, Width - 2);
                int ty = Mathf.Clamp(tile.GridPos.y, 1, Height - 2);
                int nMinX = Mathf.Min(BorderMinX, tx), nMaxX = Mathf.Max(BorderMaxX, tx);
                int nMinY = Mathf.Min(BorderMinY, ty), nMaxY = Mathf.Max(BorderMaxY, ty);
                int added = 0;
                for (int x = nMinX; x <= nMaxX; x++)
                    for (int y = nMinY; y <= nMaxY; y++)
                        if (!IsInsideCityLimits(x, y)) added++;
                int expandCost = added * CostPerExpandTile;
                if (added > 0)
                {
                    CityUndoManager.Instance?.BeginBatch("Mở rộng đất & Xây dựng");
                    CityUndoManager.Instance?.CaptureBorder(BorderMinX, BorderMaxX, BorderMinY, BorderMaxY);
                    try
                    {
                        if (!CitySimulationManager.Instance.TrySpendBudget(expandCost)) return;
                        BorderMinX = nMinX; BorderMaxX = nMaxX; BorderMinY = nMinY; BorderMaxY = nMaxY;
                        RebuildDashedCityBorder();
                        CitySimulationManager.Instance?.Notify($"Đã mở rộng +{added} ô đất (-${expandCost:N0})");
                    }
                    finally
                    {
                        CityUndoManager.Instance?.EndBatch();
                    }
                }
            }

            CityUndoManager.Instance?.BeginBatch(IsBulldozerMode ? "Phá dỡ công trình" : $"Xây / Quy hoạch ({targetZone})");
            CityUndoManager.Instance?.CaptureTile(tile);
            try
            {
            // Bulletproof Bulldozer Mode (Xe Ủi): deletes roads, bridges, pipes, power lines, buildings & forests with 50% refund!
            if (IsBulldozerMode)
            {
                if (tile.Terrain == TerrainKind.RockOutcrop)
                {
                    if (CitySimulationManager.Instance.TrySpendBudget(250))
                    {
                        tile.Terrain = TerrainKind.Hill;
                        RefreshTileVisual(tile);
                        CitySimulationManager.Instance.Notify("Đã nổ mìn phá ghềnh đá mở mặt bằng đồi! (-$250)");
                    }
                    return;
                }
                if (tile.Owner == LandOwner.Citizen && tile.Zone != ZoneType.EmptyGrass)
                {
                    CompensationSystem.Instance?.OpenCompensationDialog(tile, ZoneType.EmptyGrass);
                    return;
                }
                if (tile.HasPowerLine && (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver))
                {
                    tile.HasPowerLine = false;
                    RefreshTileVisual(tile);
                    PowerGridManager.Instance?.MarkDirty();
                    CitySimulationManager.Instance?.Notify("Đã tháo dỡ dây điện 22 kV.");
                    return;
                }
                if (tile.HasLVLine && (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver))
                {
                    tile.HasLVLine = false;
                    RefreshTileVisual(tile);
                    PowerGridManager.Instance?.MarkDirty();
                    CitySimulationManager.Instance?.Notify("Đã tháo dỡ dây điện hạ áp 220 V.");
                    return;
                }
                if (tile.HasIrrigation && (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver))
                {
                    tile.HasIrrigation = false;
                    WaterSewageManager.Instance?.MarkDirty();
                    CitySimulationManager.Instance?.Notify("Đã lấp kênh mương tưới tiêu.");
                    return;
                }
                if (tile.Zone != ZoneType.EmptyGrass)
                {
                    int refund = Mathf.RoundToInt(GetBuildCost(tile.Zone) * 0.5f);
                    ForceSetTile(tile.GridPos.x, tile.GridPos.y, ZoneType.EmptyGrass, LandOwner.PublicCity);
                    if (refund > 0) CitySimulationManager.Instance?.AddBudget(refund);
                    CitySimulationManager.Instance?.Notify($"Đã phá dỡ công trình/đường! (+${refund:N0} hoàn tiền)");
                    return;
                }
                if (tile.HasWaterPipe)
                {
                    tile.HasWaterPipe = false;
                    WaterSewageManager.Instance?.MarkDirty();
                    CitySimulationManager.Instance?.Notify("Đã tháo đường ống nước ngầm.");
                    return;
                }
                if (tile.HasWildForest || tile.LandUse != LandUseType.Unzoned)
                {
                    tile.HasWildForest = false;
                    tile.LandUse = LandUseType.Unzoned;
                    RefreshTileVisual(tile);
                    return;
                }
                return;
            }

            // Milestone progression check (unlocks gradually as population grows!)
            if (!IsBulldozerMode && !MilestoneSystem.IsUnlocked(targetZone))
            {
                int req = MilestoneSystem.GetRequiredPop(targetZone);
                CitySimulationManager.Instance?.Notify($"Công trình chưa mở khóa! Cần đạt {req} dân (hoặc bật Mở khóa tất cả trong tab Luật).");
                return;
            }

            // Dedicated Move It Tool (pick up public building & move to empty plot with 20% fee)
            if (targetZone == ZoneType.MoveItTool && !IsBulldozerMode)
            {
                if (_moveSourceTile == null)
                {
                    if (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver || tile.Owner != LandOwner.PublicCity)
                    {
                        CitySimulationManager.Instance?.Notify("Move It: Hãy click vào 1 công trình công cộng (không phải đường/nhà dân) để nhấc lên!");
                        return;
                    }
                    _moveSourceTile = tile;
                    CitySimulationManager.Instance?.Notify($"Move It: Đang nhấc [{tile.Zone}] — Click ô đất trống mới để đặt (Phí 20%) · Chuột phải: Hủy");
                    return;
                }
                else
                {
                    if (tile == _moveSourceTile) { _moveSourceTile = null; return; }
                    if (tile.Zone != ZoneType.EmptyGrass || tile.IsWaterRiver || tile.Terrain == TerrainKind.Mountain || tile.HasPowerLine)
                    {
                        CitySimulationManager.Instance?.Notify("Move It: Hãy chọn ô đất trống bằng phẳng (không sông/núi/cột điện) để đặt!");
                        return;
                    }
                    int moveFee = Mathf.Max(25, Mathf.RoundToInt(GetBuildCost(_moveSourceTile.Zone) * 0.20f));
                    CityUndoManager.Instance?.BeginBatch("Move It (Di dời công trình)");
                    CityUndoManager.Instance?.CaptureTile(_moveSourceTile);
                    CityUndoManager.Instance?.CaptureTile(tile);
                    try
                    {
                        if (!CitySimulationManager.Instance.TrySpendBudget(moveFee)) return;
                        ZoneType movedZone = _moveSourceTile.Zone;
                        int movedLevel = _moveSourceTile.Level;
                        LandOwner movedOwner = _moveSourceTile.Owner;
                        bool movedQuay = _moveSourceTile.HasQuayWall;

                        tile.HasWildForest = false;
                        tile.Zone = movedZone;
                        tile.Level = movedLevel;
                        tile.Owner = movedOwner;
                        tile.HasQuayWall = movedQuay;
                        tile.IsAbandoned = false;

                        _moveSourceTile.Zone = ZoneType.EmptyGrass;
                        _moveSourceTile.Level = 1;
                        _moveSourceTile.HasQuayWall = false;

                        RefreshTileVisual(_moveSourceTile);
                        RefreshTileVisual(tile);
                        PowerGridManager.Instance?.MarkDirty();
                        WaterSewageManager.Instance?.MarkDirty();
                        CitySimulationManager.Instance?.Notify($"Move It: Đã di dời [{movedZone}] sang ({tile.GridPos.x}, {tile.GridPos.y})! (-${moveFee:N0})");
                        _moveSourceTile = null;
                    }
                    finally
                    {
                        CityUndoManager.Instance?.EndBatch();
                    }
                    return;
                }
            }

            // District Painting Brush (District 1..3)
            if (!IsBulldozerMode && (targetZone == ZoneType.DistrictBrush1 || targetZone == ZoneType.DistrictBrush2 || targetZone == ZoneType.DistrictBrush3))
            {
                int did = targetZone == ZoneType.DistrictBrush1 ? 1 : (targetZone == ZoneType.DistrictBrush2 ? 2 : 3);
                tile.DistrictId = did;
                DistrictLabelManager.Instance?.MarkDirty();
                var sim = CitySimulationManager.Instance;
                string dName = sim != null ? sim.DistrictNames[did] : $"Quận {did}";
                int dTax = sim != null ? sim.DistrictTaxRate[did] : 9;
                sim?.Notify($"Đã gán ô ({tile.GridPos.x}, {tile.GridPos.y}) vào [{dName}] (Thuế: {dTax}%)!");
                return;
            }

            // Toggle Stop Sign at road intersection (TM:PE style)
            if (targetZone == ZoneType.StopSignToggle && !IsBulldozerMode)
            {
                if (!tile.IsRoad)
                {
                    CitySimulationManager.Instance?.Notify("Hãy click vào ô Đường/Ngã tư để gắn/gỡ Biển Báo Dừng!");
                    return;
                }
                tile.HasStopSign = !tile.HasStopSign;
                CitySimulationManager.Instance?.Notify(tile.HasStopSign
                    ? $"Đã gắn Biển Báo Dừng tại ({tile.GridPos.x}, {tile.GridPos.y})!"
                    : $"Đã gỡ Biển Báo Dừng tại ({tile.GridPos.x}, {tile.GridPos.y}).");
                return;
            }

            // Dedicated Instant Zone Erase tool (Xóa phân ô bị tô sai — miễn phí!)
            if (targetZone == ZoneType.ZoneClear && !IsBulldozerMode)
            {
                if (tile.LandUse == LandUseType.Unzoned && tile.Zone == ZoneType.EmptyGrass) return;
                if (tile.Owner == LandOwner.Citizen && tile.Zone != ZoneType.EmptyGrass)
                {
                    CompensationSystem.Instance?.OpenCompensationDialog(tile, ZoneType.EmptyGrass);
                    return;
                }
                tile.LandUse = LandUseType.Unzoned;
                RefreshTileVisual(tile);
                CitySimulationManager.Instance?.Notify("Đã xóa phân ô quy hoạch!");
                return;
            }

            // Player Land-Use Zoning Tool (paint ODT / SH / TMDV / KCN / CNN)
            if (IsZoningTool(targetZone) && !IsBulldozerMode)
            {
                if (tile.IsWaterRiver || tile.IsRoad) return;
                LandUseType newLU = ToolToLandUse(targetZone);
                if (tile.LandUse == newLU) return;
                if (tile.HasPowerLine && newLU != LandUseType.Unzoned)
                {
                    CitySimulationManager.Instance?.Notify("Không thể phân ô dưới cột điện 22 kV! Hãy tháo dây trước (Xe Ủi B) hoặc chọn ô khác.");
                    return;
                }

                // Shophouse (SH) requires frontage on a paved 2-lane road, 4-lane avenue, or roundabout!
                if (newLU == LandUseType.Shophouse && !HasNeighborPavedRoad(tile.GridPos.x, tile.GridPos.y))
                {
                    CitySimulationManager.Instance?.Notify("Đất Shophouse (SH) bắt buộc phải bám mặt tiền Đường 2 Làn hoặc Đại Lộ!");
                    return;
                }

                // If a citizen already built on this plot, changing land use triggers Compensation!
                if (tile.Owner == LandOwner.Citizen && tile.Zone != ZoneType.EmptyGrass && newLU != LandUseType.Unzoned)
                {
                    CompensationSystem.Instance?.OpenCompensationDialog(tile, ZoneType.EmptyGrass);
                    return;
                }

                int zCost = GetBuildCost(targetZone);
                // Changing an already-zoned plot to another purpose charges a conversion fee (+$60)
                if (tile.LandUse != LandUseType.Unzoned && newLU != LandUseType.Unzoned && tile.LandUse != newLU)
                    zCost += 60;

                if (zCost > 0 && !CitySimulationManager.Instance.TrySpendBudget(zCost)) return;

                tile.LandUse = newLU;
                if (newLU == LandUseType.Unzoned && tile.Owner != LandOwner.Citizen)
                    tile.Zone = ZoneType.EmptyGrass;
                else if (newLU != LandUseType.Unzoned)
                    tile.HasWildForest = false;

                RefreshTileVisual(tile);
                return;
            }

            // Toggle Traffic Light at road intersection (TM:PE style)
            if (targetZone == ZoneType.TrafficLightToggle && !IsBulldozerMode)
            {
                if (!tile.IsRoad)
                {
                    CitySimulationManager.Instance?.Notify("Hãy click vào ô Đường/Ngã tư để bật/tắt Đèn Giao Thông!");
                    return;
                }
                tile.HasTrafficLight = !tile.HasTrafficLight;
                CitySimulationManager.Instance?.Notify(tile.HasTrafficLight
                    ? $"Đã BẬT Đèn Giao Thông tại ({tile.GridPos.x}, {tile.GridPos.y})! (+1 Sức chứa thông xe)"
                    : $"Đã TẮT Đèn Giao Thông tại ({tile.GridPos.x}, {tile.GridPos.y}) — chuyển sang ưu tiên tự do.");
                return;
            }

            // Underground Water Pipe tool can be laid under almost anything except Mountains
            if (targetZone == ZoneType.WaterPipe && !IsBulldozerMode)
            {
                if (tile.HasWaterPipe) return;
                int pipeCost = GetBuildCost(ZoneType.WaterPipe);
                if (!CitySimulationManager.Instance.TrySpendBudget(pipeCost)) return;
                tile.HasWaterPipe = true;
                WaterSewageManager.Instance?.MarkDirty();
                if (tile.Zone != ZoneType.EmptyGrass)
                    CitySimulationManager.Instance?.Notify($"Đã nối Ống Nước Ngầm vào ({tile.GridPos.x}, {tile.GridPos.y})!");
                return;
            }

            // Agricultural Irrigation Canal / Ditch: connects River, Water Tower, Water Pump or Pipes into FarmPlots!
            if (targetZone == ZoneType.IrrigationCanal && !IsBulldozerMode)
            {
                if (tile.HasIrrigation) return;
                int canalCost = GetBuildCost(ZoneType.IrrigationCanal);
                if (!CitySimulationManager.Instance.TrySpendBudget(canalCost)) return;
                tile.HasIrrigation = true;
                if (tile.Zone == ZoneType.EmptyGrass && tile.HasWildForest)
                {
                    tile.HasWildForest = false;
                    RefreshTileVisual(tile);
                }
                WaterSewageManager.Instance?.MarkDirty();
                if (tile.Zone == ZoneType.FarmPlot)
                    CitySimulationManager.Instance?.Notify($"Đã nối Kênh Tưới dẫn nước vào Ruộng Lúa ({tile.GridPos.x}, {tile.GridPos.y})! (+85% tốc độ sinh trưởng)");
                return;
            }

            // Low-Voltage 220 V Feeder Line: connects Substation directly into Citizen Houses & ALL Buildings!
            if (targetZone == ZoneType.LowVoltageLine && !IsBulldozerMode)
            {
                if (tile.HasLVLine) return;
                if (tile.IsWaterRiver && !tile.IsRoad)
                {
                    CitySimulationManager.Instance?.Notify("Sông chưa có cầu! Hãy bắc cầu trước khi kéo dây 220V qua sông.");
                    return;
                }
                int lvCost = GetBuildCost(ZoneType.LowVoltageLine);
                if (!CitySimulationManager.Instance.TrySpendBudget(lvCost)) return;
                tile.HasLVLine = true;
                PowerGridManager.Instance?.MarkDirty();
                if (tile.Zone != ZoneType.EmptyGrass)
                    CitySimulationManager.Instance?.Notify($"Đã đấu nối dây hạ áp 220 V vào công trình ({tile.GridPos.x}, {tile.GridPos.y})!");
                return;
            }

            // Overhead 22 kV Power Line can cross roads/farms/grass, BUT requires a BRIDGE to cross a river!
            if (targetZone == ZoneType.PowerLine && !IsBulldozerMode)
            {
                if (tile.HasPowerLine) return;
                if (tile.IsWaterRiver && !tile.IsRoad)
                {
                    CitySimulationManager.Instance?.Notify("Sông chưa có cầu! Hãy vào tab Đường → bắc Cầu Vượt Sông trước khi kéo dây điện qua.");
                    return;
                }
                if (tile.Owner == LandOwner.Citizen || (tile.Zone != ZoneType.EmptyGrass && !tile.IsRoad))
                {
                    CitySimulationManager.Instance?.Notify("Không thể cắm cột điện 22 kV lên đất/ruộng của dân hoặc công trình! Hãy kéo dọc vỉa hè đường, cầu hoặc đất công trống (hoặc dùng [Dây 220V] để nối vào nhà).");
                    return;
                }
                if (tile.Zone == ZoneType.EmptyGrass && tile.LandUse != LandUseType.Unzoned)
                {
                    CitySimulationManager.Instance?.Notify("Ô này đã được quy hoạch cho dân! Hãy kéo cột điện 22 kV dọc vỉa hè đường hoặc đất công chưa phân ô.");
                    return;
                }
                int wireCost = GetBuildCost(ZoneType.PowerLine);
                if (!CitySimulationManager.Instance.TrySpendBudget(wireCost)) return;
                tile.HasPowerLine = true;
                tile.HasWildForest = false;
                RefreshTileVisual(tile);
                PowerGridManager.Instance?.MarkDirty();
                return;
            }

            // Bulldozing removes overhead power line cleanly first on roads/river/empty tiles
            if (IsBulldozerMode && tile.HasPowerLine && (tile.Zone == ZoneType.EmptyGrass || tile.IsRoad || tile.IsWaterRiver))
            {
                tile.HasPowerLine = false;
                RefreshTileVisual(tile);
                PowerGridManager.Instance?.MarkDirty();
                CitySimulationManager.Instance?.Notify("Đã tháo dỡ cột & đường dây trung thế 22 kV.");
                return;
            }

            // Blasting Rocky Outcrops with Bulldozer
            if (tile.Terrain == TerrainKind.RockOutcrop)
            {
                if (IsBulldozerMode)
                {
                    if (CitySimulationManager.Instance.TrySpendBudget(250))
                    {
                        tile.Terrain = TerrainKind.Hill;
                        RefreshTileVisual(tile);
                        CitySimulationManager.Instance.Notify("Đã nổ mìn phá ghềnh đá mở mặt bằng đồi! (-$250)");
                    }
                }
                else
                {
                    CitySimulationManager.Instance?.Notify("Ghềnh đá tự nhiên! Dùng Xe Ủi (góc phải dưới) để phá đá giải phóng mặt bằng ($250).");
                }
                return;
            }

            // Dedicated Bridge tool can ONLY be built over River tiles
            if (targetZone == ZoneType.Bridge && !tile.IsWaterRiver)
            {
                CitySimulationManager.Instance?.Notify("Cầu Vượt Sông chỉ đặt được trên ô Dòng Sông! Trên bờ hãy dùng Đường 2 Làn / Đại Lộ.");
                return;
            }

            // Terraforming & Quay Wall Tools
            if (!IsBulldozerMode && targetZone == ZoneType.TerraformRaise)
            {
                if (!CitySimulationManager.Instance.TrySpendBudget(GetBuildCost(ZoneType.TerraformRaise))) return;
                if (tile.Terrain == TerrainKind.River) { tile.Terrain = TerrainKind.SandBank; tile.ElevationY = 0f; }
                else if (tile.Terrain == TerrainKind.SandBank || tile.Terrain == TerrainKind.Plain || tile.Terrain == TerrainKind.FertileLoam) { tile.Terrain = TerrainKind.Hill; tile.ElevationY = 0.42f; }
                else if (tile.Terrain == TerrainKind.Hill) { tile.ElevationY = Mathf.Min(0.82f, tile.ElevationY + 0.2f); }
                ApplyTileBlockGeometry(tile);
                RefreshTileVisual(tile);
                WaterSewageManager.Instance?.MarkDirty();
                PowerGridManager.Instance?.MarkDirty();
                CitySimulationManager.Instance?.Notify("Đã đắp đất nâng cao độ địa hình! (-$80)");
                return;
            }
            if (!IsBulldozerMode && targetZone == ZoneType.TerraformLower)
            {
                if (tile.Zone != ZoneType.EmptyGrass)
                {
                    CitySimulationManager.Instance?.Notify("Hãy xóa công trình trước khi đào kênh/hạ đất!");
                    return;
                }
                if (!CitySimulationManager.Instance.TrySpendBudget(GetBuildCost(ZoneType.TerraformLower))) return;
                if (tile.Terrain == TerrainKind.Hill) { tile.Terrain = TerrainKind.Plain; tile.ElevationY = 0f; }
                else { tile.Terrain = TerrainKind.River; tile.ElevationY = -0.15f; tile.HasWildForest = false; }
                ApplyTileBlockGeometry(tile);
                RefreshTileVisual(tile);
                WaterSewageManager.Instance?.MarkDirty();
                CitySimulationManager.Instance?.Notify("Đã đào kênh / hạ thấp địa hình! (-$80)");
                return;
            }
            if (!IsBulldozerMode && targetZone == ZoneType.QuayWall)
            {
                if (tile.IsWaterRiver || tile.Terrain == TerrainKind.Mountain) return;
                if (tile.HasQuayWall) return;
                if (!CitySimulationManager.Instance.TrySpendBudget(GetBuildCost(ZoneType.QuayWall))) return;
                tile.HasQuayWall = true;
                RefreshTileVisual(tile);
                CitySimulationManager.Instance?.Notify("Đã xây Bờ Kè chắn lũ & tăng Giá trị đất! (-$90)");
                return;
            }

            // Dedicated River-only Hydro Dam
            if (!IsBulldozerMode && targetZone == ZoneType.HydroDam && !tile.IsWaterRiver)
            {
                CitySimulationManager.Instance?.Notify("Đập Thủy Điện chỉ đặt được trên ô Dòng Sông!");
                return;
            }

            // River allows 3D Bridges, Sea Tunnel, Ferry Pier, Submarine Dock, Floating Market, Hydro Dam, or Bulldozing!
            if (tile.IsWaterRiver)
            {
                if (targetZone == ZoneType.HydroDam)
                {
                    if (tile.Zone == ZoneType.HydroDam) return;
                    int dCost = GetBuildCost(ZoneType.HydroDam);
                    if (!CitySimulationManager.Instance.TrySpendBudget(dCost)) return;
                    ForceSetTile(tile.GridPos.x, tile.GridPos.y, ZoneType.HydroDam, LandOwner.PublicCity);
                    CitySimulationManager.Instance?.Notify("Đã xây Đập Thủy Điện (+48 MW / 22 kV)! Kéo Dây 22 kV tới Trạm Hạ Áp.");
                }
                else if (targetZone == ZoneType.SeaTunnel || targetZone == ZoneType.FerryPier || targetZone == ZoneType.SubmarineDock || targetZone == ZoneType.FloatingMarket)
                {
                    if (tile.Zone == targetZone) return;
                    int wCost = GetBuildCost(targetZone);
                    if (!CitySimulationManager.Instance.TrySpendBudget(wCost)) return;
                    ForceSetTile(tile.GridPos.x, tile.GridPos.y, targetZone, LandOwner.PublicCity);
                    CitySimulationManager.Instance?.Notify($"Đã xây [{targetZone}] trên sông/biển! (-${wCost:N0})");
                }
                else if (targetZone == ZoneType.Bridge || targetZone == ZoneType.SmallRoad || targetZone == ZoneType.AvenueRoad || targetZone == ZoneType.DirtRoad)
                {
                    if (tile.Zone == targetZone) return;
                    int bridgeFee = targetZone == ZoneType.Bridge ? 0 :
                                    targetZone == ZoneType.AvenueRoad ? 280 :
                                    targetZone == ZoneType.SmallRoad ? 180 : 120;
                    int totalBridgeCost = GetBuildCost(targetZone) + bridgeFee;
                    if (!CitySimulationManager.Instance.TrySpendBudget(totalBridgeCost)) return;
                    ForceSetTile(tile.GridPos.x, tile.GridPos.y, targetZone, LandOwner.PublicCity);
                    string bName = targetZone == ZoneType.DirtRoad ? "Cầu Gỗ Nông Thôn" :
                                   targetZone == ZoneType.AvenueRoad ? "Cầu Vòm 4 Làn" : "Cầu Thép Vượt Sông 2 Làn";
                    CitySimulationManager.Instance?.Notify($"Đã xây {bName}! (-${totalBridgeCost:N0}) — Xe cộ & Dây 22 kV có thể đi qua!");
                }
                else if (IsBulldozerMode && tile.IsRoad)
                {
                    ForceSetTile(tile.GridPos.x, tile.GridPos.y, ZoneType.EmptyGrass, LandOwner.PublicCity);
                }
                else
                {
                    CitySimulationManager.Instance?.Notify("Không thể xây trên nước! Hãy vào tab Đường → chọn Cầu Vượt Sông.");
                }
                return;
            }

            if (tile.HasPowerLine && !IsRoadZoneType(targetZone) && targetZone != ZoneType.PlantForest)
            {
                CitySimulationManager.Instance?.Notify("Ô này đã có cột & đường dây điện 22 kV! Hãy dùng Xe Ủi (B) tháo dây trước hoặc đặt công trình ở ô bên cạnh.");
                return;
            }

            if (tile.Zone == targetZone && targetZone != ZoneType.PlantForest) return;

            if (tile.Owner == LandOwner.Citizen && tile.Zone != ZoneType.EmptyGrass)
            {
                CompensationSystem.Instance?.OpenCompensationDialog(tile, targetZone);
                return;
            }

            ExecuteBuild(tile, targetZone, LandOwner.PublicCity);
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        public void ExecuteBuild(CityTile tile, ZoneType targetZone, LandOwner newOwner)
        {
            int cost = GetBuildCost(targetZone);
            if (cost > 0 && !CitySimulationManager.Instance.TrySpendBudget(cost)) return;

            ForceSetTile(tile.GridPos.x, tile.GridPos.y, targetZone, newOwner);
            if (targetZone == ZoneType.FarmPlot && tile.Terrain == TerrainKind.FertileLoam)
                CitySimulationManager.Instance?.Notify("Trồng trên Đất Phù Sa ven sông: Sản lượng & tốc độ chín x1.8!");
            else if (targetZone == ZoneType.WindTurbine && tile.Terrain == TerrainKind.Hill)
                CitySimulationManager.Instance?.Notify("Tua-bin trên Đồi Cao (+22 MW / 22 kV)! Kéo Dây 22 kV tới Trạm Hạ Áp để cấp điện 220 V.");
            else if (targetZone == ZoneType.WindTurbine)
                CitySimulationManager.Instance?.Notify("Tua-bin phát Trung thế 22 kV (+14 MW)! Cần kéo Dây 22 kV tới Trạm Hạ Áp.");
            else if (targetZone == ZoneType.Substation)
                CitySimulationManager.Instance?.Notify("Trạm Biến Áp 22/0.4 kV (18 MW): Cấp điện 220 V an toàn trong bán kính 4 ô!");
        }

        public void ForceSetTile(int x, int y, ZoneType zone, LandOwner owner)
        {
            var tile = _tiles[x, y];
            if (zone == ZoneType.PlantForest)
            {
                tile.Zone = ZoneType.EmptyGrass;
                tile.HasWildForest = true;
                tile.Owner = LandOwner.PublicCity;
                RefreshTileVisual(tile);
                return;
            }

            tile.HasWildForest = false;
            tile.Zone = zone;
            tile.Owner = owner;
            tile.Level = 1;
            tile.CropGrowth = 0f;
            tile.VisualCropStage = 1;
            tile.IsAbandoned = false;
            tile.NeglectTimer = 0f;
            if (zone == ZoneType.EmptyGrass)
            {
                tile.HasPowerLine = false;
                tile.HasLVLine = false;
            }

            RefreshTileVisual(tile);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = GetTile(x + d.x, y + d.y);
                if (n != null && n.IsRoad) RefreshTileVisual(n);
            }
            PowerGridManager.Instance?.MarkDirty();
            WaterSewageManager.Instance?.MarkDirty();
        }

        public void SetInfoOverlay(InfoOverlayKind kind)
        {
            if (ActiveOverlay == kind) return;
            ActiveOverlay = kind;
            PowerGridManager.Instance?.SetPowerOverlay(kind == InfoOverlayKind.Power);
            WaterSewageManager.Instance?.SetWaterOverlay(kind == InfoOverlayKind.Water);
            RefreshAllVisuals();
        }

        public void SetZoningOverlay(bool show)
        {
            if (show) SetInfoOverlay(InfoOverlayKind.Zoning);
            else if (ActiveOverlay == InfoOverlayKind.Zoning) SetInfoOverlay(InfoOverlayKind.None);
        }

        public void ToggleZoningOverlay() => SetZoningOverlay(ActiveOverlay != InfoOverlayKind.Zoning);

        public void ToggleTrafficHeatmap()
        {
            SetInfoOverlay(ActiveOverlay == InfoOverlayKind.Traffic ? InfoOverlayKind.None : InfoOverlayKind.Traffic);
        }

        public void RefreshAllVisuals()
        {
            foreach (var t in AllTiles()) RefreshTileVisual(t);
            SmoothTerrainMesh.Instance?.MarkDirty();
            PowerGridManager.Instance?.MarkDirty();
        }

        public void RefreshTileVisual(CityTile tile)
        {
            if (tile.BuildingVisual != null) Destroy(tile.BuildingVisual);

            // Apply geographic biome-tinted ground material or active Info Overlay!
            if (ActiveOverlay == InfoOverlayKind.Zoning && !tile.IsWaterRiver && tile.Terrain != TerrainKind.Mountain && tile.LandUse != LandUseType.Unzoned)
                tile.GroundRenderer.sharedMaterial = GetLandUseMaterial(tile.LandUse);
            else if (ActiveOverlay == InfoOverlayKind.LandValue && !tile.IsWaterRiver && tile.Terrain != TerrainKind.Mountain)
            {
                float lv01 = Mathf.Clamp01(tile.LandValue / 100f);
                Color c = Color.Lerp(new Color(0.55f, 0.30f, 0.25f), new Color(0.22f, 0.88f, 0.42f), lv01);
                string key = "LV_" + Mathf.RoundToInt(lv01 * 10f);
                tile.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial(key, c, 0.15f);
            }
            else if (ActiveOverlay == InfoOverlayKind.Pollution && !tile.Terrain.Equals(TerrainKind.Mountain))
            {
                float pol = Mathf.Clamp01((tile.GroundPollution + tile.NoisePollution + tile.WaterPollution * 100f) / 140f);
                Color c = pol > 0.55f ? new Color(0.58f, 0.18f, 0.62f)
                        : pol > 0.22f ? new Color(0.86f, 0.46f, 0.16f)
                        : new Color(0.28f, 0.46f, 0.30f);
                string key = "Pol_" + (pol > 0.55f ? "H" : pol > 0.22f ? "M" : "L");
                tile.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial(key, c, 0.15f);
            }
            else
                tile.GroundRenderer.sharedMaterial = GetTerrainMaterial(tile.Terrain, tile.Biome);

            Vector3 worldPos = new Vector3(tile.GridPos.x * TileSize, tile.ElevationY, tile.GridPos.y * TileSize);
            var cat = CityPrefabCatalog.Instance;

            // River: empty water OR 3D River Bridge (Wooden / 2-Lane Steel Arch / 4-Lane Grand Arch)!
            if (tile.IsWaterRiver)
            {
                if (tile.Zone != ZoneType.EmptyGrass && tile.IsRoad)
                {
                    bool ew = (GetTile(tile.GridPos.x - 1, tile.GridPos.y)?.IsRoad ?? false) ||
                              (GetTile(tile.GridPos.x + 1, tile.GridPos.y)?.IsRoad ?? false);
                    float bridgeYaw = ew ? 90f : 0f;

                    string resPath;
                    GameObject custom;
                    if (tile.Zone == ZoneType.SeaTunnel)
                    {
                        resPath = "Models/transit_sea_tunnel";
                        custom = cat?.SeaTunnel;
                    }
                    else if (tile.Zone == ZoneType.AvenueRoad)
                    {
                        resPath = "Models/ave_bridge";
                        custom = cat?.BridgeArch4Lane;
                    }
                    else if (tile.Zone == ZoneType.DirtRoad)
                    {
                        resPath = "Models/dirt_bridge";
                        custom = cat?.BridgeWooden;
                    }
                    else
                    {
                        resPath = "Models/road_bridge";
                        custom = cat?.BridgeSteel2Lane;
                    }

                    tile.BuildingVisual = CityAssetLoader.SpawnModel(custom, resPath,
                        transform, new Vector3(worldPos.x, 0f, worldPos.z), bridgeYaw);
                }
                else if (tile.Zone == ZoneType.FerryPier || tile.Zone == ZoneType.SubmarineDock)
                {
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.FerryPier, "Models/transit_ferry_pier",
                        transform, new Vector3(worldPos.x, 0f, worldPos.z), 0f);
                }
                else if (tile.Zone == ZoneType.FloatingMarket)
                {
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.FloatingMarket, "Models/lm_floating_market",
                        transform, new Vector3(worldPos.x, 0f, worldPos.z), 0f);
                }
                else if (tile.Zone == ZoneType.HydroDam)
                {
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.HydroDam, "Models/util_hydro_dam",
                        transform, new Vector3(worldPos.x, 0f, worldPos.z), 0f);
                }
                return;
            }

            // Natural Mountains: let the smooth sculpted 3D terrain mesh form the mountain, decorated with
            // cohesive SimpleNaturePack/SimplePoly organic boulders & pine groves (no blocky cliff slabs!)
            if (tile.Terrain == TerrainKind.Mountain)
            {
                if (tile.SplineRoadCount > 0)
                    return;

                bool HasRoadNear(int radius)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            var nb = GetTile(tile.GridPos.x + dx, tile.GridPos.y + dy);
                            if (nb != null && (nb.IsRoad || nb.SplineRoadCount > 0))
                                return true;
                        }
                    }
                    return false;
                }

                float h1 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 11);
                float h2 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 23);
                float h3 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 37);
                float h4 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 59);
                float h5 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 71);

                string[] mtnModels = { "Models/Terrain/Mountain_Peak_01", "Models/Terrain/Mountain_Peak_02", "Models/Terrain/Mountain_Peak_03", "Models/Terrain/Mountain_Peak_04" };
                string[] rockModels = { "Models/Terrain/Rock_Natural_01", "Models/Terrain/Rock_Natural_02", "Models/Terrain/Rock_Natural_03" };

                var group = new GameObject($"MountainGroup_{tile.GridPos.x}_{tile.GridPos.y}");
                group.transform.SetParent(transform, false);
                group.transform.position = worldPos;

                bool isAnchor = (Mathf.Abs(tile.GridPos.x) % 3 == 0 && Mathf.Abs(tile.GridPos.y) % 3 == 0);
                if (isAnchor && !HasRoadNear(2))
                {
                    float minFootY = worldPos.y;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            var nb = GetTile(tile.GridPos.x + dx, tile.GridPos.y + dy);
                            if (nb != null && !nb.IsWaterRiver && nb.ElevationY < minFootY)
                                minFootY = nb.ElevationY;
                        }
                    }
                    Vector3 spawnPos = new Vector3(worldPos.x, Mathf.Min(worldPos.y - 0.55f, minFootY - 0.15f), worldPos.z);
                    string mtnPath = mtnModels[Mathf.FloorToInt(h1 * mtnModels.Length) % mtnModels.Length];
                    var mtn = CityAssetLoader.SpawnModel(null, mtnPath, group.transform, spawnPos, h2 * 360f);
                    if (mtn != null)
                    {
                        float sXZ = Mathf.Lerp(0.42f, 0.64f, h3);
                        float sY = Mathf.Lerp(0.58f, 0.88f, h4);
                        mtn.transform.localScale = new Vector3(sXZ, sY, sXZ);
                    }
                }
                else
                {
                    if (h1 < 0.58f)
                    {
                        int treeCount = h2 > 0.45f ? 2 : 1;
                        for (int i = 0; i < treeCount; i++)
                        {
                            float tx = (i == 0 ? (h3 - 0.5f) : (h4 - 0.5f)) * 1.05f;
                            float tz = (i == 0 ? (h5 - 0.5f) : (h1 - 0.5f)) * 1.05f;
                            var tr = CityAssetLoader.SpawnModel(cat?.ForestTrees, "Models/nature_trees", group.transform, worldPos + new Vector3(tx, -0.10f, tz), (h2 + i * 0.37f) * 360f);
                            if (tr != null)
                            {
                                float ts = Mathf.Lerp(0.80f, 1.18f, i == 0 ? h4 : h5);
                                tr.transform.localScale = new Vector3(tr.transform.localScale.x * ts, tr.transform.localScale.y * ts * Mathf.Lerp(0.9f, 1.2f, h1), tr.transform.localScale.z * ts);
                            }
                        }
                    }
                    if (h3 > 0.55f)
                    {
                        string rockPath = rockModels[Mathf.FloorToInt(h4 * rockModels.Length) % rockModels.Length];
                        var rock = CityAssetLoader.SpawnModel(null, rockPath, group.transform, worldPos + new Vector3((h2 - 0.5f) * 0.6f, -0.18f, (h5 - 0.5f) * 0.6f), h4 * 360f);
                        if (rock != null)
                        {
                            float rs = Mathf.Lerp(0.45f, 0.75f, h2);
                            rock.transform.localScale = new Vector3(rs, rs * Mathf.Lerp(0.75f, 1.1f, h5), rs);
                        }
                    }
                }

                if (group.transform.childCount == 0)
                {
                    Destroy(group);
                    return;
                }
                tile.BuildingVisual = group;
                return;
            }

            // Green grassy hills (Đồi cỏ xanh): custom 3D Hill_Green_01..03 anchors, groves & Rock_Natural_01..03
            if (tile.Terrain == TerrainKind.Hill && tile.Zone == ZoneType.EmptyGrass && !tile.IsRoad && tile.SplineRoadCount == 0)
            {
                float h1 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 211);
                float h2 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 227);
                float h3 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 241);

                bool isAnchor = (Mathf.Abs(tile.GridPos.x) % 3 == 0 && Mathf.Abs(tile.GridPos.y) % 3 == 0);
                bool roadNear = false;
                if (isAnchor)
                {
                    for (int dy = -2; dy <= 2 && !roadNear; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            var nb = GetTile(tile.GridPos.x + dx, tile.GridPos.y + dy);
                            if (nb != null && (nb.IsRoad || nb.SplineRoadCount > 0)) { roadNear = true; break; }
                        }
                    }
                }

                if (isAnchor && !roadNear)
                {
                    float minFootY = worldPos.y;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            var nb = GetTile(tile.GridPos.x + dx, tile.GridPos.y + dy);
                            if (nb != null && !nb.IsWaterRiver && nb.ElevationY < minFootY)
                                minFootY = nb.ElevationY;
                        }
                    }
                    Vector3 spawnPos = new Vector3(worldPos.x, Mathf.Min(worldPos.y - 0.35f, minFootY - 0.12f), worldPos.z);
                    string[] hillModels = { "Models/Terrain/Hill_Green_01", "Models/Terrain/Hill_Green_02", "Models/Terrain/Hill_Green_03" };
                    string hillPath = hillModels[Mathf.FloorToInt(h1 * hillModels.Length) % hillModels.Length];
                    var hill = CityAssetLoader.SpawnModel(null, hillPath, transform, spawnPos, h2 * 360f);
                    if (hill != null)
                    {
                        float hs = Mathf.Lerp(0.38f, 0.54f, h3);
                        hill.transform.localScale = new Vector3(hs, hs * Mathf.Lerp(0.92f, 1.20f, h1), hs);
                    }
                    tile.BuildingVisual = hill;
                    return;
                }

                if (tile.HasWildForest || h1 < 0.42f)
                {
                    var grove = new GameObject($"HillGrove_{tile.GridPos.x}_{tile.GridPos.y}");
                    grove.transform.SetParent(transform, false);
                    grove.transform.position = worldPos;
                    int count = tile.HasWildForest ? 2 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        float ox = i == 0 ? (h2 - 0.5f) * 0.55f : (h3 - 0.5f) * 0.95f;
                        float oz = i == 0 ? (h3 - 0.5f) * 0.55f : (h1 - 0.5f) * 0.95f;
                        var tr = CityAssetLoader.SpawnModel(cat?.ForestTrees, "Models/nature_trees", grove.transform, worldPos + new Vector3(ox, -0.04f, oz), (h2 + i * 0.41f) * 360f);
                        if (tr != null)
                        {
                            float ts = Mathf.Lerp(0.85f, 1.28f, i == 0 ? h1 : h2);
                            tr.transform.localScale = new Vector3(ts, ts * Mathf.Lerp(0.92f, 1.25f, h3), ts);
                        }
                    }
                    tile.BuildingVisual = grove;
                    return;
                }
                if (h1 > 0.78f)
                {
                    string[] rockModels = { "Models/Terrain/Rock_Natural_01", "Models/Terrain/Rock_Natural_02", "Models/Terrain/Rock_Natural_03" };
                    string rockPath = rockModels[Mathf.FloorToInt(h2 * rockModels.Length) % rockModels.Length];
                    var rock = CityAssetLoader.SpawnModel(null, rockPath, transform, worldPos + new Vector3((h2 - 0.5f) * 0.4f, -0.10f, (h3 - 0.5f) * 0.4f), h2 * 360f);
                    if (rock != null)
                    {
                        float sc = Mathf.Lerp(0.32f, 0.52f, h3);
                        rock.transform.localScale = new Vector3(sc, sc * 0.85f, sc);
                    }
                    tile.BuildingVisual = rock;
                    return;
                }
                // Otherwise leave clean sunlit rolling grassy meadow!
                return;
            }
            if (tile.Terrain == TerrainKind.RockOutcrop)
            {
                if (tile.SplineRoadCount > 0)
                    return;

                float h1 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 101);
                float h2 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 131);
                float h3 = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 157);
                float yaw = h1 * 360f;
                Vector3 jitter = new Vector3((h2 - 0.5f) * 0.36f, -0.12f, (h3 - 0.5f) * 0.36f);
                float sc = Mathf.Lerp(0.42f, 0.68f, h2);

                string[] rockModels = { "Models/Terrain/Rock_Natural_01", "Models/Terrain/Rock_Natural_02", "Models/Terrain/Rock_Natural_03" };
                string rockPath = rockModels[Mathf.FloorToInt(h1 * rockModels.Length) % rockModels.Length];
                GameObject rObj = CityAssetLoader.SpawnModel(null, rockPath, transform, worldPos + jitter, yaw);
                if (rObj != null) rObj.transform.localScale = new Vector3(sc, sc * Mathf.Lerp(0.8f, 1.25f, h3), sc);
                tile.BuildingVisual = rObj;
                return;
            }

            if (tile.Zone == ZoneType.EmptyGrass && tile.HasWildForest)
            {
                float yaw = ((tile.GridPos.x * 37 + tile.GridPos.y * 17) % 360);
                tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.ForestTrees, "Models/nature_trees", transform, worldPos, yaw);
                return;
            }

            if (tile.Zone != ZoneType.EmptyGrass && tile.IsRoad)
            {
                if (tile.Zone == ZoneType.DirtRoad)
                {
                    tile.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("DirtRoadBrown", new Color(0.44f, 0.30f, 0.17f), 0.08f);
                    return;
                }
                Vector3 roadPos = ShowTrafficHeatmap ? worldPos + Vector3.down * 0.06f : worldPos;
                SpawnAutoTiledRoad(tile, roadPos, cat);
                if (tile.Zone == ZoneType.OneWayRoad && !ShowTrafficHeatmap)
                    tile.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("OneWayTint", new Color(0.18f, 0.34f, 0.56f), 0.18f);
                return;
            }

            switch (tile.Zone)
            {
                case ZoneType.FarmPlot:
                    GameObject cropCustom = tile.VisualCropStage == 1 ? cat?.CropStage1Sprout :
                                            tile.VisualCropStage == 2 ? cat?.CropStage2Growing : cat?.CropStage3Ripe;
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cropCustom, $"Models/crop_stage{tile.VisualCropStage}", transform, worldPos);
                    break;

                case ZoneType.Residential:
                {
                    float hv = Hash01(tile.GridPos.x, tile.GridPos.y, _mapSeed + 404);
                    GameObject resCustom = null;
                    string resPath;
                    if (tile.Level == 1)
                    {
                        string[] v1 = { "Models/res_lv1_cottage", "Models/res_lv1_b", "Models/res_lv1_c", "Models/res_lv1_d" };
                        int idx = Mathf.FloorToInt(hv * v1.Length) % v1.Length;
                        resPath = v1[idx];
                        if (idx == 0) resCustom = cat?.HouseLv1Cottage;
                    }
                    else if (tile.Level == 2)
                    {
                        // Shophouse zone favors the Vietnamese Shophouse variant!
                        if (tile.LandUse == LandUseType.Shophouse)
                            resPath = "Models/res_lv2_c";
                        else
                        {
                            string[] v2 = { "Models/res_lv2_apartment", "Models/res_lv2_b", "Models/res_lv2_c", "Models/res_lv2_d" };
                            int idx = Mathf.FloorToInt(hv * v2.Length) % v2.Length;
                            resPath = v2[idx];
                            if (idx == 0) resCustom = cat?.HouseLv2Apartment;
                        }
                    }
                    else
                    {
                        string[] v3 = { "Models/res_lv3_skyscraper", "Models/res_lv3_b", "Models/res_lv3_c", "Models/res_lv3_d" };
                        int idx = Mathf.FloorToInt(hv * v3.Length) % v3.Length;
                        resPath = v3[idx];
                        if (idx == 0) resCustom = cat?.HouseLv3Skyscraper;
                    }
                    float yaw = ((tile.GridPos.x * 7 + tile.GridPos.y * 13) % 4) * 90f;
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(resCustom, resPath, transform, worldPos, yaw);
                    if (tile.BuildingVisual != null && tile.Level >= 4)
                        tile.BuildingVisual.transform.localScale = new Vector3(1.04f, tile.Level == 4 ? 1.28f : 1.56f, 1.04f);
                    break;
                }

                case ZoneType.AgriMarket:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.AgriMarket, "Models/agri_market", transform, worldPos, 180f);
                    break;

                case ZoneType.AgriSilo:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.AgriSilo, "Models/agri_silo", transform, worldPos);
                    break;

                case ZoneType.FoodFactory:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.FoodFactory, "Models/agri_food_factory", transform, worldPos);
                    break;

                case ZoneType.CargoTerminal:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.CargoTerminal, "Models/agri_cargo_terminal", transform, worldPos);
                    break;

                case ZoneType.WindTurbine:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.WindTurbine, "Models/util_wind", transform, worldPos, 45f);
                    break;

                case ZoneType.Substation:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Substation, "Models/util_substation", transform, worldPos, 0f);
                    break;

                case ZoneType.WaterTower:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.WaterTower, "Models/util_water", transform, worldPos);
                    break;

                case ZoneType.WaterPump:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.WaterPump, "Models/util_water_pump", transform, worldPos);
                    break;

                case ZoneType.SewageOutlet:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.SewageOutlet, "Models/util_sewage_outlet", transform, worldPos);
                    break;

                case ZoneType.WaterTreatment:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.WaterTreatment, "Models/util_water_treatment", transform, worldPos);
                    break;

                case ZoneType.Landfill:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Landfill, "Models/util_landfill", transform, worldPos);
                    break;

                case ZoneType.CompostPlant:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.CompostPlant, "Models/util_compost_plant", transform, worldPos);
                    break;

                case ZoneType.FireStation:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.FireStation, "Models/svc_fire_station", transform, worldPos);
                    break;

                case ZoneType.Clinic:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Clinic, "Models/svc_clinic", transform, worldPos);
                    break;

                case ZoneType.PoliceStation:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.PoliceStation, "Models/svc_police", transform, worldPos);
                    break;

                case ZoneType.Cemetery:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Cemetery, "Models/svc_cemetery", transform, worldPos);
                    break;

                case ZoneType.AgriUniversity:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.AgriUniversity, "Models/svc_university", transform, worldPos);
                    break;

                case ZoneType.BusDepot:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.BusDepot, "Models/road_bus_depot", transform, worldPos);
                    break;

                case ZoneType.Airport:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Airport, "Models/transit_airport", transform, worldPos);
                    break;

                case ZoneType.TrainStation:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.TrainStation, "Models/transit_train_station", transform, worldPos);
                    break;

                case ZoneType.RailTrack:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.RailTrack, "Models/transit_rail_track", transform, worldPos);
                    break;

                case ZoneType.MetroStation:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.MetroStation, "Models/transit_metro_station", transform, worldPos);
                    break;

                case ZoneType.Park:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.CityPark, "Models/city_park", transform, worldPos);
                    break;

                case ZoneType.MayorStatue:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.MayorStatue, "Models/lm_mayor_statue", transform, worldPos);
                    break;

                case ZoneType.ClockTower:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.ClockTower, "Models/lm_clock_tower", transform, worldPos);
                    break;

                case ZoneType.Pagoda:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Pagoda, "Models/lm_pagoda", transform, worldPos);
                    break;

                case ZoneType.OfficeBuilding:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.OfficeTower, "Models/office_tower", transform, worldPos);
                    break;

                case ZoneType.TollBooth:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.TollBooth, "Models/road_toll_booth", transform, worldPos);
                    break;

                case ZoneType.NuclearPlant:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.NuclearPlant, "Models/util_nuclear_plant", transform, worldPos);
                    break;

                case ZoneType.ElementarySchool:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.ElementarySchool, "Models/svc_elementary", transform, worldPos);
                    break;

                case ZoneType.HighSchool:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.HighSchool, "Models/svc_highschool", transform, worldPos);
                    break;

                case ZoneType.Hospital:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Hospital, "Models/svc_hospital", transform, worldPos);
                    break;

                case ZoneType.Crematorium:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Crematorium, "Models/svc_crematorium", transform, worldPos);
                    break;

                case ZoneType.TouristHotel:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.TouristHotel, "Models/tourism_hotel", transform, worldPos);
                    break;

                case ZoneType.BusStop:
                    tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.BusStop, "Models/transit_bus_stop", transform, worldPos);
                    break;
            }

            if (tile.HasQuayWall && !tile.IsWaterRiver && tile.Terrain != TerrainKind.Mountain)
            {
                var quay = CityAssetLoader.SpawnModel(cat?.QuayWall, "Models/terrain_quay", transform, worldPos);
                if (quay != null)
                {
                    if (tile.BuildingVisual != null) quay.transform.SetParent(tile.BuildingVisual.transform, true);
                    else tile.BuildingVisual = quay;
                }
            }

            if (tile.IsAbandoned)
                TintAbandonedVisual(tile);
        }

        public void ApplyTileBlockGeometry(CityTile tile)
        {
            if (tile == null) return;
            float blockHeight = tile.Terrain == TerrainKind.River ? 0.22f : (0.45f + tile.ElevationY);
            float centerY = tile.Terrain == TerrainKind.River ? -0.26f : (tile.ElevationY - blockHeight * 0.5f);
            tile.transform.position = new Vector3(tile.GridPos.x * TileSize, centerY, tile.GridPos.y * TileSize);
            tile.transform.localScale = new Vector3(TileSize, blockHeight, TileSize);
            SmoothTerrainMesh.Instance?.MarkDirty();
        }

        private void TintAbandonedVisual(CityTile tile)
        {
            if (tile == null || tile.BuildingVisual == null) return;
            Material dark = CityAssetLoader.GetPaletteMaterial("RockDark", new Color(0.24f, 0.26f, 0.28f), 0.08f);
            foreach (var r in tile.BuildingVisual.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial = dark;
        }

        public bool HasNeighborRoadPublic(int x, int y) => HasNeighborRoad(x, y);

        private BiomeKind SampleBiomeAt(int x, int y)
        {
            float ox = (_mapSeed % 97) * 0.53f;
            float oy = ((_mapSeed / 13) % 89) * 0.47f;
            float n = Mathf.PerlinNoise(x * 0.11f + ox, y * 0.11f + oy);
            if (n < 0.48f) return PrimaryBiome;
            if (n < 0.82f) return SecondaryBiome;
            return (BiomeKind)((_mapSeed / 31 + 2) % 6);
        }

        private Material GetTerrainMaterial(TerrainKind tk, BiomeKind bk = BiomeKind.TemperateValley)
        {
            if (tk == TerrainKind.River)
                return bk == BiomeKind.TropicalDelta
                    ? CityAssetLoader.GetPaletteMaterial("RiverTrop", new Color(0.14f, 0.58f, 0.72f), 0.80f, 0.15f)
                    : CityAssetLoader.GetPaletteMaterial("SkylinesRiver", new Color(0.18f, 0.45f, 0.62f), 0.78f, 0.15f);
            if (tk == TerrainKind.SandBank)
                return bk == BiomeKind.DryCanyon
                    ? CityAssetLoader.GetPaletteMaterial("SandCanyon", new Color(0.76f, 0.58f, 0.36f), 0.08f)
                    : CityAssetLoader.GetPaletteMaterial("TerrainSand", new Color(0.68f, 0.60f, 0.40f), 0.08f);
            if (tk == TerrainKind.Mountain)
            {
                switch (bk)
                {
                    case BiomeKind.DryCanyon:    return CityAssetLoader.GetPaletteMaterial("MtnGroundCanyon", new Color(0.56f, 0.39f, 0.27f), 0.08f);
                    case BiomeKind.AutumnForest: return CityAssetLoader.GetPaletteMaterial("MtnGroundAutumn", new Color(0.42f, 0.44f, 0.22f), 0.08f);
                    default:                     return CityAssetLoader.GetPaletteMaterial("MtnGroundAlpine", new Color(0.30f, 0.44f, 0.23f), 0.08f);
                }
            }
            if (tk == TerrainKind.RockOutcrop)
                return bk == BiomeKind.DryCanyon
                    ? CityAssetLoader.GetPaletteMaterial("RockCanyon", new Color(0.56f, 0.36f, 0.26f), 0.10f)
                    : CityAssetLoader.GetPaletteMaterial("TerrainRockGrass", new Color(0.26f, 0.40f, 0.20f), 0.08f);

            if (tk == TerrainKind.FertileLoam)
                return bk == BiomeKind.TropicalDelta
                    ? CityAssetLoader.GetPaletteMaterial("FertileTrop", new Color(0.24f, 0.48f, 0.16f), 0.08f)
                    : CityAssetLoader.GetPaletteMaterial("TerrainFertile", new Color(0.36f, 0.42f, 0.14f), 0.08f);

            if (tk == TerrainKind.Hill)
            {
                switch (bk)
                {
                    case BiomeKind.DryCanyon:       return CityAssetLoader.GetPaletteMaterial("HillCanyon", new Color(0.64f, 0.48f, 0.24f), 0.06f);
                    case BiomeKind.AutumnForest:    return CityAssetLoader.GetPaletteMaterial("HillAutumn", new Color(0.48f, 0.38f, 0.16f), 0.06f);
                    case BiomeKind.AlpineHighlands: return CityAssetLoader.GetPaletteMaterial("HillAlpine", new Color(0.26f, 0.36f, 0.24f), 0.06f);
                    case BiomeKind.TropicalDelta:   return CityAssetLoader.GetPaletteMaterial("HillTrop",   new Color(0.20f, 0.48f, 0.20f), 0.06f);
                    default:                        return CityAssetLoader.GetPaletteMaterial("TerrainHill", new Color(0.24f, 0.38f, 0.18f), 0.06f);
                }
            }

            // Plain ground color per Biome
            switch (bk)
            {
                case BiomeKind.TropicalDelta:   return CityAssetLoader.GetPaletteMaterial("PlainTrop",   new Color(0.26f, 0.54f, 0.22f), 0.05f);
                case BiomeKind.AlpineHighlands: return CityAssetLoader.GetPaletteMaterial("PlainAlpine", new Color(0.30f, 0.40f, 0.26f), 0.05f);
                case BiomeKind.DryCanyon:       return CityAssetLoader.GetPaletteMaterial("PlainCanyon", new Color(0.66f, 0.56f, 0.30f), 0.05f);
                case BiomeKind.AutumnForest:    return CityAssetLoader.GetPaletteMaterial("PlainAutumn", new Color(0.48f, 0.42f, 0.18f), 0.05f);
                default:                        return CityAssetLoader.GetPaletteMaterial("SkylinesOliveGrass", new Color(0.28f, 0.36f, 0.16f), 0.05f);
            }
        }

        private void SpawnAutoTiledRoad(CityTile tile, Vector3 pos, CityPrefabCatalog cat)
        {
            if (tile.Zone == ZoneType.Roundabout)
            {
                tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Roundabout, "Models/road_roundabout", transform, pos, 0f);
                return;
            }
            if (tile.Zone == ZoneType.Overpass)
            {
                tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Overpass, "Models/transit_overpass", transform, pos, 0f);
                return;
            }
            if (tile.Zone == ZoneType.Underpass)
            {
                tile.BuildingVisual = CityAssetLoader.SpawnModel(cat?.Underpass, "Models/transit_underpass", transform, pos, 0f);
                return;
            }

            int x = tile.GridPos.x, y = tile.GridPos.y;
            bool n = GetTile(x, y + 1)?.IsRoad ?? false;
            bool s = GetTile(x, y - 1)?.IsRoad ?? false;
            bool e = GetTile(x + 1, y)?.IsRoad ?? false;
            bool w = GetTile(x - 1, y)?.IsRoad ?? false;

            bool ave = tile.Zone == ZoneType.AvenueRoad || tile.Zone == ZoneType.HighwayRoad;
            string prefix = ave ? "Models/ave_" : "Models/road_";
            int count = (n ? 1 : 0) + (e ? 1 : 0) + (s ? 1 : 0) + (w ? 1 : 0);
            string piece = "straight";
            float yaw = 0f;
            GameObject custom = null;

            if (count == 4) { piece = "cross"; custom = ave ? cat?.AvenueCross : cat?.RoadCross; }
            else if (count == 3)
            {
                piece = "tjunc"; custom = ave ? cat?.AvenueTJunction : cat?.RoadTJunction;
                if (!e) yaw = 0f; else if (!s) yaw = 90f; else if (!w) yaw = 180f; else yaw = 270f;
            }
            else if (count == 2)
            {
                if (n && s) { piece = "straight"; yaw = 0f; custom = ave ? cat?.AvenueStraight : cat?.RoadStraight; }
                else if (e && w) { piece = "straight"; yaw = 90f; custom = ave ? cat?.AvenueStraight : cat?.RoadStraight; }
                else
                {
                    piece = "corner"; custom = ave ? cat?.AvenueCorner : cat?.RoadCorner;
                    if (n && w) yaw = 0f; else if (n && e) yaw = 90f; else if (e && s) yaw = 180f; else yaw = 270f;
                }
            }
            else if (count == 1)
            {
                piece = "end"; custom = ave ? cat?.AvenueEnd : cat?.RoadEnd;
                if (n) yaw = 0f; else if (e) yaw = 90f; else if (s) yaw = 180f; else yaw = 270f;
            }
            else { piece = "straight"; custom = ave ? cat?.AvenueStraight : cat?.RoadStraight; }

            tile.BuildingVisual = CityAssetLoader.SpawnModel(custom, prefix + piece, transform, pos, yaw);
        }

        private static int GetCropStage(float g) => g < 0.34f ? 1 : (g < 0.74f ? 2 : 3);

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= (h >> 16);
                return (h & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }
        }

        private bool HasNeighborRoad(int x, int y)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs) { var n = GetTile(x + d.x, y + d.y); if (n != null && n.IsRoad) return true; }
            return false;
        }

        private bool HasNeighborPavedRoad(int x, int y)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = GetTile(x + d.x, y + d.y);
                if (n != null && (n.Zone == ZoneType.SmallRoad || n.Zone == ZoneType.AvenueRoad || n.Zone == ZoneType.Roundabout || n.Zone == ZoneType.OneWayRoad || n.SplineRoadCount > 0))
                    return true;
            }
            return false;
        }

        private static bool IsRoadZoneType(ZoneType z)
        {
            return z == ZoneType.DirtRoad || z == ZoneType.SmallRoad || z == ZoneType.AvenueRoad ||
                   z == ZoneType.HighwayRoad || z == ZoneType.OneWayRoad || z == ZoneType.Roundabout ||
                   z == ZoneType.Bridge || z == ZoneType.Overpass || z == ZoneType.Underpass ||
                   z == ZoneType.SeaTunnel || z == ZoneType.TollBooth || z == ZoneType.RailTrack;
        }

        public static bool IsZoningTool(ZoneType z)
        {
            return z == ZoneType.ZoneODT || z == ZoneType.ZoneODTHigh || z == ZoneType.ZoneSH || z == ZoneType.ZoneTMDV ||
                   z == ZoneType.ZoneOffice || z == ZoneType.ZoneKCN || z == ZoneType.ZoneCNN || z == ZoneType.ZoneClear;
        }

        public static LandUseType ToolToLandUse(ZoneType z)
        {
            switch (z)
            {
                case ZoneType.ZoneODT:     return LandUseType.Residential;
                case ZoneType.ZoneODTHigh: return LandUseType.ResidentialHigh;
                case ZoneType.ZoneSH:      return LandUseType.Shophouse;
                case ZoneType.ZoneTMDV:    return LandUseType.Commercial;
                case ZoneType.ZoneOffice:  return LandUseType.Office;
                case ZoneType.ZoneKCN:     return LandUseType.Industrial;
                case ZoneType.ZoneCNN:     return LandUseType.Agricultural;
                default:                   return LandUseType.Unzoned;
            }
        }

        private Material GetLandUseMaterial(LandUseType lu)
        {
            switch (lu)
            {
                case LandUseType.Residential:     return CityAssetLoader.GetPaletteMaterial("LU_ODT",     new Color(0.92f, 0.48f, 0.56f), 0.15f); // Hồng nhạt (ODT thấp)
                case LandUseType.ResidentialHigh: return CityAssetLoader.GetPaletteMaterial("LU_ODTHigh", new Color(0.85f, 0.22f, 0.35f), 0.15f); // Đỏ hồng đậm (ODT cao)
                case LandUseType.Shophouse:       return CityAssetLoader.GetPaletteMaterial("LU_SH",      new Color(0.96f, 0.62f, 0.24f), 0.15f); // Cam (SH)
                case LandUseType.Commercial:      return CityAssetLoader.GetPaletteMaterial("LU_TMDV",    new Color(0.24f, 0.58f, 0.94f), 0.15f); // Xanh dương (TMDV)
                case LandUseType.Office:          return CityAssetLoader.GetPaletteMaterial("LU_Office",  new Color(0.13f, 0.72f, 0.81f), 0.15f); // Xanh lơ (Văn phòng)
                case LandUseType.Industrial:      return CityAssetLoader.GetPaletteMaterial("LU_KCN",     new Color(0.62f, 0.36f, 0.86f), 0.15f); // Tím (KCN)
                case LandUseType.Agricultural:    return CityAssetLoader.GetPaletteMaterial("LU_CNN",     new Color(0.90f, 0.78f, 0.22f), 0.15f); // Vàng (CNN)
                default:                          return GetTerrainMaterial(TerrainKind.Plain);
            }
        }

        /// <summary>
        /// Citizens & businesses automatically build matching structures on player-designated land!
        /// </summary>
        private void StepCitizenAutoDevelopment()
        {
            List<CityTile> candidates = new List<CityTile>();
            foreach (var t in AllTiles())
            {
                if (t.Zone != ZoneType.EmptyGrass || t.LandUse == LandUseType.Unzoned || t.IsWaterRiver || t.Terrain == TerrainKind.Mountain || t.HasPowerLine)
                    continue;
                if (!HasNeighborRoad(t.GridPos.x, t.GridPos.y))
                    continue;
                if (t.LandUse == LandUseType.Shophouse && !HasNeighborPavedRoad(t.GridPos.x, t.GridPos.y))
                    continue;
                candidates.Add(t);
            }
            if (candidates.Count == 0) return;

            var pick = candidates[Random.Range(0, candidates.Count)];
            ZoneType built = ZoneType.EmptyGrass;
            int lv = 1;
            string label = "";

            switch (pick.LandUse)
            {
                case LandUseType.Residential:
                    built = ZoneType.Residential;
                    label = "Nhà ở thấp tầng (ODT)";
                    break;
                case LandUseType.ResidentialHigh:
                    built = ZoneType.Residential;
                    lv = 2;
                    label = "Chung cư cao tầng (ODT+)";
                    break;
                case LandUseType.Shophouse:
                    built = ZoneType.Residential;
                    lv = 2; // Shophouse spawns as taller 2-story mixed-use building!
                    label = "Shophouse (SH)";
                    break;
                case LandUseType.Commercial:
                    built = ZoneType.AgriMarket;
                    label = "Chợ / TMDV";
                    break;
                case LandUseType.Office:
                    built = ZoneType.OfficeBuilding;
                    label = "Văn phòng (VP)";
                    break;
                case LandUseType.Industrial:
                    built = Random.value < 0.45f ? ZoneType.AgriSilo : ZoneType.FoodFactory;
                    label = built == ZoneType.AgriSilo ? "Kho Silo (KCN)" : "Nhà máy (KCN)";
                    break;
                case LandUseType.Agricultural:
                    built = ZoneType.FarmPlot;
                    label = "Ruộng lúa (CNN)";
                    break;
            }

            if (built == ZoneType.EmptyGrass) return;

            pick.HasWildForest = false;
            pick.Zone = built;
            pick.Owner = LandOwner.Citizen; // Owned by citizens! Redeveloping later triggers Đền Bù!
            pick.Level = lv;
            pick.CropGrowth = 0f;
            pick.VisualCropStage = 1;
            RefreshTileVisual(pick);
            PowerGridManager.Instance?.MarkDirty();
            WaterSewageManager.Instance?.MarkDirty();
            CitySimulationManager.Instance?.Notify($"Người dân vừa tự xây [{label}] tại ({pick.GridPos.x}, {pick.GridPos.y})!");
        }

        private bool HasNearbyZone(int x, int y, ZoneType zone, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    var n = GetTile(x + dx, y + dy);
                    if (n != null && n.Zone == zone) return true;
                }
            return false;
        }
    }
}
