using System;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;

namespace AgriSkyline3D.Core
{
    /// <summary>
    /// Cities: Skylines Population Milestones:
    /// Progressively unlocks advanced roads, utilities, services & export infrastructure
    /// so new planners aren't overwhelmed on day one.
    /// </summary>
    public static class MilestoneSystem
    {
        public static readonly (int pop, string title, int reward)[] Tiers =
        {
            (0,   "Thôn Nông Nghiệp (Bậc 1)", 0),
            (80,  "Thị Trấn Nhỏ (Bậc 2)",     2000),
            (180, "Đô Thị Mới (Bậc 3)",       4500),
            (320, "Thành Phố Vệ Tinh (Bậc 4)",8000),
            (500, "Siêu Đô Thị Xanh (Bậc 5)", 15000),
        };

        public static bool UnlockAllBypass = false;

        public static int GetRequiredPop(ZoneType z)
        {
            if (UnlockAllBypass) return 0;
            switch (z)
            {
                // Tier 1 (Starter: always available)
                case ZoneType.DirtRoad:
                case ZoneType.SmallRoad:
                case ZoneType.Bridge:
                case ZoneType.ZoneODT:
                case ZoneType.ZoneCNN:
                case ZoneType.ZoneClear:
                case ZoneType.FarmPlot:
                case ZoneType.Residential:
                case ZoneType.WindTurbine:
                case ZoneType.PowerLine:
                case ZoneType.LowVoltageLine:
                case ZoneType.Substation:
                case ZoneType.WaterTower:
                case ZoneType.WaterPipe:
                case ZoneType.IrrigationCanal:
                case ZoneType.Park:
                case ZoneType.PlantForest:
                case ZoneType.EmptyGrass:
                case ZoneType.MoveItTool:
                    return 0;

                // Tier 2 (80 pop)
                case ZoneType.ZoneSH:
                case ZoneType.ZoneTMDV:
                case ZoneType.AgriMarket:
                case ZoneType.AgriSilo:
                case ZoneType.WaterPump:
                case ZoneType.SewageOutlet:
                case ZoneType.Landfill:
                case ZoneType.TrafficLightToggle:
                case ZoneType.StopSignToggle:
                case ZoneType.TollBooth:
                case ZoneType.ElementarySchool:
                case ZoneType.BusStop:
                    return 80;

                // Tier 3 (180 pop)
                case ZoneType.AvenueRoad:
                case ZoneType.OneWayRoad:
                case ZoneType.Roundabout:
                case ZoneType.ZoneKCN:
                case ZoneType.ZoneODTHigh:
                case ZoneType.ZoneOffice:
                case ZoneType.FoodFactory:
                case ZoneType.FireStation:
                case ZoneType.Clinic:
                case ZoneType.PoliceStation:
                case ZoneType.HydroDam:
                case ZoneType.QuayWall:
                case ZoneType.TerraformRaise:
                case ZoneType.TerraformLower:
                case ZoneType.HighSchool:
                case ZoneType.TouristHotel:
                    return 180;

                // Tier 4 (320 pop)
                case ZoneType.WaterTreatment:
                case ZoneType.CompostPlant:
                case ZoneType.Cemetery:
                case ZoneType.BusDepot:
                case ZoneType.AgriUniversity:
                case ZoneType.FerryPier:
                case ZoneType.Overpass:
                case ZoneType.Underpass:
                case ZoneType.Hospital:
                case ZoneType.Crematorium:
                    return 320;

                // Tier 5 (500 pop)
                case ZoneType.HighwayRoad:
                case ZoneType.CargoTerminal:
                case ZoneType.TrainStation:
                case ZoneType.RailTrack:
                case ZoneType.MetroStation:
                case ZoneType.SeaTunnel:
                case ZoneType.SubmarineDock:
                case ZoneType.Airport:
                case ZoneType.NuclearPlant:
                    return 500;

                default:
                    return 0;
            }
        }

        public static bool IsUnlocked(ZoneType z)
        {
            if (UnlockAllBypass) return true;
            int pop = CitySimulationManager.Instance != null ? CitySimulationManager.Instance.Population : 0;
            return pop >= GetRequiredPop(z);
        }

        public static int GetTierIndex(int pop)
        {
            int idx = 0;
            for (int i = 0; i < Tiers.Length; i++)
                if (pop >= Tiers[i].pop) idx = i;
            return idx;
        }
    }
}
