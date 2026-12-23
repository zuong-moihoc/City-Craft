using UnityEngine;

namespace AgriSkyline3D.Visuals
{
    /// <summary>
    /// Commercial Asset Plug-and-Play Catalog:
    /// Attach this to Bootstrap (or leave empty to use the built-in Low-Poly 3D OBJ pack).
    /// Drag any Kenney / Quaternius / Synty POLYGON prefabs into these slots to swap visuals instantly!
    /// </summary>
    public class CityPrefabCatalog : MonoBehaviour
    {
        public static CityPrefabCatalog Instance { get; private set; }

        [Header("2-Lane Roads (Default Orientation: North +Z / West -X for Corner)")]
        public GameObject RoadStraight;
        public GameObject RoadCorner;
        public GameObject RoadTJunction;
        public GameObject RoadCross;
        public GameObject RoadEnd;

        [Header("4-Lane Avenues")]
        public GameObject AvenueStraight;
        public GameObject AvenueCorner;
        public GameObject AvenueTJunction;
        public GameObject AvenueCross;
        public GameObject AvenueEnd;

        [Header("River Bridges")]
        public GameObject BridgeWooden;
        public GameObject BridgeSteel2Lane;
        public GameObject BridgeArch4Lane;

        [Header("Agriculture (3 Growth Stages)")]
        public GameObject CropStage1Sprout;
        public GameObject CropStage2Growing;
        public GameObject CropStage3Ripe;

        [Header("Residential Evolution (Lv.1 -> Lv.2 -> Lv.3 Skyscraper)")]
        public GameObject HouseLv1Cottage;
        public GameObject HouseLv2Apartment;
        public GameObject HouseLv3Skyscraper;

        [Header("Commercial, Utilities & Parks")]
        public GameObject AgriMarket;
        public GameObject CityPark;
        public GameObject WindTurbine;
        public GameObject PowerPylon;
        public GameObject PowerPylonCorner;
        public GameObject Substation;
        public GameObject WaterTower;
        public GameObject WaterPump;
        public GameObject SewageOutlet;
        public GameObject WaterTreatment;
        public GameObject ForestTrees;
        public GameObject[] MountainPrefabs;
        public GameObject[] RockPrefabs;

        [Header("Supply Chain & Garbage")]
        public GameObject AgriSilo;
        public GameObject FoodFactory;
        public GameObject CargoTerminal;
        public GameObject Landfill;
        public GameObject CompostPlant;

        [Header("Civic Services & Transit")]
        public GameObject FireStation;
        public GameObject Clinic;
        public GameObject Hospital;
        public GameObject PoliceStation;
        public GameObject Cemetery;
        public GameObject Crematorium;
        public GameObject ElementarySchool;
        public GameObject HighSchool;
        public GameObject AgriUniversity;
        public GameObject TouristHotel;
        public GameObject Roundabout;
        public GameObject BusDepot;
        public GameObject BusStop;

        [Header("Modern Mega-Transit & Structures")]
        public GameObject Airport;
        public GameObject TrainStation;
        public GameObject RailTrack;
        public GameObject MetroStation;
        public GameObject FerryPier;
        public GameObject Overpass;
        public GameObject Underpass;
        public GameObject SeaTunnel;
        public GameObject Airplane;
        public GameObject Train;
        public GameObject Ferry;
        public GameObject Submarine;

        [Header("City Landmarks (Biểu tượng)")]
        public GameObject MayorStatue;
        public GameObject ClockTower;
        public GameObject FloatingMarket;
        public GameObject Pagoda;

        [Header("Expansion: Office, Toll, Energy & Terrain")]
        public GameObject OfficeTower;
        public GameObject TollBooth;
        public GameObject HydroDam;
        public GameObject NuclearPlant;
        public GameObject QuayWall;

        [Header("3D Traffic Vehicles (Facing +Z)")]
        public GameObject CargoTruck;
        public GameObject CommuterCar;
        public GameObject GarbageTruck;
        public GameObject FireTruck;
        public GameObject Ambulance;
        public GameObject PoliceCar;
        public GameObject Hearse;
        public GameObject CityBus;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            ApplyProfileDefaults();
        }

