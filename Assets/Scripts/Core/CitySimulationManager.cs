using System;
using System.Collections.Generic;
using UnityEngine;

namespace AgriSkyline3D.Core
{
    public class CitySimulationManager : MonoBehaviour
    {
        public static CitySimulationManager Instance { get; private set; }

        [Header("Cities: Skylines Economy & RCI")]
        public string CityName = "NEW AGRI CITY";
        public int Budget = 70000;
        public int LastIncomeDelta = 180;
        [Range(0, 100)] public float ApprovalRating = 84f;
        public int Population = 36;
        public int WheatStock = 12;
        public int ProcessedFood = 6;
        public float TrafficFlowPercent = 100f;

        [Header("Utilities")]
        public int PowerProduced = 16;
        public int PowerUsed = 6;
        public int WaterProduced = 16;
        public int WaterUsed = 6;
        public int SewageCapacity = 0;
        public int SewageProduced = 0;
        public float WaterPollutionPercent = 0f;

        [Header("Supply Chain & Export (Industries DLC)")]
        public int ExportGoods = 0;
        public int TotalExportsEarned = 0;

        [Header("Civic Services & Land Value")]
        public float AverageGarbage = 0f;
        public float EducationLevel = 22f;
        public float AverageLandValue = 50f;
        public int ActiveFires = 0;
        public int SickCount = 0;
        public int MetroCount = 0;
        public int OfficeCount = 0;
        public int TollIncome = 0;
        public int TouristCount = 0;
        public int TourismIncome = 0;
        public float CrimeRate = 0f;

        [Header("City Statistics History (last 16 days)")]
        public readonly List<int> PopHistory = new List<int>();
        public readonly List<int> BudgetHistory = new List<int>();
        public readonly List<int> NetIncomeHistory = new List<int>();
        public int DeathsWaiting = 0;
        public float AvgGroundPollution = 0f;
        public float AvgNoisePollution = 0f;
        public int MilestoneTier = 0;

        [Header("District Policies (Districts 1..3)")]
        public string[] DistrictNames = { "Chung", "Quận 1", "Quận 2", "Quận 3" };
        public int[] DistrictTaxRate = { 9, 9, 9, 9 }; // 5..20%
        public bool[] DistrictTruckBan = new bool[4];
        public bool[] DistrictEcoRecycle = new bool[4];
        public bool[] DistrictFreeBus = new bool[4];
        public int[] DistrictSpec = new int[4]; // 0=Chung, 1=Nông nghiệp, 2=Du lịch, 3=Công nghệ

        public static string GetDistrictSpecLabel(int spec)
        {
            switch (spec)
            {
                case 1: return "Nông nghiệp";
                case 2: return "Du lịch";
                case 3: return "Công nghệ";
                default: return "Chung";
            }
        }

        [Header("Economy: Taxes, Utility Budgets & Loans")]
        [Range(5, 20)] public int TaxRes = 9;
        [Range(5, 20)] public int TaxCom = 9;
        [Range(5, 20)] public int TaxAgri = 9;
        [Range(50, 150)] public int PowerBudget = 100;
        [Range(50, 150)] public int WaterBudget = 100;
        public int LoanBalance = 0;
        public int LoanDailyPayment = 280;

        [Header("RCI Demand (0..100)")]
        public float ResDemand = 75f;
        public float ComDemand = 45f;
        public float AgriDemand = 85f;

        [Header("Date & Speed Control")]
        public DateTime CurrentDate = new DateTime(2026, 12, 21);
        public bool IsPaused = false;
        public float GameSpeed = 1f; // 1, 2, 3
        public float EffectiveSpeed => IsPaused ? 0f : GameSpeed;

        [Header("3D Lighting")]
        public Light SunLight;
        public float TimeOfDay = 10.5f;

        [Header("Mayor Policies (Cities: Skylines Style)")]
        public bool PolicyAgriSubsidy = false;     // +40% crop growth, $35 upkeep
        public bool PolicyTruckPriority = false;   // +1 road capacity everywhere, $25 upkeep
        public bool PolicyFairLandAct = false;     // -20% fair compensation cost & +7% approval

        public bool IsProtesting => ApprovalRating < 30f;

        private float _dayTimer;

        public event Action OnStatsChanged;
        public event Action<string> OnNotification;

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
            float dt = Time.deltaTime * EffectiveSpeed;
            if (dt <= 0f) return;

            TimeOfDay = (TimeOfDay + dt * 0.36f) % 24f;

