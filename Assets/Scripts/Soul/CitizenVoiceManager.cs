using System;
using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Power;

namespace AgriSkyline3D.Soul
{
    [Serializable]
    public class ResidentStory
    {
        public string Name;
        public int Age;
        public string Occupation;
        public float Happiness;
        public string Quote;
        public string CustomBuildingName;

        public override string ToString()
        {
            string title = string.IsNullOrEmpty(CustomBuildingName)
                ? $"{Name} ({Age}t) — {Occupation}"
                : $"{CustomBuildingName} • {Name} ({Age}t)";
            return $"{title} | Hài lòng: {Mathf.RoundToInt(Happiness)}%\n\"{Quote}\"";
        }
    }

    /// <summary>
    /// Brings Agri-Skyline 3D to life with authentic Vietnamese resident stories,
    /// a contextual Live Chirper Feed reacting to actual city conditions,
    /// periodic mini quests/random events, and custom building/road renaming.
    /// </summary>
    public class CitizenVoiceManager : MonoBehaviour
    {
        public static CitizenVoiceManager Instance { get; private set; }

        [Header("Live Chirper Feed")]
        public string LatestPost { get; private set; } = "Chào Thị trưởng! Bà con rất phấn khởi trước ngày mới tại đô thị.";
        public event Action<string> OnChirperPost;

        [Header("Mini Quests & Events")]
        public bool HasActiveQuest { get; private set; }
        public string ActiveQuestTitle { get; private set; } = string.Empty;
        public int ActiveQuestReward { get; private set; }
        private int _questStartParkCount = 0;
        public event Action<string> OnEventTriggered;

        /// <summary>
        /// Custom player-assigned names for any building, park, bridge, or road tile.
        /// </summary>
        public Dictionary<Vector2Int, string> CustomTileNames { get; private set; } = new Dictionary<Vector2Int, string>();

        private float _chirperTimer = 6f;
        private float _nextChirperInterval = 11f;
        private float _eventTimer = 25f;
        private float _questCheckTimer = 1f;
        private int _lastEventIndex = -1;

        private static readonly string[] ResidentNames =
        {
            "Chú Ba Tùng", "Cô Lan", "Anh Minh", "Bác Hùng",
            "Chị Hoa", "Ông Tư", "Bạn Nam", "Cô Mai",
            "Chú Sáu", "Chị Thảo", "Anh Tuấn", "Bà Năm",
            "Em Linh", "Bác Dũng", "Cô Hạnh", "Anh Khoa"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (CustomTileNames == null) CustomTileNames = new Dictionary<Vector2Int, string>();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (CustomTileNames == null) CustomTileNames = new Dictionary<Vector2Int, string>();
        }

        private void Update()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;

            float dt = Time.deltaTime * sim.EffectiveSpeed;
            if (dt <= 0f) return;

            // Live Chirper Feed every ~9-14s of game time
            _chirperTimer += dt;
            if (_chirperTimer >= _nextChirperInterval)
            {
                _chirperTimer = 0f;
                _nextChirperInterval = UnityEngine.Random.Range(9f, 14f);
                PublishContextualPost();
            }

            // Mini Quests & Random Events every ~40s
            _eventTimer += dt;
            if (_eventTimer >= 40f)
            {
                _eventTimer = 0f;
                TriggerRandomEvent();
            }

            // Automatic quest completion check
            if (HasActiveQuest)
            {
                _questCheckTimer += dt;
                if (_questCheckTimer >= 1.5f)
                {
                    _questCheckTimer = 0f;
                    CheckQuestCompletion();
                }
            }
        }

        #region Custom Tile Naming

        public void SetCustomTileName(Vector2Int pos, string customName)
        {
            if (string.IsNullOrWhiteSpace(customName))
            {
                CustomTileNames.Remove(pos);
                return;
            }
            CustomTileNames[pos] = customName.Trim();
            CitySimulationManager.Instance?.Notify($"Đã đặt tên ô ({pos.x}, {pos.y}) thành \"{CustomTileNames[pos]}\"!");
        }

        public string GetCustomTileName(Vector2Int pos)
        {
            if (CustomTileNames != null && CustomTileNames.TryGetValue(pos, out string val))
                return val;
            return string.Empty;
        }

