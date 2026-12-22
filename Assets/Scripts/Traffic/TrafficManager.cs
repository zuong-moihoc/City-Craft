using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Traffic
{
    /// <summary>
    /// Spawns & routes all 3D vehicle fleets across the BFS road network:
    /// - Cargo Trucks (Farm -> Silo/Factory/Market)
    /// - Export Trucks (Factory/Cargo -> Export Terminal, +$185 foreign revenue!)
    /// - Commuter Cars (Residential -> Market/University, reduced by Bus Depots!)
    /// - Garbage Trucks (Landfill/Compost -> Trashy Buildings)
    /// - Fire Trucks (FireStation -> Burning Buildings)
    /// - Ambulances (Clinic -> Sick Buildings)
    /// - City Buses (BusDepot -> Residential/Market loops)
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }

        private readonly List<TrafficVehicle> _activeVehicles = new List<TrafficVehicle>();
        private float _spawnTimer;
        private float _serviceTimer;
        private float _metricsTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        public void UnregisterVehicle(TrafficVehicle v) => _activeVehicles.Remove(v);

        private void Update()
        {
            if (CityGridManager.Instance == null) return;
            float dt = Time.deltaTime * (CitySimulationManager.Instance != null ? CitySimulationManager.Instance.EffectiveSpeed : 1f);
            if (dt <= 0f) return;

            _spawnTimer += dt;
            if (_spawnTimer >= 1.35f && _activeVehicles.Count < 55)
            {
                _spawnTimer = 0f;
                TrySpawnVehicle();
            }

            _serviceTimer += dt;
            if (_serviceTimer >= 2.2f && _activeVehicles.Count < 60)
            {
                _serviceTimer = 0f;
                TryDispatchServiceVehicles();
            }

            _metricsTimer += dt;
            if (_metricsTimer >= 1.0f)
            {
                _metricsTimer = 0f;
                UpdateCityMetrics();
            }
        }

        private void TrySpawnVehicle()
        {
            List<CityTile> origins = new List<CityTile>();
            List<CityTile> markets = new List<CityTile>();
            List<CityTile> cargos = new List<CityTile>();
            List<CityTile> factories = new List<CityTile>();
            int busDepots = 0;
            int busStops = 0;
            int metroStations = 0;

            foreach (var t in CityGridManager.Instance.AllTiles())
            {
                if (t.Zone == ZoneType.FarmPlot || t.Zone == ZoneType.Residential) origins.Add(t);
                else if (t.Zone == ZoneType.AgriMarket) markets.Add(t);
                else if (t.Zone == ZoneType.CargoTerminal) cargos.Add(t);
                else if (t.Zone == ZoneType.FoodFactory) factories.Add(t);
                else if (t.Zone == ZoneType.BusDepot) busDepots++;
                else if (t.Zone == ZoneType.BusStop) busStops++;
                else if (t.Zone == ZoneType.MetroStation) metroStations++;
            }

            // Outside Provincial Highway intercity traffic inflow!
            var hwNorth = CityGridManager.Instance.GetTile(38, CityGridManager.Instance.Height - 2);
            var hwSouth = CityGridManager.Instance.GetTile(38, 1);
            if (markets.Count > 0 && Random.value < 0.28f)
            {
                var entry = Random.value < 0.5f ? hwNorth : hwSouth;
                if (entry != null && entry.IsRoad)
                {
                    var destHw = (factories.Count > 0 && Random.value < 0.35f)
                        ? factories[Random.Range(0, factories.Count)]
                        : markets[Random.Range(0, markets.Count)];
                    DispatchTrip(entry, destHw, destHw.Zone == ZoneType.FoodFactory ? VehicleKind.ExportTruck : VehicleKind.CommuterCar);
                    return;
                }
            }

            // Export truck dispatch if ExportGoods > 0 and CargoTerminal exists
            if (cargos.Count > 0 && factories.Count > 0 && CitySimulationManager.Instance != null &&
                CitySimulationManager.Instance.ExportGoods > 0 && Random.value < 0.45f)
            {
                DispatchTrip(factories[Random.Range(0, factories.Count)], cargos[Random.Range(0, cargos.Count)], VehicleKind.ExportTruck);
                return;
            }

            if (origins.Count == 0 || markets.Count == 0) return;

            CityTile origin = origins[Random.Range(0, origins.Count)];
            // Bus depots + Bus stops + Metro stations + Free Bus policy reduce commuter car spawns by up to 85%!
            bool anyFreeBus = false;
            if (CitySimulationManager.Instance != null)
            {
                for (int d = 1; d <= 3; d++)
                    if (CitySimulationManager.Instance.DistrictFreeBus[d]) anyFreeBus = true;
            }
            float transitCut = Mathf.Min(0.85f, busDepots * 0.25f + busStops * 0.12f + metroStations * 0.35f + (anyFreeBus ? 0.10f : 0f));
            if (origin.Zone == ZoneType.Residential && transitCut > 0f && Random.value < transitCut)
                return;

            CityTile dest = markets[Random.Range(0, markets.Count)];
            VehicleKind kind = origin.Zone == ZoneType.FarmPlot ? VehicleKind.CargoTruck : VehicleKind.CommuterCar;
            DispatchTrip(origin, dest, kind);
        }

        private void TryDispatchServiceVehicles()
        {
            List<CityTile> fireStations = new List<CityTile>();
            List<CityTile> clinics = new List<CityTile>();
            List<CityTile> policeStations = new List<CityTile>();
            List<CityTile> cemeteries = new List<CityTile>();
            List<CityTile> garbageDepots = new List<CityTile>();
            List<CityTile> busDepots = new List<CityTile>();
            List<CityTile> busStops = new List<CityTile>();
            List<CityTile> fires = new List<CityTile>();
            List<CityTile> sick = new List<CityTile>();
            List<CityTile> crimes = new List<CityTile>();
            List<CityTile> dead = new List<CityTile>();
            List<CityTile> trashy = new List<CityTile>();
            List<CityTile> res = new List<CityTile>();
            bool hasHospital = false;

            foreach (var t in CityGridManager.Instance.AllTiles())
            {
                if (t.Zone == ZoneType.FireStation) fireStations.Add(t);
                else if (t.Zone == ZoneType.Clinic) clinics.Add(t);
                else if (t.Zone == ZoneType.Hospital) { clinics.Add(t); hasHospital = true; }
                else if (t.Zone == ZoneType.PoliceStation) policeStations.Add(t);
                else if (t.Zone == ZoneType.Cemetery || t.Zone == ZoneType.Crematorium) cemeteries.Add(t);
                else if (t.Zone == ZoneType.Landfill || t.Zone == ZoneType.CompostPlant) garbageDepots.Add(t);
                else if (t.Zone == ZoneType.BusDepot) busDepots.Add(t);
                else if (t.Zone == ZoneType.BusStop) busStops.Add(t);

                if (t.IsOnFire) fires.Add(t);
                if (t.IsSick) sick.Add(t);
                if (t.CrimeLevel > 35f) crimes.Add(t);
                if (t.HasDeceased) dead.Add(t);
                if (t.GarbageLevel > 25f) trashy.Add(t);
                if (t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket) res.Add(t);
            }

            if (fireStations.Count > 0 && fires.Count > 0)
                DispatchTrip(fireStations[Random.Range(0, fireStations.Count)], fires[0], VehicleKind.FireTruck, fires[0]);
            if (clinics.Count > 0 && sick.Count > 0)
            {
                DispatchTrip(clinics[Random.Range(0, clinics.Count)], sick[0], VehicleKind.Ambulance, sick[0]);
                if (hasHospital && sick.Count > 1)
                    DispatchTrip(clinics[Random.Range(0, clinics.Count)], sick[1], VehicleKind.Ambulance, sick[1]);
            }
            if (policeStations.Count > 0 && crimes.Count > 0)
                DispatchTrip(policeStations[Random.Range(0, policeStations.Count)], crimes[0], VehicleKind.PoliceCar, crimes[0]);
            if (cemeteries.Count > 0 && dead.Count > 0)
                DispatchTrip(cemeteries[Random.Range(0, cemeteries.Count)], dead[0], VehicleKind.Hearse, dead[0]);
            if (garbageDepots.Count > 0 && trashy.Count > 0)
            {
                var target = trashy[Random.Range(0, trashy.Count)];
                DispatchTrip(garbageDepots[Random.Range(0, garbageDepots.Count)], target, VehicleKind.GarbageTruck, target);
            }
            if (busStops.Count >= 2 && Random.value < 0.7f)
            {
                var a = busStops[Random.Range(0, busStops.Count)];
                var b = busStops[Random.Range(0, busStops.Count)];
                if (a != b) DispatchTrip(a, b, VehicleKind.CityBus);
            }
            else if (busDepots.Count > 0 && res.Count > 0 && Random.value < 0.6f)
                DispatchTrip(busDepots[Random.Range(0, busDepots.Count)], res[Random.Range(0, res.Count)], VehicleKind.CityBus);
        }

        private void DispatchTrip(CityTile origin, CityTile dest, VehicleKind kind, CityTile targetBuilding = null)
        {
            CityTile startRoad = FindAdjacentRoad(origin);
            CityTile endRoad = FindAdjacentRoad(dest);
            if (startRoad == null || endRoad == null) return;

            List<CityTile> path = FindRoadPathBFS(startRoad, endRoad);
            if (path == null || path.Count < 2) return;

            var cat = CityPrefabCatalog.Instance;
            GameObject go = null;

            switch (kind)
            {
                case VehicleKind.CargoTruck:
                case VehicleKind.ExportTruck:
                    go = CityAssetLoader.SpawnModel(cat?.CargoTruck, "Models/vehicle_truck", transform, Vector3.zero);
                    break;
                case VehicleKind.GarbageTruck:
                    go = CityAssetLoader.SpawnModel(cat?.GarbageTruck, "Models/vehicle_garbage", transform, Vector3.zero);
                    break;
                case VehicleKind.FireTruck:
                    go = CityAssetLoader.SpawnModel(cat?.FireTruck, "Models/vehicle_fire", transform, Vector3.zero);
                    break;
                case VehicleKind.Ambulance:
                    go = CityAssetLoader.SpawnModel(cat?.Ambulance, "Models/vehicle_ambulance", transform, Vector3.zero);
                    break;
                case VehicleKind.PoliceCar:
                    go = CityAssetLoader.SpawnModel(cat?.PoliceCar, "Models/vehicle_police", transform, Vector3.zero);
                    break;
                case VehicleKind.Hearse:
                    go = CityAssetLoader.SpawnModel(cat?.Hearse, "Models/vehicle_hearse", transform, Vector3.zero);
                    break;
                case VehicleKind.CityBus:
                    go = CityAssetLoader.SpawnModel(cat?.CityBus, "Models/vehicle_bus", transform, Vector3.zero);
                    break;
                default:
                    Color[] carColors = {
                        new Color(0.24f, 0.72f, 0.96f),
                        new Color(0.95f, 0.32f, 0.32f),
                        new Color(0.30f, 0.85f, 0.56f),
                        new Color(0.98f, 0.82f, 0.24f),
                        new Color(0.94f, 0.95f, 0.98f)
                    };
                    go = CityAssetLoader.SpawnModel(cat?.CommuterCar, "Models/vehicle_car", transform, Vector3.zero, 0f, carColors[Random.Range(0, carColors.Length)]);
                    break;
            }

            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(transform);
                go.transform.localScale = new Vector3(0.4f, 0.3f, 0.7f);
                Destroy(go.GetComponent<Collider>());
            }
            go.name = kind.ToString() + "3D";

            var vehicle = go.AddComponent<TrafficVehicle>();
            vehicle.Init(kind, path, targetBuilding);
            _activeVehicles.Add(vehicle);
        }

        private CityTile FindAdjacentRoad(CityTile tile)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = CityGridManager.Instance.GetTile(tile.GridPos.x + d.x, tile.GridPos.y + d.y);
                if (n != null && n.IsRoad) return n;
            }
            return null;
        }

        private List<CityTile> FindRoadPathBFS(CityTile start, CityTile goal)
        {
            var queue = new Queue<CityTile>();
            var cameFrom = new Dictionary<CityTile, CityTile>();
            queue.Enqueue(start);
            cameFrom[start] = null;

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (cur == goal) break;

                foreach (var d in dirs)
                {
                    if (cur.Zone == ZoneType.OneWayRoad && d != cur.OneWayDir) continue;
                    var next = CityGridManager.Instance.GetTile(cur.GridPos.x + d.x, cur.GridPos.y + d.y);
                    if (next != null && next.IsRoad && !cameFrom.ContainsKey(next))
                    {
                        cameFrom[next] = cur;
                        queue.Enqueue(next);
                    }
                }
            }

            if (!cameFrom.ContainsKey(goal)) return null;

            var path = new List<CityTile>();
            CityTile step = goal;
            while (step != null)
            {
                path.Add(step);
                step = cameFrom[step];
            }
            path.Reverse();
            return path;
        }

        private void UpdateCityMetrics()
        {
            var sim = CitySimulationManager.Instance;
            float pMult = sim != null ? Mathf.Clamp(sim.PowerBudget / 100f, 0.5f, 1.5f) : 1f;
            float wMult = sim != null ? Mathf.Clamp(sim.WaterBudget / 100f, 0.5f, 1.5f) : 1f;

            int pop = 0, pProd = 0, pUse = 0, wProd = 0, wUse = 0, farms = 0, markets = 0, houses = 0, metroStations = 0, offices = 0;
            foreach (var t in CityGridManager.Instance.AllTiles())
            {
                if (t.IsAbandoned) continue;
                if (t.Zone == ZoneType.Residential) { houses++; pop += t.Level * 14; pUse += t.Level * 2; wUse += t.Level; }
                else if (t.Zone == ZoneType.FarmPlot) { farms++; pUse += 1; wUse += 1; }
                else if (t.Zone == ZoneType.AgriMarket) { markets++; pUse += 3; wUse += 2; }
                else if (t.Zone == ZoneType.OfficeBuilding) { offices++; pUse += 3; wUse += 1; }
                else if (t.Zone == ZoneType.FoodFactory) { pUse += 4; wUse += 3; }
                else if (t.Zone == ZoneType.CargoTerminal) { pUse += 3; }
                else if (t.Zone == ZoneType.FireStation) { pUse += 2; wUse += 1; }
                else if (t.Zone == ZoneType.Clinic) { pUse += 3; wUse += 2; }
                else if (t.Zone == ZoneType.AgriUniversity) { pUse += 4; wUse += 3; }
                else if (t.Zone == ZoneType.MetroStation) { metroStations++; pUse += 3; }
                else if (t.Zone == ZoneType.WindTurbine) { pProd += Mathf.RoundToInt((t.Terrain == TerrainKind.Hill ? 22 : 14) * pMult); }
                else if (t.Zone == ZoneType.HydroDam) { pProd += Mathf.RoundToInt(48 * pMult); }
                else if (t.Zone == ZoneType.NuclearPlant) { pProd += Mathf.RoundToInt(95 * pMult); }
                else if (t.Zone == ZoneType.WaterTower) { wProd += Mathf.RoundToInt(14 * wMult); pUse += 2; }
                else if (t.Zone == ZoneType.WaterPump) { wProd += Mathf.RoundToInt(28 * wMult); pUse += 3; }
            }

            if (sim != null)
            {
                sim.MetroCount = metroStations;
                sim.OfficeCount = offices;
            }

            int stuck = 0;
            foreach (var v in _activeVehicles)
                if (v != null && v.IsStuckInTraffic) stuck++;

            float flow = _activeVehicles.Count == 0 ? 100f : Mathf.Clamp(100f - (stuck / (float)_activeVehicles.Count) * 100f, 10f, 100f);
            sim?.UpdateCityMetrics(pop, flow, pProd, pUse, wProd, wUse, farms, markets, houses);
        }
    }
}
