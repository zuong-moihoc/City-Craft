#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.EditorTools
{
    [InitializeOnLoad]
    public static class AssetStoreAutoWirer
    {
        private const string ProfilePath = "Assets/Resources/CityPrefabProfile.asset";

        static AssetStoreAutoWirer()
        {
            EditorApplication.delayCall += () => AutoWire(silent: true);
        }

        [MenuItem("AgriSkyline/Auto-Wire Asset Store Prefabs")]
        public static void AutoWireMenu() => AutoWire(silent: false);

        public static void AutoWire(bool silent)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var prof = AssetDatabase.LoadAssetAtPath<CityPrefabProfile>(ProfilePath);
            bool created = false;
            if (prof == null)
            {
                prof = ScriptableObject.CreateInstance<CityPrefabProfile>();
                AssetDatabase.CreateAsset(prof, ProfilePath);
                created = true;
            }

            int wired = 0;
            wired += SetIfFound(ref prof.CropStage1Sprout, "Assets/Pandazole_Ultimate_Pack/Pandazole Farm Ranch Pack/Prefabs/Env_FarmLand_02.prefab");
            wired += SetIfFound(ref prof.CropStage2Growing, "Assets/Pandazole_Ultimate_Pack/Pandazole Farm Ranch Pack/Prefabs/Env_FarmLand_04.prefab");
            wired += SetIfFound(ref prof.CropStage3Ripe, "Assets/Pandazole_Ultimate_Pack/Pandazole Farm Ranch Pack/Prefabs/Env_FarmLand_06_Watered.prefab");

            wired += SetIfFound(ref prof.HouseLv1Cottage, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_House_01_color01.prefab");
            wired += SetIfFound(ref prof.HouseLv2Apartment, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_Residential_color01.prefab");
            wired += SetIfFound(ref prof.HouseLv3Skyscraper, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building Sky_big_color01.prefab");

            wired += SetIfFound(ref prof.AgriMarket, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_Super Market.prefab");
            wired += SetIfFound(ref prof.OfficeTower, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building Sky_small_color01.prefab");
            wired += SetIfFound(ref prof.TouristHotel, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_Restaurant.prefab");
            wired += SetIfFound(ref prof.CityPark, "Assets/SimplePoly City - Low Poly Assets/Prefab/Natures/Natures_Grass Tile.prefab");
            wired += SetIfFound(ref prof.WindTurbine, "Assets/SimplePoly City - Low Poly Assets/Prefab/Props/Props_Windmill.prefab");
            wired += SetIfFound(ref prof.WaterTower, "Assets/Aletheia/Prefabs/water_tank_01.prefab");
            wired += SetIfFound(ref prof.ForestTrees, "Assets/SimpleNaturePack/Prefabs/Tree_01.prefab");

            wired += SetIfFound(ref prof.AgriSilo, "Assets/Pandazole_Ultimate_Pack/Pandazole Farm Ranch Pack/Prefabs/Bld_Silo_01.prefab");
            wired += SetIfFound(ref prof.FoodFactory, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_Factory.prefab");
            wired += SetIfFound(ref prof.BusStop, "Assets/SimplePoly City - Low Poly Assets/Prefab/Props/Props_Bus Stop.prefab");

            wired += SetIfFound(ref prof.FireStation, "Assets/Kenney/CityKitCommercial/building-a.fbx");
            wired += SetIfFound(ref prof.Clinic, "Assets/SimplePoly City - Low Poly Assets/Prefab/Buildings/Building_Drug Store.prefab");
            wired += SetIfFound(ref prof.Hospital, "Assets/Kenney/CityKitCommercial/building-c.fbx");
            wired += SetIfFound(ref prof.PoliceStation, "Assets/Kenney/CityKitCommercial/building-d.fbx");
            wired += SetIfFound(ref prof.Cemetery, "Assets/Kenney/GraveyardKit/crypt-large.fbx");
            wired += SetIfFound(ref prof.Crematorium, "Assets/Kenney/GraveyardKit/crypt-a.fbx");
            wired += SetIfFound(ref prof.ElementarySchool, "Assets/Kenney/CityKitSuburban/building-type-a.fbx");
            wired += SetIfFound(ref prof.HighSchool, "Assets/Kenney/CityKitCommercial/building-e.fbx");
            wired += SetIfFound(ref prof.AgriUniversity, "Assets/Kenney/CityKitCommercial/building-f.fbx");
            wired += SetIfFound(ref prof.Roundabout, "Assets/Kenney/CityKitRoads/road-roundabout.fbx");
            wired += SetIfFound(ref prof.BusDepot, "Assets/Kenney/CityKitCommercial/building-g.fbx");

            wired += SetIfFound(ref prof.Substation, "Assets/Kenney/CityKitIndustrial/building-a.fbx");
            wired += SetIfFound(ref prof.WaterPump, "Assets/Kenney/CityKitIndustrial/building-c.fbx");
            wired += SetIfFound(ref prof.SewageOutlet, "Assets/Kenney/CityKitIndustrial/building-d.fbx");
            wired += SetIfFound(ref prof.WaterTreatment, "Assets/Kenney/CityKitIndustrial/detail-tank-large.fbx");
            wired += SetIfFound(ref prof.Landfill, "Assets/Kenney/CityKitIndustrial/shipping-container-a.fbx");
            wired += SetIfFound(ref prof.CompostPlant, "Assets/Kenney/CityKitIndustrial/building-g.fbx");
            wired += SetIfFound(ref prof.CargoTerminal, "Assets/Kenney/CityKitIndustrial/building-h.fbx");
            wired += SetIfFound(ref prof.NuclearPlant, "Assets/Kenney/CityKitIndustrial/chimney-large.fbx");

            wired += SetIfFound(ref prof.TrainStation, "Assets/Kenney/CityKitCommercial/building-h.fbx");
            wired += SetIfFound(ref prof.RailTrack, "Assets/Kenney/TrainKit/track-detailed.fbx");
            wired += SetIfFound(ref prof.MetroStation, "Assets/Kenney/CityKitCommercial/building-i.fbx");
            wired += SetIfFound(ref prof.FerryPier, "Assets/Kenney/WatercraftKit/ramp-wide.fbx");
            wired += SetIfFound(ref prof.Overpass, "Assets/Kenney/CityKitRoads/road-bridge.fbx");
            wired += SetIfFound(ref prof.Underpass, "Assets/Kenney/CityKitRoads/road-slant.fbx");
            wired += SetIfFound(ref prof.SeaTunnel, "Assets/Kenney/CastleKit/wall-doorway.fbx");
            wired += SetIfFound(ref prof.Train, "Assets/Kenney/TrainKit/train-electric-bullet-a.fbx");
            wired += SetIfFound(ref prof.Ferry, "Assets/Kenney/WatercraftKit/ship-ocean-liner-small.fbx");

            wired += SetIfFound(ref prof.TollBooth, "Assets/Kenney/CityKitRoads/sign-highway-wide.fbx");
            wired += SetIfFound(ref prof.HydroDam, "Assets/Kenney/CastleKit/wall-half-modular.fbx");
            wired += SetIfFound(ref prof.QuayWall, "Assets/Kenney/CastleKit/wall.fbx");
            wired += SetIfFound(ref prof.MayorStatue, "Assets/Kenney/GraveyardKit/pillar-obelisk.fbx");
            wired += SetIfFound(ref prof.ClockTower, "Assets/Kenney/CastleKit/tower-square-top-roof-high.fbx");
            wired += SetIfFound(ref prof.FloatingMarket, "Assets/Kenney/WatercraftKit/boat-house-a.fbx");

            wired += SetIfFound(ref prof.CargoTruck, "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels/Vehicle_Truck_color01.prefab");
            wired += SetIfFound(ref prof.CommuterCar, "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels/Vehicle_Car_color01.prefab");
            wired += SetIfFound(ref prof.Ambulance, "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels/Vehicle_Ambulance.prefab");
            wired += SetIfFound(ref prof.PoliceCar, "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels/Vehicle_Police Car.prefab");
            wired += SetIfFound(ref prof.CityBus, "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels/Vehicle_Bus_color01.prefab");
            wired += SetIfFound(ref prof.FireTruck, "Assets/Kenney/CarKit/firetruck.fbx");
            wired += SetIfFound(ref prof.GarbageTruck, "Assets/Kenney/CarKit/garbage-truck.fbx");
            wired += SetIfFound(ref prof.Hearse, "Assets/Kenney/CarKit/suv-luxury.fbx");

            if (created || wired > 0)
            {
                EditorUtility.SetDirty(prof);
                AssetDatabase.SaveAssets();
            }

            if (!silent)
                Debug.Log($"[AgriSkyline] Auto-wired {wired} Asset Store prefabs into {ProfilePath}!");
        }

        private static int SetIfFound(ref GameObject slot, string assetPath)
        {
            if (slot != null) return 0;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null) return 0;
            slot = go;
            return 1;
        }
    }
}
#endif