        private void ApplyProfileDefaults()
        {
            var prof = Resources.Load<CityPrefabProfile>("CityPrefabProfile");
            if (prof == null) return;

            if (CropStage1Sprout == null) CropStage1Sprout = prof.CropStage1Sprout;
            if (CropStage2Growing == null) CropStage2Growing = prof.CropStage2Growing;
            if (CropStage3Ripe == null) CropStage3Ripe = prof.CropStage3Ripe;

            if (HouseLv1Cottage == null) HouseLv1Cottage = prof.HouseLv1Cottage;
            if (HouseLv2Apartment == null) HouseLv2Apartment = prof.HouseLv2Apartment;
            if (HouseLv3Skyscraper == null) HouseLv3Skyscraper = prof.HouseLv3Skyscraper;

            if (AgriMarket == null) AgriMarket = prof.AgriMarket;
            if (OfficeTower == null) OfficeTower = prof.OfficeTower;
            if (TouristHotel == null) TouristHotel = prof.TouristHotel;
            if (CityPark == null) CityPark = prof.CityPark;
            if (WindTurbine == null) WindTurbine = prof.WindTurbine;
            if (WaterTower == null) WaterTower = prof.WaterTower;
            if (ForestTrees == null) ForestTrees = prof.ForestTrees;
            if ((MountainPrefabs == null || MountainPrefabs.Length == 0) && prof.MountainPrefabs != null) MountainPrefabs = prof.MountainPrefabs;
            if ((RockPrefabs == null || RockPrefabs.Length == 0) && prof.RockPrefabs != null) RockPrefabs = prof.RockPrefabs;

            if (AgriSilo == null) AgriSilo = prof.AgriSilo;
            if (FoodFactory == null) FoodFactory = prof.FoodFactory;
            if (BusStop == null) BusStop = prof.BusStop;

            if (FireStation == null) FireStation = prof.FireStation;
            if (Clinic == null) Clinic = prof.Clinic;
            if (Hospital == null) Hospital = prof.Hospital;
            if (PoliceStation == null) PoliceStation = prof.PoliceStation;
            if (Cemetery == null) Cemetery = prof.Cemetery;
            if (Crematorium == null) Crematorium = prof.Crematorium;
            if (ElementarySchool == null) ElementarySchool = prof.ElementarySchool;
            if (HighSchool == null) HighSchool = prof.HighSchool;
            if (AgriUniversity == null) AgriUniversity = prof.AgriUniversity;
            if (Roundabout == null) Roundabout = prof.Roundabout;
            if (BusDepot == null) BusDepot = prof.BusDepot;

            if (Substation == null) Substation = prof.Substation;
            if (WaterPump == null) WaterPump = prof.WaterPump;
            if (SewageOutlet == null) SewageOutlet = prof.SewageOutlet;
            if (WaterTreatment == null) WaterTreatment = prof.WaterTreatment;
            if (Landfill == null) Landfill = prof.Landfill;
            if (CompostPlant == null) CompostPlant = prof.CompostPlant;
            if (CargoTerminal == null) CargoTerminal = prof.CargoTerminal;
            if (NuclearPlant == null) NuclearPlant = prof.NuclearPlant;

            if (TrainStation == null) TrainStation = prof.TrainStation;
            if (RailTrack == null) RailTrack = prof.RailTrack;
            if (MetroStation == null) MetroStation = prof.MetroStation;
            if (FerryPier == null) FerryPier = prof.FerryPier;
            if (Overpass == null) Overpass = prof.Overpass;
            if (Underpass == null) Underpass = prof.Underpass;
            if (SeaTunnel == null) SeaTunnel = prof.SeaTunnel;
            if (Train == null) Train = prof.Train;
            if (Ferry == null) Ferry = prof.Ferry;

            if (TollBooth == null) TollBooth = prof.TollBooth;
            if (HydroDam == null) HydroDam = prof.HydroDam;
            if (QuayWall == null) QuayWall = prof.QuayWall;
            if (MayorStatue == null) MayorStatue = prof.MayorStatue;
            if (ClockTower == null) ClockTower = prof.ClockTower;
            if (FloatingMarket == null) FloatingMarket = prof.FloatingMarket;

            if (CargoTruck == null) CargoTruck = prof.CargoTruck;
            if (CommuterCar == null) CommuterCar = prof.CommuterCar;
            if (Ambulance == null) Ambulance = prof.Ambulance;
            if (PoliceCar == null) PoliceCar = prof.PoliceCar;
            if (CityBus == null) CityBus = prof.CityBus;
            if (FireTruck == null) FireTruck = prof.FireTruck;
            if (GarbageTruck == null) GarbageTruck = prof.GarbageTruck;
            if (Hearse == null) Hearse = prof.Hearse;
        }
    }
}
