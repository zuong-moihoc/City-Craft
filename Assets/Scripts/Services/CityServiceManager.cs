using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Services
{
    /// <summary>
    /// Cities: Skylines Municipal Services, Garbage, Composting, Education, Fires, Health & Land Value:
    /// - Residential/Market/Factory tiles accumulate Garbage; Garbage Trucks collect it (affected by Traffic!).
    /// - CompostPlant converts garbage into Fertilizer boosting nearby farms by +40%.
    /// - FireStation extinguishes fires via Fire Engines; Clinic heals sickness via Ambulances.
    /// - AgriUniversity raises EducationLevel (unlocks Lv.3 Skyscrapers & boosts Factory efficiency).
    /// - Computes per-tile LandValue for realistic urban growth.
    /// </summary>
    public class CityServiceManager : MonoBehaviour
    {
        public static CityServiceManager Instance { get; private set; }

        public float AverageGarbage { get; private set; }
        public float EducationLevel { get; private set; }
        public float AverageLandValue { get; private set; }
        public int ActiveFires { get; private set; }
        public int SickBuildings { get; private set; }
        public float AverageCrime { get; private set; }
        public int DeathsWaiting { get; private set; }
        public float AvgGroundPollution { get; private set; }
        public float AvgNoisePollution { get; private set; }
        public int GarbageCapacity { get; private set; }

        private float _simTimer;
        private float _eventTimer;
        private GameObject _alertRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void Update()
        {
            if (CityGridManager.Instance == null || CitySimulationManager.Instance == null) return;
            float dt = Time.deltaTime * CitySimulationManager.Instance.EffectiveSpeed;
            if (dt <= 0f) return;

            _simTimer += dt;
            if (_simTimer >= 2.0f)
            {
                _simTimer = 0f;
                StepServices(2.0f);
            }

            _eventTimer += dt;
            if (_eventTimer >= 18f)
            {
                _eventTimer = 0f;
                MaybeTriggerFireOrSickness();
            }
        }

        private void StepServices(float dt)
        {
            var grid = CityGridManager.Instance;
            var sim = CitySimulationManager.Instance;

            List<CityTile> fireStations = new List<CityTile>();
            List<CityTile> clinics = new List<CityTile>();
            List<CityTile> hospitals = new List<CityTile>();
            List<CityTile> policeStations = new List<CityTile>();
            List<CityTile> cemeteries = new List<CityTile>();
            List<CityTile> compostPlants = new List<CityTile>();
            List<CityTile> elementarySchools = new List<CityTile>();
            List<CityTile> highSchools = new List<CityTile>();
            List<CityTile> universities = new List<CityTile>();
            List<CityTile> hotels = new List<CityTile>();
            List<CityTile> parks = new List<CityTile>();
            List<CityTile> metroStations = new List<CityTile>();
            List<CityTile> abandoned = new List<CityTile>();
            List<CityTile> polluters = new List<CityTile>();
            List<CityTile> noisy = new List<CityTile>();
            int landfills = 0;
            int airports = 0, trainStations = 0, ferryPiers = 0, floatingMarkets = 0, pagodas = 0, clockTowers = 0, mayorStatues = 0;

            foreach (var t in grid.AllTiles())
            {
                if (t.Zone == ZoneType.FireStation) fireStations.Add(t);
                else if (t.Zone == ZoneType.Clinic) clinics.Add(t);
                else if (t.Zone == ZoneType.Hospital) { hospitals.Add(t); clinics.Add(t); }
                else if (t.Zone == ZoneType.PoliceStation) policeStations.Add(t);
                else if (t.Zone == ZoneType.Cemetery || t.Zone == ZoneType.Crematorium) cemeteries.Add(t);
                else if (t.Zone == ZoneType.CompostPlant) compostPlants.Add(t);
                else if (t.Zone == ZoneType.Landfill) { landfills++; polluters.Add(t); }
                else if (t.Zone == ZoneType.ElementarySchool) elementarySchools.Add(t);
                else if (t.Zone == ZoneType.HighSchool) highSchools.Add(t);
                else if (t.Zone == ZoneType.AgriUniversity) universities.Add(t);
                else if (t.Zone == ZoneType.TouristHotel) hotels.Add(t);
                else if (t.Zone == ZoneType.Park) parks.Add(t);
                else if (t.Zone == ZoneType.MetroStation) metroStations.Add(t);
                else if (t.Zone == ZoneType.Airport) airports++;
                else if (t.Zone == ZoneType.TrainStation) trainStations++;
                else if (t.Zone == ZoneType.FerryPier) ferryPiers++;
                else if (t.Zone == ZoneType.FloatingMarket) floatingMarkets++;
                else if (t.Zone == ZoneType.Pagoda) pagodas++;
                else if (t.Zone == ZoneType.ClockTower) clockTowers++;
                else if (t.Zone == ZoneType.MayorStatue) mayorStatues++;
                if (t.IsAbandoned) abandoned.Add(t);

                if (t.Zone == ZoneType.FoodFactory || t.Zone == ZoneType.CargoTerminal)
                {
                    polluters.Add(t);
                    noisy.Add(t);
                }
                else if (t.Zone == ZoneType.HighwayRoad || t.Zone == ZoneType.AvenueRoad)
                {
                    noisy.Add(t);
                }
            }

            GarbageCapacity = landfills * 30 + compostPlants.Count * 45;

            float totalGarbage = 0f;
            int garbageTiles = 0;
            float totalLandVal = 0f;
            int valTiles = 0;
            float totalCrime = 0f;
            float totalGPol = 0f;
            float totalNPol = 0f;
            int fires = 0;
            int sick = 0;
            int dead = 0;

            foreach (var t in grid.AllTiles())
            {
                // Ground Pollution & Noise Pollution calculation
                float gPol = 0f;
                foreach (var p in polluters)
                {
                    float dSq = (t.GridPos - p.GridPos).sqrMagnitude;
                    if (dSq <= 12f) gPol = Mathf.Max(gPol, Mathf.Lerp(85f, 15f, dSq / 12f));
                }
                t.GroundPollution = gPol;

                float nPol = 0f;
                foreach (var nz in noisy)
                {
                    float dSq = (t.GridPos - nz.GridPos).sqrMagnitude;
                    if (dSq <= 9f) nPol = Mathf.Max(nPol, Mathf.Lerp(70f, 10f, dSq / 9f));
                }
                t.NoisePollution = nPol;

                // Garbage generation on occupied urban buildings (reduced by District Eco Recycling!)
                if (t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket || t.Zone == ZoneType.FoodFactory)
                {
                    float ecoMult = (t.DistrictId > 0 && t.DistrictId < sim.DistrictEcoRecycle.Length && sim.DistrictEcoRecycle[t.DistrictId]) ? 0.65f : 1.0f;
                    float rate = (t.Zone == ZoneType.Residential ? (1.1f * t.Level) : (t.Zone == ZoneType.FoodFactory ? 2.6f : 1.8f)) * ecoMult;
                    t.GarbageLevel = Mathf.Clamp(t.GarbageLevel + rate * dt * 0.4f, 0f, 100f);
                    totalGarbage += t.GarbageLevel;
                    garbageTiles++;

                    // Crime grows unless near a Police Station
                    bool hasPolice = false;
                    foreach (var ps in policeStations) if ((t.GridPos - ps.GridPos).sqrMagnitude <= 20) { hasPolice = true; break; }
                    float cRate = hasPolice ? -1.4f : 0.45f;
                    t.CrimeLevel = Mathf.Clamp(t.CrimeLevel + cRate * dt, 0f, 100f);
                    totalCrime += t.CrimeLevel;

                    totalGPol += gPol;
                    totalNPol += nPol;
                }
                else
                {
                    t.GarbageLevel = 0f;
                    t.CrimeLevel = 0f;
                }

                // Compost fertilizer check (radius 4)
                bool hasCompost = false;
                foreach (var cp in compostPlants)
                {
                    if ((t.GridPos - cp.GridPos).sqrMagnitude <= 16) { hasCompost = true; break; }
                }
                t.HasCompostBoost = hasCompost;

                // Land value calculation (0..100) including Ground & Noise pollution!
                if (t.Zone == ZoneType.Residential || t.Zone == ZoneType.AgriMarket)
                {
                    float lv = 42f;
                    foreach (var pk in parks) if ((t.GridPos - pk.GridPos).sqrMagnitude <= 9) lv += 16f;
                    foreach (var cl in clinics) if ((t.GridPos - cl.GridPos).sqrMagnitude <= 16) lv += 12f;
                    foreach (var hs in hospitals) if ((t.GridPos - hs.GridPos).sqrMagnitude <= 49) { lv += 18f; break; }
                    foreach (var fs in fireStations) if ((t.GridPos - fs.GridPos).sqrMagnitude <= 16) lv += 10f;
                    foreach (var ps in policeStations) if ((t.GridPos - ps.GridPos).sqrMagnitude <= 16) lv += 10f;
                    foreach (var el in elementarySchools) if ((t.GridPos - el.GridPos).sqrMagnitude <= 16) { lv += 8f; break; }
                    foreach (var hi in highSchools) if ((t.GridPos - hi.GridPos).sqrMagnitude <= 25) { lv += 12f; break; }
                    foreach (var uni in universities) if ((t.GridPos - uni.GridPos).sqrMagnitude <= 25) lv += 15f;
                    foreach (var ht in hotels) if ((t.GridPos - ht.GridPos).sqrMagnitude <= 16) { lv += 8f; break; }
                    foreach (var ms in metroStations) if ((t.GridPos - ms.GridPos).sqrMagnitude <= 16) { lv += 14f; break; }
                    foreach (var ab in abandoned) if ((t.GridPos - ab.GridPos).sqrMagnitude <= 9) { lv -= 20f; break; }
                    if (t.HasQuayWall) lv += 10f;
                    if (t.HasCleanWater) lv += 10f;
                    lv -= t.GarbageLevel * 0.30f;
                    lv -= gPol * 0.35f;
                    lv -= nPol * 0.20f;
                    lv -= t.CrimeLevel * 0.25f;
                    if (sim.WaterPollutionPercent > 30f) lv -= 15f;
                    t.LandValue = Mathf.Clamp(lv, 10f, 100f);
                    totalLandVal += t.LandValue;
                    valTiles++;
                }

                if (t.IsOnFire) fires++;
                if (t.IsSick) sick++;
                if (t.HasDeceased) dead++;
            }

            AverageGarbage = garbageTiles > 0 ? totalGarbage / garbageTiles : 0f;
            AverageCrime = garbageTiles > 0 ? totalCrime / garbageTiles : 0f;
            AvgGroundPollution = garbageTiles > 0 ? totalGPol / garbageTiles : 0f;
            AvgNoisePollution = garbageTiles > 0 ? totalNPol / garbageTiles : 0f;
            AverageLandValue = valTiles > 0 ? totalLandVal / valTiles : 50f;
            EducationLevel = Mathf.Clamp(18f + elementarySchools.Count * 16f + highSchools.Count * 22f + universities.Count * 28f, 0f, 100f);

            int tourists = airports * 28 + trainStations * 18 + ferryPiers * 12 + floatingMarkets * 14 +
                           pagodas * 16 + clockTowers * 10 + mayorStatues * 8 + hotels.Count * 15;
            bool hasTourismSpec = false;
            for (int d = 1; d <= 3; d++)
                if (sim.DistrictSpec[d] == 2) hasTourismSpec = true;
            if (hasTourismSpec) tourists = Mathf.RoundToInt(tourists * 1.35f);
            sim.TouristCount = tourists;
            sim.TourismIncome = tourists * 4 + hotels.Count * 45;
            ActiveFires = fires;
            SickBuildings = sick;
            DeathsWaiting = dead;

            sim.AverageGarbage = AverageGarbage;
            sim.CrimeRate = AverageCrime;
            sim.DeathsWaiting = dead;
            sim.AvgGroundPollution = AvgGroundPollution;
            sim.AvgNoisePollution = AvgNoisePollution;
            sim.EducationLevel = EducationLevel;
            sim.AverageLandValue = AverageLandValue;
            sim.ActiveFires = fires;
            sim.SickCount = sick;

            RebuildAlertBeacons(grid);
        }

        private void MaybeTriggerFireOrSickness()
        {
            var grid = CityGridManager.Instance;
            var sim = CitySimulationManager.Instance;
            if (grid == null || sim == null) return;

            List<CityTile> targets = new List<CityTile>();
            foreach (var t in grid.AllTiles())
                if (t.Zone == ZoneType.Residential || t.Zone == ZoneType.FoodFactory || t.Zone == ZoneType.AgriMarket)
                    targets.Add(t);

            if (targets.Count == 0) return;

            // Chance of fire (reduced if FireStations exist)
            if (ActiveFires < 2 && Random.value < 0.28f)
            {
                var pick = targets[Random.Range(0, targets.Count)];
                if (!pick.IsOnFire)
                {
                    pick.IsOnFire = true;
                    sim.Notify($"CẢNH BÁO CHÁY tại ({pick.GridPos.x}, {pick.GridPos.y})! Xây Trạm Cứu Hỏa để điều xe dập lửa!");
                }
            }

            // Sickness triggered by water pollution, ground pollution, or heavy garbage!
            if (SickBuildings < 3 && (sim.WaterPollutionPercent > 35f || AverageGarbage > 55f || AvgGroundPollution > 45f))
            {
                var pick = targets[Random.Range(0, targets.Count)];
                if (!pick.IsSick)
                {
                    pick.IsSick = true;
                    sim.ModifyApproval(-2.5f);
                    sim.Notify($"Dịch bệnh tại ({pick.GridPos.x}, {pick.GridPos.y}) do Ô nhiễm nước/đất/rác thải!");
                }
            }

            // Citizen Lifecycle / Death Wave event (requires Cemetery & Hearses!)
            if (DeathsWaiting < 3 && sim.Population >= 120 && Random.value < 0.25f)
            {
                var homes = targets.FindAll(t => t.Zone == ZoneType.Residential);
                if (homes.Count > 0)
                {
                    var pick = homes[Random.Range(0, homes.Count)];
                    if (!pick.HasDeceased)
                    {
                        pick.HasDeceased = true;
                        sim.ModifyApproval(-1.5f);
                        sim.Notify($"Có cư dân qua đời tại ({pick.GridPos.x}, {pick.GridPos.y})! Xây Nghĩa Trang để điều Xe Tang.");
                    }
                }
            }
        }

        public void RebuildAlertBeacons(CityGridManager grid)
        {
            // Replaced by crisp billboarded Cities: Skylines icon bubbles in BuildingAlertIconManager!
            if (_alertRoot != null) { Destroy(_alertRoot); _alertRoot = null; }
        }
    }
}
