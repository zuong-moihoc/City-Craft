using System;
using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Map;
using AgriSkyline3D.Power;
using AgriSkyline3D.Roads;
using AgriSkyline3D.Soul;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Core
{
    public struct TileSnapshot
    {
        public Vector2Int GridPos;
        public TerrainKind Terrain;
        public float ElevationY;
        public ZoneType Zone;
        public LandUseType LandUse;
        public LandOwner Owner;
        public bool HasWildForest;
        public int Level;
        public float CropGrowth;
        public int VisualCropStage;
        public bool HasPowerLine;
        public bool HasLVLine;
        public bool HasWaterPipe;
        public bool HasIrrigation;
        public bool HasTrafficLight;
        public bool HasStopSign;
        public bool HasQuayWall;
        public bool IsAbandoned;
        public float NeglectTimer;
        public int DistrictId;

        public static TileSnapshot Capture(CityTile t)
        {
            return new TileSnapshot
            {
                GridPos = t.GridPos,
                Terrain = t.Terrain,
                ElevationY = t.ElevationY,
                Zone = t.Zone,
                LandUse = t.LandUse,
                Owner = t.Owner,
                HasWildForest = t.HasWildForest,
                Level = t.Level,
                CropGrowth = t.CropGrowth,
                VisualCropStage = t.VisualCropStage,
                HasPowerLine = t.HasPowerLine,
                HasLVLine = t.HasLVLine,
                HasWaterPipe = t.HasWaterPipe,
                HasIrrigation = t.HasIrrigation,
                HasTrafficLight = t.HasTrafficLight,
                HasStopSign = t.HasStopSign,
                HasQuayWall = t.HasQuayWall,
                IsAbandoned = t.IsAbandoned,
                NeglectTimer = t.NeglectTimer,
                DistrictId = t.DistrictId
            };
        }

        public static bool AreEqual(TileSnapshot a, TileSnapshot b)
        {
            return a.GridPos == b.GridPos &&
                   a.Terrain == b.Terrain &&
                   Mathf.Approximately(a.ElevationY, b.ElevationY) &&
                   a.Zone == b.Zone &&
                   a.LandUse == b.LandUse &&
                   a.Owner == b.Owner &&
                   a.HasWildForest == b.HasWildForest &&
                   a.Level == b.Level &&
                   Mathf.Approximately(a.CropGrowth, b.CropGrowth) &&
                   a.VisualCropStage == b.VisualCropStage &&
                   a.HasPowerLine == b.HasPowerLine &&
                   a.HasLVLine == b.HasLVLine &&
                   a.HasWaterPipe == b.HasWaterPipe &&
                   a.HasIrrigation == b.HasIrrigation &&
                   a.HasTrafficLight == b.HasTrafficLight &&
                   a.HasStopSign == b.HasStopSign &&
                   a.HasQuayWall == b.HasQuayWall &&
                   a.IsAbandoned == b.IsAbandoned &&
                   Mathf.Approximately(a.NeglectTimer, b.NeglectTimer) &&
                   a.DistrictId == b.DistrictId;
        }

        public void ApplyTo(CityTile t)
        {
            t.Terrain = Terrain;
            t.ElevationY = ElevationY;
            t.Zone = Zone;
            t.LandUse = LandUse;
            t.Owner = Owner;
            t.HasWildForest = HasWildForest;
            t.Level = Level;
            t.CropGrowth = CropGrowth;
            t.VisualCropStage = VisualCropStage;
            t.HasPowerLine = HasPowerLine;
            t.HasLVLine = HasLVLine;
            t.HasWaterPipe = HasWaterPipe;
            t.HasIrrigation = HasIrrigation;
            t.HasTrafficLight = HasTrafficLight;
            t.HasStopSign = HasStopSign;
            t.HasQuayWall = HasQuayWall;
            t.IsAbandoned = IsAbandoned;
            t.NeglectTimer = NeglectTimer;
            t.DistrictId = DistrictId;
        }
    }

    public class UndoBatch
    {
        public string Label;
        public List<TileSnapshot> TilesBefore = new List<TileSnapshot>();
        public List<TileSnapshot> TilesAfter = new List<TileSnapshot>();
        public int BudgetDelta;
        public float ApprovalDelta;
        public bool HasBorderChange;
        public int BorderMinXBefore, BorderMaxXBefore, BorderMinYBefore, BorderMaxYBefore;
        public int BorderMinXAfter, BorderMaxXAfter, BorderMinYAfter, BorderMaxYAfter;
        public SavedSplineRoadRecord AddedSpline;
        public SavedSplineRoadRecord RemovedSpline;
        public SavedSplineRoadRecord UpgradedFromSpline;
        public SavedSplineRoadRecord UpgradedToSpline;
    }

    /// <summary>
    /// Full Undo / Redo (Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z) history stack for planning decisions:
    /// - Single & drag-stroke grid building, zoning, roads, pipes, power lines & bulldozing
    /// - Terraforming & quay walls
    /// - Citizen land compensation / forced eviction resolutions
    /// - City border expansion
    /// - Free-form spline road additions & removals
    /// </summary>
    public class CityUndoManager : MonoBehaviour
    {
        public static CityUndoManager Instance { get; private set; }

        public const int MaxHistoryEntries = 40;

        private readonly List<UndoBatch> _undoStack = new List<UndoBatch>();
        private readonly List<UndoBatch> _redoStack = new List<UndoBatch>();
        private readonly Dictionary<Vector2Int, TileSnapshot> _capturedBefore = new Dictionary<Vector2Int, TileSnapshot>();

        private UndoBatch _activeBatch;
        private int _batchDepth;
        private int _batchStartBudget;
        private float _batchStartApproval;

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;
        public event Action OnHistoryChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        public void BeginBatch(string label)
        {
            if (_batchDepth == 0)
            {
                _activeBatch = new UndoBatch { Label = label };
                _capturedBefore.Clear();
                var sim = CitySimulationManager.Instance;
                _batchStartBudget = sim != null ? sim.Budget : 0;
                _batchStartApproval = sim != null ? sim.ApprovalRating : 0f;
            }
            _batchDepth++;
        }

        public void CaptureTile(CityTile tile)
        {
            if (_activeBatch == null || tile == null) return;
            if (!_capturedBefore.ContainsKey(tile.GridPos))
                _capturedBefore[tile.GridPos] = TileSnapshot.Capture(tile);
        }

        public void CaptureBorder(int minX, int maxX, int minY, int maxY)
        {
            if (_activeBatch == null || _activeBatch.HasBorderChange) return;
            _activeBatch.HasBorderChange = true;
            _activeBatch.BorderMinXBefore = minX;
            _activeBatch.BorderMaxXBefore = maxX;
            _activeBatch.BorderMinYBefore = minY;
            _activeBatch.BorderMaxYBefore = maxY;
        }

        public void EndBatch()
        {
            if (_batchDepth <= 0) return;
            _batchDepth--;
            if (_batchDepth > 0 || _activeBatch == null) return;

            var batch = _activeBatch;
            _activeBatch = null;

            var sim = CitySimulationManager.Instance;
            batch.BudgetDelta = sim != null ? (sim.Budget - _batchStartBudget) : 0;
            batch.ApprovalDelta = sim != null ? (sim.ApprovalRating - _batchStartApproval) : 0f;

            var grid = CityGridManager.Instance;
            if (batch.HasBorderChange && grid != null)
            {
                batch.BorderMinXAfter = grid.BorderMinX;
                batch.BorderMaxXAfter = grid.BorderMaxX;
                batch.BorderMinYAfter = grid.BorderMinY;
                batch.BorderMaxYAfter = grid.BorderMaxY;
                if (batch.BorderMinXBefore == batch.BorderMinXAfter && batch.BorderMaxXBefore == batch.BorderMaxXAfter &&
                    batch.BorderMinYBefore == batch.BorderMinYAfter && batch.BorderMaxYBefore == batch.BorderMaxYAfter)
                    batch.HasBorderChange = false;
            }

            if (grid != null)
            {
                foreach (var kv in _capturedBefore)
                {
                    var tile = grid.GetTile(kv.Key.x, kv.Key.y);
                    if (tile == null) continue;
                    var after = TileSnapshot.Capture(tile);
                    if (!TileSnapshot.AreEqual(kv.Value, after))
                    {
                        batch.TilesBefore.Add(kv.Value);
                        batch.TilesAfter.Add(after);
                    }
                }
            }
            _capturedBefore.Clear();

            bool hasChange = batch.TilesBefore.Count > 0 ||
                             batch.HasBorderChange ||
                             batch.BudgetDelta != 0 ||
                             !Mathf.Approximately(batch.ApprovalDelta, 0f) ||
                             batch.AddedSpline != null ||
                             batch.RemovedSpline != null ||
                             batch.UpgradedToSpline != null;

            if (!hasChange) return;

            PushBatch(batch);
        }

        public void RecordSplineAdded(SavedSplineRoadRecord rec, int cost, string label)
        {
            if (rec == null) return;
            PushBatch(new UndoBatch
            {
                Label = label,
                BudgetDelta = -cost,
                AddedSpline = rec
            });
        }

        public void RecordSplineRemoved(SavedSplineRoadRecord rec, int refund, string label)
        {
            if (rec == null) return;
            PushBatch(new UndoBatch
            {
                Label = label,
                BudgetDelta = refund,
                RemovedSpline = rec
            });
        }

        public void RecordSplineUpgraded(SavedSplineRoadRecord oldRec, SavedSplineRoadRecord newRec, int cost, string label)
        {
            if (oldRec == null || newRec == null) return;
            PushBatch(new UndoBatch
            {
                Label = label,
                BudgetDelta = -cost,
                UpgradedFromSpline = oldRec,
                UpgradedToSpline = newRec
            });
        }

        private void PushBatch(UndoBatch batch)
        {
            _undoStack.Add(batch);
            if (_undoStack.Count > MaxHistoryEntries)
                _undoStack.RemoveAt(0);
            _redoStack.Clear();
            OnHistoryChanged?.Invoke();
        }

        public void ClearHistory()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            _capturedBefore.Clear();
            _activeBatch = null;
            _batchDepth = 0;
            OnHistoryChanged?.Invoke();
        }

        public bool Undo()
        {
            var sim = CitySimulationManager.Instance;
            if (_undoStack.Count == 0)
            {
                sim?.Notify("Không còn thao tác nào để hoàn tác (Ctrl+Z)!");
                return false;
            }

            int lastIdx = _undoStack.Count - 1;
            var batch = _undoStack[lastIdx];
            _undoStack.RemoveAt(lastIdx);
            _redoStack.Add(batch);

            var grid = CityGridManager.Instance;
            if (grid != null && batch.TilesBefore.Count > 0)
                ApplySnapshots(grid, batch.TilesBefore);

            if (grid != null && batch.HasBorderChange)
            {
                grid.BorderMinX = batch.BorderMinXBefore;
                grid.BorderMaxX = batch.BorderMaxXBefore;
                grid.BorderMinY = batch.BorderMinYBefore;
                grid.BorderMaxY = batch.BorderMaxYBefore;
                grid.RebuildDashedCityBorder();
            }

            if (batch.AddedSpline != null)
                SplineRoadGraph.Instance?.RemoveSegmentMatching(batch.AddedSpline);
            if (batch.RemovedSpline != null)
                SplineRoadGraph.Instance?.RestoreSegmentPublic(batch.RemovedSpline);
            if (batch.UpgradedToSpline != null && batch.UpgradedFromSpline != null)
            {
                SplineRoadGraph.Instance?.RemoveSegmentMatching(batch.UpgradedToSpline);
                SplineRoadGraph.Instance?.RestoreSegmentPublic(batch.UpgradedFromSpline);
            }

            if (sim != null)
            {
                if (batch.BudgetDelta != 0) sim.AddBudget(-batch.BudgetDelta);
                if (!Mathf.Approximately(batch.ApprovalDelta, 0f)) sim.ModifyApproval(-batch.ApprovalDelta);
            }

            string moneyNote = batch.BudgetDelta < 0
                ? $" (+${-batch.BudgetDelta:N0})"
                : (batch.BudgetDelta > 0 ? $" (-${batch.BudgetDelta:N0})" : "");
            sim?.Notify($"Đã hoàn tác: {batch.Label}{moneyNote}");
            OnHistoryChanged?.Invoke();
            return true;
        }

        public bool Redo()
        {
            var sim = CitySimulationManager.Instance;
            if (_redoStack.Count == 0)
            {
                sim?.Notify("Không còn thao tác nào để làm lại (Ctrl+Y)!");
                return false;
            }

            int lastIdx = _redoStack.Count - 1;
            var batch = _redoStack[lastIdx];

            if (sim != null && batch.BudgetDelta < 0 && sim.Budget < -batch.BudgetDelta)
            {
                sim.Notify("Không đủ ngân sách để làm lại thao tác này!");
                return false;
            }

            _redoStack.RemoveAt(lastIdx);
            _undoStack.Add(batch);

            var grid = CityGridManager.Instance;
            if (grid != null && batch.TilesAfter.Count > 0)
                ApplySnapshots(grid, batch.TilesAfter);

            if (grid != null && batch.HasBorderChange)
            {
                grid.BorderMinX = batch.BorderMinXAfter;
                grid.BorderMaxX = batch.BorderMaxXAfter;
                grid.BorderMinY = batch.BorderMinYAfter;
                grid.BorderMaxY = batch.BorderMaxYAfter;
                grid.RebuildDashedCityBorder();
            }

            if (batch.AddedSpline != null)
                SplineRoadGraph.Instance?.RestoreSegmentPublic(batch.AddedSpline);
            if (batch.RemovedSpline != null)
                SplineRoadGraph.Instance?.RemoveSegmentMatching(batch.RemovedSpline);
            if (batch.UpgradedToSpline != null && batch.UpgradedFromSpline != null)
            {
                SplineRoadGraph.Instance?.RemoveSegmentMatching(batch.UpgradedFromSpline);
                SplineRoadGraph.Instance?.RestoreSegmentPublic(batch.UpgradedToSpline);
            }

            if (sim != null)
            {
                if (batch.BudgetDelta != 0) sim.AddBudget(batch.BudgetDelta);
                if (!Mathf.Approximately(batch.ApprovalDelta, 0f)) sim.ModifyApproval(batch.ApprovalDelta);
            }

            string moneyNote = batch.BudgetDelta < 0
                ? $" (-${-batch.BudgetDelta:N0})"
                : (batch.BudgetDelta > 0 ? $" (+${batch.BudgetDelta:N0})" : "");
            sim?.Notify($"Đã làm lại: {batch.Label}{moneyNote}");
            OnHistoryChanged?.Invoke();
            return true;
        }

        private void ApplySnapshots(CityGridManager grid, List<TileSnapshot> snapshots)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            HashSet<Vector2Int> neighborRoads = new HashSet<Vector2Int>();

            foreach (var snap in snapshots)
            {
                var tile = grid.GetTile(snap.GridPos.x, snap.GridPos.y);
                if (tile == null) continue;
                snap.ApplyTo(tile);
                grid.ApplyTileBlockGeometry(tile);
                grid.RefreshTileVisual(tile);

                foreach (var d in dirs)
                {
                    var n = grid.GetTile(snap.GridPos.x + d.x, snap.GridPos.y + d.y);
                    if (n != null && n.IsRoad)
                        neighborRoads.Add(n.GridPos);
                }
            }

            foreach (var coord in neighborRoads)
            {
                var n = grid.GetTile(coord.x, coord.y);
                if (n != null) grid.RefreshTileVisual(n);
            }

            PowerGridManager.Instance?.MarkDirty();
            WaterSewageManager.Instance?.MarkDirty();
            DistrictLabelManager.Instance?.MarkDirty();
        }
    }
}