        public string GetTileDisplayName(CityTile t)
        {
            if (t == null) return "Không xác định";
            if (CustomTileNames != null && CustomTileNames.TryGetValue(t.GridPos, out string custom) && !string.IsNullOrEmpty(custom))
                return custom;
            return $"{t.Zone} ({t.GridPos.x},{t.GridPos.y})";
        }

        #endregion

        #region Deterministic Resident Stories

        public ResidentStory GetResidentStory(CityTile t)
        {
            if (t == null)
            {
                return new ResidentStory
                {
                    Name = "Cô Lan",
                    Age = 34,
                    Occupation = "Cư dân",
                    Happiness = 75f,
                    Quote = "Thành phố mình hôm nay yên bình quá."
                };
            }

            int hash = ComputeTileHash(t.GridPos.x, t.GridPos.y);
            string name = ResidentNames[hash % ResidentNames.Length];
            int age = 20 + ((hash / 7) % 48); // 20..67
            string occupation = ResolveOccupation(t.Zone);
            float happiness = ComputeTileHappiness(t);
            string quote = BuildResidentQuote(t, happiness, occupation);

            return new ResidentStory
            {
                Name = name,
                Age = age,
                Occupation = occupation,
                Happiness = happiness,
                Quote = quote,
                CustomBuildingName = GetCustomTileName(t.GridPos)
            };
        }