            // Advance Calendar Date & collect periodic municipal tax
            _dayTimer += dt;
            if (_dayTimer >= 3.5f)
            {
                _dayTimer = 0f;
                CurrentDate = CurrentDate.AddDays(1);

                float avgDistTax = (DistrictTaxRate[1] + DistrictTaxRate[2] + DistrictTaxRate[3]) / 3f;
                int resTax = Mathf.RoundToInt(Population * 0.38f * ((TaxRes + avgDistTax) * 0.5f) * (ApprovalRating / 100f));
                int comTax = Mathf.RoundToInt(ProcessedFood * 2.2f * (TaxCom / 9f));
                int agriTax = Mathf.RoundToInt(WheatStock * 1.4f * (TaxAgri / 9f));
                int tax = resTax + comTax + agriTax;

                int pUpkeep = Mathf.RoundToInt(PowerProduced * 1.6f * (PowerBudget / 100f));
                int wUpkeep = Mathf.RoundToInt((WaterProduced + SewageCapacity * 0.5f) * 1.4f * (WaterBudget / 100f));
                int policyUpkeep = (PolicyAgriSubsidy ? 35 : 0) + (PolicyTruckPriority ? 25 : 0);

                int loanPay = 0;
                if (LoanBalance > 0)
                {
                    loanPay = Mathf.Min(LoanDailyPayment, LoanBalance);
                    LoanBalance -= loanPay;
                }

                // Environmental & service impact on Approval
                if (WaterPollutionPercent > 35f) ModifyApproval(-1.2f);
                if (AverageGarbage > 55f) ModifyApproval(-0.8f);
                if (ActiveFires > 0) ModifyApproval(-0.6f * ActiveFires);
                if (TaxRes > 12) ModifyApproval(-0.4f * (TaxRes - 12));
                else if (TaxRes <= 7) ModifyApproval(0.25f);

                int transitFare = MetroCount * 55;
                bool hasTechSpec = false;
                int freeBusCount = 0;
                for (int d = 1; d <= 3; d++)
                {
                    if (DistrictSpec[d] == 3) hasTechSpec = true;
                    if (DistrictFreeBus[d]) freeBusCount++;
                }
                if (freeBusCount > 0) ModifyApproval(0.15f * freeBusCount);
                int freeBusUpkeep = freeBusCount * 15;
                float techMult = hasTechSpec ? 1.25f : 1.0f;
                int officeTax = Mathf.RoundToInt(OfficeCount * 35f * (TaxCom / 9f) * techMult);
                LastIncomeDelta = tax + officeTax + transitFare + TourismIncome - (pUpkeep + wUpkeep + policyUpkeep + freeBusUpkeep + loanPay);
                Budget += LastIncomeDelta;

                PopHistory.Add(Population);
                BudgetHistory.Add(Budget);
                NetIncomeHistory.Add(LastIncomeDelta);
                if (PopHistory.Count > 16) PopHistory.RemoveAt(0);
                if (BudgetHistory.Count > 16) BudgetHistory.RemoveAt(0);
                if (NetIncomeHistory.Count > 16) NetIncomeHistory.RemoveAt(0);

                OnStatsChanged?.Invoke();
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            OnStatsChanged?.Invoke();
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            OnStatsChanged?.Invoke();
        }

        public void CycleSpeed()
        {
            IsPaused = false;
            GameSpeed = Mathf.Approximately(GameSpeed, 1f) ? 2f : (Mathf.Approximately(GameSpeed, 2f) ? 3f : 1f);
            OnStatsChanged?.Invoke();
        }

        public void SetSpeed(float speed)
        {
            IsPaused = false;
            GameSpeed = Mathf.Clamp(speed, 1f, 3f);
            OnStatsChanged?.Invoke();
        }

        public bool TrySpendBudget(int amount)
        {
            if (Budget < amount)
            {
                Notify($"Không đủ ngân sách! Cần ${amount:N0}");
                return false;
            }
            Budget -= amount;
            OnStatsChanged?.Invoke();
            return true;
        }

        public void AddBudget(int amount)
        {
            Budget += amount;
            OnStatsChanged?.Invoke();
        }

        public void ModifyApproval(float delta)
        {
            ApprovalRating = Mathf.Clamp(ApprovalRating + delta, 0f, 100f);
            OnStatsChanged?.Invoke();
        }

        public void AddWheat(int amount)
        {
            WheatStock = Mathf.Max(0, WheatStock + amount);
            OnStatsChanged?.Invoke();
        }

        public void AddProcessedFood(int amount)
        {
            ProcessedFood = Mathf.Max(0, ProcessedFood + amount);
            OnStatsChanged?.Invoke();
        }

        public void AddExportGoods(int amount)
        {
            ExportGoods = Mathf.Max(0, ExportGoods + amount);
            OnStatsChanged?.Invoke();
        }

        public void AdjustTax(string sector, int delta)
        {
            if (sector == "res") TaxRes = Mathf.Clamp(TaxRes + delta, 5, 20);
            else if (sector == "com") TaxCom = Mathf.Clamp(TaxCom + delta, 5, 20);
            else if (sector == "agri") TaxAgri = Mathf.Clamp(TaxAgri + delta, 5, 20);
            OnStatsChanged?.Invoke();
        }

        public void AdjustUtilityBudget(string util, int delta)
        {
            if (util == "power") PowerBudget = Mathf.Clamp(PowerBudget + delta, 50, 150);
            else if (util == "water") WaterBudget = Mathf.Clamp(WaterBudget + delta, 50, 150);
            Power.PowerGridManager.Instance?.MarkDirty();
            Water.WaterSewageManager.Instance?.MarkDirty();
            OnStatsChanged?.Invoke();
        }

