using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Power
{
    public enum PowerStatus
    {
        None,           // Non-consumer tile (grass, forest, road)
        Unpowered,      // Consumer with no powered Substation within 220V radius (0V)
        Brownout,       // Voltage Drop / Overload (160V..197V)
        Powered         // Stable 220V (198V..220V)
    }

    /// <summary>
    /// Realistic 22 kV -> 0.4 kV (220 V) Electrical Distribution Grid:
    /// 1. Wind Turbine (Nguồn phát Trung thế 22 kV): 14 MW plain / 22 MW hill.
    /// 2. Overhead Power Lines (Đường dây 3 pha 22 kV): Sagging catenary cables connecting turbines -> substations.
    ///    Each hop incurs line voltage drop (ΔU = I * R * L ≈ 2.2% per span).
    /// 3. Step-Down Substation (Trạm Biến Áp Hạ Áp 22/0.4 kV): Rated 18 MW, serves consumers in radius 4 at 220V.
    ///    Overloading a substation (>18 MW) causes transformer voltage sag & warning!
    /// </summary>
    public class PowerGridManager : MonoBehaviour
    {
        public static PowerGridManager Instance { get; private set; }

        public const int SubstationRadius = 4;
        public const int SubstationRatedMW = 28;
        public const int MaxMVSpan = 3; // 1 cây cột 22 kV nối tối đa trong vùng 7x7 (cách 3 ô)
        public const int MaxLVPoleSpan = 4; // 1 cột điện 220V nối trục sang cột kế tiếp tối đa 4 ô
        public const int LVPoleHouseRadius = 3; // 1 cột điện 220V tỏa dây cấp cho các hộ trong bán kính 3 ô (7x7)
        public const int MaxLVHops = 14;
        public const float DropPerSpan = 0.022f; // 2.2% voltage drop per 22 kV pylon span

        // Exact unified engineering coordinates matching gen_power_models.py!
        private const float CrossArmY = 1.72f;
        private const float WireAnchorY = 1.96f;
        private const float PhaseOffset = 0.44f;

        public bool ShowPowerOverlay { get; private set; }
        public int EnergizedTurbines { get; private set; }
        public int TotalSubstations { get; private set; }
        public int EnergizedSubstations { get; private set; }
        public int OverloadedSubstations { get; private set; }
        public int PoweredConsumers { get; private set; }
        public int BrownoutConsumers { get; private set; }
        public int TotalConsumers { get; private set; }
        public float MinSubstationVoltage { get; private set; } = 220f;
        public int MaxLineHops { get; private set; }
        public int TotalPowerLineTiles { get; private set; }

        private GameObject _pylonRoot;
        private GameObject _wireRoot;
        private GameObject _badgeRoot;
        private Material _wireLiveMat;
        private Material _wireDeadMat;
        private Material _wireNormalMat;
        private Material _wireLVNormalMat;
        private Material _wireLVStableMat;
        private Material _wireLVBrownoutMat;
        private bool _isDirty = true;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitMaterials();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (_wireNormalMat == null) InitMaterials();
            _isDirty = true;
        }

        private void InitMaterials()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            _wireNormalMat     = new Material(unlit) { color = new Color(0.16f, 0.19f, 0.24f) };
            _wireLiveMat       = new Material(unlit) { color = new Color(0.25f, 0.92f, 1.00f) };
            _wireDeadMat       = new Material(unlit) { color = new Color(0.95f, 0.25f, 0.22f) };
            _wireLVNormalMat   = new Material(unlit) { color = new Color(0.28f, 0.24f, 0.18f) };
            _wireLVStableMat   = new Material(unlit) { color = new Color(1.00f, 0.84f, 0.22f) };
            _wireLVBrownoutMat = new Material(unlit) { color = new Color(0.98f, 0.48f, 0.12f) };
        }

        public void MarkDirty() => _isDirty = true;

        public void SetPowerOverlay(bool show)
        {
            if (ShowPowerOverlay == show) return;
            ShowPowerOverlay = show;
            _isDirty = true;
            if (CityGridManager.Instance != null)
                CityGridManager.Instance.RefreshAllVisuals();
            AgriSkyline3D.Map.SmoothTerrainMesh.Instance?.MarkDirty();
        }

        public void TogglePowerOverlay() => SetPowerOverlay(!ShowPowerOverlay);

        private void LateUpdate()
        {
            if (!_isDirty || CityGridManager.Instance == null) return;
            _isDirty = false;
            RecalculateAndRebuildVisuals();
        }

        private bool HasLocalCoolingWater(CityGridManager grid, CityTile plant)
        {
            if (plant.HasCleanWater) return true;
            for (int dx = -4; dx <= 4; dx++)
            {
                for (int dy = -4; dy <= 4; dy++)
                {
                    if (dx * dx + dy * dy > 16) continue;
                    var n = grid.GetTile(plant.GridPos.x + dx, plant.GridPos.y + dy);
                    if (n != null && (n.Zone == ZoneType.WaterTower || n.Zone == ZoneType.WaterPump))
                        return true;
                }
            }
            return false;
        }

        public bool IsMVNode(CityTile t)
        {
            return t != null && (t.HasPowerLine || t.Zone == ZoneType.WindTurbine || t.Zone == ZoneType.HydroDam || t.Zone == ZoneType.NuclearPlant || t.Zone == ZoneType.Substation);
        }

        public bool IsLVNode(CityTile t)
        {
            return t != null && (t.HasLVLine || t.Zone == ZoneType.Substation || IsConsumer(t));
        }

        public bool IsConsumer(CityTile t)
        {
            return t != null && (t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket ||
                                 t.Zone == ZoneType.OfficeBuilding ||
                                 t.Zone == ZoneType.WaterTower || t.Zone == ZoneType.FarmPlot ||
                                 t.Zone == ZoneType.AgriSilo ||
                                 t.Zone == ZoneType.FoodFactory || t.Zone == ZoneType.CargoTerminal ||
                                 t.Zone == ZoneType.WaterPump || t.Zone == ZoneType.WaterTreatment ||
                                 t.Zone == ZoneType.CompostPlant || t.Zone == ZoneType.FireStation ||
                                 t.Zone == ZoneType.Clinic || t.Zone == ZoneType.Hospital ||
                                 t.Zone == ZoneType.PoliceStation || t.Zone == ZoneType.Cemetery ||
                                 t.Zone == ZoneType.Crematorium ||
                                 t.Zone == ZoneType.ElementarySchool || t.Zone == ZoneType.HighSchool ||
                                 t.Zone == ZoneType.AgriUniversity || t.Zone == ZoneType.TouristHotel ||
                                 t.Zone == ZoneType.BusDepot || t.Zone == ZoneType.TrainStation ||
                                 t.Zone == ZoneType.MetroStation || t.Zone == ZoneType.Airport ||
                                 t.Zone == ZoneType.FerryPier || t.Zone == ZoneType.SubmarineDock ||
                                 t.Zone == ZoneType.ClockTower || t.Zone == ZoneType.Pagoda);
        }

        public int GetConsumerDemandMW(CityTile t)
        {
            switch (t.Zone)
            {
                case ZoneType.Residential:      return t.Level * 2;
                case ZoneType.AgriMarket:       return 3;
                case ZoneType.OfficeBuilding:   return 3;
                case ZoneType.AgriSilo:         return 1;
                case ZoneType.FoodFactory:      return 4;
                case ZoneType.CargoTerminal:    return 3;
                case ZoneType.WaterTower:       return 2;
                case ZoneType.WaterPump:        return 3;
                case ZoneType.WaterTreatment:   return 4;
                case ZoneType.CompostPlant:     return 2;
                case ZoneType.FireStation:      return 2;
                case ZoneType.Clinic:           return 3;
                case ZoneType.Hospital:         return 5;
                case ZoneType.PoliceStation:    return 2;
                case ZoneType.Cemetery:         return 1;
                case ZoneType.Crematorium:      return 3;
                case ZoneType.ElementarySchool: return 2;
                case ZoneType.HighSchool:       return 3;
                case ZoneType.AgriUniversity:   return 4;
                case ZoneType.TouristHotel:     return 4;
                case ZoneType.BusDepot:         return 2;
                case ZoneType.TrainStation:     return 3;
                case ZoneType.MetroStation:     return 4;
                case ZoneType.Airport:          return 6;
                case ZoneType.FerryPier:        return 2;
                case ZoneType.SubmarineDock:    return 3;
                case ZoneType.ClockTower:       return 1;
                case ZoneType.Pagoda:           return 1;
                case ZoneType.FarmPlot:         return 1;
                default: return IsConsumer(t) ? 1 : 0;
            }
        }

        public void RecalculateAndRebuildVisuals()
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return;

            // 1. Reset tile power fields
            List<CityTile> turbines = new List<CityTile>();
            List<CityTile> substations = new List<CityTile>();
            List<CityTile> consumers = new List<CityTile>();
            int lineCount = 0;

            foreach (var t in grid.AllTiles())
            {
                t.IsMVEnergized = false;
                t.MVHopsFromSource = 999;
                t.SubstationLoadMW = 0;
                t.DeliveredVoltage = 0f;
                t.PowerState = IsConsumer(t) ? PowerStatus.Unpowered : PowerStatus.None;

                if (t.HasPowerLine) lineCount++;
                if (t.Zone == ZoneType.WindTurbine || t.Zone == ZoneType.HydroDam || t.Zone == ZoneType.NuclearPlant) turbines.Add(t);
                else if (t.Zone == ZoneType.Substation) substations.Add(t);
                else if (IsConsumer(t)) consumers.Add(t);
            }

            TotalPowerLineTiles = lineCount;
            EnergizedTurbines = turbines.Count;
            TotalSubstations = substations.Count;
            TotalConsumers = consumers.Count;

            // 2. Group 22 kV MV Nodes into connected grid islands (so isolated turbines NEVER prop up disconnected towns!)
            float budMult = CitySimulationManager.Instance != null
                ? Mathf.Clamp(CitySimulationManager.Instance.PowerBudget / 100f, 0.5f, 1.5f)
                : 1.0f;

            Dictionary<CityTile, int> mvIsland = new Dictionary<CityTile, int>();
            Dictionary<int, int> islandGeneratedMW = new Dictionary<int, int>();
            int nextIslandId = 0;

            foreach (var start in grid.AllTiles())
            {
                if (!IsMVNode(start) || mvIsland.ContainsKey(start)) continue;
                int id = nextIslandId++;
                islandGeneratedMW[id] = 0;
                Queue<CityTile> compQ = new Queue<CityTile>();
                mvIsland[start] = id;
                compQ.Enqueue(start);
                while (compQ.Count > 0)
                {
                    var cur = compQ.Dequeue();
                    for (int dx = -MaxMVSpan; dx <= MaxMVSpan; dx++)
                    {
                        for (int dy = -MaxMVSpan; dy <= MaxMVSpan; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            var n = grid.GetTile(cur.GridPos.x + dx, cur.GridPos.y + dy);
                            if (n == null || !IsMVNode(n) || mvIsland.ContainsKey(n)) continue;
                            mvIsland[n] = id;
                            compQ.Enqueue(n);
                        }
                    }
                }
            }

            // 2b. Activate generators per island (Nuclear requires local cooling water or clean water pipe!)
            Queue<CityTile> q = new Queue<CityTile>();
            int maxHops = 0;
            int activeGenCount = 0;

            foreach (var tb in turbines)
            {
                if (tb.Zone == ZoneType.NuclearPlant && !HasLocalCoolingWater(grid, tb)) continue;
                activeGenCount++;
                tb.IsMVEnergized = true;
                tb.MVHopsFromSource = 0;
                tb.DeliveredVoltage = 22000f; // 22 kV busbar

                int rawMW = tb.Zone == ZoneType.HydroDam ? 48
                          : (tb.Zone == ZoneType.NuclearPlant ? 95
                          : (tb.Terrain == TerrainKind.Hill ? 22 : 14));
                int genMW = Mathf.RoundToInt(rawMW * budMult);
                if (mvIsland.TryGetValue(tb, out int islId))
                    islandGeneratedMW[islId] = islandGeneratedMW[islId] + genMW;

                q.Enqueue(tb);
            }
            EnergizedTurbines = activeGenCount;

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                for (int dx = -MaxMVSpan; dx <= MaxMVSpan; dx++)
                {
                    for (int dy = -MaxMVSpan; dy <= MaxMVSpan; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var n = grid.GetTile(cur.GridPos.x + dx, cur.GridPos.y + dy);
                        if (n == null || !IsMVNode(n)) continue;
                        int nextHops = cur.MVHopsFromSource + 1;
                        if (nextHops < n.MVHopsFromSource)
                        {
                            n.IsMVEnergized = true;
                            n.MVHopsFromSource = nextHops;
                            if (n.HasPowerLine && nextHops > maxHops) maxHops = nextHops;
                            q.Enqueue(n);
                        }
                    }
                }
            }
            MaxLineHops = maxHops;

            // 3. Real 220V LV Network BFS from each energized Step-Down Substation (radius 4 + HasLVLine feeder chains!)
            int energizedSubs = 0;
            int overloadedSubs = 0;
            float minVolt = 220f;
            bool anyVoltSample = false;

            var subServedConsumers = new Dictionary<CityTile, Dictionary<CityTile, int>>();
            Vector2Int[] dirs8 = {
                Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
                new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
            };

            foreach (var sub in substations)
            {
                if (!sub.IsMVEnergized)
                {
                    sub.DeliveredVoltage = 0f;
                    continue;
                }
                energizedSubs++;

                var bestHops = new Dictionary<CityTile, int>();
                var served = new Dictionary<CityTile, int>();
                var lvQ = new Queue<(CityTile tile, int hops, int spread)>();

                bestHops[sub] = 0;
                lvQ.Enqueue((sub, 0, 0));

                // Also seed neighborhood radius around substation
                for (int dx = -SubstationRadius; dx <= SubstationRadius; dx++)
                {
                    for (int dy = -SubstationRadius; dy <= SubstationRadius; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        if (dx * dx + dy * dy > SubstationRadius * SubstationRadius + 1) continue;
                        var ct = grid.GetTile(sub.GridPos.x + dx, sub.GridPos.y + dy);
                        if (ct == null) continue;
                        if (IsConsumer(ct) || ct.HasLVLine)
                        {
                            int rHop = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy)));
                            if (!bestHops.ContainsKey(ct) || rHop < bestHops[ct])
                            {
                                bestHops[ct] = rHop;
                                lvQ.Enqueue((ct, rHop, 0));
                            }
                            if (IsConsumer(ct))
                                served[ct] = rHop;
                        }
                    }
                }

                // Propagate along HasLVLine pole chains (up to MaxLVPoleSpan = 4 tiles apart)
                // and fan out from each energized LV pole to houses in LVPoleHouseRadius (3 tiles)!
                while (lvQ.Count > 0)
                {
                    var (cur, h, spread) = lvQ.Dequeue();
                    if (h >= MaxLVHops) continue;

                    bool curIsWireOrSub = cur.HasLVLine || cur.Zone == ZoneType.Substation;
                    if (curIsWireOrSub)
                    {
                        // Jump pole-to-pole up to MaxLVPoleSpan tiles
                        for (int dx = -MaxLVPoleSpan; dx <= MaxLVPoleSpan; dx++)
                        {
                            for (int dy = -MaxLVPoleSpan; dy <= MaxLVPoleSpan; dy++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                var n = grid.GetTile(cur.GridPos.x + dx, cur.GridPos.y + dy);
                                if (n == null) continue;
                                if (n.HasLVLine)
                                {
                                    int stepHop = h + 1;
                                    if (!bestHops.TryGetValue(n, out int prevH) || stepHop < prevH)
                                    {
                                        bestHops[n] = stepHop;
                                        lvQ.Enqueue((n, stepHop, 0));
                                    }
                                }
                                else if (cur.HasLVLine && IsConsumer(n) && dx * dx + dy * dy <= LVPoleHouseRadius * LVPoleHouseRadius + 1)
                                {
                                    int stepHop = h + 1;
                                    if (!bestHops.TryGetValue(n, out int prevH) || stepHop < prevH)
                                    {
                                        bestHops[n] = stepHop;
                                        lvQ.Enqueue((n, stepHop, 0));
                                    }
                                    if (!served.TryGetValue(n, out int sPrev) || stepHop < sPrev)
                                        served[n] = stepHop;
                                }
                            }
                        }
                    }

                    // Short neighborhood fallback jump between adjacent consumers
                    var neighbors = curIsWireOrSub ? dirs8 : dirs;
                    foreach (var d in neighbors)
                    {
                        var n = grid.GetTile(cur.GridPos.x + d.x, cur.GridPos.y + d.y);
                        if (n == null || (!n.HasLVLine && !IsConsumer(n))) continue;

                        int nextH = h + 1;
                        int nextSpread;
                        if (n.HasLVLine || curIsWireOrSub)
                            nextSpread = 0;
                        else if (spread < 2)
                            nextSpread = spread + 1;
                        else
                            continue;

                        if (!bestHops.TryGetValue(n, out int prevH) || nextH < prevH)
                        {
                            bestHops[n] = nextH;
                            lvQ.Enqueue((n, nextH, nextSpread));
                        }
                        if (IsConsumer(n) && (!served.TryGetValue(n, out int sPrev) || nextH < sPrev))
                            served[n] = nextH;
                    }
                }

                subServedConsumers[sub] = served;
            }

            // 3b. Deduplicate overlapping Substation loads: assign each consumer to its SINGLE best Substation!
            Dictionary<CityTile, CityTile> consumerPrimarySub = new Dictionary<CityTile, CityTile>();
            Dictionary<CityTile, int> consumerPrimaryHops = new Dictionary<CityTile, int>();
            Dictionary<CityTile, float> consumerPrimaryScore = new Dictionary<CityTile, float>();

            foreach (var sub in substations)
            {
                if (!sub.IsMVEnergized || !subServedConsumers.TryGetValue(sub, out var served)) continue;
                float subUnloadedV = 220f * (1f - Mathf.Max(0, sub.MVHopsFromSource - 1) * DropPerSpan);
                foreach (var kv in served)
                {
                    CityTile ct = kv.Key;
                    int hopDist = kv.Value;
                    float estV = subUnloadedV * (1f - Mathf.Max(0, hopDist - 1) * 0.012f);
                    if (!consumerPrimaryScore.TryGetValue(ct, out float prevScore) ||
                        estV > prevScore + 0.01f ||
                        (Mathf.Abs(estV - prevScore) <= 0.01f && hopDist < consumerPrimaryHops[ct]))
                    {
                        consumerPrimaryScore[ct] = estV;
                        consumerPrimarySub[ct] = sub;
                        consumerPrimaryHops[ct] = hopDist;
                    }
                }
            }

            // 3c. Compute true Substation load & transformer voltage sag without double-counting!
            foreach (var kv in consumerPrimarySub)
            {
                kv.Value.SubstationLoadMW += GetConsumerDemandMW(kv.Key);
            }

            foreach (var sub in substations)
            {
                if (!sub.IsMVEnergized) continue;
                float lineDropRatio = Mathf.Max(0, sub.MVHopsFromSource - 1) * DropPerSpan;
                int load = sub.SubstationLoadMW;
                float overloadRatio = load > SubstationRatedMW ? (load - SubstationRatedMW) * 0.025f : 0f;
                if (load > SubstationRatedMW) overloadedSubs++;

                float vOut = Mathf.Clamp(220f * (1f - lineDropRatio - overloadRatio), 0f, 225f);
                sub.DeliveredVoltage = vOut;

                if (!anyVoltSample || vOut < minVolt) { minVolt = vOut; anyVoltSample = true; }
            }

            EnergizedSubstations = energizedSubs;
            OverloadedSubstations = overloadedSubs;
            MinSubstationVoltage = anyVoltSample ? minVolt : 0f;

            // 4. Sum total demand PER CONNECTED 22 kV ISLAND *before* applying uniform shortage voltage drop!
            Dictionary<int, int> islandDemandMW = new Dictionary<int, int>();
            foreach (var kv in consumerPrimarySub)
            {
                if (!mvIsland.TryGetValue(kv.Value, out int islId)) continue;
                islandDemandMW.TryGetValue(islId, out int curDem);
                islandDemandMW[islId] = curDem + GetConsumerDemandMW(kv.Key);
            }

            // 4b. Assign final delivered 220V voltage & separate Powered vs Brownout counts cleanly!
            int poweredCount = 0;
            int brownoutCount = 0;
            foreach (var c in consumers)
            {
                float bestV = 0f;
                CityTile bestSub = null;

                foreach (var sub in substations)
                {
                    if (!sub.IsMVEnergized) continue;
                    if (subServedConsumers.TryGetValue(sub, out var served) && served.TryGetValue(c, out int hopDist))
                    {
                        float vAtHome = sub.DeliveredVoltage * (1f - Mathf.Max(0, hopDist - 1) * 0.012f);
                        if (vAtHome > bestV) { bestV = vAtHome; bestSub = sub; }
                    }
                }

                // Uniform island-wide shortage sag (disconnected islands NEVER share generation!)
                if (bestV > 0f && bestSub != null && mvIsland.TryGetValue(bestSub, out int islId))
                {
                    int gen = islandGeneratedMW.TryGetValue(islId, out int g) ? g : 0;
                    int dem = islandDemandMW.TryGetValue(islId, out int d) ? d : 0;
                    if (dem > gen)
                    {
                        float shortage = Mathf.Clamp01((float)gen / Mathf.Max(1, dem));
                        bestV *= Mathf.Lerp(0.55f, 1.0f, shortage);
                    }
                }

                c.DeliveredVoltage = bestV;
                if (bestV >= 198f) { c.PowerState = PowerStatus.Powered; poweredCount++; }
                else if (bestV >= 150f) { c.PowerState = PowerStatus.Brownout; brownoutCount++; }
                else c.PowerState = PowerStatus.Unpowered;
            }
            PoweredConsumers = poweredCount;
            BrownoutConsumers = brownoutCount;

            // 5. Rebuild 3D Pylons, Sagging 3-Phase Overhead Wires & Overlay Highlights
            Rebuild3DPowerNetwork(grid, subServedConsumers);
            ApplyOverlayColors(grid);
        }

        private void Rebuild3DPowerNetwork(CityGridManager grid, Dictionary<CityTile, Dictionary<CityTile, int>> subServedConsumers)
        {
            if (_pylonRoot != null) Destroy(_pylonRoot);
            if (_wireRoot != null) Destroy(_wireRoot);
            if (_badgeRoot != null) Destroy(_badgeRoot);

            _pylonRoot = new GameObject("PowerPylons3D");
            _pylonRoot.transform.SetParent(transform);
            _wireRoot = new GameObject("PowerWires3D");
            _wireRoot.transform.SetParent(transform);
            _badgeRoot = new GameObject("PowerStatusBadges");
            _badgeRoot.transform.SetParent(transform);

            float ts = grid.TileSize;
            var cat = CityPrefabCatalog.Instance;

            foreach (var t in grid.AllTiles())
            {
                float groundY = t.IsWaterRiver ? 0f : t.ElevationY;
                Vector3 tilePos = GetMVNodeWorldPos(t, grid, ts);
                tilePos.y = groundY;

                bool connN = HasMVNeighborInSpan(grid, t, 0, 1);
                bool connS = HasMVNeighborInSpan(grid, t, 0, -1);
                bool connE = HasMVNeighborInSpan(grid, t, 1, 0);
                bool connW = HasMVNeighborInSpan(grid, t, -1, 0);
                bool hasEW = connE || connW;
                bool hasNS = connN || connS;
                bool isJunction = hasEW && hasNS;

                Material nodeWireMat = ShowPowerOverlay ? (t.IsMVEnergized ? _wireLiveMat : _wireDeadMat) : _wireNormalMat;
                float wireWidth = ShowPowerOverlay ? 0.068f : 0.044f;

                // 1. Spawn unified 22 kV Pylon (Straight OR Dual '+' Corner/Junction Pylon!)
                if (t.HasPowerLine)
                {
                    if (isJunction)
                    {
                        CityAssetLoader.SpawnModel(cat?.PowerPylonCorner, "Models/util_pylon_corner", _pylonRoot.transform, tilePos, 0f);
                        // Unified curved jumper bridges connecting X-arm insulators cleanly to Z-arm insulators!
                        AddCornerJumperLoops(tilePos + Vector3.up * WireAnchorY, wireWidth, nodeWireMat);
                    }
                    else
                    {
                        // Straight arm along X carries wires running N/S; rotate 90° for E/W spans
                        float yaw = (hasEW && !hasNS) ? 90f : 0f;
                        CityAssetLoader.SpawnModel(cat?.PowerPylon, "Models/util_pylon", _pylonRoot.transform, tilePos, yaw);
                    }
                }

                // 2. Attach unified 22 kV Cross-Arm + Porcelain Insulators onto Wind Turbine mast
                if (t.Zone == ZoneType.WindTurbine)
                {
                    AttachTurbineHVTerminal(tilePos, hasEW, hasNS, wireWidth, nodeWireMat);
                }

                // 3. Substation drop-down jumper cables from overhead portal straight into the 3 HV Transformer Bushings!
                if (t.Zone == ZoneType.Substation)
                {
                    if (isJunction)
                        AddCornerJumperLoops(tilePos + Vector3.up * WireAnchorY, wireWidth, nodeWireMat);

                    Vector3[] portalPts = {
                        tilePos + new Vector3(-PhaseOffset, WireAnchorY, 0f),
                        tilePos + new Vector3(0f,           WireAnchorY, 0f),
                        tilePos + new Vector3( PhaseOffset, WireAnchorY, 0f)
                    };
                    Vector3[] bushPts = {
                        tilePos + new Vector3(-0.44f, 1.38f, 0.22f),
                        tilePos + new Vector3(-0.18f, 1.38f, 0.22f),
                        tilePos + new Vector3( 0.08f, 1.38f, 0.22f)
                    };
                    for (int i = 0; i < 3; i++)
                        SpawnCatenaryWire(portalPts[i], bushPts[i], 0.08f, wireWidth * 0.9f, nodeWireMat);

                    // Low-Voltage 0.4 kV Cable Reel (Cuộn cáp hạ áp 220V) mounted cleanly right beside the LV cabinet!
                    SpawnLVCableReel(tilePos + new Vector3(0.62f, 0.24f, -0.58f));
                }

                // 4. (Legacy floating warning cube removed; BuildingAlertIconManager renders crisp billboarded alert bubbles)

                // 5. Draw unified 3-Phase Overhead Catenary Cables within 7x7 span (MaxMVSpan = 3 tiles)
                if (!IsMVNode(t)) continue;

                for (int dx = -MaxMVSpan; dx <= MaxMVSpan; dx++)
                {
                    for (int dy = 0; dy <= MaxMVSpan; dy++)
                    {
                        if (dy == 0 && dx <= 0) continue; // Only half-plane to draw each pair once
                        var n = grid.GetTile(t.GridPos.x + dx, t.GridPos.y + dy);
                        if (n == null || !IsMVNode(n)) continue;
                        if (!ShouldDrawMVSpan(grid, t, n, dx, dy)) continue;

                        Vector3 aBase = GetMVNodeWorldPos(t, grid, ts) + Vector3.up * WireAnchorY;
                        Vector3 bBase = GetMVNodeWorldPos(n, grid, ts) + Vector3.up * WireAnchorY;

                        Vector3 spanDir = (bBase - aBase);
                        spanDir.y = 0f;
                        Vector3 perp = spanDir.sqrMagnitude > 0.001f
                            ? Vector3.Cross(Vector3.up, spanDir.normalized).normalized
                            : Vector3.forward;
                        bool energized = t.IsMVEnergized && n.IsMVEnergized;
                        Material wMat = ShowPowerOverlay ? (energized ? _wireLiveMat : _wireDeadMat) : _wireNormalMat;

                        float[] phaseOffsets = { -PhaseOffset, 0f, PhaseOffset };
                        foreach (float off in phaseOffsets)
                        {
                            SpawnCatenaryWire(aBase + perp * off, bBase + perp * off, 0.24f, wireWidth, wMat);
                        }
                    }
                }
            }

            // 6. Build Low-Voltage 220 V Feeder Poles & Service-Drop Cables (Substation -> Dây 220V -> Houses/Buildings!)
            BuildLowVoltageHouseDrops(grid, ts, subServedConsumers);
        }

        private bool HasMVNeighborInSpan(CityGridManager grid, CityTile t, int dirX, int dirY)
        {
            for (int step = 1; step <= MaxMVSpan; step++)
            {
                var n = grid.GetTile(t.GridPos.x + dirX * step, t.GridPos.y + dirY * step);
                if (n != null && IsMVNode(n)) return true;
            }
            return false;
        }

        private bool ShouldDrawMVSpan(CityGridManager grid, CityTile a, CityTile b, int dx, int dy)
        {
            // Orthogonal span: skip if an intermediate MV node sits directly between a and b
            if (dx == 0 || dy == 0)
            {
                int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                int sx = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                int sy = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                for (int s = 1; s < steps; s++)
                {
                    if (IsMVNode(grid.GetTile(a.GridPos.x + sx * s, a.GridPos.y + sy * s)))
                        return false;
                }
                return true;
            }

            // Diagonal span: skip if already bridged by an orthogonal/closer MV node in the bounding box
            int minX = Mathf.Min(a.GridPos.x, b.GridPos.x);
            int maxX = Mathf.Max(a.GridPos.x, b.GridPos.x);
            int minY = Mathf.Min(a.GridPos.y, b.GridPos.y);
            int maxY = Mathf.Max(a.GridPos.y, b.GridPos.y);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if ((x == a.GridPos.x && y == a.GridPos.y) || (x == b.GridPos.x && y == b.GridPos.y)) continue;
                    if (IsMVNode(grid.GetTile(x, y))) return false;
                }
            }
            return true;
        }

        private void BuildLowVoltageHouseDrops(CityGridManager grid, float ts, Dictionary<CityTile, Dictionary<CityTile, int>> subServedConsumers)
        {
            Material poleMat = CityAssetLoader.GetPaletteMaterial("ConcretePole", new Color(0.56f, 0.54f, 0.50f), 0.25f);
            Material metal = CityAssetLoader.GetPaletteMaterial("MetalDark", new Color(0.24f, 0.27f, 0.32f), 0.45f, 0.5f);
            Material insulMat = CityAssetLoader.GetPaletteMaterial("Insulator", new Color(0.88f, 0.94f, 0.98f), 0.85f, 0.1f);
            Material wood = CityAssetLoader.GetPaletteMaterial("Wood", new Color(0.54f, 0.35f, 0.20f), 0.18f);
            Material boxMat = CityAssetLoader.GetPaletteMaterial("WallCream", new Color(0.95f, 0.91f, 0.83f), 0.25f);
            Material jboxMat = CityAssetLoader.GetPaletteMaterial("LVJunctionBox", new Color(0.42f, 0.46f, 0.52f), 0.35f, 0.3f);
            Material ledOK = CityAssetLoader.GetPaletteMaterial("TrafficGreen", new Color(0.20f, 0.95f, 0.42f), 0.5f, 0f, emissive: true);
            Material ledWarn = CityAssetLoader.GetPaletteMaterial("WarnYellow", new Color(1.0f, 0.80f, 0.12f), 0.5f, 0f, emissive: true);

            // Phase A: Spawn crisp sidewalk-snapped 220V Utility Poles (never blocking traffic lanes!)
            List<CityTile> allHubs = new List<CityTile>();
            HashSet<CityTile> energizedHubs = new HashSet<CityTile>();

            foreach (var t in grid.AllTiles())
            {
                if (t.Zone == ZoneType.Substation)
                {
                    allHubs.Add(t);
                    if (t.IsMVEnergized) energizedHubs.Add(t);
                    continue;
                }
                if (!t.HasLVLine) continue;

                allHubs.Add(t);
                if (t.Zone == ZoneType.EmptyGrass || t.IsRoad)
                {
                    Vector3 poleBase = GetLVPoleBasePos(t, grid, ts);
                    bool roadEW = (grid.GetTile(t.GridPos.x + 1, t.GridPos.y)?.IsRoad ?? false) ||
                                  (grid.GetTile(t.GridPos.x - 1, t.GridPos.y)?.IsRoad ?? false);
                    Vector3 armScale = roadEW ? new Vector3(0.06f, 0.05f, 0.46f) : new Vector3(0.46f, 0.05f, 0.06f);
                    Vector3 insOff = roadEW ? new Vector3(0f, 1.63f, 0.16f) : new Vector3(0.16f, 1.63f, 0f);
                    Vector3 insOffNeg = roadEW ? new Vector3(0f, 1.63f, -0.16f) : new Vector3(-0.16f, 1.63f, 0f);

                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cylinder, poleBase + Vector3.up * 0.86f, new Vector3(0.11f, 0.86f, 0.11f), poleMat);
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, poleBase + Vector3.up * 1.56f, armScale, metal);
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cylinder, poleBase + insOff, new Vector3(0.06f, 0.05f, 0.06f), insulMat);
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cylinder, poleBase + insOffNeg, new Vector3(0.06f, 0.05f, 0.06f), insulMat);
                    // Compact 220V distribution junction box where household drop cables fan out cleanly
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, poleBase + Vector3.up * 1.18f, new Vector3(0.18f, 0.22f, 0.14f), jboxMat);
                }
            }

            // Phase B: Clean non-crossing Prim's MST pole-to-pole backbone (Substations + LV Poles ONLY!)
            HashSet<CityTile> mstVisited = new HashSet<CityTile>();
            List<CityTile> mstFrontier = new List<CityTile>();
            int maxSpanSq = MaxLVPoleSpan * MaxLVPoleSpan * 2; // Chebyshev <= MaxLVPoleSpan

            // Seed MST from each energized Substation so power flows cleanly outward along poles
            foreach (var sub in allHubs)
            {
                if (sub.Zone != ZoneType.Substation || !sub.IsMVEnergized) continue;
                mstVisited.Add(sub);
                mstFrontier.Add(sub);
            }

            while (mstFrontier.Count > 0)
            {
                CityTile bestA = null;
                CityTile bestB = null;
                float bestDistSq = float.MaxValue;

                foreach (var src in mstVisited)
                {
                    foreach (var cand in allHubs)
                    {
                        if (mstVisited.Contains(cand) || !cand.HasLVLine) continue;
                        int dx = Mathf.Abs(cand.GridPos.x - src.GridPos.x);
                        int dy = Mathf.Abs(cand.GridPos.y - src.GridPos.y);
                        if (dx > MaxLVPoleSpan || dy > MaxLVPoleSpan) continue;
                        float dSq = dx * dx + dy * dy;
                        if (dSq > maxSpanSq) continue;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestA = src;
                            bestB = cand;
                        }
                    }
                }

                if (bestA == null || bestB == null) break;
                mstVisited.Add(bestB);
                mstFrontier.Add(bestB);
                energizedHubs.Add(bestB);

                Vector3 aPt = GetLVAnchorPoint(bestA, grid, ts);
                Vector3 bPt = GetLVAnchorPoint(bestB, grid, ts);
                bool brownout = bestB.PowerState == PowerStatus.Brownout;
                Material feederMat = ShowPowerOverlay ? (brownout ? _wireLVBrownoutMat : _wireLVStableMat) : _wireLVNormalMat;
                float feederW = ShowPowerOverlay ? 0.030f : 0.018f;

                Vector3 dir = bPt - aPt; dir.y = 0f;
                Vector3 side = dir.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, dir.normalized) * 0.045f : Vector3.zero;
                float sag = Mathf.Clamp(Vector3.Distance(aPt, bPt) * 0.06f, 0.10f, 0.28f);
                SpawnCatenaryWire(aPt + side, bPt + side, sag, feederW, feederMat);
                SpawnCatenaryWire(aPt - side, bPt - side, sag, feederW * 0.85f, feederMat);
            }

            // Phase C: Draw un-energized pole-to-pole preview links in clean MST too (so players see placed pole chains)
            foreach (var p in allHubs)
            {
                if (!p.HasLVLine || mstVisited.Contains(p)) continue;
                mstVisited.Add(p);
                CityTile near = null;
                float bestDSq = float.MaxValue;
                foreach (var other in allHubs)
                {
                    if (other == p || !other.HasLVLine) continue;
                    int dx = Mathf.Abs(other.GridPos.x - p.GridPos.x);
                    int dy = Mathf.Abs(other.GridPos.y - p.GridPos.y);
                    if (dx > MaxLVPoleSpan || dy > MaxLVPoleSpan) continue;
                    float dSq = dx * dx + dy * dy;
                    if (dSq < bestDSq && mstVisited.Contains(other))
                    {
                        bestDSq = dSq;
                        near = other;
                    }
                }
                if (near != null)
                {
                    Vector3 aPt = GetLVAnchorPoint(near, grid, ts);
                    Vector3 bPt = GetLVAnchorPoint(p, grid, ts);
                    Material deadMat = ShowPowerOverlay ? _wireDeadMat : _wireLVNormalMat;
                    float w = ShowPowerOverlay ? 0.026f : 0.016f;
                    float sag = Mathf.Clamp(Vector3.Distance(aPt, bPt) * 0.06f, 0.10f, 0.24f);
                    SpawnCatenaryWire(aPt, bPt, sag, w, deadMat);
                }
            }

            // Phase D: True "1 cây cột điện nối vào các hộ" — EXACTLY 1 slender service drop wire per powered house!
            HashSet<CityTile> wiredHouses = new HashSet<CityTile>();
            List<CityTile> fallbackHouses = new List<CityTile>();

            foreach (var sub in allHubs)
            {
                if (sub.Zone != ZoneType.Substation || !sub.IsMVEnergized) continue;
                if (!subServedConsumers.TryGetValue(sub, out var served) || served.Count == 0) continue;

                foreach (var kv in served)
                {
                    CityTile house = kv.Key;
                    if (house == null || wiredHouses.Contains(house) || house.PowerState == PowerStatus.Unpowered) continue;

                    // Prefer nearest actual LV utility pole within LVPoleHouseRadius + 0.5f so poles visibly feed nearby houses!
                    CityTile bestHub = null;
                    float bestPoleScore = float.MaxValue;
                    float maxPoleDistSq = (LVPoleHouseRadius + 0.6f) * (LVPoleHouseRadius + 0.6f);

                    foreach (var hub in energizedHubs)
                    {
                        float dSq = (house.GridPos - hub.GridPos).sqrMagnitude;
                        if (hub.HasLVLine && dSq <= maxPoleDistSq && dSq < bestPoleScore)
                        {
                            bestPoleScore = dSq;
                            bestHub = hub;
                        }
                    }

                    // Otherwise connect to nearest energized Substation / Hub within 5.5 tiles
                    if (bestHub == null)
                    {
                        float bestAnyDistSq = 5.5f * 5.5f;
                        foreach (var hub in energizedHubs)
                        {
                            float dSq = (house.GridPos - hub.GridPos).sqrMagnitude;
                            if (dSq < bestAnyDistSq)
                            {
                                bestAnyDistSq = dSq;
                                bestHub = hub;
                            }
                        }
                    }

                    if (bestHub == null)
                    {
                        fallbackHouses.Add(house);
                        continue;
                    }

                    wiredHouses.Add(house);
                    bool brownout = house.PowerState == PowerStatus.Brownout;
                    Vector3 poleTop = GetLVAnchorPoint(bestHub, grid, ts);
                    Vector3 housePt = GetLVAnchorPoint(house, grid, ts);

                    // Fan radiating wires neatly around the pole's junction ring so multiple drops never clump
                    Vector3 dirToHouse = housePt - poleTop; dirToHouse.y = 0f;
                    if (dirToHouse.sqrMagnitude > 0.001f)
                        poleTop = poleTop + dirToHouse.normalized * 0.12f - Vector3.up * 0.08f;

                    Material dropMat = ShowPowerOverlay ? (brownout ? _wireLVBrownoutMat : _wireLVStableMat) : _wireLVNormalMat;
                    float dropW = ShowPowerOverlay ? 0.022f : 0.014f;
                    float sag = Mathf.Clamp(Vector3.Distance(poleTop, housePt) * 0.07f, 0.08f, 0.24f);
                    SpawnCatenaryWire(poleTop, housePt, sag, dropW, dropMat);

                    // Compact 3D electric meter box + LED at the house anchor
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, housePt + new Vector3(0f, -0.06f, 0f), new Vector3(0.20f, 0.24f, 0.16f), boxMat);
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, housePt + new Vector3(0f, -0.01f, 0.09f), new Vector3(0.06f, 0.06f, 0.03f), brownout ? ledWarn : ledOK);
                    SpawnPrim(_pylonRoot.transform, PrimitiveType.Cylinder, housePt + new Vector3(0.08f, -0.14f, -0.06f), new Vector3(0.14f, 0.05f, 0.14f), wood);
                }
            }

            // Fallback: any powered house >5.5 tiles from all hubs gets 1 single slender wire from nearest wired house
            foreach (var house in fallbackHouses)
            {
                if (wiredHouses.Contains(house)) continue;
                CityTile near = null;
                float bestDSq = float.MaxValue;
                foreach (var w in wiredHouses)
                {
                    float dSq = (house.GridPos - w.GridPos).sqrMagnitude;
                    if (dSq < bestDSq) { bestDSq = dSq; near = w; }
                }
                if (near == null) continue;
                wiredHouses.Add(house);
                bool brownout = house.PowerState == PowerStatus.Brownout;
                Vector3 aPt = GetLVAnchorPoint(near, grid, ts);
                Vector3 bPt = GetLVAnchorPoint(house, grid, ts);
                Material dropMat = ShowPowerOverlay ? (brownout ? _wireLVBrownoutMat : _wireLVStableMat) : _wireLVNormalMat;
                float dropW = ShowPowerOverlay ? 0.020f : 0.013f;
                SpawnCatenaryWire(aPt, bPt, Mathf.Clamp(Vector3.Distance(aPt, bPt) * 0.07f, 0.08f, 0.22f), dropW, dropMat);
                SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, bPt + new Vector3(0f, -0.06f, 0f), new Vector3(0.20f, 0.24f, 0.16f), boxMat);
                SpawnPrim(_pylonRoot.transform, PrimitiveType.Cube, bPt + new Vector3(0f, -0.01f, 0.09f), new Vector3(0.06f, 0.06f, 0.03f), brownout ? ledWarn : ledOK);
            }
        }

        private Vector3 GetLVPoleBasePos(CityTile t, CityGridManager grid, float ts)
        {
            float baseY = t.IsWaterRiver ? 0f : t.ElevationY;
            Vector3 p = new Vector3(t.GridPos.x * ts, baseY, t.GridPos.y * ts);
            if (t.IsRoad)
            {
                bool roadN = grid.GetTile(t.GridPos.x, t.GridPos.y + 1)?.IsRoad ?? false;
                bool roadS = grid.GetTile(t.GridPos.x, t.GridPos.y - 1)?.IsRoad ?? false;
                bool roadE = grid.GetTile(t.GridPos.x + 1, t.GridPos.y)?.IsRoad ?? false;
                bool roadW = grid.GetTile(t.GridPos.x - 1, t.GridPos.y)?.IsRoad ?? false;
                if ((roadN || roadS) && !(roadE || roadW))
                    p.x += 0.82f; // Snap to right sidewalk edge
                else if ((roadE || roadW) && !(roadN || roadS))
                    p.z += 0.82f; // Snap to north sidewalk edge
                else
                {
                    p.x += 0.82f;
                    p.z += 0.82f;
                }
                return p;
            }
            return p + new Vector3(0.55f, 0f, 0.55f);
        }

        private Vector3 GetLVAnchorPoint(CityTile t, CityGridManager grid, float ts)
        {
            float baseY = t.IsWaterRiver ? 0f : t.ElevationY;
            Vector3 p = new Vector3(t.GridPos.x * ts, baseY, t.GridPos.y * ts);

            if (t.HasLVLine && (t.Zone == ZoneType.EmptyGrass || t.IsRoad))
                return GetLVPoleBasePos(t, grid, ts) + Vector3.up * 1.62f; // Crossarm top of 220V street utility pole
            if (t.Zone == ZoneType.Substation)
                return p + new Vector3(0.62f, 0.92f, -0.22f); // Output top of cream 0.4kV LV Cabinet!
            if (t.Zone == ZoneType.Residential)
                return p + new Vector3(0.56f, 0.86f, 0.42f);   // House roof eave / meter box height
            if (t.Zone == ZoneType.OfficeBuilding || t.Zone == ZoneType.TouristHotel)
                return p + new Vector3(0.58f, 1.15f, 0.50f);
            if (t.Zone == ZoneType.Hospital)
                return p + new Vector3(0.62f, 1.05f, 0.48f);
            if (t.Zone == ZoneType.ElementarySchool || t.Zone == ZoneType.HighSchool || t.Zone == ZoneType.AgriUniversity)
                return p + new Vector3(0.58f, 0.96f, 0.46f);
            if (t.Zone == ZoneType.AgriMarket)
                return p + new Vector3(-0.68f, 0.95f, 0.45f);
            if (t.Zone == ZoneType.WaterTower)
                return p + new Vector3(0.32f, 0.95f, 0.32f);
            if (t.Zone == ZoneType.FarmPlot)
                return p + new Vector3(0.68f, 0.72f, 0.68f);
            return p + new Vector3(0.55f, 0.92f, 0.48f);
        }

        private void SpawnLVCableReel(Vector3 pos)
        {
            Material wood = CityAssetLoader.GetPaletteMaterial("Wood", new Color(0.54f, 0.35f, 0.20f), 0.18f);
            Material copp = CityAssetLoader.GetPaletteMaterial("Copper", new Color(0.86f, 0.50f, 0.24f), 0.72f, 0.85f);

            GameObject reel = new GameObject("LVCableReel220V");
            reel.transform.SetParent(_pylonRoot.transform);
            reel.transform.position = pos;
            reel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Two wooden spool flanges + thick wound copper 220V cable core!
            SpawnPrim(reel.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.42f, 0.03f, 0.42f), wood);
            SpawnPrim(reel.transform, PrimitiveType.Cylinder, new Vector3(0f,  0.14f, 0f), new Vector3(0.42f, 0.03f, 0.42f), wood);
            SpawnPrim(reel.transform, PrimitiveType.Cylinder, Vector3.zero,                new Vector3(0.30f, 0.12f, 0.30f), copp);
        }

        /// <summary>
        /// Automatically snaps poles placed on roads onto the SIDEWALK CURB so traffic lanes stay clear!
        /// </summary>
        private Vector3 GetMVNodeWorldPos(CityTile t, CityGridManager grid, float ts)
        {
            Vector3 p = new Vector3(t.GridPos.x * ts, t.IsWaterRiver ? 0f : t.ElevationY, t.GridPos.y * ts);
            if (t.HasPowerLine && t.IsRoad)
            {
                bool roadN = grid.GetTile(t.GridPos.x, t.GridPos.y + 1)?.IsRoad ?? false;
                bool roadS = grid.GetTile(t.GridPos.x, t.GridPos.y - 1)?.IsRoad ?? false;
                bool roadE = grid.GetTile(t.GridPos.x + 1, t.GridPos.y)?.IsRoad ?? false;
                bool roadW = grid.GetTile(t.GridPos.x - 1, t.GridPos.y)?.IsRoad ?? false;
                if ((roadN || roadS) && !(roadE || roadW))
                    p.x += 0.78f; // Vertical road -> right sidewalk curb
                else if ((roadE || roadW) && !(roadN || roadS))
                    p.z += 0.78f; // Horizontal road -> north sidewalk curb
                else
                {
                    p.x += 0.78f;
                    p.z += 0.78f;
                }
            }
            return p;
        }

        private void AddCornerJumperLoops(Vector3 hubTop, float width, Material mat)
        {
            // Natural gravity-drooping curved jumper loops (+sag goes DOWN cleanly!)
            SpawnCatenaryWire(hubTop + new Vector3(-PhaseOffset, 0f, 0f), hubTop + new Vector3(0f, 0f, -PhaseOffset), 0.10f, width * 0.9f, mat);
            SpawnCatenaryWire(hubTop + new Vector3( PhaseOffset, 0f, 0f), hubTop + new Vector3(0f, 0f,  PhaseOffset), 0.10f, width * 0.9f, mat);
        }

        private void AttachTurbineHVTerminal(Vector3 tilePos, bool hasEW, bool hasNS, float wireWidth, Material wireMat)
        {
            Material steel = CityAssetLoader.GetPaletteMaterial("SteelBlue", new Color(0.52f, 0.63f, 0.74f), 0.6f, 0.5f);
            Material dark  = CityAssetLoader.GetPaletteMaterial("MetalDark", new Color(0.24f, 0.27f, 0.32f), 0.55f, 0.6f);
            Material insul = CityAssetLoader.GetPaletteMaterial("Insulator", new Color(0.84f, 0.94f, 0.98f), 0.85f, 0.10f);
            Material copp  = CityAssetLoader.GetPaletteMaterial("Copper",    new Color(0.86f, 0.50f, 0.24f), 0.72f, 0.85f);

            GameObject term = new GameObject("TurbineHVTerminal");
            term.transform.SetParent(_pylonRoot.transform);
            term.transform.position = tilePos;

            // Central bolted steel collar hugging the Wind Turbine tower
            SpawnPrim(term.transform, PrimitiveType.Cube, new Vector3(0f, CrossArmY, 0f), new Vector3(0.28f, 0.18f, 0.28f), dark);

            bool showX = !hasEW || hasNS;
            bool showZ = hasEW;

            if (showX)
            {
                SpawnPrim(term.transform, PrimitiveType.Cube, new Vector3(0f, CrossArmY, 0f), new Vector3(1.18f, 0.09f, 0.12f), steel);
                foreach (float ix in new[] { -PhaseOffset, PhaseOffset })
                {
                    SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(ix, CrossArmY + 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.11f), insul);
                    SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(ix, CrossArmY + 0.23f, 0f), new Vector3(0.08f, 0.03f, 0.08f), copp);
                }
            }
            if (showZ)
            {
                SpawnPrim(term.transform, PrimitiveType.Cube, new Vector3(0f, CrossArmY, 0f), new Vector3(0.12f, 0.09f, 1.18f), steel);
                foreach (float iz in new[] { -PhaseOffset, PhaseOffset })
                {
                    SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(0f, CrossArmY + 0.12f, iz), new Vector3(0.11f, 0.09f, 0.11f), insul);
                    SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(0f, CrossArmY + 0.23f, iz), new Vector3(0.08f, 0.03f, 0.08f), copp);
                }
            }
            // Center B-phase insulator right at (0, WIRE_Y, 0)
            SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(0f, CrossArmY + 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.11f), insul);
            SpawnPrim(term.transform, PrimitiveType.Cylinder, new Vector3(0f, CrossArmY + 0.23f, 0f), new Vector3(0.08f, 0.03f, 0.08f), copp);

            if (showX && showZ)
                AddCornerJumperLoops(tilePos + Vector3.up * WireAnchorY, wireWidth, wireMat);
        }

        private void SpawnPrim(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = localScale;
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void SpawnCatenaryWire(Vector3 start, Vector3 end, float sag, float width, Material mat)
        {
            GameObject go = new GameObject("Cable22kV");
            go.transform.SetParent(_wireRoot.transform);
            var lr = go.AddComponent<LineRenderer>();
            const int pts = 13;
            lr.positionCount = pts;
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            for (int i = 0; i < pts; i++)
            {
                float t = i / (float)(pts - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                // Parabolic catenary droop: maximum sag at midpoint (t = 0.5)
                p.y -= 4f * sag * t * (1f - t);
                lr.SetPosition(i, p);
            }
        }

        private void ApplyOverlayColors(CityGridManager grid)
        {
            if (!ShowPowerOverlay) return;

            foreach (var t in grid.AllTiles())
            {
                if (t.GroundRenderer == null || t.IsWaterRiver || t.Terrain == TerrainKind.Mountain) continue;

                if (t.Zone == ZoneType.WindTurbine)
                    t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("PwrSource", new Color(0.18f, 0.90f, 0.42f), 0.2f);
                else if (t.Zone == ZoneType.Substation)
                {
                    Color sc = !t.IsMVEnergized ? new Color(0.92f, 0.22f, 0.20f)
                             : (t.DeliveredVoltage < 198f ? new Color(0.98f, 0.78f, 0.14f) : new Color(0.14f, 0.80f, 0.98f));
                    t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("PwrSub_" + ColorUtility.ToHtmlStringRGB(sc), sc, 0.2f);
                }
                else if (t.HasPowerLine)
                {
                    Color lc = t.IsMVEnergized ? new Color(0.68f, 0.42f, 0.96f) : new Color(0.45f, 0.20f, 0.20f);
                    t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("PwrLine_" + ColorUtility.ToHtmlStringRGB(lc), lc, 0.2f);
                }
                else if (IsConsumer(t))
                {
                    Color cc = t.PowerState == PowerStatus.Powered ? new Color(0.18f, 0.78f, 0.96f)
                             : t.PowerState == PowerStatus.Brownout ? new Color(0.98f, 0.80f, 0.16f)
                             : new Color(0.94f, 0.22f, 0.22f);
                    t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("PwrC_" + ColorUtility.ToHtmlStringRGB(cc), cc, 0.2f);
                }
                else
                {
                    // Check if tile sits inside an energized Substation's 220V coverage zone!
                    bool inLVZone = false;
                    bool inBrownoutZone = false;
                    foreach (var s in grid.AllTiles())
                    {
                        if (s.Zone != ZoneType.Substation || !s.IsMVEnergized) continue;
                        int dx = t.GridPos.x - s.GridPos.x;
                        int dy = t.GridPos.y - s.GridPos.y;
                        if (dx * dx + dy * dy <= SubstationRadius * SubstationRadius + 1)
                        {
                            inLVZone = true;
                            if (s.DeliveredVoltage < 198f) inBrownoutZone = true;
                        }
                    }
                    if (inLVZone)
                    {
                        t.GroundRenderer.sharedMaterial = inBrownoutZone
                            ? CityAssetLoader.GetPaletteMaterial("PwrZoneLow", new Color(0.64f, 0.56f, 0.20f), 0.1f)
                            : CityAssetLoader.GetPaletteMaterial("PwrZoneOK", new Color(0.16f, 0.46f, 0.62f), 0.1f);
                    }
                }
            }
            AgriSkyline3D.Map.SmoothTerrainMesh.Instance?.MarkDirty();
        }
    }
}
