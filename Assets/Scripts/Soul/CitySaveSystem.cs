using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Power;
using AgriSkyline3D.Roads;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Soul
{
    [Serializable]
    public class SavedTileRecord
    {
        public int x;
        public int y;
        public int zoneInt;
        public int landUseInt;
        public int level;
        public int ownerInt;
        public int districtId;
        public bool hasPowerLine;
        public bool hasLVLine;
        public bool hasWaterPipe;
        public bool hasIrrigation;
        public bool isAbandoned;
        public bool hasQuayWall;
    }

    [Serializable]
    public class CitySaveData
    {
        public int Budget;
        public int Population;
        public float ApprovalRating;
        public int WheatStock;
        public int ProcessedFood;
        public int ExportGoods;
        public int TaxRes;
        public int TaxCom;
        public int TaxAgri;
        public string CityName;
        public string[] DistrictNames;
        public int[] DistrictTaxRate;
        public int MapSeed;
        public List<SavedTileRecord> Tiles = new List<SavedTileRecord>();
        public List<SavedSplineRoadRecord> SplineRoads = new List<SavedSplineRoadRecord>();
    }

    /// <summary>
    /// JSON Save/Load helper for Agri-Skyline 3D using Unity JsonUtility.
    /// Persists economy, taxes, districts, map seed, and all non-empty tiles.
    /// </summary>
    public static class CitySaveSystem
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "agriskyline_save.json");

        public static bool HasSaveFile() => File.Exists(SavePath);

        public static bool SaveCity()
        {
            var sim = CitySimulationManager.Instance;
            var grid = CityGridManager.Instance;
            if (sim == null || grid == null)
            {
                Debug.LogWarning("[CitySaveSystem] Simulation or Grid manager not ready.");
                return false;
            }

            try
            {
                CitySaveData data = new CitySaveData
                {
                    Budget = sim.Budget,
                    Population = sim.Population,
                    ApprovalRating = sim.ApprovalRating,
                    WheatStock = sim.WheatStock,
                    ProcessedFood = sim.ProcessedFood,
                    ExportGoods = sim.ExportGoods,
                    TaxRes = sim.TaxRes,
                    TaxCom = sim.TaxCom,
                    TaxAgri = sim.TaxAgri,
                    CityName = sim.CityName,
                    DistrictNames = sim.DistrictNames != null ? (string[])sim.DistrictNames.Clone() : new[] { "Chung", "Quận 1", "Quận 2", "Quận 3" },
                    DistrictTaxRate = sim.DistrictTaxRate != null ? (int[])sim.DistrictTaxRate.Clone() : new[] { 9, 9, 9, 9 },
                    MapSeed = grid.MapSeed,
                    Tiles = new List<SavedTileRecord>(),
                    SplineRoads = SplineRoadGraph.Instance != null ? SplineRoadGraph.Instance.ExportSavedSegments() : new List<SavedSplineRoadRecord>()
                };

                foreach (var t in grid.AllTiles())
                {
                    bool isEmpty = t.Zone == ZoneType.EmptyGrass &&
                                   t.LandUse == LandUseType.Unzoned &&
                                   t.DistrictId == 0 &&
                                   !t.HasPowerLine &&
                                   !t.HasLVLine &&
                                   !t.HasWaterPipe &&
                                   !t.HasIrrigation;
                    if (isEmpty) continue;

                    data.Tiles.Add(new SavedTileRecord
                    {
                        x = t.GridPos.x,
                        y = t.GridPos.y,
                        zoneInt = (int)t.Zone,
                        landUseInt = (int)t.LandUse,
                        level = t.Level,
                        ownerInt = (int)t.Owner,
                        districtId = t.DistrictId,
                        hasPowerLine = t.HasPowerLine,
                        hasLVLine = t.HasLVLine,
                        hasWaterPipe = t.HasWaterPipe,
                        hasIrrigation = t.HasIrrigation,
                        isAbandoned = t.IsAbandoned,
                        hasQuayWall = t.HasQuayWall
                    });
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(SavePath, json);
                sim.Notify($"Đã lưu thành phố! ({data.Tiles.Count} ô công trình, {data.SplineRoads.Count} đoạn đường cong)");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CitySaveSystem] SaveCity failed: {ex.Message}");
                sim.Notify("Lưu thành phố thất bại!");
                return false;
            }
        }

        public static bool LoadCity()
        {
            var sim = CitySimulationManager.Instance;
            var grid = CityGridManager.Instance;
            if (sim == null || grid == null)
            {
                Debug.LogWarning("[CitySaveSystem] Simulation or Grid manager not ready.");
                return false;
            }

            if (!File.Exists(SavePath))
            {
                sim.Notify("Chưa tìm thấy file lưu thành phố!");
                return false;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                CitySaveData data = JsonUtility.FromJson<CitySaveData>(json);
                if (data == null)
                {
                    sim.Notify("File lưu bị lỗi hoặc rỗng!");
                    return false;
                }

                // Restore economy & city settings
                sim.Budget = data.Budget;
                sim.Population = data.Population;
                sim.ApprovalRating = Mathf.Clamp(data.ApprovalRating, 0f, 100f);
                sim.WheatStock = Mathf.Max(0, data.WheatStock);
                sim.ProcessedFood = Mathf.Max(0, data.ProcessedFood);
                sim.ExportGoods = Mathf.Max(0, data.ExportGoods);
                sim.TaxRes = Mathf.Clamp(data.TaxRes, 5, 20);
                sim.TaxCom = Mathf.Clamp(data.TaxCom, 5, 20);
                sim.TaxAgri = Mathf.Clamp(data.TaxAgri, 5, 20);

                if (!string.IsNullOrWhiteSpace(data.CityName))
                    sim.CityName = data.CityName.Trim();
                if (data.DistrictNames != null && data.DistrictNames.Length == 4)
                    sim.DistrictNames = (string[])data.DistrictNames.Clone();
                if (data.DistrictTaxRate != null && data.DistrictTaxRate.Length == 4)
                    sim.DistrictTaxRate = (int[])data.DistrictTaxRate.Clone();

                // Reset all mutable tile data before applying saved state
                foreach (var t in grid.AllTiles())
                {
                    t.Zone = ZoneType.EmptyGrass;
                    t.LandUse = LandUseType.Unzoned;
                    t.Level = 1;
                    t.Owner = LandOwner.PublicCity;
                    t.DistrictId = 0;
                    t.HasPowerLine = false;
                    t.HasLVLine = false;
                    t.HasWaterPipe = false;
                    t.HasIrrigation = false;
                    t.HasIrrigationWater = false;
                    t.IsOnFire = false;
                    t.IsSick = false;
                    t.HasDeceased = false;
                    t.IsAbandoned = false;
                    t.NeglectTimer = 0f;
                    t.HasQuayWall = false;
                    t.SplineRoadCount = 0;
                    t.SplineRoadCapacity = 0;
                    t.SurfaceRoadCount = 0;
                    if (!t.IsWaterRiver)
                    {
                        t.ElevationY = t.OriginalElevationY;
                        grid.SyncTileColliderElevation(t);
                    }
                    t.CropGrowth = 0f;
                    t.VisualCropStage = 1;
                }

                // Restore non-empty tiles
                int restored = 0;
                if (data.Tiles != null)
                {
                    foreach (var rec in data.Tiles)
                    {
                        var tile = grid.GetTile(rec.x, rec.y);
                        if (tile == null) continue;

                        tile.Zone = (ZoneType)rec.zoneInt;
                        tile.LandUse = (LandUseType)rec.landUseInt;
                        tile.Level = Mathf.Max(1, rec.level);
                        tile.Owner = (LandOwner)rec.ownerInt;
                        tile.DistrictId = Mathf.Clamp(rec.districtId, 0, 3);
                        tile.HasPowerLine = rec.hasPowerLine;
                        tile.HasLVLine = rec.hasLVLine;
                        tile.HasWaterPipe = rec.hasWaterPipe;
                        tile.HasIrrigation = rec.hasIrrigation;
                        tile.IsAbandoned = rec.isAbandoned;
                        tile.HasQuayWall = rec.hasQuayWall;

                        if (tile.Zone != ZoneType.EmptyGrass || tile.HasPowerLine)
                            tile.HasWildForest = false;

                        restored++;
                    }
                }

                SplineRoadGraph.Instance?.ClearAndRestoreSegments(data.SplineRoads);
                grid.RefreshAllVisuals();
                PowerGridManager.Instance?.MarkDirty();
                WaterSewageManager.Instance?.MarkDirty();
                int splineCount = data.SplineRoads != null ? data.SplineRoads.Count : 0;
                CityUndoManager.Instance?.ClearHistory();
                sim.Notify($"Đã tải thành phố thành công! ({restored} ô công trình, {splineCount} đoạn đường cong, Seed #{data.MapSeed})");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CitySaveSystem] LoadCity failed: {ex.Message}");
                sim.Notify("Tải thành phố thất bại!");
                return false;
            }
        }
    }
}
