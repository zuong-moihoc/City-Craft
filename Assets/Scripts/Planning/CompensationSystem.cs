using System;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;

namespace AgriSkyline3D.Planning
{
    public class CompensationRequest
    {
        public CityTile TargetTile;
        public ZoneType PlannedZone;
        public int MarketCompensation;
        public int ForcedCompensation;
        public int BuildCost;
    }

    /// <summary>
    /// Urban Planning Land Acquisition & Compensation System (Đền bù giải tỏa):
    /// Whenever the planner builds a road or zone over Citizen-owned farms or houses,
    /// they must choose between Fair Market Compensation (+Approval) or Forced Buyout (-Approval).
    /// </summary>
    public class CompensationSystem : MonoBehaviour
    {
        public static CompensationSystem Instance { get; private set; }

        public CompensationRequest CurrentRequest { get; private set; }
        public bool HasPendingRequest => CurrentRequest != null;

        public event Action<CompensationRequest> OnCompensationOpened;
        public event Action OnCompensationClosed;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void OpenCompensationDialog(CityTile tile, ZoneType plannedZone)
        {
            int rawMarket = tile.GetMarketCompensationValue();
            bool fairAct = CitySimulationManager.Instance != null && CitySimulationManager.Instance.PolicyFairLandAct;
            int market = fairAct ? Mathf.RoundToInt(rawMarket * 0.80f) : rawMarket;

            CurrentRequest = new CompensationRequest
            {
                TargetTile = tile,
                PlannedZone = plannedZone,
                MarketCompensation = market,
                ForcedCompensation = Mathf.RoundToInt(rawMarket * 0.45f),
                BuildCost = CityGridManager.GetBuildCost(plannedZone)
            };

            OnCompensationOpened?.Invoke(CurrentRequest);
        }

        public void ResolveFairCompensation()
        {
            if (CurrentRequest == null) return;
            int total = CurrentRequest.MarketCompensation + CurrentRequest.BuildCost;
            CityUndoManager.Instance?.BeginBatch("Đền bù giải tỏa");
            CityUndoManager.Instance?.CaptureTile(CurrentRequest.TargetTile);
            try
            {
                if (!CitySimulationManager.Instance.TrySpendBudget(total)) return;

                bool fairAct = CitySimulationManager.Instance.PolicyFairLandAct;
                float bonus = fairAct ? 7.0f : 3.5f;
                CitySimulationManager.Instance.ModifyApproval(bonus);
                CityGridManager.Instance.ForceSetTile(CurrentRequest.TargetTile.GridPos.x, CurrentRequest.TargetTile.GridPos.y, CurrentRequest.PlannedZone, LandOwner.PublicCity);
                CitySimulationManager.Instance.Notify($"Đền bù thỏa đáng ${CurrentRequest.MarketCompensation:N0}! Dân đồng thuận (+{bonus:0.#}% Uy tín).");

                Close();
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        public void ResolveForcedEviction()
        {
            if (CurrentRequest == null) return;
            int total = CurrentRequest.ForcedCompensation + CurrentRequest.BuildCost;
            CityUndoManager.Instance?.BeginBatch("Cưỡng chế giải tỏa");
            CityUndoManager.Instance?.CaptureTile(CurrentRequest.TargetTile);
            try
            {
                if (!CitySimulationManager.Instance.TrySpendBudget(total)) return;

                CitySimulationManager.Instance.ModifyApproval(-12f);
                CityGridManager.Instance.ForceSetTile(CurrentRequest.TargetTile.GridPos.x, CurrentRequest.TargetTile.GridPos.y, CurrentRequest.PlannedZone, LandOwner.PublicCity);
                CitySimulationManager.Instance.Notify("Cưỡng chế giải tỏa! (-12% Uy tín Thị trưởng). Coi chừng nông dân đình công!");

                Close();
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        public void Cancel()
        {
            Close();
        }

        private void Close()
        {
            CurrentRequest = null;
            OnCompensationClosed?.Invoke();
        }
    }
}
