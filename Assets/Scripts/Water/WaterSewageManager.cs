using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Water
{
    /// <summary>
    /// Cities: Skylines Water, Sewage & Downstream River Pollution Simulation:
    /// - River flows North -> South (decreasing Y).
    /// - WaterPump draws clean water upstream; if downstream pollution reaches it, city water gets contaminated!
    /// - SewageOutlet dumps raw wastewater (+pollution); WaterTreatment purifies 85% before discharge.
    /// - Underground pipes run automatically under roads or dedicated WaterPipe tiles.
    /// </summary>
    public class WaterSewageManager : MonoBehaviour
    {
        public static WaterSewageManager Instance { get; private set; }

        public bool ShowWaterOverlay { get; private set; }
        public int TotalWaterProduced { get; private set; }
        public int TotalSewageCapacity { get; private set; }
        public int TotalSewageDemand { get; private set; }
        public float CityWaterPollutionPercent { get; private set; }
        public float RiverIntakePollutionPercent { get; private set; }
        public int ConnectedConsumers { get; private set; }
        public int TotalWaterConsumers { get; private set; }

        private GameObject _pipeRoot;
        private GameObject _irrigationRoot;
        private bool _isDirty = true;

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

        public void MarkDirty() => _isDirty = true;

        public void SetWaterOverlay(bool show)
        {
            if (ShowWaterOverlay == show) return;
            ShowWaterOverlay = show;
            _isDirty = true;
            CityGridManager.Instance?.RefreshAllVisuals();
            AgriSkyline3D.Map.SmoothTerrainMesh.Instance?.MarkDirty();
        }

        public void ToggleWaterOverlay() => SetWaterOverlay(!ShowWaterOverlay);

        private void LateUpdate()
        {
            if (!_isDirty || CityGridManager.Instance == null) return;
            _isDirty = false;
            Recalculate();
        }

        public bool IsWaterConsumer(CityTile t)
        {
            if (t == null) return false;
            return t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket ||
                   t.Zone == ZoneType.FarmPlot || t.Zone == ZoneType.FoodFactory ||
                   t.Zone == ZoneType.Clinic || t.Zone == ZoneType.FireStation ||
                   t.Zone == ZoneType.AgriUniversity || t.Zone == ZoneType.ElementarySchool ||
                   t.Zone == ZoneType.HighSchool || t.Zone == ZoneType.Hospital ||
                   t.Zone == ZoneType.Crematorium || t.Zone == ZoneType.TouristHotel;
        }

        public bool HasPipeNetwork(CityTile t)
        {
            if (t == null) return false;
            return t.HasWaterPipe || t.IsRoad || t.Zone == ZoneType.WaterTower ||
                   t.Zone == ZoneType.WaterPump || t.Zone == ZoneType.SewageOutlet ||
                   t.Zone == ZoneType.WaterTreatment;
        }

        public void Recalculate()
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return;

            float wBudgetMult = CitySimulationManager.Instance != null
                ? Mathf.Clamp(CitySimulationManager.Instance.WaterBudget / 100f, 0.5f, 1.5f)
                : 1.0f;

            // 1. Reset tile water/pollution fields
            List<CityTile> sources = new List<CityTile>();
            List<CityTile> pumps = new List<CityTile>();
            List<CityTile> outlets = new List<CityTile>();
            List<CityTile> consumers = new List<CityTile>();

            int waterProd = 0;
            int sewageCap = 0;
            int sewageDemand = 0;

            foreach (var t in grid.AllTiles())
            {
                t.WaterPollution = 0f;
                t.HasCleanWater = false;
                t.HasIrrigationWater = false;

                if (t.Zone == ZoneType.WaterTower)
                {
                    waterProd += Mathf.RoundToInt(14 * wBudgetMult);
                    sources.Add(t);
                }
                else if (t.Zone == ZoneType.WaterPump)
                {
                    waterProd += Mathf.RoundToInt(28 * wBudgetMult);
                    sources.Add(t);
                    pumps.Add(t);
                }
                else if (t.Zone == ZoneType.SewageOutlet)
                {
                    sewageCap += Mathf.RoundToInt(24 * wBudgetMult);
                    outlets.Add(t);
                }
                else if (t.Zone == ZoneType.WaterTreatment)
                {
                    sewageCap += Mathf.RoundToInt(42 * wBudgetMult);
                    outlets.Add(t);
                }

                if (IsWaterConsumer(t))
                {
                    consumers.Add(t);
                    if (t.Zone != ZoneType.FarmPlot)
                    {
                        sewageDemand += (t.Zone == ZoneType.Residential ? t.Level :
                                        t.Zone == ZoneType.FoodFactory ? 3 :
                                        t.Zone == ZoneType.AgriUniversity ? 3 : 1);
                    }
                }
            }

            // 2. Simulate River Pollution flowing DOWNSTREAM (North y=Height-1 -> South y=0)
            foreach (var outTile in outlets)
            {
                float emission = outTile.Zone == ZoneType.WaterTreatment ? 0.16f : 0.95f;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var rt = grid.GetTile(outTile.GridPos.x + dx, outTile.GridPos.y + dy);
                        if (rt != null && rt.IsWaterRiver)
                            rt.WaterPollution = Mathf.Clamp01(rt.WaterPollution + emission);
                    }
                }
            }

            for (int y = grid.Height - 1; y >= 1; y--)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var rt = grid.GetTile(x, y);
                    if (rt == null || !rt.IsWaterRiver || rt.WaterPollution <= 0.01f) continue;

                    // Propagate south with natural river dilution
                    float carried = rt.WaterPollution * 0.88f;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var down = grid.GetTile(x + dx, y - 1);
                        if (down != null && down.IsWaterRiver)
                            down.WaterPollution = Mathf.Max(down.WaterPollution, carried);
                    }
                }
            }

            // 3. Check if any WaterPump is sucking polluted river water downstream!
            float maxIntakePoll = 0f;
            foreach (var p in pumps)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        var rt = grid.GetTile(p.GridPos.x + dx, p.GridPos.y + dy);
                        if (rt != null && rt.IsWaterRiver && rt.WaterPollution > maxIntakePoll)
                            maxIntakePoll = rt.WaterPollution;
                    }
                }
            }

            // If sewage demand exceeds capacity, slight overflow pollution occurs
            // (Starter cities before SewageOutlet unlocks get capped at 15% so they aren't stuck with unfixable sewage alerts!)
            float overflowPoll = sewageDemand > sewageCap && sewageDemand > 0
                ? Mathf.Clamp01((sewageDemand - sewageCap) / (float)sewageDemand * 0.45f)
                : 0f;
            if (sewageCap == 0 && !MilestoneSystem.IsUnlocked(ZoneType.SewageOutlet))
                overflowPoll = Mathf.Min(overflowPoll, 0.15f);

            RiverIntakePollutionPercent = Mathf.Clamp(maxIntakePoll * 100f, 0f, 100f);
            CityWaterPollutionPercent = Mathf.Clamp(Mathf.Max(maxIntakePoll, overflowPoll) * 100f, 0f, 100f);

            // 4. BFS Underground Pipe Network from Water Sources
            HashSet<CityTile> pressurized = new HashSet<CityTile>();
            Queue<CityTile> q = new Queue<CityTile>();
            foreach (var s in sources)
            {
                if (pressurized.Add(s)) q.Enqueue(s);
            }

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                foreach (var d in dirs)
                {
                    var n = grid.GetTile(cur.GridPos.x + d.x, cur.GridPos.y + d.y);
                    if (n != null && HasPipeNetwork(n) && pressurized.Add(n))
                        q.Enqueue(n);
                }
            }

            // 4b. BFS Irrigation Canal Network from Rivers, Water Towers, Pumps & Pressurized Pipes
            HashSet<CityTile> wetCanals = new HashSet<CityTile>();
            Dictionary<CityTile, float> canalPoll = new Dictionary<CityTile, float>();
            Queue<CityTile> cq = new Queue<CityTile>();

            foreach (var t in grid.AllTiles())
            {
                if (!t.HasIrrigation) continue;
                bool seeded = false;
                float seedPoll = 0f;

                if (t.IsWaterRiver)
                {
                    seeded = true;
                    seedPoll = t.WaterPollution;
                }
                else if (pressurized.Contains(t))
                {
                    seeded = true;
                    seedPoll = maxIntakePoll;
                }
                else
                {
                    foreach (var d in dirs)
                    {
                        var n = grid.GetTile(t.GridPos.x + d.x, t.GridPos.y + d.y);
                        if (n == null) continue;
                        if (n.IsWaterRiver)
                        {
                            if (!seeded || n.WaterPollution < seedPoll) seedPoll = n.WaterPollution;
                            seeded = true;
                        }
                        else if (pressurized.Contains(n))
                        {
                            if (!seeded || maxIntakePoll < seedPoll) seedPoll = maxIntakePoll;
                            seeded = true;
                        }
                    }
                }

                if (seeded && wetCanals.Add(t))
                {
                    canalPoll[t] = seedPoll;
                    if (!t.IsWaterRiver)
                        t.WaterPollution = Mathf.Max(t.WaterPollution, seedPoll);
                    cq.Enqueue(t);
                }
            }

            while (cq.Count > 0)
            {
                var cur = cq.Dequeue();
                float curPoll = canalPoll.TryGetValue(cur, out float cp) ? cp : 0f;
                foreach (var d in dirs)
                {
                    var n = grid.GetTile(cur.GridPos.x + d.x, cur.GridPos.y + d.y);
                    if (n == null || !n.HasIrrigation) continue;
                    float carried = curPoll * 0.94f;
                    if (wetCanals.Add(n))
                    {
                        canalPoll[n] = carried;
                        if (!n.IsWaterRiver)
                            n.WaterPollution = Mathf.Max(n.WaterPollution, carried);
                        cq.Enqueue(n);
                    }
                    else if (carried < canalPoll[n] - 0.02f)
                    {
                        canalPoll[n] = carried;
                        cq.Enqueue(n);
                    }
                }
            }

            // Mark consumers supplied (FarmPlots prioritize connected wet Irrigation Canals!)
            int connected = 0;
            foreach (var c in consumers)
            {
                if (c.Zone == ZoneType.FarmPlot)
                {
                    bool irrigated = false;
                    float irrPoll = 1f;
                    if (c.HasIrrigation && wetCanals.Contains(c))
                    {
                        irrigated = true;
                        irrPoll = canalPoll.TryGetValue(c, out float cp) ? cp : 0f;
                    }
                    foreach (var d in dirs)
                    {
                        var n = grid.GetTile(c.GridPos.x + d.x, c.GridPos.y + d.y);
                        if (n != null && n.HasIrrigation && wetCanals.Contains(n))
                        {
                            float np = canalPoll.TryGetValue(n, out float cp) ? cp : 0f;
                            if (!irrigated || np < irrPoll) irrPoll = np;
                            irrigated = true;
                        }
                    }

                    if (irrigated)
                    {
                        c.HasIrrigationWater = true;
                        c.WaterPollution = irrPoll;
                        c.HasCleanWater = irrPoll < 0.35f;
                        connected++;
                        continue;
                    }

                    bool okFarm = false;
                    for (int dx = -2; dx <= 2 && !okFarm; dx++)
                    {
                        for (int dy = -2; dy <= 2 && !okFarm; dy++)
                        {
                            var n = grid.GetTile(c.GridPos.x + dx, c.GridPos.y + dy);
                            if (n != null && pressurized.Contains(n)) okFarm = true;
                        }
                    }
                    c.HasCleanWater = okFarm && maxIntakePoll < 0.35f;
                    if (okFarm) connected++;
                    continue;
                }

                bool ok = false;
                for (int dx = -2; dx <= 2 && !ok; dx++)
                {
                    for (int dy = -2; dy <= 2 && !ok; dy++)
                    {
                        var n = grid.GetTile(c.GridPos.x + dx, c.GridPos.y + dy);
                        if (n != null && pressurized.Contains(n)) ok = true;
                    }
                }
                c.HasCleanWater = ok && CityWaterPollutionPercent < 35f;
                if (ok) connected++;
            }

            TotalWaterProduced = waterProd;
            TotalSewageCapacity = sewageCap;
            TotalSewageDemand = sewageDemand;
            ConnectedConsumers = connected;
            TotalWaterConsumers = consumers.Count;

            if (CitySimulationManager.Instance != null)
            {
                CitySimulationManager.Instance.SewageCapacity = sewageCap;
                CitySimulationManager.Instance.SewageProduced = sewageDemand;
                CitySimulationManager.Instance.WaterPollutionPercent = CityWaterPollutionPercent;
            }

            RebuildIrrigationVisuals(grid, wetCanals, pressurized);
            RebuildOverlayVisuals(grid, pressurized, wetCanals);
        }

        private void RebuildIrrigationVisuals(CityGridManager grid, HashSet<CityTile> wetCanals, HashSet<CityTile> pressurized)
        {
            if (_irrigationRoot != null) Destroy(_irrigationRoot);
            _irrigationRoot = new GameObject("IrrigationCanals3D");
            _irrigationRoot.transform.SetParent(transform);

            Material bankMat = CityAssetLoader.GetPaletteMaterial("IrrigationBank", new Color(0.52f, 0.48f, 0.42f), 0.18f);
            Material wetMat = CityAssetLoader.GetPaletteMaterial("IrrigationWaterWet", new Color(0.14f, 0.72f, 0.96f), 0.75f);
            Material pollMat = CityAssetLoader.GetPaletteMaterial("IrrigationWaterPoll", new Color(0.48f, 0.36f, 0.22f), 0.35f);
            Material dryMat = CityAssetLoader.GetPaletteMaterial("IrrigationDry", new Color(0.44f, 0.38f, 0.30f), 0.15f);
            Material woodMat = CityAssetLoader.GetPaletteMaterial("SluiceWood", new Color(0.48f, 0.30f, 0.16f), 0.15f);
            Material culvertMat = CityAssetLoader.GetPaletteMaterial("CulvertSteel", new Color(0.36f, 0.40f, 0.44f), 0.38f, 0.45f);
            Material pvcMat = CityAssetLoader.GetPaletteMaterial("IrrigationPipeBlue", new Color(0.12f, 0.56f, 0.88f), 0.45f);

            float ts = grid.TileSize;
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var t in grid.AllTiles())
            {
                if (!t.HasIrrigation) continue;
                float cx = t.GridPos.x * ts;
                float cz = t.GridPos.y * ts;
                float baseY = t.IsWaterRiver ? 0.04f : (t.ElevationY + 0.045f);
                bool isWet = wetCanals.Contains(t);
                Material waterMat = !isWet ? dryMat : (t.WaterPollution > 0.35f ? pollMat : wetMat);

                if (!t.IsRoad && !t.IsWaterRiver)
                {
                    // Stone/concrete junction basin + inner water strip
                    var basin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    basin.transform.SetParent(_irrigationRoot.transform);
                    basin.transform.position = new Vector3(cx, baseY, cz);
                    basin.transform.localScale = new Vector3(0.54f, 0.05f, 0.54f);
                    Destroy(basin.GetComponent<Collider>());
                    basin.GetComponent<Renderer>().sharedMaterial = bankMat;

                    var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    water.transform.SetParent(_irrigationRoot.transform);
                    water.transform.position = new Vector3(cx, baseY + 0.012f, cz);
                    water.transform.localScale = new Vector3(0.36f, 0.065f, 0.36f);
                    Destroy(water.GetComponent<Collider>());
                    water.GetComponent<Renderer>().sharedMaterial = waterMat;
                }

                if (t.Zone == ZoneType.FarmPlot)
                {
                    // Vertical blue irrigation intake riser + sprinkler crossbar on plot corner
                    float rx = cx + 0.52f;
                    float rz = cz + 0.52f;
                    var riser = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    riser.transform.SetParent(_irrigationRoot.transform);
                    riser.transform.position = new Vector3(rx, baseY + 0.16f, rz);
                    riser.transform.localScale = new Vector3(0.08f, 0.16f, 0.08f);
                    Destroy(riser.GetComponent<Collider>());
                    riser.GetComponent<Renderer>().sharedMaterial = pvcMat;

                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.transform.SetParent(_irrigationRoot.transform);
                    bar.transform.position = new Vector3(rx, baseY + 0.30f, rz);
                    bar.transform.localScale = new Vector3(0.28f, 0.045f, 0.05f);
                    Destroy(bar.GetComponent<Collider>());
                    bar.GetComponent<Renderer>().sharedMaterial = pvcMat;

                    var bar2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar2.transform.SetParent(_irrigationRoot.transform);
                    bar2.transform.position = new Vector3(rx, baseY + 0.30f, rz);
                    bar2.transform.localScale = new Vector3(0.05f, 0.045f, 0.28f);
                    Destroy(bar2.GetComponent<Collider>());
                    bar2.GetComponent<Renderer>().sharedMaterial = pvcMat;

                    // Small feeder ditch from corner riser toward plot center
                    var feeder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    feeder.transform.SetParent(_irrigationRoot.transform);
                    feeder.transform.position = new Vector3(cx + 0.26f, baseY + 0.01f, cz + 0.26f);
                    feeder.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                    feeder.transform.localScale = new Vector3(0.18f, 0.055f, 0.72f);
                    Destroy(feeder.GetComponent<Collider>());
                    feeder.GetComponent<Renderer>().sharedMaterial = waterMat;
                }

                foreach (var d in dirs)
                {
                    var n = grid.GetTile(t.GridPos.x + d.x, t.GridPos.y + d.y);
                    if (n == null) continue;
                    bool shouldConnect = n.HasIrrigation || n.IsWaterRiver || n.Zone == ZoneType.FarmPlot ||
                                         n.Zone == ZoneType.WaterTower || n.Zone == ZoneType.WaterPump ||
                                         n.HasWaterPipe || (n.IsRoad && pressurized.Contains(n));
                    if (!shouldConnect) continue;

                    float armLen = ts * 0.5f;
                    Vector3 offset = new Vector3(d.x * ts * 0.25f, 0f, d.y * ts * 0.25f);
                    bool horiz = d.x != 0;

                    if (t.IsRoad)
                    {
                        // Steel culvert grate flush along road edge + subtle side channel
                        Vector3 edgePos = new Vector3(cx + d.x * ts * 0.44f, baseY + 0.02f, cz + d.y * ts * 0.44f);
                        var grate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        grate.transform.SetParent(_irrigationRoot.transform);
                        grate.transform.position = edgePos;
                        grate.transform.localScale = horiz ? new Vector3(0.16f, 0.055f, 0.48f) : new Vector3(0.48f, 0.055f, 0.16f);
                        Destroy(grate.GetComponent<Collider>());
                        grate.GetComponent<Renderer>().sharedMaterial = culvertMat;
                    }
                    else if (!t.IsWaterRiver)
                    {
                        var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bank.transform.SetParent(_irrigationRoot.transform);
                        bank.transform.position = new Vector3(cx, baseY, cz) + offset;
                        bank.transform.localScale = horiz ? new Vector3(armLen, 0.048f, 0.50f) : new Vector3(0.50f, 0.048f, armLen);
                        Destroy(bank.GetComponent<Collider>());
                        bank.GetComponent<Renderer>().sharedMaterial = bankMat;

                        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        water.transform.SetParent(_irrigationRoot.transform);
                        water.transform.position = new Vector3(cx, baseY + 0.014f, cz) + offset;
                        water.transform.localScale = horiz ? new Vector3(armLen + 0.04f, 0.062f, 0.32f) : new Vector3(0.32f, 0.062f, armLen + 0.04f);
                        Destroy(water.GetComponent<Collider>());
                        water.GetComponent<Renderer>().sharedMaterial = waterMat;
                    }

                    // Wooden sluice gate frame at riverbank intake edge
                    if (n.IsWaterRiver && !t.IsWaterRiver)
                    {
                        Vector3 gatePos = new Vector3(cx + d.x * ts * 0.46f, baseY, cz + d.y * ts * 0.46f);
                        Vector3 sideVec = horiz ? new Vector3(0f, 0f, 0.28f) : new Vector3(0.28f, 0f, 0f);
                        foreach (float s in new[] { -1f, 1f })
                        {
                            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            post.transform.SetParent(_irrigationRoot.transform);
                            post.transform.position = gatePos + sideVec * s + Vector3.up * 0.20f;
                            post.transform.localScale = new Vector3(0.07f, 0.40f, 0.07f);
                            Destroy(post.GetComponent<Collider>());
                            post.GetComponent<Renderer>().sharedMaterial = woodMat;
                        }
                        var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        beam.transform.SetParent(_irrigationRoot.transform);
                        beam.transform.position = gatePos + Vector3.up * 0.38f;
                        beam.transform.localScale = horiz ? new Vector3(0.08f, 0.07f, 0.64f) : new Vector3(0.64f, 0.07f, 0.08f);
                        Destroy(beam.GetComponent<Collider>());
                        beam.GetComponent<Renderer>().sharedMaterial = woodMat;
                    }
                }
            }
        }

        private void RebuildOverlayVisuals(CityGridManager grid, HashSet<CityTile> pressurized, HashSet<CityTile> wetCanals)
        {
            if (_pipeRoot != null) Destroy(_pipeRoot);
            if (!ShowWaterOverlay) return;

            _pipeRoot = new GameObject("WaterOverlayPipes");
            _pipeRoot.transform.SetParent(transform);

            Material pipeOK = CityAssetLoader.GetPaletteMaterial("PipeCyan", new Color(0.18f, 0.80f, 1.0f), 0.4f, 0f, emissive: true);
            Material pipeDry = CityAssetLoader.GetPaletteMaterial("PipeDry", new Color(0.55f, 0.58f, 0.62f), 0.2f);
            Material feedMat = CityAssetLoader.GetPaletteMaterial("PipeFeederAqua", new Color(0.25f, 0.94f, 0.88f), 0.5f, 0f, emissive: true);
            float ts = grid.TileSize;
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var t in grid.AllTiles())
            {
                if (t.IsWaterRiver)
                {
                    Color rc = t.WaterPollution > 0.55f ? new Color(0.45f, 0.20f, 0.36f)
                             : t.WaterPollution > 0.20f ? new Color(0.52f, 0.38f, 0.22f)
                             : new Color(0.12f, 0.64f, 0.92f);
                    t.GroundRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("WOverlayR_" + ColorUtility.ToHtmlStringRGB(rc), rc, 0.5f);
                }
                else if (HasPipeNetwork(t))
                {
                    bool wet = pressurized.Contains(t);
                    float py = t.ElevationY + 0.16f;
                    var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    hub.transform.SetParent(_pipeRoot.transform);
                    hub.transform.position = new Vector3(t.GridPos.x * ts, py, t.GridPos.y * ts);
                    hub.transform.localScale = new Vector3(0.26f, 0.07f, 0.26f);
                    Destroy(hub.GetComponent<Collider>());
                    hub.GetComponent<Renderer>().sharedMaterial = wet ? pipeOK : pipeDry;

                    // Draw continuous pipe connectors to East (+1,0) and North (0,+1) pipe neighbors
                    foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                    {
                        var n = grid.GetTile(t.GridPos.x + d.x, t.GridPos.y + d.y);
                        if (n == null || !HasPipeNetwork(n)) continue;
                        bool bothWet = wet && pressurized.Contains(n);
                        float ny = n.IsWaterRiver ? 0.16f : (n.ElevationY + 0.16f);
                        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bar.transform.SetParent(_pipeRoot.transform);
                        bar.transform.position = new Vector3((t.GridPos.x + d.x * 0.5f) * ts, (py + ny) * 0.5f, (t.GridPos.y + d.y * 0.5f) * ts);
                        bar.transform.localScale = d.x != 0 ? new Vector3(ts, 0.11f, 0.15f) : new Vector3(0.15f, 0.11f, ts);
                        Destroy(bar.GetComponent<Collider>());
                        bar.GetComponent<Renderer>().sharedMaterial = bothWet ? pipeOK : pipeDry;
                    }
                }
                else if (IsWaterConsumer(t) && t.HasCleanWater)
                {
                    // Draw thin aqua feeder lines from adjacent pressurized pipes or wet irrigation canals into supplied buildings/farms
                    float cy = t.ElevationY + 0.15f;
                    foreach (var d in dirs)
                    {
                        var n = grid.GetTile(t.GridPos.x + d.x, t.GridPos.y + d.y);
                        if (n == null) continue;
                        if (!pressurized.Contains(n) && !wetCanals.Contains(n)) continue;
                        float ny = n.IsWaterRiver ? 0.15f : (n.ElevationY + 0.15f);
                        var feed = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        feed.transform.SetParent(_pipeRoot.transform);
                        feed.transform.position = new Vector3((t.GridPos.x + d.x * 0.5f) * ts, (cy + ny) * 0.5f, (t.GridPos.y + d.y * 0.5f) * ts);
                        feed.transform.localScale = d.x != 0 ? new Vector3(ts * 0.9f, 0.06f, 0.09f) : new Vector3(0.09f, 0.06f, ts * 0.9f);
                        Destroy(feed.GetComponent<Collider>());
                        feed.GetComponent<Renderer>().sharedMaterial = feedMat;
                    }
                }
            }
            AgriSkyline3D.Map.SmoothTerrainMesh.Instance?.MarkDirty();
        }
    }
}