        private static int ComputeTileHash(int x, int y)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + x * 73856093;
                h = h * 31 + y * 19349663;
                return h & 0x7FFFFFFF;
            }
        }

        private static string ResolveOccupation(ZoneType zone)
        {
            switch (zone)
            {
                case ZoneType.FarmPlot:
                case ZoneType.AgriSilo:
                case ZoneType.CompostPlant:
                    return "Nông dân";
                case ZoneType.FoodFactory:
                case ZoneType.CargoTerminal:
                case ZoneType.Landfill:
                    return "Công nhân nhà máy";
                case ZoneType.AgriMarket:
                case ZoneType.BusDepot:
                case ZoneType.FerryPier:
                    return "Tiểu thương";
                case ZoneType.WindTurbine:
                case ZoneType.Substation:
                case ZoneType.PowerLine:
                case ZoneType.WaterTower:
                case ZoneType.WaterPump:
                case ZoneType.WaterTreatment:
                case ZoneType.SewageOutlet:
                case ZoneType.WaterPipe:
                case ZoneType.IrrigationCanal:
                case ZoneType.SmallRoad:
                case ZoneType.AvenueRoad:
                case ZoneType.HighwayRoad:
                case ZoneType.Bridge:
                case ZoneType.Overpass:
                case ZoneType.Underpass:
                case ZoneType.SeaTunnel:
                case ZoneType.TrainStation:
                case ZoneType.MetroStation:
                case ZoneType.Airport:
                    return "Kỹ sư đô thị";
                case ZoneType.AgriUniversity:
                    return "Sinh viên";
                default:
                    return "Cư dân";
            }
        }

        private static float ComputeTileHappiness(CityTile t)
        {
            var sim = CitySimulationManager.Instance;
            float score = 30f + Mathf.Clamp(t.LandValue, 0f, 100f) * 0.6f;

            // Garbage penalty
            score -= Mathf.Clamp(t.GarbageLevel, 0f, 100f) * 0.35f;

            // Power state penalty/bonus
            if (t.PowerState == PowerStatus.Unpowered) score -= 28f;
            else if (t.PowerState == PowerStatus.Brownout) score -= 14f;
            else if (t.PowerState == PowerStatus.Powered) score += 8f;

            // Water pollution penalty
            float localWaterPoll = t.WaterPollution * 100f;
            float cityWaterPoll = sim != null ? sim.WaterPollutionPercent : 0f;
            float maxPoll = Mathf.Max(localWaterPoll, cityWaterPoll);
            if (maxPoll > 25f) score -= (maxPoll - 25f) * 0.45f;

            if (t.IsOnFire) score -= 45f;
            if (t.IsSick) score -= 25f;
            if (t.HasCompostBoost && t.Zone == ZoneType.FarmPlot) score += 10f;

            return Mathf.Clamp(score, 5f, 100f);
        }

        private static string BuildResidentQuote(CityTile t, float happiness, string occupation)
        {
            if (t.IsOnFire) return "Cháy rồi! Cứu hỏa ơi mau tới giúp với!";
            if (t.IsSick) return "Dạo này nước với không khí tệ quá, cả nhà đều mệt.";
            if (t.PowerState == PowerStatus.Unpowered) return "Nhà mất điện rồi, quạt không chạy được nóng quá!";
            if (t.PowerState == PowerStatus.Brownout) return "Điện chập chờn quá, bóng đèn cứ nhấp nháy suốt.";
            if (t.GarbageLevel > 60f) return "Rác chất đầy trước ngõ rồi, mong xe rác sớm ghé dọn.";
            if (happiness >= 80f)
            {
                if (occupation == "Nông dân") return "Mùa vụ năm nay bội thu, bà con ai cũng phấn khởi!";
                if (occupation == "Sinh viên") return "Khuôn viên trường xanh mát, học tập thích lắm!";
                if (occupation == "Tiểu thương") return "Chợ đông vui, buôn bán phát đạt nhờ đường sá thông thoáng.";
                return "Khu này đáng sống thật sự, sạch sẽ và yên bình!";
            }
            if (happiness >= 55f)
                return "Cuộc sống tạm ổn, nếu có thêm công viên gần nhà thì tuyệt hơn.";
            return "Mong chính quyền sớm cải thiện điện nước và môi trường quanh đây.";
        }

        #endregion

        #region Live Chirper Feed

        public void PublishContextualPost()
        {
            var sim = CitySimulationManager.Instance;
            var grid = CityGridManager.Instance;
            if (sim == null) return;

            List<string> pool = new List<string>();

            // Scan quick city highlights
            int parkCount = 0;
            int skyscraperCount = 0;
            int ripeFarmCount = 0;
            if (grid != null)
            {
                foreach (var t in grid.AllTiles())
                {
                    if (t.Zone == ZoneType.Park) parkCount++;
                    else if (t.Zone == ZoneType.Residential && t.Level >= 3) skyscraperCount++;
                    else if (t.Zone == ZoneType.FarmPlot && t.CropGrowth >= 0.72f) ripeFarmCount++;
                }
            }

            // Traffic jams
            if (sim.TrafficFlowPercent < 70f)
                pool.Add($"@{PickName()}: Kẹt xe quá trời ơi! Lưu thông chỉ còn {Mathf.RoundToInt(sim.TrafficFlowPercent)}%, mong mở rộng đường sớm!");

            // Active fires
            if (sim.ActiveFires > 0)
                pool.Add($"@{PickName()}: Có {sim.ActiveFires} đám cháy đang bùng lên! Xe cứu hỏa mau chi viện!");

            // Pollution
            if (sim.WaterPollutionPercent > 30f)
                pool.Add($"@{PickName()}: Nước sông bị ô nhiễm ({Mathf.RoundToInt(sim.WaterPollutionPercent)}%) rồi, cần thêm nhà máy xử lý nước thải!");
            if (sim.AvgGroundPollution > 35f || sim.AverageGarbage > 50f)
                pool.Add($"@{PickName()}: Không khí hơi ngột ngạt vì rác thải và khói bụi, nhờ đội vệ sinh xử lý giúp nhé.");

            // Low approval
            if (sim.ApprovalRating < 45f)
                pool.Add($"@{PickName()}: Uy tín thành phố đang giảm còn {Mathf.RoundToInt(sim.ApprovalRating)}%, bà con mong Thị trưởng lắng nghe!");

            // Weather / Season / Harvest / Winter
            int month = sim.CurrentDate.Month;
            if (month >= 11 || month <= 1)
                pool.Add($"@{PickName()}: Trời chuyển đông se lạnh, ngồi nhâm nhi ly trà nóng ngắm phố thật thích!");
            else if (month >= 5 && month <= 8)
                pool.Add($"@{PickName()}: Hôm nay trời đổ cơn mưa rào nhẹ, ruộng lúa ngoài ven sông xanh mướt hẳn lên.");
            else
                pool.Add($"@{PickName()}: Trời nắng hanh khô, nhớ tưới tiêu đầy đủ cho các cánh đồng nhé bà con!");

            if (ripeFarmCount > 0)
                pool.Add($"@{PickName()}: Lúa chín vàng rực cả bờ Tây rồi ({ripeFarmCount} thửa sẵn sàng gặt), mùa màng bội thu!");

            // Night lights
            if (sim.TimeOfDay >= 19f || sim.TimeOfDay < 5.5f)
                pool.Add($"@{PickName()}: Đèn đường về đêm lung linh quá! Ngắm thành phố lên đèn mê mẩn luôn.");

            // Skyscrapers
            if (skyscraperCount > 0)
                pool.Add($"@{PickName()}: Tự hào quá! Thành phố đã có {skyscraperCount} tòa cao tầng hiện đại rồi!");

            // Park praise
            if (parkCount >= 2)
                pool.Add($"@{PickName()}: Chiều nào cả nhà cũng ra công viên đi dạo, cây xanh mát rượi luôn!");
            else
                pool.Add($"@{PickName()}: Giá như gần khu dân cư có thêm một công viên xanh mát thì tuyệt vời biết mấy.");

            // High approval cheer
            if (sim.ApprovalRating >= 80f)
                pool.Add($"@{PickName()}: Quá tuyệt vời Thị trưởng ơi! Tỷ lệ hài lòng đạt {Mathf.RoundToInt(sim.ApprovalRating)}% rồi!");

            LatestPost = pool[UnityEngine.Random.Range(0, pool.Count)];
            OnChirperPost?.Invoke(LatestPost);
        }

        private static string PickName()
        {
            return ResidentNames[UnityEngine.Random.Range(0, ResidentNames.Length)];
        }

        #endregion

        #region Mini Quests & Random Events

        private void TriggerRandomEvent()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;

            // Choose an event different from the last one
            int idx = UnityEngine.Random.Range(0, 4);
            if (idx == _lastEventIndex) idx = (idx + 1) % 4;
            _lastEventIndex = idx;

            string message;
            switch (idx)
            {
                case 0:
                    sim.AddBudget(600);
                    sim.ModifyApproval(4f);
                    message = "SỰ KIỆN: Lễ hội Mùa Gặt tưng bừng! Thành phố thu về +$600 & +4% uy tín.";
                    break;

                case 1:
                    sim.AddBudget(1000);
                    message = "SỰ KIỆN: Đoàn đầu tư tới thăm và đánh giá cao tiềm năng nông nghiệp! Tài trợ +$1,000.";
                    break;

                case 2:
                    AgriSkyline3D.Environment.DayNightSeasonManager.Instance?.TriggerFlood(20f);
                    message = "CẢNH BÁO: Lũ sông dâng mùa mưa! Hãy xây Bờ Kè chắn lũ & kiểm tra thoát nước ven sông.";
                    break;

                default:
                    if (!HasActiveQuest)
                    {
                        HasActiveQuest = true;
                        ActiveQuestTitle = "Dân xin thêm Công viên";
                        ActiveQuestReward = 800;
                        _questStartParkCount = CountParks();
                        message = "NHIỆM VỤ MỚI: Dân xin thêm 1 Công viên xanh mát — Hoàn thành nhận thưởng +$800!";
                    }
                    else
                    {
                        sim.AddBudget(600);
                        sim.ModifyApproval(4f);
                        message = "SỰ KIỆN: Lễ hội Mùa Gặt tưng bừng! Thành phố thu về +$600 & +4% uy tín.";
                    }
                    break;
            }

            LatestPost = $"[TIN NÓNG] {message}";
            OnChirperPost?.Invoke(LatestPost);
            OnEventTriggered?.Invoke(message);
            sim.Notify(message);
        }

        private void CheckQuestCompletion()
        {
            if (!HasActiveQuest) return;
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;

            if (CountParks() > _questStartParkCount)
            {
                int reward = ActiveQuestReward;
                HasActiveQuest = false;
                ActiveQuestTitle = string.Empty;
                ActiveQuestReward = 0;

                sim.AddBudget(reward);
                sim.ModifyApproval(3f);
                string msg = $"HOÀN THÀNH NHIỆM VỤ: Đã xây thêm Công viên mới! Thưởng +${reward:N0} & +3% uy tín.";
                LatestPost = $"@{PickName()}: Cảm ơn Thị trưởng đã xây công viên cho bà con! Đẹp quá trời!";
                OnChirperPost?.Invoke(LatestPost);
                OnEventTriggered?.Invoke(msg);
                sim.Notify(msg);
            }
        }

        private static int CountParks()
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return 0;
            int count = 0;
            foreach (var t in grid.AllTiles())
            {
                if (t.Zone == ZoneType.Park) count++;
            }
            return count;
        }

        #endregion
    }
}