        public void SetCityName(string newName)
        {
            if (string.IsNullOrWhiteSpace(newName)) return;
            string trimmed = newName.Trim();
            if (trimmed.Length > 26) trimmed = trimmed.Substring(0, 26);
            CityName = trimmed;
            OnStatsChanged?.Invoke();
        }

        public void SetDistrictName(int id, string newName)
        {
            if (id < 1 || id > 3 || string.IsNullOrWhiteSpace(newName)) return;
            DistrictNames[id] = newName.Trim();
            AgriSkyline3D.Soul.DistrictLabelManager.Instance?.MarkDirty();
            OnStatsChanged?.Invoke();
        }

        public void AdjustDistrictTax(int id, int delta)
        {
            if (id < 1 || id > 3) return;
            DistrictTaxRate[id] = Mathf.Clamp(DistrictTaxRate[id] + delta, 5, 20);
            AgriSkyline3D.Soul.DistrictLabelManager.Instance?.MarkDirty();
            OnStatsChanged?.Invoke();
        }

        public void ToggleDistrictTruckBan(int id)
        {
            if (id < 1 || id > 3) return;
            DistrictTruckBan[id] = !DistrictTruckBan[id];
            Notify($"{DistrictNames[id]}: {(DistrictTruckBan[id] ? "ĐÃ BẬT" : "ĐÃ TẮT")} Cấm xe tải nặng.");
            OnStatsChanged?.Invoke();
        }

        public void ToggleDistrictEcoRecycle(int id)
        {
            if (id < 1 || id > 3) return;
            DistrictEcoRecycle[id] = !DistrictEcoRecycle[id];
            Notify($"{DistrictNames[id]}: {(DistrictEcoRecycle[id] ? "ĐÃ BẬT" : "ĐÃ TẮT")} Phân loại rác (-35% rác).");
            OnStatsChanged?.Invoke();
        }

        public void ToggleDistrictFreeBus(int id)
        {
            if (id < 1 || id > 3) return;
            DistrictFreeBus[id] = !DistrictFreeBus[id];
            Notify($"{DistrictNames[id]}: {(DistrictFreeBus[id] ? "ĐÃ BẬT" : "ĐÃ TẮT")} Xe buýt miễn phí ($15/ngày).");
            OnStatsChanged?.Invoke();
        }

        public void CycleDistrictSpec(int id)
        {
            if (id < 1 || id > 3) return;
            DistrictSpec[id] = (DistrictSpec[id] + 1) % 4;
            Notify($"{DistrictNames[id]} chuyên biệt hóa: [{GetDistrictSpecLabel(DistrictSpec[id])}]!");
            OnStatsChanged?.Invoke();
        }

        public void TakeLoan()
        {
            if (LoanBalance >= 40000)
            {
                Notify("Đã đạt trần nợ ngân hàng ($40,000)! Hãy trả bớt trước khi vay thêm.");
                return;
            }
            LoanBalance += 20000;
            Budget += 20000;
            Notify("Đã vay ngân hàng $20,000! (Tự động trả góp $280/ngày)");
            OnStatsChanged?.Invoke();
        }

        public void RepayLoan()
        {
            if (LoanBalance <= 0) { Notify("Thành phố không có nợ ngân hàng!"); return; }
            int pay = Mathf.Min(10000, LoanBalance);
            if (!TrySpendBudget(pay)) return;
            LoanBalance -= pay;
            Notify($"Đã tất toán trước hạn ${pay:N0}! Dư nợ còn: ${LoanBalance:N0}");
            OnStatsChanged?.Invoke();
        }

        public void UpdateCityMetrics(int pop, float trafficFlow, int pProd, int pUse, int wProd, int wUse, int farms, int markets, int houses)
        {
            Population = pop;
            int newTier = MilestoneSystem.GetTierIndex(pop);
            if (newTier > MilestoneTier)
            {
                MilestoneTier = newTier;
                int bonus = MilestoneSystem.Tiers[newTier].reward;
                Budget += bonus;
                Notify($"ĐẠT CỘT MỐC: {MilestoneSystem.Tiers[newTier].title}! Thưởng +${bonus:N0} & mở khóa công trình mới!");
            }
            TrafficFlowPercent = trafficFlow;
            PowerProduced = pProd;
            PowerUsed = pUse;
            WaterProduced = wProd;
            WaterUsed = wUse;

            // Dynamic RCI Demand bars influenced by Tax Rates!
            float resTaxPen = (TaxRes - 9) * 3.5f;
            float comTaxPen = (TaxCom - 9) * 3.5f;
            float agriTaxPen = (TaxAgri - 9) * 3.5f;
            ResDemand = Mathf.Clamp(85f - houses * 4f + markets * 8f - resTaxPen, 10f, 98f);
            AgriDemand = Mathf.Clamp(90f - farms * 6f + houses * 5f - agriTaxPen, 12f, 98f);
            ComDemand = Mathf.Clamp(40f + farms * 7f + houses * 4f - markets * 18f - comTaxPen, 10f, 96f);
            OnStatsChanged?.Invoke();
        }

        public void Notify(string message)
        {
            OnNotification?.Invoke(message);
        }
    }
}
