using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using AgriSkyline3D.Audio;
using AgriSkyline3D.Core;
using AgriSkyline3D.Environment;
using AgriSkyline3D.Map;
using AgriSkyline3D.Planning;
using AgriSkyline3D.Power;
using AgriSkyline3D.Roads;
using AgriSkyline3D.Services;
using AgriSkyline3D.Soul;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.UI
{
    public class CityHUDController : MonoBehaviour
    {
        public static CityHUDController Instance { get; private set; }

        private UIDocument _doc;

        private class SubToolDef
        {
            public ZoneType Zone;
            public string Title;
            public int Cost;
            public string ThumbIcon;
            public string Spec;
            public bool IsPolicy;
            public string PolicyId;
            public bool IsSplineRoad;
            public SplineRoadType SplineType;
        }

        private class SubGroupDef
        {
            public string TabName;
            public string Header;
            public bool ShowSplineControls;
            public SubToolDef[] Items;
        }

        private VisualElement _root;
        private VisualElement _csRoot;
        private VisualElement _pauseFrame, _dateBox, _subDrawerDock, _hoverGuideBox, _subDrawerWrap, _subTabStrip, _subDrawer, _toolOptionsPanel, _toolbarTier, _bottomDock, _infoPanel, _infoBars, _inspMeters, _compModal, _economyModal, _settingsModal;
        private VisualElement _mainMenuModal, _biomePickerGrid, _tutorialCard, _statsModal, _chartPop, _chartBudget, _chartNet;
        private BiomeKind _selectedMenuBiome = BiomeKind.TemperateValley;
        private readonly Dictionary<BiomeKind, Texture2D> _biomeThumbCache = new Dictionary<BiomeKind, Texture2D>();
        private VisualElement _buildingInspector;
        private Action _refreshRoadModeChips;
        private ScrollView _inspProblems;
        private VisualElement _rciRes, _rciResHigh, _rciCom, _rciAgri, _rciOffice, _milestoneFill;

        private Label _lblDrawerCat, _lblDrawerSpec, _lblMilestoneBadge, _lblMilestoneTitle;
        private Label _lblHoverTitle, _lblHoverCost, _lblHoverDesc, _lblHoverControls;
        private Label _lblDate, _lblBudget, _lblDelta, _lblPop, _lblTrafficShort, _lblApproval, _lblToast, _lblBuildCostPill, _lblInfoDetails, _lblCompDesc;
        private Label _lblTaxRes, _lblTaxCom, _lblTaxAgri, _lblPowerBud, _lblWaterBud, _lblLoanInfo;
        private Label _lblMenuSeed, _lblTutStep;
        private Label _lblInspTitle, _lblInspSub, _lblInspStats, _lblInspVoice;
        private TextField _txtDist1, _txtDist2, _txtDist3, _txtCityName;
        private int _activeDistrictEditId = 1;
        private Label _lblDist1Tax, _lblDist2Tax, _lblDist3Tax;
        private Button _btnPause, _btnSpeed1, _btnSpeed2, _btnSpeed3, _btnSeasonChip, _btnWeatherChip, _btnTimePhase, _btnBudgetPanel, _btnBulldoze, _btnInfoView, _btnTrafficView, _btnPowerView, _btnWaterView, _btnLandValView, _btnPollView, _btnEconomyView, _btnStatsView, _btnStatsClose, _btnHelpGear, _btnUndo;
        private Button _btnSetSave, _btnSetLoad, _btnSetMute, _btnSetLockBorder, _btnSetShrinkBorder, _btnSetNewSeed, _btnSetClose;
        private bool _hasActiveGridTool = false;
        public bool HasActiveGridTool => _hasActiveGridTool;
        public bool IsTypingText => _root?.focusController?.focusedElement is TextField;
        private Button _btnQuickSearch, _btnQsClose, _btnPhotoMode, _btnPhotoTime, _btnPhotoWeather, _btnPhotoLumina, _btnPhotoCapture, _btnPhotoExit;
        private VisualElement _quickSearchBox, _photoBar;
        private ScrollView _quickSearchResults;
        private TextField _txtQuickSearch;
        private bool _isPhotoMode = false;
        private readonly Button[] _distTruckBtns = new Button[4];
        private readonly Button[] _distEcoBtns = new Button[4];
        private readonly Button[] _distBusBtns = new Button[4];
        private readonly Button[] _distSpecBtns = new Button[4];
        private float _clockUiTimer = 0f;
        private Button _btnCompFair, _btnCompForced, _btnCompCancel;
        private Button _btnMenuPlay, _btnMenuContinue, _btnMenuNewSeed, _btnMapSmall, _btnMapMedium, _btnMapLarge, _btnTutClose, _btnInspClose, _btnDrawerClose;
        private bool _wasDrawingRoadStroke = false;
        private CityTile _inspectedTile;
        private string _lastDiagSignature;

        private int _tutorialStep = 0; // 0 = inactive/done, 1..5 = active steps
        private float _tutorialTimer = 0f;
        private int _tutBaseRoads, _tutBaseZones, _tutBasePower, _tutBaseWater;
        private bool _economyOpenedOnce = false;
        [SerializeField] private bool _hasInitializedOnce = false;
        private SplineRoadType _selectedSplineType = SplineRoadType.TwoLane;
        private readonly List<Button> _activeRoadCards = new List<Button>();
        private readonly List<Action> _activeCardActions = new List<Action>();

        private static SplineRoadGraph GetSpline()
        {
            return SplineRoadGraph.Instance != null ? SplineRoadGraph.Instance : FindFirstObjectByType<SplineRoadGraph>();
        }
        private FontDefinition _cachedFontDef;
        private bool _hasCachedFont = false;
        private FontDefinition _displayFontDef;
        private bool _hasDisplayFont = false;
        private FontDefinition _telemetryFontDef;
        private bool _hasTelemetryFont = false;
        private VisualElement _hudBrandEmblem;
        private float _displayedBudget;
        private float _displayedPop;
        private bool _hasOdometerInit;
        private int _lastObservedBudget;
        private int _lastObservedTier = -1;
        private float _toastIdleTimer;
        private float _pausePulsePhase;
        private float _floatPopTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (_hasInitializedOnce)
            {
                _doc = _doc ?? GetComponent<UIDocument>();
                if (_doc != null && _doc.rootVisualElement != null && _doc.rootVisualElement != _root)
                    Init(_doc, isLiveReload: true);
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void UnsubscribeEvents()
        {
            if (CitySimulationManager.Instance != null)
            {
                CitySimulationManager.Instance.OnStatsChanged -= RefreshStats;
                CitySimulationManager.Instance.OnNotification -= HandleNotification;
            }
            if (CitizenVoiceManager.Instance != null)
            {
                CitizenVoiceManager.Instance.OnChirperPost -= HandleChirperPost;
            }
            if (CompensationSystem.Instance != null)
            {
                CompensationSystem.Instance.OnCompensationOpened -= ShowCompensationModal;
                CompensationSystem.Instance.OnCompensationClosed -= HandleCompensationClosed;
            }
            if (CityUndoManager.Instance != null)
            {
                CityUndoManager.Instance.OnHistoryChanged -= RefreshUndoButton;
            }
        }

        private void AnimatePanelIn(VisualElement el, string enterClass)
        {
            if (el == null) return;
            el.RemoveFromClassList("hidden");
            el.AddToClassList(enterClass);
            el.schedule.Execute(() => el.RemoveFromClassList(enterClass)).StartingIn(16);
        }

        private void AnimateModalIn(VisualElement overlay)
        {
            if (overlay == null) return;
            overlay.RemoveFromClassList("hidden");
            var card = overlay.Q<VisualElement>(className: "modal-card");
            if (card != null)
            {
                card.AddToClassList("enter-modal");
                card.schedule.Execute(() => card.RemoveFromClassList("enter-modal")).StartingIn(16);
            }
        }

        private void PunchElement(VisualElement el, string cls = "stat-punch", long holdMs = 150)
        {
            if (el == null) return;
            el.AddToClassList(cls);
            el.schedule.Execute(() => el.RemoveFromClassList(cls)).StartingIn(holdMs);
        }

        private void SpawnBudgetFloat(int delta)
        {
            if (delta == 0 || _floatPopTimer > 0f) return;
            VisualElement host = _root?.Q<VisualElement>(className: "money-capsule");
            if (host == null) return;
            _floatPopTimer = 0.25f;

            string sign = delta > 0 ? "+" : "-";
            var pop = new Label($"{sign}${Mathf.Abs(delta):N0}");
            pop.pickingMode = PickingMode.Ignore;
            pop.AddToClassList("budget-float-pop");
            pop.style.color = delta > 0 ? new Color(0.298f, 0.851f, 0.482f) : new Color(0.949f, 0.388f, 0.388f);
            host.Add(pop);
            pop.schedule.Execute(() => pop.AddToClassList("fly")).StartingIn(16);
            pop.schedule.Execute(() => pop.RemoveFromHierarchy()).StartingIn(980);
        }

        private void HandleNotification(string msg)
        {
            if (_lblToast == null) return;
            _lblToast.text = msg;
            _toastIdleTimer = 0f;
            _lblToast.RemoveFromClassList("toast-idle");
            PunchElement(_lblToast, "toast-bump", 180);
        }

        private void HandleChirperPost(string post)
        {
            if (_lblToast == null) return;
            _lblToast.text = post;
            _toastIdleTimer = 0f;
            _lblToast.RemoveFromClassList("toast-idle");
            PunchElement(_lblToast, "toast-bump", 180);
        }

        private void HandleCompensationClosed()
        {
            _compModal?.AddToClassList("hidden");
        }

        public bool IsPointerOverUI()
        {
            if (_root == null || _root.panel == null) return false;
            if ((_compModal != null && !_compModal.ClassListContains("hidden")) ||
                (_economyModal != null && !_economyModal.ClassListContains("hidden")) ||
                (_statsModal != null && !_statsModal.ClassListContains("hidden")) ||
                (_settingsModal != null && !_settingsModal.ClassListContains("hidden")) ||
                (_mainMenuModal != null && !_mainMenuModal.ClassListContains("hidden")))
                return true;

            Vector3 mPos = AgriInput.MousePosition;
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(mPos.x, Screen.height - mPos.y));
            VisualElement picked = _root.panel.Pick(panelPos);
            return picked != null && picked != _root && picked != _csRoot && picked != _pauseFrame && picked != _lblToast && picked != _lblBuildCostPill && picked != _bottomDock && picked != _subDrawerDock && picked != _hoverGuideBox;
        }

        private readonly Dictionary<string, Button> _catButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, int> _activeSubTab = new Dictionary<string, int>();
        private readonly Dictionary<string, SubGroupDef[]> _catalog = new Dictionary<string, SubGroupDef[]>
        {
            ["catRoads"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Đường Phố",
                    Header = "ĐƯỜNG PHỐ TỰ DO (THẲNG / CONG / CAO ĐỘ)",
                    ShowSplineControls = true,
                    Items = new[]
                    {
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.TwoLane,      Title = "2 Làn",      Cost = 35, ThumbIcon = "rd_2lane",      Spec = "Đường 2 làn tự do ($35/m) · Qua sông tự dựng Cầu Treo!" },
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.TwoLaneTree,  Title = "2 Làn Cây",  Cost = 45, ThumbIcon = "rd_2lane_tree", Spec = "Đường 2 làn trồng cây xanh ($45/m)" },
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.FourLane,     Title = "4 Làn",      Cost = 55, ThumbIcon = "rd_4lane",      Spec = "Đường 4 làn vạch đôi vàng ($55/m)" },
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.FourLaneTree, Title = "Đại Lộ Cây", Cost = 65, ThumbIcon = "rd_4lane_tree", Spec = "Đại lộ dải phân cách xanh ($65/m)" },
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.SixLane,      Title = "6 Làn",      Cost = 80, ThumbIcon = "rd_6lane",      Spec = "Đại lộ 6 làn chống kẹt xe ($80/m)" },
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.OneWay,       Title = "1 Chiều",    Cost = 40, ThumbIcon = "rd_oneway",     Spec = "Đường 1 chiều phân luồng ($40/m)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Cao Tốc & Cầu",
                    Header = "CAO TỐC, CẦU VƯỢT, HẦM & VÒNG XOAY",
                    ShowSplineControls = true,
                    Items = new[]
                    {
                        new SubToolDef { IsSplineRoad = true, SplineType = SplineRoadType.Highway, Title = "Cao Tốc",   Cost = 95,  ThumbIcon = "rd_highway",    Spec = "Cao tốc trên cao / liên vùng ($95/m)" },
                        new SubToolDef { Zone = ZoneType.Overpass,   Title = "Cầu Cạn",   Cost = 380, ThumbIcon = "th_overpass",   Spec = "Cầu cạn trên cao · 12 xe/ô" },
                        new SubToolDef { Zone = ZoneType.Underpass,  Title = "Hầm Chui",  Cost = 420, ThumbIcon = "th_tunnel",     Spec = "Hầm chui đô thị · 11 xe/ô" },
                        new SubToolDef { Zone = ZoneType.SeaTunnel,  Title = "Hầm Biển",  Cost = 620, ThumbIcon = "th_tunnel",     Spec = "Đặt trên Sông/Biển · 12 xe/ô" },
                        new SubToolDef { Zone = ZoneType.Bridge,     Title = "Cầu Sông",  Cost = 300, ThumbIcon = "th_bridge",     Spec = "Cầu bắc qua Sông" },
                        new SubToolDef { Zone = ZoneType.Roundabout, Title = "Bùng Binh", Cost = 420, ThumbIcon = "th_roundabout", Spec = "Vòng xoay giải tỏa kẹt xe · 10 xe/ô" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Điều Tiết",
                    Header = "TRẠM THU PHÍ, ĐÈN GIAO THÔNG & ĐƯỜNG ĐẤT",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.TollBooth,          Title = "Thu Phí",   Cost = 420, ThumbIcon = "th_toll",          Spec = "Thu $12 mỗi xe đi qua (Mở 80 dân)" },
                        new SubToolDef { Zone = ZoneType.TrafficLightToggle, Title = "Đèn GT",    Cost = 0,   ThumbIcon = "th_traffic_light", Spec = "Bật/tắt đèn ngã tư (Mở 80 dân)" },
                        new SubToolDef { Zone = ZoneType.StopSignToggle,     Title = "Biển Dừng", Cost = 0,   ThumbIcon = "th_traffic_light", Spec = "Gắn/gỡ biển dừng (Mở 80 dân)" },
                        new SubToolDef { Zone = ZoneType.DirtRoad,           Title = "Đường Đất", Cost = 60,  ThumbIcon = "th_road_dirt",     Spec = "Đường nông thôn giá rẻ · 2 xe/ô" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Công Cộng",
                    Header = "GIAO THÔNG CÔNG CỘNG (BUÝT, TÀU & METRO)",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.BusDepot,     Title = "Xe Buýt",   Cost = 520,  ThumbIcon = "th_bus",      Spec = "Giảm 25% xe con (Mở 320 dân)" },
                        new SubToolDef { Zone = ZoneType.BusStop,      Title = "Trạm Buýt", Cost = 90,   ThumbIcon = "th_bus_stop", Spec = "Kết nối tuyến xe buýt & giảm kẹt xe (Mở 80 dân)" },
                        new SubToolDef { Zone = ZoneType.RailTrack,    Title = "Đường Ray", Cost = 120,  ThumbIcon = "th_rail",     Spec = "Đặt đường sắt cho tàu chạy" },
                        new SubToolDef { Zone = ZoneType.TrainStation, Title = "Ga Tàu",    Cost = 950,  ThumbIcon = "th_train", Spec = "Chạy Tàu cao tốc 3D" },
                        new SubToolDef { Zone = ZoneType.MetroStation, Title = "Ga Metro",  Cost = 1100, ThumbIcon = "th_metro", Spec = "Tàu điện ngầm (-35% xe con, +$55/ngày)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Thủy & Bay",
                    Header = "ĐƯỜNG THỦY, TÀU NGẦM & HÀNG KHÔNG",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.FerryPier,     Title = "Bến Phà",  Cost = 480,  ThumbIcon = "th_ferry",     Spec = "Chạy Phà 3D trên sông" },
                        new SubToolDef { Zone = ZoneType.SubmarineDock, Title = "Tàu Ngầm", Cost = 780,  ThumbIcon = "th_submarine", Spec = "Tuần tra Tàu ngầm" },
                        new SubToolDef { Zone = ZoneType.Airport,       Title = "Sân Bay",  Cost = 1600, ThumbIcon = "th_airport",   Spec = "Máy bay bay vòng +$95" },
                    }
                },
            },
            ["catZones"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Dân Cư",
                    Header = "PHÂN KHU DÂN CƯ & NHÀ PHỐ",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.ZoneODT,     Title = "Đất Ở Thấp", Cost = 40, ThumbIcon = "th_zone_res", Spec = "Ngoại ô thấp tầng Lv.1–2 (Hồng nhạt)" },
                        new SubToolDef { Zone = ZoneType.ZoneODTHigh, Title = "Đất Ở Cao",  Cost = 70, ThumbIcon = "th_res_high", Spec = "Cao ốc Lv.2–5 (Đỏ hồng · Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.ZoneSH,      Title = "Shophouse",  Cost = 65, ThumbIcon = "th_zone_res", Spec = "Bám đường 2-4 làn (Cam)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Kinh Tế",
                    Header = "THƯƠNG MẠI, VĂN PHÒNG, KCN & NÔNG NGHIỆP",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.ZoneTMDV,   Title = "Thương Mại",  Cost = 50, ThumbIcon = "th_market",    Spec = "Chợ / TMDV (Xanh dương)" },
                        new SubToolDef { Zone = ZoneType.ZoneOffice, Title = "Văn Phòng",   Cost = 65, ThumbIcon = "th_office",    Spec = "Việc làm sạch, thuế cao (Xanh lơ · Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.ZoneKCN,    Title = "Đất KCN",     Cost = 55, ThumbIcon = "th_factory",   Spec = "Kho Silo & Nhà máy chế biến (Tím)" },
                        new SubToolDef { Zone = ZoneType.ZoneCNN,    Title = "Nông Nghiệp", Cost = 25, ThumbIcon = "th_zone_farm", Spec = "Nông dân tự trồng Lúa mì (Vàng)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Xóa Ô",
                    Header = "XÓA QUY HOẠCH ĐẤT TRỐNG",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.ZoneClear, Title = "Xóa Phân Ô", Cost = 0, ThumbIcon = "th_zone_clear", Spec = "Phím tắt X · Kéo xóa phân ô tô sai" },
                    }
                },
            },
            ["catAgri"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Nông Sản",
                    Header = "NÔNG SẢN & CHỢ",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.FarmPlot,        Title = "Ruộng Lúa",   Cost = 180, ThumbIcon = "th_zone_farm",  Spec = "Thu hoạch Lúa mì (x1.8 đất phù sa)" },
                        new SubToolDef { Zone = ZoneType.IrrigationCanal, Title = "Kênh Tưới",   Cost = 25,  ThumbIcon = "th_irrigation", Spec = "Nối nước từ Sông / Tháp Nước / Ống Ngầm vào Ruộng Lúa (+85% tốc độ lúa)" },
                        new SubToolDef { Zone = ZoneType.AgriSilo,        Title = "Kho Silo",    Cost = 360, ThumbIcon = "th_silo",       Spec = "Tăng +1 sản lượng ruộng bán kính 4 ô" },
                        new SubToolDef { Zone = ZoneType.FoodFactory,   Title = "Nhà Máy Bột", Cost = 620, ThumbIcon = "th_factory",   Spec = "Chế biến Lúa → Thực phẩm & Xuất khẩu" },
                        new SubToolDef { Zone = ZoneType.AgriMarket,    Title = "Chợ Nông",    Cost = 450, ThumbIcon = "th_market",    Spec = "Điểm bán nông sản cho dân" },
                        new SubToolDef { Zone = ZoneType.CargoTerminal, Title = "Xuất Khẩu",   Cost = 850, ThumbIcon = "th_cargo",     Spec = "Xuất khẩu thu ngoại tệ ($185/chuyến)" },
                    }
                }
            },
            ["catPower"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Điện",
                    Header = "LƯỚI ĐIỆN PHÂN PHỐI (22 kV → HẠ ÁP 0.4 kV / 220 V)",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.WindTurbine,  Title = "Tua-bin 22kV", Cost = 400,  ThumbIcon = "th_wind",       Spec = "Phát +14 MW đồng bằng / +22 MW trên đồi" },
                        new SubToolDef { Zone = ZoneType.HydroDam,     Title = "Thủy Điện",    Cost = 1100, ThumbIcon = "th_hydro_dam",  Spec = "Đặt trên Sông · +48 MW (Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.NuclearPlant, Title = "Hạt Nhân",     Cost = 2400, ThumbIcon = "th_nuclear",    Spec = "+95 MW (cần nước làm mát · Mở 500 dân)" },
                        new SubToolDef { Zone = ZoneType.PowerLine,      Title = "Dây 22kV",     Cost = 45,   ThumbIcon = "th_pylon",      Spec = "Cáp 3 pha 22kV · 1 cột nối tối đa vùng 7×7 (cách 3 ô)" },
                        new SubToolDef { Zone = ZoneType.Substation,     Title = "Trạm Hạ Áp",   Cost = 320,  ThumbIcon = "th_substation", Spec = "MBA 22/0.4 kV (28 MW) cấp điện 220V bán kính 4 ô & qua Dây 220V" },
                        new SubToolDef { Zone = ZoneType.LowVoltageLine, Title = "Cột 220V",     Cost = 20,   ThumbIcon = "th_lv_wire",    Spec = "Đặt 1 cột điện cách nhau tối đa 4 ô · Tự nối trục & tỏa dây vào các hộ dân xung quanh (bán kính 3 ô)" },
                    }
                }
            },
            ["catWater"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Nước",
                    Header = "CẤP NƯỚC, THOÁT NƯỚC THẢI & Ô NHIỄM DÒNG SÔNG",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.WaterTower,     Title = "Tháp Nước",     Cost = 380, ThumbIcon = "th_water",      Spec = "+14 m³ Nước sạch (không phụ thuộc sông) & tưới ruộng bán kính 3 ô" },
                        new SubToolDef { Zone = ZoneType.WaterPump,      Title = "Trạm Bơm Sông", Cost = 460, ThumbIcon = "th_water_pump", Spec = "+28 m³ Nước · ĐẶT THƯỢNG NGUỒN! Hút nước bẩn sẽ gây dịch bệnh!" },
                        new SubToolDef { Zone = ZoneType.SewageOutlet,   Title = "Cống Xả Thải",  Cost = 340, ThumbIcon = "th_sewage",     Spec = "+24 m³ Xả thải · Bắt buộc đặt HẠ NGUỒN để tránh ô nhiễm trạm bơm!" },
                        new SubToolDef { Zone = ZoneType.WaterTreatment, Title = "Nhà Máy XLNT",  Cost = 760, ThumbIcon = "th_treatment",  Spec = "+42 m³ Xử lý sạch 85% nước thải trước khi trả về sông" },
                        new SubToolDef { Zone = ZoneType.WaterPipe,       Title = "Ống Ngầm",      Cost = 30,  ThumbIcon = "th_water_pipe", Spec = "Kéo ống nước ngầm nối nhà dân & công trình tách rời đường (không cần đền bù)" },
                        new SubToolDef { Zone = ZoneType.IrrigationCanal, Title = "Kênh Tưới",     Cost = 25,  ThumbIcon = "th_irrigation", Spec = "Đào mương dẫn nước từ Sông / Tháp Nước / Ống Ngầm vào Ruộng Lúa (+85% tốc độ lúa)" },
                    }
                }
            },
            ["catGarbage"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Rác",
                    Header = "RÁC THẢI ĐÔ THỊ & TÁI CHẾ PHÂN BÓN HỮU CƠ",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.Landfill,     Title = "Bãi Rác",        Cost = 360, ThumbIcon = "th_landfill", Spec = "Điều Xe Rác xanh thu gom rác toàn thành phố (chịu ảnh hưởng Kẹt Xe!)" },
                        new SubToolDef { Zone = ZoneType.CompostPlant, Title = "Nhà Máy Ủ Phân", Cost = 640, ThumbIcon = "th_compost",  Spec = "Thu gom rác + biến rác thành Phân Hữu Cơ tăng +40% tốc độ lớn ruộng (R=4)" },
                    }
                }
            },
            ["catServices"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "An Ninh & Y Tế",
                    Header = "CỨU HỎA, Y TẾ, CẢNH SÁT & MAI TÁNG",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.FireStation,   Title = "Cứu Hỏa",     Cost = 540,  ThumbIcon = "th_fire",        Spec = "Dập cháy · Mở 180 dân" },
                        new SubToolDef { Zone = ZoneType.Clinic,        Title = "Phòng Khám",  Cost = 560,  ThumbIcon = "th_clinic",      Spec = "Chữa bệnh cơ bản · Mở 180 dân" },
                        new SubToolDef { Zone = ZoneType.Hospital,      Title = "Bệnh Viện",   Cost = 1150, ThumbIcon = "th_hospital",    Spec = "Bệnh viện lớn (2 xe cấp cứu, +18 giá đất · Mở 320 dân)" },
                        new SubToolDef { Zone = ZoneType.PoliceStation, Title = "Cảnh Sát",    Cost = 580,  ThumbIcon = "th_police",      Spec = "Giảm tội phạm · Mở 180 dân" },
                        new SubToolDef { Zone = ZoneType.Cemetery,      Title = "Nghĩa Trang", Cost = 480,  ThumbIcon = "th_cemetery",    Spec = "Xe tang giải quyết Death Wave · Mở 320 dân" },
                        new SubToolDef { Zone = ZoneType.Crematorium,   Title = "Lò Hỏa Táng", Cost = 680,  ThumbIcon = "th_crematorium", Spec = "Mai táng công suất cao chống Death Wave (Mở 320 dân)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Giáo Dục & Du Lịch",
                    Header = "GIÁO DỤC 3 CẤP & LƯU TRÚ DU LỊCH",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.ElementarySchool, Title = "Tiểu Học",   Cost = 380, ThumbIcon = "th_elementary", Spec = "+16% Dân trí & +8 giá đất (Mở 80 dân)" },
                        new SubToolDef { Zone = ZoneType.HighSchool,       Title = "Trung Học",  Cost = 640, ThumbIcon = "th_highschool", Spec = "+22% Dân trí & +12 giá đất (Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.AgriUniversity,   Title = "Đại Học",    Cost = 920, ThumbIcon = "th_university", Spec = "+28% Dân trí & Cao ốc Lv.5 (Mở 320 dân)" },
                        new SubToolDef { Zone = ZoneType.TouristHotel,     Title = "Khách Sạn",  Cost = 720, ThumbIcon = "th_hotel",      Spec = "+15 Du khách & +$45/ngày (Mở 180 dân)" },
                    }
                },
            },
            ["catPark"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Cây Xanh",
                    Header = "CÔNG VIÊN & CÂY XANH",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.Park,        Title = "Công Viên",  Cost = 200, ThumbIcon = "th_park",   Spec = "Tăng Giá trị đất & giúp nhà lên Lv.5" },
                        new SubToolDef { Zone = ZoneType.PlantForest, Title = "Trồng Rừng", Cost = 40,  ThumbIcon = "tb_forest", Spec = "Kéo chuột phủ rừng xanh" },
                    }   
                },
                new SubGroupDef
                {
                    TabName = "Địa Hình",
                    Header = "SAN LẤP ĐỊA HÌNH & BỜ KÈ",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.TerraformRaise, Title = "Nâng Đất", Cost = 80, ThumbIcon = "th_terraform_up",   Spec = "Đắp đất / Lấp sông (Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.TerraformLower, Title = "Đào Kênh", Cost = 80, ThumbIcon = "th_terraform_down", Spec = "Hạ đất / Đào sông mới (Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.QuayWall,       Title = "Bờ Kè",    Cost = 90, ThumbIcon = "th_quay",           Spec = "Chống lũ & +10 Giá trị đất (Mở 180 dân)" },
                        new SubToolDef { Zone = ZoneType.MoveItTool,     Title = "Di Dời",   Cost = 0,  ThumbIcon = "th_move_it",        Spec = "Move It: Nhấc công trình công cộng sang ô trống (Phí 20%)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Biểu Tượng",
                    Header = "CÔNG TRÌNH BIỂU TƯỢNG ĐÔ THỊ",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.MayorStatue,    Title = "Tượng Đài",    Cost = 750, ThumbIcon = "th_statue",          Spec = "Biểu tượng Thị trưởng (+Giá trị đất)" },
                        new SubToolDef { Zone = ZoneType.ClockTower,     Title = "Tháp Đồng Hồ", Cost = 880, ThumbIcon = "th_clock",           Spec = "Biểu tượng trung tâm thành phố" },
                        new SubToolDef { Zone = ZoneType.FloatingMarket, Title = "Chợ Nổi",      Cost = 680, ThumbIcon = "th_floating_market", Spec = "Đặt trên Sông · Đặc sản sông nước!" },
                        new SubToolDef { Zone = ZoneType.Pagoda,         Title = "Chùa Cổ",      Cost = 960, ThumbIcon = "th_pagoda",          Spec = "Di sản văn hóa tâm linh" },
                    }
                },
            },
            ["catPolicy"] = new[]
            {
                new SubGroupDef
                {
                    TabName = "Sắc Lệnh",
                    Header = "SẮC LỆNH THỊ TRƯỞNG & MỞ KHÓA",
                    Items = new[]
                    {
                        new SubToolDef { IsPolicy = true, PolicyId = "agri",   Title = "Trợ Giá Lúa", ThumbIcon = "tb_agri",    Spec = "Ruộng chín nhanh +40% ($35/ngày)" },
                        new SubToolDef { IsPolicy = true, PolicyId = "truck",  Title = "Ưu Tiên Xe",  ThumbIcon = "tb_traffic", Spec = "Tăng +1 sức chứa đường ($25/ngày)" },
                        new SubToolDef { IsPolicy = true, PolicyId = "land",   Title = "Quỹ Đền Bù",  ThumbIcon = "tb_policy",  Spec = "Giảm 20% giá đền bù & +7% uy tín" },
                        new SubToolDef { IsPolicy = true, PolicyId = "unlock", Title = "Mở Tất Cả",   ThumbIcon = "tb_info",    Spec = "Bỏ khóa Cột mốc dân số (Freeplay)" },
                    }
                },
                new SubGroupDef
                {
                    TabName = "Chia Quận",
                    Header = "CHIA QUẬN — CHỌN QUẬN ĐỂ TÔ VÙNG & ĐẶT TÊN TRỰC TIẾP",
                    Items = new[]
                    {
                        new SubToolDef { Zone = ZoneType.DistrictBrush1, Title = "Quận 1", Cost = 0, ThumbIcon = "th_district", Spec = "Tô vùng Quận 1" },
                        new SubToolDef { Zone = ZoneType.DistrictBrush2, Title = "Quận 2", Cost = 0, ThumbIcon = "th_district", Spec = "Tô vùng Quận 2" },
                        new SubToolDef { Zone = ZoneType.DistrictBrush3, Title = "Quận 3", Cost = 0, ThumbIcon = "th_district", Spec = "Tô vùng Quận 3" },
                    }
                },
            },
        };

        private string _activeCategory = "catRoads";

        public void Init(UIDocument doc, bool isLiveReload = false)
        {
            _doc = doc;
            _root = doc.rootVisualElement;
            if (_root == null) return;

            var uss = Resources.Load<StyleSheet>("UI/CityHUD");
            if (uss != null && !_root.styleSheets.Contains(uss))
                _root.styleSheets.Add(uss);
            _root.style.flexGrow = 1f;
            _root.style.width = Length.Percent(100);
            _root.style.height = Length.Percent(100);
            _root.pickingMode = PickingMode.Ignore;
            _csRoot = _root.Q<VisualElement>("root");
            if (_csRoot != null) _csRoot.pickingMode = PickingMode.Ignore;

            if (!_hasCachedFont)
            {
                Font uiFont = Resources.Load<Font>("Fonts/Phudu-SemiBold")
                           ?? Resources.Load<Font>("Fonts/Phudu-Bold")
                           ?? Resources.Load<Font>("Fonts/BricolageGrotesque-SemiBold")
                           ?? Font.CreateDynamicFontFromOSFont("Segoe UI", 48)
                           ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (uiFont != null)
                {
                    FontAsset sdf = FontAsset.CreateFontAsset(uiFont, 52, 5, GlyphRenderMode.SDFAA, 2048, 2048);
                    _cachedFontDef = sdf != null ? FontDefinition.FromSDFFont(sdf) : FontDefinition.FromFont(uiFont);
                    _hasCachedFont = true;
                }
            }
            if (_hasCachedFont)
                _root.style.unityFontDefinition = _cachedFontDef;

            if (!_hasDisplayFont)
            {
                Font dispFont = Resources.Load<Font>("Fonts/TiltWarp-Regular")
                             ?? Resources.Load<Font>("Fonts/Fraunces-Bold")
                             ?? Resources.Load<Font>("Fonts/Prata-Regular");
                if (dispFont != null)
                {
                    FontAsset dispSdf = FontAsset.CreateFontAsset(dispFont, 60, 5, GlyphRenderMode.SDFAA, 2048, 2048);
                    _displayFontDef = dispSdf != null ? FontDefinition.FromSDFFont(dispSdf) : FontDefinition.FromFont(dispFont);
                    _hasDisplayFont = true;
                }
            }

            if (!_hasTelemetryFont)
            {
                Font telFont = Resources.Load<Font>("Fonts/Bungee-Regular")
                            ?? Resources.Load<Font>("Fonts/Rowdies-Bold")
                            ?? Resources.Load<Font>("Fonts/ChakraPetch-Bold");
                if (telFont != null)
                {
                    FontAsset telSdf = FontAsset.CreateFontAsset(telFont, 52, 5, GlyphRenderMode.SDFAA, 2048, 2048);
                    _telemetryFontDef = telSdf != null ? FontDefinition.FromSDFFont(telSdf) : FontDefinition.FromFont(telFont);
                    _hasTelemetryFont = true;
                }
            }

            _pauseFrame = _root.Q<VisualElement>("pauseFrame");
            if (_pauseFrame != null) _pauseFrame.pickingMode = PickingMode.Ignore;
            _bottomDock = _root.Q<VisualElement>("bottomDock");
            if (_bottomDock != null) _bottomDock.pickingMode = PickingMode.Ignore;
            _subDrawerDock = _root.Q<VisualElement>("subDrawerDock");
            if (_subDrawerDock != null) _subDrawerDock.pickingMode = PickingMode.Ignore;
            _hoverGuideBox = _root.Q<VisualElement>("hoverGuideBox");
            if (_hoverGuideBox != null) _hoverGuideBox.pickingMode = PickingMode.Ignore;
            _lblHoverTitle = _root.Q<Label>("lblHoverTitle");
            _lblHoverCost = _root.Q<Label>("lblHoverCost");
            _lblHoverDesc = _root.Q<Label>("lblHoverDesc");
            _lblHoverControls = _root.Q<Label>("lblHoverControls");
            _dateBox = _root.Q<VisualElement>("dateBox");
            _subDrawerWrap = _root.Q<VisualElement>("subDrawerWrap");
            _btnDrawerClose = _root.Q<Button>("btnDrawerClose");
            if (_btnDrawerClose != null)
            {
                _btnDrawerClose.focusable = false;
                _btnDrawerClose.tooltip = "Thu gọn khay công cụ (bấm lại icon ở thanh dưới để mở)";
                _btnDrawerClose.clicked += () => CloseBuildTool();
            }   
            _subTabStrip = _root.Q<VisualElement>("subTabStrip");
            _toolOptionsPanel = _root.Q<VisualElement>("toolOptionsPanel");
            _subDrawer = _root.Q<VisualElement>("subDrawer");
            _toolbarTier = _root.Q<VisualElement>("toolbarTier");
            _infoPanel = _root.Q<VisualElement>("infoPanel");
            _infoBars = _root.Q<VisualElement>("infoBars");
            _inspMeters = _root.Q<VisualElement>("inspMeters");
            _compModal = _root.Q<VisualElement>("compModal");
            _economyModal = _root.Q<VisualElement>("economyModal");
            _settingsModal = _root.Q<VisualElement>("settingsModal");
            _btnSetSave = _root.Q<Button>("btnSetSave");
            _btnSetLoad = _root.Q<Button>("btnSetLoad");
            _btnSetMute = _root.Q<Button>("btnSetMute");
            _btnSetLockBorder = _root.Q<Button>("btnSetLockBorder");
            _btnSetShrinkBorder = _root.Q<Button>("btnSetShrinkBorder");
            _btnSetNewSeed = _root.Q<Button>("btnSetNewSeed");
            _btnSetClose = _root.Q<Button>("btnSetClose");
            _statsModal = _root.Q<VisualElement>("statsModal");
            _chartPop = _root.Q<VisualElement>("chartPop");
            _chartBudget = _root.Q<VisualElement>("chartBudget");
            _chartNet = _root.Q<VisualElement>("chartNet");
            _mainMenuModal = _root.Q<VisualElement>("mainMenuModal");
            _biomePickerGrid = _root.Q<VisualElement>("biomePickerGrid");
            _tutorialCard = _root.Q<VisualElement>("tutorialCard");
            _lblMenuSeed = _root.Q<Label>("lblMenuSeed");
            _lblTutStep = _root.Q<Label>("lblTutStep");
            _btnMenuPlay = _root.Q<Button>("btnMenuPlay");
            _btnMenuContinue = _root.Q<Button>("btnMenuContinue");
            _btnMenuNewSeed = _root.Q<Button>("btnMenuNewSeed");
            _btnMapSmall = _root.Q<Button>("btnMapSmall");
            _btnMapMedium = _root.Q<Button>("btnMapMedium");
            _btnMapLarge = _root.Q<Button>("btnMapLarge");
            _btnTutClose = _root.Q<Button>("btnTutClose");

            _buildingInspector = _root.Q<VisualElement>("buildingInspector");
            _inspProblems = _root.Q<ScrollView>("inspProblems");
            if (_inspProblems != null)
                _inspProblems.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _lblInspTitle = _root.Q<Label>("lblInspTitle");
            _lblInspSub = _root.Q<Label>("lblInspSub");
            _lblInspStats = _root.Q<Label>("lblInspStats");
            _lblInspVoice = _root.Q<Label>("lblInspVoice");
            _btnInspClose = _root.Q<Button>("btnInspClose");
            if (_btnInspClose != null) _btnInspClose.clicked += HideBuildingInspector;

            _lblDrawerCat = _root.Q<Label>("lblDrawerCategory");
            _lblDrawerSpec = _root.Q<Label>("lblDrawerSpec");

            _rciRes = _root.Q<VisualElement>("rciRes");
            _rciResHigh = _root.Q<VisualElement>("rciResHigh");
            _rciCom = _root.Q<VisualElement>("rciCom");
            _rciAgri = _root.Q<VisualElement>("rciAgri");
            _rciOffice = _root.Q<VisualElement>("rciOffice");
            _milestoneFill = _root.Q<VisualElement>("milestoneFill");
            _lblMilestoneBadge = _root.Q<Label>("lblMilestoneBadge");
            _lblMilestoneTitle = _root.Q<Label>("lblMilestoneTitle");

            _lblDate = _root.Q<Label>("lblDate");
            _lblBudget = _root.Q<Label>("lblBudget");
            _lblDelta = _root.Q<Label>("lblDelta");
            _lblPop = _root.Q<Label>("lblPop");
            _lblTrafficShort = _root.Q<Label>("lblTrafficShort");
            _lblApproval = _root.Q<Label>("lblApproval");
            _lblToast = _root.Q<Label>("lblToast");
            if (_lblToast != null) _lblToast.pickingMode = PickingMode.Ignore;
            _lblBuildCostPill = _root.Q<Label>("lblBuildCostPill");
            if (_lblBuildCostPill != null) _lblBuildCostPill.pickingMode = PickingMode.Ignore;
            _btnBudgetPanel = _root.Q<Button>("btnBudgetPanel");
            if (_btnBudgetPanel != null)
            {
                _btnBudgetPanel.focusable = false;
                _btnBudgetPanel.tooltip = "Bấm để mở Tài Chính, Thuế & Vay Vốn";
                _btnBudgetPanel.clicked += () =>
                {
                    if (_economyModal == null) return;
                    bool hidden = _economyModal.ClassListContains("hidden");
                    CityAudioManager.Instance?.PlayClick();
                    if (hidden)
                    {
                        AnimateModalIn(_economyModal);
                        _economyOpenedOnce = true;
                    }
                    else
                    {
                        _economyModal.AddToClassList("hidden");
                    }
                    _btnEconomyView?.EnableInClassList("active", hidden);
                    RefreshEconomyModal();
                };
            }
            _lblInfoDetails = _root.Q<Label>("lblInfoDetails");
            _lblCompDesc = _root.Q<Label>("lblCompDesc");

            _lblTaxRes = _root.Q<Label>("lblTaxRes");
            _lblTaxCom = _root.Q<Label>("lblTaxCom");
            _lblTaxAgri = _root.Q<Label>("lblTaxAgri");
            _lblPowerBud = _root.Q<Label>("lblPowerBud");
            _lblWaterBud = _root.Q<Label>("lblWaterBud");
            _lblLoanInfo = _root.Q<Label>("lblLoanInfo");
            _txtDist1 = _root.Q<TextField>("txtDist1");
            _txtDist2 = _root.Q<TextField>("txtDist2");
            _txtDist3 = _root.Q<TextField>("txtDist3");
            _txtCityName = _root.Q<TextField>("txtCityName");
            if (_txtCityName != null)
            {
                _txtCityName.maxLength = 26;
                _txtCityName.tooltip = "Bấm để đổi tên thành phố";
                _txtCityName.RegisterValueChangedCallback(evt => CitySimulationManager.Instance?.SetCityName(evt.newValue));
            }
            _lblDist1Tax = _root.Q<Label>("lblDist1Tax");
            _lblDist2Tax = _root.Q<Label>("lblDist2Tax");
            _lblDist3Tax = _root.Q<Label>("lblDist3Tax");

            _btnPause = _root.Q<Button>("btnPause");
            _btnSpeed1 = _root.Q<Button>("btnSpeed1");
            _btnSpeed2 = _root.Q<Button>("btnSpeed2");
            _btnSpeed3 = _root.Q<Button>("btnSpeed3");
            _btnSeasonChip = _root.Q<Button>("btnSeasonChip");
            _btnWeatherChip = _root.Q<Button>("btnWeatherChip");
            _btnTimePhase = _root.Q<Button>("btnTimePhase");
            if (_btnPause != null) _btnPause.focusable = false;
            if (_btnSpeed1 != null) _btnSpeed1.focusable = false;
            if (_btnSpeed2 != null) _btnSpeed2.focusable = false;
            if (_btnSpeed3 != null) _btnSpeed3.focusable = false;
            if (_btnSeasonChip != null)
            {
                _btnSeasonChip.focusable = false;
                _btnSeasonChip.tooltip = "Bấm để đổi Mùa (Xuân / Hạ / Thu / Đông)";
                _btnSeasonChip.clicked += () =>
                {
                    DayNightSeasonManager.Instance?.CycleSeasonManual();
                    RefreshTimePhaseButton();
                };
            }
            if (_btnWeatherChip != null)
            {
                _btnWeatherChip.focusable = false;
                _btnWeatherChip.tooltip = "Bấm để đổi thời tiết (Nắng / Mây / Mưa)";
                _btnWeatherChip.clicked += () =>
                {
                    DayNightSeasonManager.Instance?.CycleWeatherManual();
                    RefreshTimePhaseButton();
                };
            }
            if (_btnTimePhase != null)
            {
                _btnTimePhase.focusable = false;
                _btnTimePhase.tooltip = "Bấm để đổi ánh sáng: Sáng / Trưa / Chiều Hoàng Hôn / Tối (Phím T: tua nhanh)";
                _btnTimePhase.clicked += () =>
                {
                    DayNightSeasonManager.Instance?.CycleTimePreset();
                    RefreshTimePhaseButton();
                };
                RefreshTimePhaseButton();
            }
            _btnBulldoze = _root.Q<Button>("btnBulldoze");
            _btnInfoView = _root.Q<Button>("btnInfoView");
            _btnTrafficView = _root.Q<Button>("btnTrafficView");
            _btnPowerView = _root.Q<Button>("btnPowerView");
            _btnWaterView = _root.Q<Button>("btnWaterView");
            _btnLandValView = _root.Q<Button>("btnLandValView");
            _btnPollView = _root.Q<Button>("btnPollView");
            _btnEconomyView = _root.Q<Button>("btnEconomyView");
            _btnStatsView = _root.Q<Button>("btnStatsView");
            _btnStatsClose = _root.Q<Button>("btnStatsClose");
            _btnUndo = _root.Q<Button>("btnUndo");
            if (_btnUndo != null)
            {
                _btnUndo.tooltip = "Hoàn tác (Ctrl+Z) · Làm lại (Ctrl+Y)";
                _btnUndo.clicked += TriggerUndo;
            }
            if (CityUndoManager.Instance != null)
                CityUndoManager.Instance.OnHistoryChanged += RefreshUndoButton;
            RefreshUndoButton();

            _quickSearchBox = _root.Q<VisualElement>("quickSearchBox");
            _quickSearchResults = _root.Q<ScrollView>("quickSearchResults");
            _txtQuickSearch = _root.Q<TextField>("txtQuickSearch");
            _btnQuickSearch = _root.Q<Button>("btnQuickSearch");
            _btnQsClose = _root.Q<Button>("btnQsClose");
            if (_btnQuickSearch != null)
            {
                _btnQuickSearch.tooltip = "Tìm nhanh công trình (Ctrl+F)";
                _btnQuickSearch.clicked += ToggleQuickSearch;
            }
            if (_btnQsClose != null) _btnQsClose.clicked += () => _quickSearchBox?.AddToClassList("hidden");
            _txtQuickSearch?.RegisterValueChangedCallback(e => RefreshQuickSearchResults(e.newValue));

            _photoBar = _root.Q<VisualElement>("photoBar");
            _btnPhotoMode = _root.Q<Button>("btnPhotoMode");
            _btnPhotoTime = _root.Q<Button>("btnPhotoTime");
            _btnPhotoWeather = _root.Q<Button>("btnPhotoWeather");
            _btnPhotoLumina = _root.Q<Button>("btnPhotoLumina");
            _btnPhotoCapture = _root.Q<Button>("btnPhotoCapture");
            _btnPhotoExit = _root.Q<Button>("btnPhotoExit");
            if (_btnPhotoMode != null)
            {
                _btnPhotoMode.tooltip = "Chế độ Chụp ảnh (Phím H) · F12: Lưu ảnh PNG";
                _btnPhotoMode.clicked += () => SetPhotoMode(!_isPhotoMode);
            }
            if (_btnPhotoTime != null) _btnPhotoTime.clicked += () => { DayNightSeasonManager.Instance?.CycleTimePreset(); RefreshTimePhaseButton(); };
            if (_btnPhotoWeather != null) _btnPhotoWeather.clicked += () => DayNightSeasonManager.Instance?.CycleWeatherManual();
            if (_btnPhotoLumina != null) _btnPhotoLumina.clicked += () => { DayNightSeasonManager.Instance?.CycleLuminaPreset(); RefreshPhotoBarLabels(); };
            if (_btnPhotoCapture != null) _btnPhotoCapture.clicked += CaptureScreenshotPNG;
            if (_btnPhotoExit != null) _btnPhotoExit.clicked += () => SetPhotoMode(false);

            _btnHelpGear = _root.Q<Button>("btnHelpGear");

            if (_btnSetSave != null) _btnSetSave.clicked += () => { CitySaveSystem.SaveCity(); _settingsModal?.AddToClassList("hidden"); };
            if (_btnSetLoad != null) _btnSetLoad.clicked += () => { CitySaveSystem.LoadCity(); _settingsModal?.AddToClassList("hidden"); };
            if (_btnSetNewSeed != null) _btnSetNewSeed.clicked += () => { CityGridManager.Instance?.RegenerateNewSeedMap(); _settingsModal?.AddToClassList("hidden"); };
            if (_btnSetClose != null) _btnSetClose.clicked += () => _settingsModal?.AddToClassList("hidden");
            if (_btnSetMute != null)
            {
                _btnSetMute.clicked += () =>
                {
                    CityAudioManager.Instance?.ToggleMute();
                    RefreshSettingsMuteLabel();
                };
            }
            if (_btnSetLockBorder != null)
            {
                _btnSetLockBorder.clicked += () =>
                {
                    if (CityGridManager.Instance != null)
                    {
                        CityGridManager.Instance.LockCityBorder = !CityGridManager.Instance.LockCityBorder;
                        RefreshSettingsMuteLabel();
                        CitySimulationManager.Instance?.Notify(CityGridManager.Instance.LockCityBorder
                            ? "Đã KHÓA viền quy hoạch — không tự mở rộng khi xây sát mép."
                            : "Đã MỞ KHÓA viền quy hoạch — tự động mở rộng khi xây ra ngoài.");
                    }
                };
            }
            if (_btnSetShrinkBorder != null)
            {
                _btnSetShrinkBorder.clicked += () => CityGridManager.Instance?.TryShrinkCityLimits();
            }

            _btnCompFair = _root.Q<Button>("btnCompFair");
            _btnCompForced = _root.Q<Button>("btnCompForced");
            _btnCompCancel = _root.Q<Button>("btnCompCancel");

            SetIcon(_btnInfoView, "tb_info");
            SetIcon(_btnTrafficView, "tb_traffic");
            SetIcon(_btnPowerView, "tb_powerview");
            SetIcon(_btnWaterView, "tb_waterview");
            SetIcon(_btnLandValView, "tb_landval");
            SetIcon(_btnPollView, "tb_pollution");
            SetIcon(_btnEconomyView, "tb_economy");
            SetIcon(_btnStatsView, "tb_stats");
            SetIcon(_btnHelpGear, "tb_gear");
            SetIcon(_root.Q<VisualElement>("ico_bulldoze"), "tb_bulldoze");
            SetIcon(_root.Q<VisualElement>("menuLogoBanner"), "logo_agriskyline_banner");
            _hudBrandEmblem = _root.Q<VisualElement>("hudBrandEmblem");
            SetIcon(_hudBrandEmblem, "logo_agriskyline_emblem");
            SetIcon(_root.Q<VisualElement>("ico_money"), "tb_economy");
            SetIcon(_root.Q<VisualElement>("ico_pop"), "tb_services");

            if (_hasDisplayFont)
            {
                if (_txtCityName != null)
                {
                    _txtCityName.style.unityFontDefinition = _displayFontDef;
                    var innerInput = _txtCityName.Q(className: "unity-base-text-field__input");
                    if (innerInput != null) innerInput.style.unityFontDefinition = _displayFontDef;
                }
                if (_lblMilestoneTitle != null) _lblMilestoneTitle.style.unityFontDefinition = _displayFontDef;
                if (_lblInspTitle != null) _lblInspTitle.style.unityFontDefinition = _displayFontDef;
                if (_lblDrawerCat != null) _lblDrawerCat.style.unityFontDefinition = _displayFontDef;
                if (_lblToast != null) _lblToast.style.unityFontDefinition = _displayFontDef;
                foreach (var cls in new[] { "modal-title", "info-title", "menu-subtitle", "biome-name" })
                {
                    foreach (var el in _root.Query<Label>(className: cls).ToList())
                        el.style.unityFontDefinition = _displayFontDef;
                }
                foreach (var mb in _root.Query<Button>(className: "menu-btn").ToList())
                    mb.style.unityFontDefinition = _displayFontDef;
            }
            if (_hasTelemetryFont)
            {
                if (_lblBudget != null) _lblBudget.style.unityFontDefinition = _telemetryFontDef;
                if (_lblDelta != null) _lblDelta.style.unityFontDefinition = _telemetryFontDef;
                if (_lblPop != null) _lblPop.style.unityFontDefinition = _telemetryFontDef;
                if (_lblApproval != null) _lblApproval.style.unityFontDefinition = _telemetryFontDef;
                if (_lblTrafficShort != null) _lblTrafficShort.style.unityFontDefinition = _telemetryFontDef;
                if (_lblDate != null) _lblDate.style.unityFontDefinition = _telemetryFontDef;
                if (_btnTimePhase != null) _btnTimePhase.style.unityFontDefinition = _telemetryFontDef;
                if (_btnWeatherChip != null) _btnWeatherChip.style.unityFontDefinition = _telemetryFontDef;
                if (_btnSeasonChip != null) _btnSeasonChip.style.unityFontDefinition = _telemetryFontDef;
                if (_lblMilestoneBadge != null) _lblMilestoneBadge.style.unityFontDefinition = _telemetryFontDef;
                if (_lblBuildCostPill != null) _lblBuildCostPill.style.unityFontDefinition = _telemetryFontDef;
                foreach (var el in _root.Query<Label>(className: "card-cost").ToList())
                    el.style.unityFontDefinition = _telemetryFontDef;
            }

            BindCategory("catRoads",    "tb_roads");
            BindCategory("catZones",    "tb_zoning");
            BindCategory("catAgri",     "tb_agri");
            BindCategory("catPower",    "tb_power");
            BindCategory("catWater",    "tb_water");
            BindCategory("catGarbage",  "tb_garbage");
            BindCategory("catServices", "tb_services");
            BindCategory("catPark",     "tb_park");
            BindCategory("catPolicy",   "tb_policy");

            if (_btnInfoView != null)
            {
                _btnInfoView.clicked += () =>
                {
                    bool hidden = _infoPanel.ClassListContains("hidden");
                    CityAudioManager.Instance?.PlayClick();
                    if (hidden) AnimatePanelIn(_infoPanel, "enter-from-left");
                    else _infoPanel.AddToClassList("hidden");
                    _btnInfoView.EnableInClassList("active", hidden);
                    RefreshStats();
                };
            }

            if (_btnTrafficView != null)
            {
                _btnTrafficView.clicked += () =>
                {
                    CityGridManager.Instance?.ToggleTrafficHeatmap();
                    _btnTrafficView.EnableInClassList("active", CityGridManager.Instance.ShowTrafficHeatmap);
                    _btnPowerView?.RemoveFromClassList("active");
                    _btnWaterView?.RemoveFromClassList("active");
                };
            }

            if (_btnPowerView != null)
            {
                _btnPowerView.clicked += () =>
                {
                    if (PowerGridManager.Instance == null) return;
                    PowerGridManager.Instance.TogglePowerOverlay();
                    bool on = PowerGridManager.Instance.ShowPowerOverlay;
                    _btnPowerView.EnableInClassList("active", on);
                    if (on)
                    {
                        if (CityGridManager.Instance != null) CityGridManager.Instance.ShowTrafficHeatmap = false;
                        WaterSewageManager.Instance?.SetWaterOverlay(false);
                        _btnTrafficView?.RemoveFromClassList("active");
                        _btnWaterView?.RemoveFromClassList("active");
                        CitySimulationManager.Instance?.Notify("LƯỚI ĐIỆN: Cyan = 22 kV | Vàng = 220 V | Cam = Sụt áp | Đỏ = Mất điện");
                    }
                };
            }

            if (_btnWaterView != null)
            {
                _btnWaterView.clicked += () =>
                {
                    if (WaterSewageManager.Instance == null) return;
                    WaterSewageManager.Instance.ToggleWaterOverlay();
                    bool on = WaterSewageManager.Instance.ShowWaterOverlay;
                    _btnWaterView.EnableInClassList("active", on);
                    if (on)
                    {
                        if (CityGridManager.Instance != null) CityGridManager.Instance.ShowTrafficHeatmap = false;
                        PowerGridManager.Instance?.SetPowerOverlay(false);
                        _btnTrafficView?.RemoveFromClassList("active");
                        _btnPowerView?.RemoveFromClassList("active");
                        CitySimulationManager.Instance?.Notify("BẢN ĐỒ NƯỚC: Xanh dương = Nước sạch | Nâu tím = Sông ô nhiễm do Cống Xả Thải!");
                    }
                };
            }

            if (_btnLandValView != null)
            {
                _btnLandValView.clicked += () =>
                {
                    if (CityGridManager.Instance == null) return;
                    bool turnOn = CityGridManager.Instance.ActiveOverlay != InfoOverlayKind.LandValue;
                    CityGridManager.Instance.SetInfoOverlay(turnOn ? InfoOverlayKind.LandValue : InfoOverlayKind.None);
                    _btnLandValView.EnableInClassList("active", turnOn);
                    _btnPollView?.RemoveFromClassList("active");
                    _btnTrafficView?.RemoveFromClassList("active");
                    _btnPowerView?.RemoveFromClassList("active");
                    _btnWaterView?.RemoveFromClassList("active");
                    if (turnOn) CitySimulationManager.Instance?.Notify("BẢN ĐỒ GIÁ TRỊ ĐẤT: Xanh lá = Đất vàng | Nâu = Thấp (cần Công viên/Metro/Bờ kè)");
                };
            }

            if (_btnPollView != null)
            {
                _btnPollView.clicked += () =>
                {
                    if (CityGridManager.Instance == null) return;
                    bool turnOn = CityGridManager.Instance.ActiveOverlay != InfoOverlayKind.Pollution;
                    CityGridManager.Instance.SetInfoOverlay(turnOn ? InfoOverlayKind.Pollution : InfoOverlayKind.None);
                    _btnPollView.EnableInClassList("active", turnOn);
                    _btnLandValView?.RemoveFromClassList("active");
                    _btnTrafficView?.RemoveFromClassList("active");
                    _btnPowerView?.RemoveFromClassList("active");
                    _btnWaterView?.RemoveFromClassList("active");
                    if (turnOn) CitySimulationManager.Instance?.Notify("BẢN ĐỒ Ô NHIỄM: Tím = Cao | Cam = Trung bình | Xanh = Sạch");
                };
            }

            if (_btnStatsView != null)
            {
                _btnStatsView.clicked += () =>
                {
                    if (_statsModal == null) return;
                    bool hidden = _statsModal.ClassListContains("hidden");
                    CityAudioManager.Instance?.PlayClick();
                    if (hidden) AnimateModalIn(_statsModal);
                    else _statsModal.AddToClassList("hidden");
                    _btnStatsView.EnableInClassList("active", hidden);
                    if (hidden) RefreshStatsModal();
                };
            }

            if (_btnStatsClose != null)
            {
                _btnStatsClose.clicked += () =>
                {
                    _statsModal?.AddToClassList("hidden");
                    _btnStatsView?.RemoveFromClassList("active");
                };
            }

            if (_btnEconomyView != null)
            {
                _btnEconomyView.clicked += () =>
                {
                    if (_economyModal == null) return;
                    bool hidden = _economyModal.ClassListContains("hidden");
                    CityAudioManager.Instance?.PlayClick();
                    if (hidden)
                    {
                        AnimateModalIn(_economyModal);
                        _economyOpenedOnce = true;
                    }
                    else
                    {
                        _economyModal.AddToClassList("hidden");
                    }
                    _btnEconomyView.EnableInClassList("active", hidden);
                    RefreshEconomyModal();
                };
            }

            BindEconomyButtons();

            if (_btnHelpGear != null)
            {
                _btnHelpGear.tooltip = "Cài đặt, Lưu/Tải & Phím tắt";
                _btnHelpGear.clicked += () =>
                {
                    if (_settingsModal == null) return;
                    bool show = _settingsModal.ClassListContains("hidden");
                    CityAudioManager.Instance?.PlayClick();
                    if (show) AnimateModalIn(_settingsModal);
                    else _settingsModal.AddToClassList("hidden");
                    if (show) RefreshSettingsMuteLabel();
                };
            }

            if (_btnBulldoze != null)
            {
                _btnBulldoze.clicked += () =>
                {
                    if (CityGridManager.Instance == null) return;
                    CityGridManager.Instance.IsBulldozerMode = !CityGridManager.Instance.IsBulldozerMode;
                    _btnBulldoze.EnableInClassList("active", CityGridManager.Instance.IsBulldozerMode);
                    _subDrawerWrap?.EnableInClassList("hidden", CityGridManager.Instance.IsBulldozerMode);
                    if (CityGridManager.Instance.IsBulldozerMode)
                        CitySimulationManager.Instance?.Notify("XE ỦI GIẢI TỎA: Click hoặc kéo qua công trình để phá dỡ (Đất dân sẽ mở bảng Đền Bù!)");
                };
            }

            if (_btnPause != null) _btnPause.clicked += () => CitySimulationManager.Instance?.TogglePause();
            if (_btnSpeed1 != null) _btnSpeed1.clicked += () => CitySimulationManager.Instance?.SetSpeed(1f);
            if (_btnSpeed2 != null) _btnSpeed2.clicked += () => CitySimulationManager.Instance?.SetSpeed(2f);
            if (_btnSpeed3 != null) _btnSpeed3.clicked += () => CitySimulationManager.Instance?.SetSpeed(3f);

            if (_btnCompFair != null) _btnCompFair.clicked += () => CompensationSystem.Instance?.ResolveFairCompensation();
            if (_btnCompForced != null) _btnCompForced.clicked += () => CompensationSystem.Instance?.ResolveForcedEviction();
            if (_btnCompCancel != null) _btnCompCancel.clicked += () => CompensationSystem.Instance?.Cancel();

            UnsubscribeEvents();

            if (CitySimulationManager.Instance != null)
            {
                CitySimulationManager.Instance.OnStatsChanged += RefreshStats;
                CitySimulationManager.Instance.OnNotification += HandleNotification;
            }
            if (CitizenVoiceManager.Instance != null)
            {
                CitizenVoiceManager.Instance.OnChirperPost += HandleChirperPost;
            }

            if (CompensationSystem.Instance != null)
            {
                CompensationSystem.Instance.OnCompensationOpened += ShowCompensationModal;
                CompensationSystem.Instance.OnCompensationClosed += HandleCompensationClosed;
            }

            if (!isLiveReload)
            {
                // Unified single-mode: toolbar always visible, build drawer closed until user picks a tool
                SetEditMode(true);
                CloseBuildTool();
                InitMainMenu();
                _hasInitializedOnce = true;
            }
            else
            {
                _mainMenuModal?.AddToClassList("hidden");
                SetEditMode(true);
                if (_btnTutClose != null)
                {
                    _btnTutClose.clicked += () =>
                    {
                        _tutorialStep = 0;
                        _tutorialCard?.AddToClassList("hidden");
                    };
                }
                if (_tutorialStep > 0)
                {
                    _tutorialCard?.RemoveFromClassList("hidden");
                    UpdateTutorialLabel();
                }
                else
                {
                    _tutorialCard?.AddToClassList("hidden");
                }
                if (_inspectedTile != null)
                {
                    _lastDiagSignature = null;
                    _buildingInspector?.RemoveFromClassList("hidden");
                    RefreshBuildingInspector();
                }
            }
            RefreshStats();
        }

        private void InitMainMenu()
        {
            if (_mainMenuModal == null) return;
            AnimateModalIn(_mainMenuModal);
            CitySimulationManager.Instance?.SetPaused(true);
            if (CityGridManager.Instance != null)
                _selectedMenuBiome = CityGridManager.Instance.PrimaryBiome;
            BuildBiomePicker();
            RefreshMenuSeedLabel();
            _btnMenuContinue?.EnableInClassList("hidden", !CitySaveSystem.HasSaveFile());

            if (_btnMenuPlay != null)
            {
                _btnMenuPlay.clicked += () =>
                {
                    _mainMenuModal.AddToClassList("hidden");
                    CitySimulationManager.Instance?.SetPaused(false);
                    StartTutorial();
                };
            }

            if (_btnMenuContinue != null)
            {
                _btnMenuContinue.clicked += () =>
                {
                    _mainMenuModal.AddToClassList("hidden");
                    CitySaveSystem.LoadCity();
                    CitySimulationManager.Instance?.SetPaused(false);
                    _tutorialStep = 0;
                    _tutorialCard?.AddToClassList("hidden");
                };
            }

            if (_btnMenuNewSeed != null)
            {
                _btnMenuNewSeed.clicked += () =>
                {
                    CityGridManager.Instance?.RegenerateWithBiome(_selectedMenuBiome);
                    RefreshMenuSeedLabel();
                };
            }

            if (_btnMapSmall != null) _btnMapSmall.clicked += () => ApplyMenuMapSize(56);
            if (_btnMapMedium != null) _btnMapMedium.clicked += () => ApplyMenuMapSize(84);
            if (_btnMapLarge != null) _btnMapLarge.clicked += () => ApplyMenuMapSize(112);
            RefreshMapSizeButtons();

            if (_btnTutClose != null)
            {
                _btnTutClose.clicked += () =>
                {
                    _tutorialStep = 0;
                    _tutorialCard?.AddToClassList("hidden");
                };
            }
        }

        private void CaptureInGameBiomeThumbnails()
        {
            var grid = CityGridManager.Instance;
            if (grid == null || _biomeThumbCache.Count >= 6) return;

            BiomeKind original = grid.PrimaryBiome;
            RenderTexture rt = RenderTexture.GetTemporary(320, 180, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;

            var camGo = new GameObject("BiomePreviewSnapshotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 42f;
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 240f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Camera.main != null ? Camera.main.backgroundColor : new Color(0.54f, 0.74f, 0.94f);
            float midWorld = grid.Width * grid.TileSize * 0.5f;
            cam.transform.position = new Vector3(midWorld - 24f, 22f, midWorld - 26f);
            cam.transform.LookAt(new Vector3(midWorld, 0.5f, midWorld));
            cam.targetTexture = rt;

            RenderTexture prevActive = RenderTexture.active;
            try
            {
                BiomeKind[] all = {
                    BiomeKind.TemperateValley,
                    BiomeKind.TropicalDelta,
                    BiomeKind.AlpineHighlands,
                    BiomeKind.DryCanyon,
                    BiomeKind.AutumnForest,
                    BiomeKind.HighlandPlateau
                };
                foreach (var b in all)
                {
                    if (_biomeThumbCache.ContainsKey(b)) continue;
                    grid.ApplyBiomePreviewToExistingMap(b);
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(320, 180, TextureFormat.RGB24, false)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    tex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
                    tex.Apply(false, false);
                    _biomeThumbCache[b] = tex;
                }
            }
            finally
            {
                RenderTexture.active = prevActive;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(camGo);
                grid.ApplyBiomePreviewToExistingMap(original);
            }
        }

        private void BuildBiomePicker()
        {
            if (_biomePickerGrid == null) return;
            _biomePickerGrid.Clear();
            CaptureInGameBiomeThumbnails();

            var defs = new (BiomeKind kind, string icon, string title, string desc)[]
            {
                (BiomeKind.TemperateValley, "biome_temperate", "Ôn Đới",        "Thung lũng xanh · Đất cân bằng"),
                (BiomeKind.TropicalDelta,   "biome_tropical",  "Nhiệt Đới",     "Đồng bằng phù sa · Sông rộng"),
                (BiomeKind.AlpineHighlands, "biome_alpine",    "Cao Nguyên Đá", "Đỉnh tuyết · Đồi gió +22 MW"),
                (BiomeKind.DryCanyon,       "biome_canyon",    "Thảo Nguyên",   "Hẻm núi đỏ · Khoáng sản"),
                (BiomeKind.AutumnForest,    "biome_autumn",    "Rừng Thu",      "Rừng lá vàng · Nông sản tốt"),
                (BiomeKind.HighlandPlateau, "biome_alpine",    "Cao Nguyên",    "Địa hình cao độ · Đồi bậc thang"),
            };

            foreach (var d in defs)
            {
                var biome = d.kind;
                var card = new Button();
                card.focusable = false;
                card.AddToClassList("biome-card");
                card.EnableInClassList("selected", biome == _selectedMenuBiome);

                var thumb = new VisualElement();
                thumb.pickingMode = PickingMode.Ignore;
                thumb.AddToClassList("biome-thumb");
                if (_biomeThumbCache.TryGetValue(biome, out Texture2D liveShot) && liveShot != null)
                    thumb.style.backgroundImage = new StyleBackground(liveShot);
                else
                    SetIcon(thumb, d.icon);
                card.Add(thumb);

                var nameLbl = new Label(d.title);
                nameLbl.pickingMode = PickingMode.Ignore;
                nameLbl.AddToClassList("biome-name");
                card.Add(nameLbl);

                var descLbl = new Label(d.desc);
                descLbl.pickingMode = PickingMode.Ignore;
                descLbl.AddToClassList("biome-desc");
                card.Add(descLbl);

                card.clicked += () =>
                {
                    _selectedMenuBiome = biome;
                    foreach (var ch in _biomePickerGrid.Children())
                        ch.EnableInClassList("selected", ch == card);
                    if (CityGridManager.Instance != null)
                    {
                        CityGridManager.Instance.GenerateCityWithBiome(biome, CityGridManager.Instance.MapSeed);
                        RefreshMenuSeedLabel();
                    }
                };
                _biomePickerGrid.Add(card);
            }
        }

        private void ApplyMenuMapSize(int size)
        {
            CityGridManager.Instance?.SetMapSize(size);
            RefreshMenuSeedLabel();
            RefreshMapSizeButtons();
        }

        private void RefreshMapSizeButtons()
        {
            int cur = CityGridManager.Instance != null ? CityGridManager.Instance.Width : 84;
            SetMapBtnState(_btnMapSmall, cur <= 64);
            SetMapBtnState(_btnMapMedium, cur > 64 && cur < 100);
            SetMapBtnState(_btnMapLarge, cur >= 100);
        }

        private static void SetMapBtnState(Button b, bool active)
        {
            if (b == null) return;
            b.EnableInClassList("active", active);
        }

        private void RefreshMenuSeedLabel()
        {
            if (_lblMenuSeed == null || CityGridManager.Instance == null) return;
            var g = CityGridManager.Instance;
            _lblMenuSeed.text = $"Open World {g.Width}×{g.Height} · Seed #{g.MapSeed} · Địa hình chính: {CityGridManager.GetBiomeLabel(g.PrimaryBiome)}";
        }

        private void StartTutorial()
        {
            SnapshotTutorialBaselines();
            _tutorialStep = 1;
            _economyOpenedOnce = false;
            AnimatePanelIn(_tutorialCard, "enter-from-left");
            UpdateTutorialLabel();
        }

        private void SnapshotTutorialBaselines()
        {
            CountTutorialMetrics(out _tutBaseRoads, out _tutBaseZones, out _tutBasePower, out _tutBaseWater);
        }

        private void CountTutorialMetrics(out int roads, out int zones, out int power, out int water)
        {
            roads = SplineRoadGraph.Instance != null ? SplineRoadGraph.Instance.SegmentCount : 0;
            zones = 0; power = 0; water = 0;
            if (CityGridManager.Instance == null) return;
            foreach (var t in CityGridManager.Instance.AllTiles())
            {
                if (t.Zone == ZoneType.DirtRoad || t.Zone == ZoneType.SmallRoad || t.Zone == ZoneType.AvenueRoad ||
                    t.Zone == ZoneType.HighwayRoad || t.Zone == ZoneType.Bridge || t.Zone == ZoneType.OneWayRoad ||
                    t.Zone == ZoneType.Roundabout || t.Zone == ZoneType.Overpass || t.Zone == ZoneType.Underpass ||
                    t.Zone == ZoneType.SeaTunnel)
                    roads++;
                if (t.LandUse != LandUseType.Unzoned) zones++;
                if (t.HasPowerLine || t.Zone == ZoneType.Substation || t.Zone == ZoneType.WindTurbine) power++;
                if (t.Zone == ZoneType.WaterPump || t.Zone == ZoneType.WaterTower || t.Zone == ZoneType.SewageOutlet || t.HasIrrigation || t.HasWaterPipe) water++;
            }
        }

        private void StepTutorial()
        {
            if (_tutorialStep <= 0 || _tutorialCard == null || _tutorialCard.ClassListContains("hidden")) return;
            CountTutorialMetrics(out int roads, out int zones, out int power, out int water);
            bool advance = false;

            if (_tutorialStep == 1 && roads > _tutBaseRoads) advance = true;
            else if (_tutorialStep == 2 && zones > _tutBaseZones) advance = true;
            else if (_tutorialStep == 3 && power > _tutBasePower) advance = true;
            else if (_tutorialStep == 4 && water > _tutBaseWater) advance = true;
            else if (_tutorialStep == 5 && _economyOpenedOnce)
            {
                _tutorialStep = 0;
                _tutorialCard.AddToClassList("hidden");
                CitySimulationManager.Instance?.AddBudget(1500);
                CitySimulationManager.Instance?.Notify("Hoàn thành Hướng dẫn nhanh! Thưởng +$1,500 ngân sách.");
                return;
            }

            if (advance)
            {
                _tutorialStep++;
                UpdateTutorialLabel();
            }
        }

        private void UpdateTutorialLabel()
        {
            if (_lblTutStep == null) return;
            switch (_tutorialStep)
            {
                case 1: _lblTutStep.text = "Bước 1/5: Bấm icon Đường ở thanh dưới và vẽ 1 đoạn đường mới"; break;
                case 2: _lblTutStep.text = "Bước 2/5: Mở tab Nhà và tô 1 ô quy hoạch (ODT/SH/TMDV/KCN/CNN)"; break;
                case 3: _lblTutStep.text = "Bước 3/5: Mở tab Điện và đặt dây điện / trạm hạ áp / tua-bin"; break;
                case 4: _lblTutStep.text = "Bước 4/5: Mở tab Nước và đặt tháp nước / trạm bơm / cống thải"; break;
                case 5: _lblTutStep.text = "Bước 5/5: Bấm nút Tài chính bên trái để kiểm tra thuế & quận (+$1,500)"; break;
            }
        }

        private void BindEconomyButtons()
        {
            BindBtn("btnTaxResDown", () => { CitySimulationManager.Instance?.AdjustTax("res", -1); RefreshEconomyModal(); });
            BindBtn("btnTaxResUp",   () => { CitySimulationManager.Instance?.AdjustTax("res", +1); RefreshEconomyModal(); });
            BindBtn("btnTaxComDown", () => { CitySimulationManager.Instance?.AdjustTax("com", -1); RefreshEconomyModal(); });
            BindBtn("btnTaxComUp",   () => { CitySimulationManager.Instance?.AdjustTax("com", +1); RefreshEconomyModal(); });
            BindBtn("btnTaxAgriDown",() => { CitySimulationManager.Instance?.AdjustTax("agri", -1); RefreshEconomyModal(); });
            BindBtn("btnTaxAgriUp",  () => { CitySimulationManager.Instance?.AdjustTax("agri", +1); RefreshEconomyModal(); });

            BindBtn("btnPowerBudDown", () => { CitySimulationManager.Instance?.AdjustUtilityBudget("power", -10); RefreshEconomyModal(); });
            BindBtn("btnPowerBudUp",   () => { CitySimulationManager.Instance?.AdjustUtilityBudget("power", +10); RefreshEconomyModal(); });
            BindBtn("btnWaterBudDown", () => { CitySimulationManager.Instance?.AdjustUtilityBudget("water", -10); RefreshEconomyModal(); });
            BindBtn("btnWaterBudUp",   () => { CitySimulationManager.Instance?.AdjustUtilityBudget("water", +10); RefreshEconomyModal(); });

            BindBtn("btnTakeLoan",  () => { CitySimulationManager.Instance?.TakeLoan(); RefreshEconomyModal(); });
            BindBtn("btnRepayLoan", () => { CitySimulationManager.Instance?.RepayLoan(); RefreshEconomyModal(); });
            BindBtn("btnEconClose", () => { _economyModal?.AddToClassList("hidden"); _btnEconomyView?.RemoveFromClassList("active"); });

            BindBtn("btnDist1Down", () => { CitySimulationManager.Instance?.AdjustDistrictTax(1, -1); RefreshEconomyModal(); });
            BindBtn("btnDist1Up",   () => { CitySimulationManager.Instance?.AdjustDistrictTax(1, +1); RefreshEconomyModal(); });
            BindBtn("btnDist2Down", () => { CitySimulationManager.Instance?.AdjustDistrictTax(2, -1); RefreshEconomyModal(); });
            BindBtn("btnDist2Up",   () => { CitySimulationManager.Instance?.AdjustDistrictTax(2, +1); RefreshEconomyModal(); });
            BindBtn("btnDist3Down", () => { CitySimulationManager.Instance?.AdjustDistrictTax(3, -1); RefreshEconomyModal(); });
            BindBtn("btnDist3Up",   () => { CitySimulationManager.Instance?.AdjustDistrictTax(3, +1); RefreshEconomyModal(); });

            _txtDist1?.RegisterValueChangedCallback(e => CitySimulationManager.Instance?.SetDistrictName(1, e.newValue));
            _txtDist2?.RegisterValueChangedCallback(e => CitySimulationManager.Instance?.SetDistrictName(2, e.newValue));
            _txtDist3?.RegisterValueChangedCallback(e => CitySimulationManager.Instance?.SetDistrictName(3, e.newValue));

            for (int d = 1; d <= 3; d++)
            {
                int did = d;
                _distTruckBtns[did] = _root.Q<Button>($"btnDist{did}Truck");
                _distEcoBtns[did]   = _root.Q<Button>($"btnDist{did}Eco");
                _distBusBtns[did]   = _root.Q<Button>($"btnDist{did}Bus");
                _distSpecBtns[did]  = _root.Q<Button>($"btnDist{did}Spec");
                if (_distTruckBtns[did] != null) _distTruckBtns[did].clicked += () => { CitySimulationManager.Instance?.ToggleDistrictTruckBan(did); RefreshEconomyModal(); };
                if (_distEcoBtns[did] != null)   _distEcoBtns[did].clicked   += () => { CitySimulationManager.Instance?.ToggleDistrictEcoRecycle(did); RefreshEconomyModal(); };
                if (_distBusBtns[did] != null)   _distBusBtns[did].clicked   += () => { CitySimulationManager.Instance?.ToggleDistrictFreeBus(did); RefreshEconomyModal(); };
                if (_distSpecBtns[did] != null)  _distSpecBtns[did].clicked  += () => { CitySimulationManager.Instance?.CycleDistrictSpec(did); RefreshEconomyModal(); };
            }
        }

        private void BindBtn(string name, Action act)
        {
            var b = _root.Q<Button>(name);
            if (b != null) b.clicked += act;
        }

        private void RefreshEconomyModal()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;
            if (_lblTaxRes != null) _lblTaxRes.text = $"Thuế Dân Cư: {sim.TaxRes}%";
            if (_lblTaxCom != null) _lblTaxCom.text = $"Thuế Thương Mại: {sim.TaxCom}%";
            if (_lblTaxAgri != null) _lblTaxAgri.text = $"Thuế Nông Nghiệp: {sim.TaxAgri}%";
            if (_lblPowerBud != null) _lblPowerBud.text = $"Ngân Sách Điện: {sim.PowerBudget}%";
            if (_lblWaterBud != null) _lblWaterBud.text = $"Ngân Sách Nước: {sim.WaterBudget}%";
            if (_lblLoanInfo != null) _lblLoanInfo.text = $"Dư nợ: ${sim.LoanBalance:N0} / $40,000 · Doanh thu Xuất khẩu: ${sim.TotalExportsEarned:N0}";
            if (_lblDist1Tax != null) _lblDist1Tax.text = $"{sim.DistrictTaxRate[1]}%";
            if (_lblDist2Tax != null) _lblDist2Tax.text = $"{sim.DistrictTaxRate[2]}%";
            if (_lblDist3Tax != null) _lblDist3Tax.text = $"{sim.DistrictTaxRate[3]}%";
            if (_txtDist1 != null && _txtDist1.focusController?.focusedElement != _txtDist1) _txtDist1.SetValueWithoutNotify(sim.DistrictNames[1]);
            if (_txtDist2 != null && _txtDist2.focusController?.focusedElement != _txtDist2) _txtDist2.SetValueWithoutNotify(sim.DistrictNames[2]);
            if (_txtDist3 != null && _txtDist3.focusController?.focusedElement != _txtDist3) _txtDist3.SetValueWithoutNotify(sim.DistrictNames[3]);
            for (int d = 1; d <= 3; d++)
            {
                _distTruckBtns[d]?.EnableInClassList("active", sim.DistrictTruckBan[d]);
                _distEcoBtns[d]?.EnableInClassList("active", sim.DistrictEcoRecycle[d]);
                _distBusBtns[d]?.EnableInClassList("active", sim.DistrictFreeBus[d]);
                if (_distSpecBtns[d] != null)
                    _distSpecBtns[d].text = $"Ngành: {CitySimulationManager.GetDistrictSpecLabel(sim.DistrictSpec[d])}";
            }
        }

        public void ShowBuildCostPill(string text, bool affordable = true)
        {
            if (_lblBuildCostPill == null) return;
            _lblBuildCostPill.text = text ?? "";
            _lblBuildCostPill.style.color = affordable ? new Color(0.988f, 0.906f, 0.698f) : new Color(0.988f, 0.647f, 0.647f);
            _lblBuildCostPill.RemoveFromClassList("hidden");
        }

        public void HideBuildCostPill()
        {
            _lblBuildCostPill?.AddToClassList("hidden");
        }

        private void RefreshSettingsMuteLabel()
        {
            if (_btnSetMute != null)
                _btnSetMute.text = (CityAudioManager.Instance != null && CityAudioManager.Instance.Muted) ? "Âm thanh: TẮT (M)" : "Âm thanh: BẬT (M)";
            if (_btnSetLockBorder != null && CityGridManager.Instance != null)
                _btnSetLockBorder.text = CityGridManager.Instance.LockCityBorder ? "Khóa viền: BẬT" : "Khóa viền: TẮT";
        }

        private void CloseBuildTool()
        {
            _hasActiveGridTool = false;
            _subDrawerWrap?.AddToClassList("hidden");
            HideHoverGuide();
            foreach (var kv in _catButtons)
                kv.Value.RemoveFromClassList("active");
            SplineRoadGraph.Instance?.SetToolActive(false);
            if (CityGridManager.Instance != null)
            {
                CityGridManager.Instance.IsBulldozerMode = false;
                CityGridManager.Instance.SetZoningOverlay(false);
            }
            _btnBulldoze?.RemoveFromClassList("active");
            PowerGridManager.Instance?.SetPowerOverlay(false);
            WaterSewageManager.Instance?.SetWaterOverlay(false);
            _btnPowerView?.RemoveFromClassList("active");
            _btnWaterView?.RemoveFromClassList("active");
        }

        public void SetEditMode(bool enabled)
        {
            if (CityGridManager.Instance != null)
                CityGridManager.Instance.IsEditMode = true;
            _toolbarTier?.RemoveFromClassList("hidden");
            if (!enabled)
                CloseBuildTool();
        }

        private void Update()
        {
            float dtUnscaled = Time.unscaledDeltaTime;
            if (_floatPopTimer > 0f) _floatPopTimer -= dtUnscaled;

            // Gentle toast auto-dim after 5.5s of quiet
            if (_lblToast != null && !_lblToast.ClassListContains("toast-idle"))
            {
                _toastIdleTimer += dtUnscaled;
                if (_toastIdleTimer >= 5.5f)
                    _lblToast.AddToClassList("toast-idle");
            }

            // Rolling odometer smoothing for budget & population
            var simOdo = CitySimulationManager.Instance;
            if (simOdo != null && _hasOdometerInit)
            {
                if (Mathf.Abs(_displayedBudget - simOdo.Budget) > 0.5f)
                {
                    _displayedBudget = Mathf.Lerp(_displayedBudget, simOdo.Budget, Mathf.Clamp01(dtUnscaled * 10f));
                    if (Mathf.Abs(_displayedBudget - simOdo.Budget) < 1f) _displayedBudget = simOdo.Budget;
                    if (_lblBudget != null) _lblBudget.text = $"${Mathf.RoundToInt(_displayedBudget):N0}";
                }
                if (Mathf.Abs(_displayedPop - simOdo.Population) > 0.2f)
                {
                    _displayedPop = Mathf.Lerp(_displayedPop, simOdo.Population, Mathf.Clamp01(dtUnscaled * 8f));
                    if (Mathf.Abs(_displayedPop - simOdo.Population) < 0.5f) _displayedPop = simOdo.Population;
                    if (_lblPop != null) _lblPop.text = $"{Mathf.RoundToInt(_displayedPop):N0}";
                }
                if (_pauseFrame != null && simOdo.IsPaused && !_pauseFrame.ClassListContains("hidden"))
                {
                    _pausePulsePhase += dtUnscaled;
                    _pauseFrame.style.opacity = 0.45f + 0.40f * (0.5f + 0.5f * Mathf.Sin(_pausePulsePhase * 2.6f));
                }
                else if (_pauseFrame != null && _pauseFrame.style.opacity.keyword != StyleKeyword.Null)
                {
                    _pauseFrame.style.opacity = StyleKeyword.Null;
                }
            }

            if (_tutorialStep > 0)
            {
                _tutorialTimer += dtUnscaled;
                if (_tutorialTimer >= 1.0f)
                {
                    _tutorialTimer = 0f;
                    StepTutorial();
                }
            }
            _clockUiTimer += Time.unscaledDeltaTime;
            if (_clockUiTimer >= 0.5f)
            {
                _clockUiTimer = 0f;
                RefreshTimePhaseButton();
            }

            // Auto-hide drawer while actively drawing a road stroke so the entire lower map is unobstructed!
            bool drawingRoad = SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsDrawingStroke;
            if (drawingRoad != _wasDrawingRoadStroke)
            {
                _wasDrawingRoadStroke = drawingRoad;
                if (drawingRoad)
                {
                    _subDrawerWrap?.AddToClassList("hidden");
                    HideHoverGuide();
                }
                else if (CityGridManager.Instance != null && CityGridManager.Instance.IsEditMode &&
                         !CityGridManager.Instance.IsBulldozerMode && _activeCategory == "catRoads")
                {
                    _subDrawerWrap?.RemoveFromClassList("hidden");
                }
            }
            if (!drawingRoad && (CityGridManager.Instance == null || !CityGridManager.Instance.IsDraggingPlan))
                HideBuildCostPill();
            bool typingText = _root?.focusController?.focusedElement is TextField;
            if (AgriInput.GetKeyDown(Key.F12))
                CaptureScreenshotPNG();

            bool ctrlHeldAny = AgriInput.IsCtrlHeld();
            if (ctrlHeldAny && AgriInput.GetKeyDown(Key.F))
            {
                ToggleQuickSearch();
                return;
            }
            if (typingText)
            {
                if (AgriInput.GetKeyDown(Key.Escape))
                    _quickSearchBox?.AddToClassList("hidden");
                return;
            }

            if (AgriInput.GetKeyDown(Key.H))
                SetPhotoMode(!_isPhotoMode);

            if (AgriInput.GetKeyDown(Key.Space))
                CitySimulationManager.Instance?.TogglePause();

            bool roadHotkeysAllowed = CityGridManager.Instance != null && CityGridManager.Instance.IsEditMode &&
                                      _activeCategory == "catRoads" &&
                                      _subDrawerWrap != null && !_subDrawerWrap.ClassListContains("hidden") &&
                                      !(_root?.focusController?.focusedElement is TextField) &&
                                      _activeCardActions.Count > 0;
            if (roadHotkeysAllowed)
            {
                Key[] numKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
                for (int ki = 0; ki < numKeys.Length && ki < _activeCardActions.Count; ki++)
                {
                    if (AgriInput.GetKeyDown(numKeys[ki]))
                    {
                        _activeCardActions[ki]?.Invoke();
                        break;
                    }
                }
            }

            bool ctrlHeld = AgriInput.IsCtrlHeld();
            bool blockUndoKeys = (_root?.focusController?.focusedElement is TextField) ||
                                 (CompensationSystem.Instance != null && CompensationSystem.Instance.HasPendingRequest) ||
                                 (_mainMenuModal != null && !_mainMenuModal.ClassListContains("hidden"));
            if (ctrlHeld && !blockUndoKeys)
            {
                bool shiftHeld = AgriInput.IsShiftHeld();
                if (AgriInput.GetKeyDown(Key.Z))
                {
                    if (shiftHeld) TriggerRedo();
                    else TriggerUndo();
                }
                else if (AgriInput.GetKeyDown(Key.Y))
                {
                    TriggerRedo();
                }
            }
            if (AgriInput.GetKeyDown(Key.N) && CityGridManager.Instance != null)
                CityGridManager.Instance.RegenerateNewSeedMap();
            if (AgriInput.GetKeyDown(Key.M))
            {
                CityAudioManager.Instance?.ToggleMute();
                CitySimulationManager.Instance?.Notify(CityAudioManager.Instance != null && CityAudioManager.Instance.Muted ? "Đã tắt âm thanh nền (M)" : "Đã bật âm thanh nền thành phố (M)");
            }
            if (AgriInput.GetKeyDown(Key.T))
                DayNightSeasonManager.Instance?.ToggleDayNightFast();
            if (AgriInput.GetKeyDown(Key.F5))
                CitySaveSystem.SaveCity();
            if (AgriInput.GetKeyDown(Key.F9))
                CitySaveSystem.LoadCity();
            if (AgriInput.GetKeyDown(Key.Escape))
            {
                if (_settingsModal != null && !_settingsModal.ClassListContains("hidden"))
                    _settingsModal.AddToClassList("hidden");
                else if (SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsDrawingStroke)
                    SplineRoadGraph.Instance.CancelStroke();
                else if (_hasActiveGridTool || (SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsActive) ||
                         (CityGridManager.Instance != null && CityGridManager.Instance.IsBulldozerMode))
                    CloseBuildTool();
                else if (_buildingInspector != null && !_buildingInspector.ClassListContains("hidden"))
                    HideBuildingInspector();
            }
            // Quick hotkey X to toggle Xóa Phân Ô (ZoneClear) directly!
            if (AgriInput.GetKeyDown(Key.X) && CityGridManager.Instance != null)
            {
                _hasActiveGridTool = true;
                CityGridManager.Instance.IsBulldozerMode = false;
                _btnBulldoze?.RemoveFromClassList("active");
                CityGridManager.Instance.SelectedTool = ZoneType.ZoneClear;
                CityGridManager.Instance.SetZoningOverlay(true);
                CitySimulationManager.Instance?.Notify("XÓA PHÂN Ô (Phím X): Click hoặc kéo chuột qua ô đã tô sai để xóa (Miễn phí)!");
            }
            if (AgriInput.GetKeyDown(Key.B) && CityGridManager.Instance != null)
            {
                CityGridManager.Instance.IsBulldozerMode = !CityGridManager.Instance.IsBulldozerMode;
                _btnBulldoze?.EnableInClassList("active", CityGridManager.Instance.IsBulldozerMode);
                if (CityGridManager.Instance.IsBulldozerMode)
                {
                    _hasActiveGridTool = false;
                    _subDrawerWrap?.AddToClassList("hidden");
                    CitySimulationManager.Instance?.Notify("XE ỦI (Phím B): Click hoặc kéo qua đường/cầu/nhà để xóa (hoàn 50% tiền!)");
                }
            }
            if (!blockUndoKeys && AgriInput.GetKeyDown(Key.V) && SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsActive)
            {
                SplineRoadGraph.Instance.Set3DPinMode(!SplineRoadGraph.Instance.Is3DPinMode);
                _refreshRoadModeChips?.Invoke();
            }
        }

        private void SetIcon(VisualElement el, string iconName)
        {
            if (el == null) return;
            var tex = CSIcons.Get(iconName);
            if (tex != null) el.style.backgroundImage = new StyleBackground(tex);
        }

        private void BindCategory(string catId, string iconName)
        {
            var btn = _root.Q<Button>(catId);
            if (btn == null) return;
            SetIcon(_root.Q<VisualElement>("ico_" + catId), iconName);
            _catButtons[catId] = btn;
            if (_catalog.TryGetValue(catId, out var groups) && groups.Length > 0)
            {
                btn.tooltip = groups[0].Header;
                btn.RegisterCallback<MouseEnterEvent>(_ =>
                {
                    if (_lblToast != null) _lblToast.text = groups[0].Header;
                    ShowHoverGuide(groups[0].TabName, "", groups[0].Header, "Click để mở danh mục công cụ này.");
                });
                btn.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());
            }
            btn.clicked += () =>
            {
                if (_activeCategory == catId && !_subDrawerWrap.ClassListContains("hidden"))
                {
                    CloseBuildTool();
                    return;
                }
                SelectCategory(catId);
            };
        }

        private void SelectCategory(string catId)
        {
            _activeCategory = catId;
            if (CityGridManager.Instance != null) CityGridManager.Instance.IsBulldozerMode = false;
            _btnBulldoze?.RemoveFromClassList("active");

            foreach (var kv in _catButtons)
                kv.Value.EnableInClassList("active", kv.Key == catId);

            if (_subDrawerWrap == null || !_catalog.TryGetValue(catId, out var groups) || groups.Length == 0) return;
            bool wasHidden = _subDrawerWrap.ClassListContains("hidden");
            CityAudioManager.Instance?.PlayClick();
            if (wasHidden) AnimatePanelIn(_subDrawerWrap, "enter-from-bottom");
            else _subDrawerWrap.RemoveFromClassList("hidden");

            // Auto-toggle Power / Water / Zoning overlays just like Cities: Skylines!
            if (catId == "catPower" && PowerGridManager.Instance != null && !PowerGridManager.Instance.ShowPowerOverlay)
            {
                CityGridManager.Instance?.SetZoningOverlay(false);
                WaterSewageManager.Instance?.SetWaterOverlay(false);
                _btnWaterView?.RemoveFromClassList("active");
                PowerGridManager.Instance.SetPowerOverlay(true);
                _btnPowerView?.EnableInClassList("active", true);
            }
            else if (catId == "catWater" && WaterSewageManager.Instance != null && !WaterSewageManager.Instance.ShowWaterOverlay)
            {
                CityGridManager.Instance?.SetZoningOverlay(false);
                PowerGridManager.Instance?.SetPowerOverlay(false);
                _btnPowerView?.RemoveFromClassList("active");
                WaterSewageManager.Instance.SetWaterOverlay(true);
                _btnWaterView?.EnableInClassList("active", true);
            }
            else if (catId == "catZones")
            {
                PowerGridManager.Instance?.SetPowerOverlay(false);
                WaterSewageManager.Instance?.SetWaterOverlay(false);
                _btnPowerView?.RemoveFromClassList("active");
                _btnWaterView?.RemoveFromClassList("active");
                CityGridManager.Instance?.SetZoningOverlay(true);
            }
            else if (catId != "catPower" && catId != "catWater")
            {
                CityGridManager.Instance?.SetZoningOverlay(false);
                PowerGridManager.Instance?.SetPowerOverlay(false);
                WaterSewageManager.Instance?.SetWaterOverlay(false);
                _btnPowerView?.RemoveFromClassList("active");
                _btnWaterView?.RemoveFromClassList("active");
            }

            if (!_activeSubTab.TryGetValue(catId, out int subIdx) || subIdx < 0 || subIdx >= groups.Length)
                subIdx = 0;

            if (_subTabStrip != null)
            {
                _subTabStrip.Clear();
                if (groups.Length > 1)
                {
                    _subTabStrip.RemoveFromClassList("hidden");
                    for (int i = 0; i < groups.Length; i++)
                    {
                        int capturedIdx = i;
                        var tabBtn = new Button(() =>
                        {
                            _activeSubTab[catId] = capturedIdx;
                            RenderSubGroup(catId, capturedIdx);
                        }) { text = groups[i].TabName };
                        tabBtn.focusable = false;
                        tabBtn.AddToClassList("sub-tab-btn");
                        _subTabStrip.Add(tabBtn);
                    }
                }
                else
                {
                    _subTabStrip.AddToClassList("hidden");
                }
            }

            RenderSubGroup(catId, subIdx);
        }

        private void RenderSubGroup(string catId, int subIdx)
        {
            if (!_catalog.TryGetValue(catId, out var groups) || subIdx < 0 || subIdx >= groups.Length) return;
            var group = groups[subIdx];

            if (_subTabStrip != null)
            {
                int iTab = 0;
                foreach (var child in _subTabStrip.Children())
                {
                    child.EnableInClassList("active", iTab == subIdx);
                    iTab++;
                }
            }

            if (_lblDrawerCat != null) _lblDrawerCat.text = group.Header;

            _subDrawer.Clear();
            _activeRoadCards.Clear();
            _activeCardActions.Clear();

            if (group.ShowSplineControls)
            {
                if (_toolOptionsPanel != null)
                {
                    _toolOptionsPanel.Clear();
                    _toolOptionsPanel.RemoveFromClassList("hidden");
                    var optHdr = new Label("CÔNG CỤ");
                    optHdr.AddToClassList("cs2-tool-hdr");
                    _toolOptionsPanel.Add(optHdr);

                    Button btnStraight = null;
                    Button btnCurved = null;
                    Button btnUpgrade = null;
                    Button btn3DPin = null;
                    Action refreshModeChips = () =>
                    {
                        var sp = GetSpline();
                        var mode = sp != null ? sp.DrawMode : RoadDrawMode.Straight;
                        bool upg = sp != null && sp.IsUpgradeMode;
                        bool pin3D = sp != null && sp.Is3DPinMode;
                        btnStraight?.EnableInClassList("active", !upg && mode == RoadDrawMode.Straight);
                        btnCurved?.EnableInClassList("active", !upg && mode == RoadDrawMode.Curved);
                        btnUpgrade?.EnableInClassList("upgrade-active", upg);
                        btn3DPin?.EnableInClassList("active", pin3D);
                    };
                    _refreshRoadModeChips = refreshModeChips;
                    btnStraight = MakeModeChip("Thẳng", () =>
                    {
                        var sp = GetSpline();
                        if (sp != null) { sp.SetUpgradeMode(false); sp.DrawMode = RoadDrawMode.Straight; }
                        refreshModeChips();
                    });
                    btnCurved = MakeModeChip("Cong", () =>
                    {
                        var sp = GetSpline();
                        if (sp != null) { sp.SetUpgradeMode(false); sp.DrawMode = RoadDrawMode.Curved; }
                        refreshModeChips();
                    });
                    btnUpgrade = MakeModeChip("Nâng Cấp", () =>
                    {
                        var sp = GetSpline();
                        if (sp != null) sp.SetUpgradeMode(!sp.IsUpgradeMode);
                        refreshModeChips();
                        CitySimulationManager.Instance?.Notify(sp != null && sp.IsUpgradeMode
                            ? "NÂNG CẤP ĐƯỜNG: Click trực tiếp lên đường cũ để đổi sang loại đang chọn!"
                            : "Đã quay lại chế độ vẽ đường mới.");
                    });
                    btn3DPin = MakeModeChip("3D Chấm Điểm", () =>
                    {
                        var sp = GetSpline();
                        if (sp != null) sp.Set3DPinMode(!sp.Is3DPinMode);
                        refreshModeChips();
                    });
                    refreshModeChips();
                    _toolOptionsPanel.Add(btnStraight);
                    _toolOptionsPanel.Add(btnCurved);
                    _toolOptionsPanel.Add(btnUpgrade);
                    _toolOptionsPanel.Add(btn3DPin);
                    _toolOptionsPanel.Add(MakeModeChip("Cao +2m", () => GetSpline()?.AdjustElevation(+2f), "Nâng cao độ đường lên +2m (Phím PageUp) để làm cầu vượt."));
                    _toolOptionsPanel.Add(MakeModeChip("Hạ -2m",  () => GetSpline()?.AdjustElevation(-2f), "Hạ cao độ đường xuống -2m (Phím PageDown) để làm hầm chui."));
                    btnStraight.RegisterCallback<MouseEnterEvent>(_ => ShowHoverGuide("Vẽ Đường Thẳng", "", "Nối thẳng từ điểm đầu tới điểm cuối (tự bắt dính ngã ba/ngã tư).", "Click đầu → Click cuối · Giữ Alt để xoay góc tự do."));
                    btnStraight.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());
                    btnCurved.RegisterCallback<MouseEnterEvent>(_ => ShowHoverGuide("Vẽ Đường Cong", "", "Uốn cong đường mềm mại theo 3 điểm (Đầu → Uốn → Cuối).", "Click đầu → Click điểm uốn → Click cuối."));
                    btnCurved.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());
                    btnUpgrade.RegisterCallback<MouseEnterEvent>(_ => ShowHoverGuide("Nâng Cấp Đường", "", "Đổi loại đường cũ sang loại đang chọn mà không cần phá dỡ.", "Bật Nâng Cấp rồi click trực tiếp lên đoạn đường cũ."));
                    btn3DPin.RegisterCallback<MouseEnterEvent>(_ => ShowHoverGuide("Chế Độ 3D Chấm Điểm", "Phím V", "Hạ góc camera xuống thấp, hiện chốt tròn vàng tại mọi đầu nối để click chính xác trên đèo/cầu.", "V: Bật/Tắt · Shift+Cuộn: Chỉnh cao ±0.5m · Chuột giữa: Xoay 3D."));
                    btn3DPin.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());
                }
            }
            else if (catId == "catPolicy" && group.TabName == "Chia Quận")
            {
                GetSpline()?.SetToolActive(false);
                if (_toolOptionsPanel != null)
                {
                    _toolOptionsPanel.Clear();
                    _toolOptionsPanel.RemoveFromClassList("hidden");
                    var simD = CitySimulationManager.Instance;
                    if (_activeDistrictEditId < 1 || _activeDistrictEditId > 3) _activeDistrictEditId = 1;

                    var hdr = new Label("ĐỔI TÊN QUẬN:");
                    hdr.AddToClassList("cs2-tool-hdr");
                    _toolOptionsPanel.Add(hdr);

                    var distInput = new TextField();
                    distInput.maxLength = 22;
                    distInput.AddToClassList("district-inline-input");
                    distInput.SetValueWithoutNotify(simD != null ? simD.DistrictNames[_activeDistrictEditId] : $"Quận {_activeDistrictEditId}");
                    _toolOptionsPanel.Add(distInput);

                    var taxLbl = new Label($"Thuế {(simD != null ? simD.DistrictTaxRate[_activeDistrictEditId] : 9)}%");
                    taxLbl.AddToClassList("district-tax-inline-lbl");

                    var btnTaxDown = MakeModeChip("-1%", () =>
                    {
                        var s = CitySimulationManager.Instance;
                        if (s == null) return;
                        s.AdjustDistrictTax(_activeDistrictEditId, -1);
                        taxLbl.text = $"Thuế {s.DistrictTaxRate[_activeDistrictEditId]}%";
                    });
                    var btnTaxUp = MakeModeChip("+1%", () =>
                    {
                        var s = CitySimulationManager.Instance;
                        if (s == null) return;
                        s.AdjustDistrictTax(_activeDistrictEditId, +1);
                        taxLbl.text = $"Thuế {s.DistrictTaxRate[_activeDistrictEditId]}%";
                    });
                    _toolOptionsPanel.Add(btnTaxDown);
                    _toolOptionsPanel.Add(taxLbl);
                    _toolOptionsPanel.Add(btnTaxUp);

                    distInput.RegisterValueChangedCallback(evt =>
                    {
                        var s = CitySimulationManager.Instance;
                        if (s == null) return;
                        s.SetDistrictName(_activeDistrictEditId, evt.newValue);
                        string shown = string.IsNullOrWhiteSpace(evt.newValue) ? $"Quận {_activeDistrictEditId}" : evt.newValue.Trim();
                        int cardIdx = _activeDistrictEditId - 1;
                        if (cardIdx >= 0 && cardIdx < _subDrawer.childCount)
                        {
                            var tl = _subDrawer.ElementAt(cardIdx)?.Q<Label>(className: "card-title");
                            if (tl != null) tl.text = shown;
                        }
                        if (_lblDrawerSpec != null) _lblDrawerSpec.text = $"Tô vùng {shown}";
                    });

                    // Build 3 district cards with live custom names & instant input switch on click
                    var dItems = group.Items;
                    for (int i = 0; i < dItems.Length; i++)
                    {
                        int did = i + 1;
                        var item = dItems[i];
                        string liveName = (simD != null && did < simD.DistrictNames.Length) ? simD.DistrictNames[did] : item.Title;
                        var card = BuildVisualCard(item, did == _activeDistrictEditId, out Action baseSelect);
                        var tl = card.Q<Label>(className: "card-title");
                        if (tl != null) tl.text = liveName;
                        if (card is Button dBtn)
                        {
                            dBtn.clicked += () =>
                            {
                                _activeDistrictEditId = did;
                                var s = CitySimulationManager.Instance;
                                if (s != null)
                                {
                                    distInput.SetValueWithoutNotify(s.DistrictNames[did]);
                                    taxLbl.text = $"Thuế {s.DistrictTaxRate[did]}%";
                                    if (_lblDrawerSpec != null) _lblDrawerSpec.text = $"Tô vùng {s.DistrictNames[did]}";
                                }
                            };
                        }
                        card.AddToClassList("card-enter");
                        _subDrawer.Add(card);
                        long delayMs = 16 + i * 26L;
                        card.schedule.Execute(() => card.RemoveFromClassList("card-enter")).StartingIn(delayMs);
                    }
                    if (_lblDrawerSpec != null && simD != null)
                        _lblDrawerSpec.text = $"Tô vùng {simD.DistrictNames[_activeDistrictEditId]}";
                    return;
                }
            }
            else
            {
                if (_toolOptionsPanel != null)
                {
                    _toolOptionsPanel.Clear();
                    _toolOptionsPanel.AddToClassList("hidden");
                }
                GetSpline()?.SetToolActive(false);
            }

            var items = group.Items;
            int defaultIdx = 0;
            if (catId == "catRoads" && group.ShowSplineControls)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i].IsSplineRoad && items[i].SplineType == _selectedSplineType)
                    {
                        defaultIdx = i;
                        break;
                    }
                }
            }

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var card = BuildVisualCard(item, i == defaultIdx, out Action selectAction);
                card.AddToClassList("card-enter");
                _subDrawer.Add(card);
                long delayMs = 16 + i * 26L;
                card.schedule.Execute(() => card.RemoveFromClassList("card-enter")).StartingIn(delayMs);
                if (catId == "catRoads" && card is Button roadBtn)
                {
                    _activeRoadCards.Add(roadBtn);
                    _activeCardActions.Add(selectAction);
                }
                if (i == defaultIdx && _lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
            }
        }

        private Button MakeModeChip(string label, Action onClick, string hoverTip = null)
        {
            var b = new Button(onClick) { text = label };
            b.focusable = false;
            b.AddToClassList("cs2-tool-chip");
            if (!string.IsNullOrEmpty(hoverTip))
            {
                b.RegisterCallback<MouseEnterEvent>(_ => ShowHoverGuide(label, "", hoverTip, ""));
                b.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());
            }
            return b;
        }

        private void ShowHoverGuide(string title, string cost, string desc, string controls)
        {
            if (_hoverGuideBox == null) return;
            if (_lblHoverTitle != null) _lblHoverTitle.text = title ?? "";
            if (_lblHoverCost != null)
            {
                _lblHoverCost.text = cost ?? "";
                _lblHoverCost.EnableInClassList("hidden", string.IsNullOrEmpty(cost));
            }
            if (_lblHoverDesc != null) _lblHoverDesc.text = desc ?? "";
            if (_lblHoverControls != null)
            {
                _lblHoverControls.text = controls ?? "";
                _lblHoverControls.EnableInClassList("hidden", string.IsNullOrEmpty(controls));
            }
            if (_hoverGuideBox.ClassListContains("hidden"))
                AnimatePanelIn(_hoverGuideBox, "enter-from-bottom");
            else
                _hoverGuideBox.RemoveFromClassList("hidden");
        }

        private void HideHoverGuide()
        {
            _hoverGuideBox?.AddToClassList("hidden");
        }

        private static string GetControlHint(SubToolDef item)
        {
            if (item == null) return "";
            if (item.IsSplineRoad)
                return "Cách dùng: Click điểm đầu → Click điểm cuối · Chuột phải: Hủy · PageUp/PageDown: Cao/Thấp · Giữ Alt: Góc tự do";
            if (item.IsPolicy)
                return "Cách dùng: Click để BẬT / TẮT sắc lệnh ngay lập tức.";
            if (item.Zone == ZoneType.LowVoltageLine)
                return "Cách dùng: Click đặt 1 cột điện mỗi 3–4 ô dọc vỉa hè — hệ thống tự nối trục & tỏa dây 220V vào từng hộ dân xung quanh.";
            if (item.Zone == ZoneType.WaterPipe || item.Zone == ZoneType.IrrigationCanal ||
                item.Zone == ZoneType.PowerLine ||
                item.Zone == ZoneType.DirtRoad || item.Zone == ZoneType.Bridge || item.Zone == ZoneType.RailTrack)
                return "Cách dùng: Nhấn giữ và kéo chuột trái trên bản đồ để nối liên tục.";
            if (CityGridManager.IsZoningTool(item.Zone))
                return "Cách dùng: Nhấn giữ và kéo chuột trái để khoanh vùng quy hoạch (tối đa 6×6 ô).";
            return "Cách dùng: Click chuột trái lên ô đất phù hợp trên bản đồ để đặt.";
        }

        private VisualElement BuildVisualCard(SubToolDef item, bool isDefault, out Action selectAction)
        {
            var card = new Button();
            card.focusable = false;
            card.AddToClassList("visual-card");

            var thumb = new VisualElement();
            thumb.pickingMode = PickingMode.Ignore;
            thumb.AddToClassList("card-thumb");
            SetIcon(thumb, item.ThumbIcon);
            card.Add(thumb);

            var title = new Label(item.Title);
            title.pickingMode = PickingMode.Ignore;
            title.AddToClassList("card-title");
            card.Add(title);

            var costLbl = new Label();
            costLbl.pickingMode = PickingMode.Ignore;
            costLbl.AddToClassList("card-cost");
            if (_hasTelemetryFont) costLbl.style.unityFontDefinition = _telemetryFontDef;
            card.Add(costLbl);

            selectAction = null;

            if (item.IsPolicy)
            {
                UpdatePolicyCardState(card, costLbl, item.PolicyId);
                selectAction = () =>
                {
                    TogglePolicy(item.PolicyId);
                    UpdatePolicyCardState(card, costLbl, item.PolicyId);
                    if (_lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
                };
                card.clicked += selectAction;
            }
            else if (item.IsSplineRoad)
            {
                costLbl.text = $"${item.Cost}/m";
                if (isDefault)
                {
                    card.AddToClassList("selected");
                    _selectedSplineType = item.SplineType;
                    _hasActiveGridTool = false;
                    var sp = GetSpline();
                    if (sp != null)
                    {
                        sp.SelectedRoadType = item.SplineType;
                        sp.SetToolActive(true);
                    }
                }
                selectAction = () =>
                {
                    _selectedSplineType = item.SplineType;
                    _hasActiveGridTool = false;
                    var sp = GetSpline();
                    if (sp != null)
                    {
                        sp.CancelStroke();
                        sp.SelectedRoadType = item.SplineType;
                        sp.SetToolActive(true);
                    }
                    if (CityGridManager.Instance != null)
                        CityGridManager.Instance.IsBulldozerMode = false;
                    _btnBulldoze?.RemoveFromClassList("active");
                    if (_lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
                    foreach (var child in _subDrawer.Children())
                        child.EnableInClassList("selected", child == card);
                    CitySimulationManager.Instance?.Notify($"Đã chọn: {item.Title} (${item.Cost}/m) — {item.Spec}");
                };
                card.clicked += selectAction;
            }
            else
            {
                costLbl.text = item.Cost > 0 ? $"${item.Cost}" : "Miễn phí";
                if (isDefault)
                {
                    card.AddToClassList("selected");
                    _hasActiveGridTool = true;
                    GetSpline()?.SetToolActive(false);
                    if (CityGridManager.Instance != null)
                        CityGridManager.Instance.SelectedTool = item.Zone;
                }

                selectAction = () =>
                {
                    _hasActiveGridTool = true;
                    GetSpline()?.SetToolActive(false);
                    if (CityGridManager.Instance != null)
                    {
                        CityGridManager.Instance.IsBulldozerMode = false;
                        CityGridManager.Instance.SelectedTool = item.Zone;
                    }
                    _btnBulldoze?.RemoveFromClassList("active");
                    if (_lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
                    foreach (var child in _subDrawer.Children())
                        child.EnableInClassList("selected", child == card);
                    CitySimulationManager.Instance?.Notify($"Đã chọn: {item.Title} — {item.Spec}");
                };
                card.clicked += selectAction;
            }

            card.RegisterCallback<MouseEnterEvent>(_ =>
            {
                if (_lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
                string costStr = item.IsPolicy ? "" : (item.IsSplineRoad ? $"${item.Cost}/m" : (item.Cost > 0 ? $"${item.Cost}" : "Miễn phí"));
                string lockNote = "";
                if (!item.IsPolicy && !item.IsSplineRoad && !MilestoneSystem.IsUnlocked(item.Zone))
                    lockNote = $"\n[Chưa mở khóa — Cần {MilestoneSystem.GetRequiredPop(item.Zone)} dân]";
                ShowHoverGuide(item.Title, costStr, item.Spec + lockNote, GetControlHint(item));
            });
            card.RegisterCallback<MouseLeaveEvent>(_ => HideHoverGuide());

            return card;
        }

        private void TogglePolicy(string id)
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;
            if (id == "agri") sim.PolicyAgriSubsidy = !sim.PolicyAgriSubsidy;
            else if (id == "truck") sim.PolicyTruckPriority = !sim.PolicyTruckPriority;
            else if (id == "land") sim.PolicyFairLandAct = !sim.PolicyFairLandAct;
            else if (id == "unlock") MilestoneSystem.UnlockAllBypass = !MilestoneSystem.UnlockAllBypass;
            sim.Notify(id == "unlock"
                ? (MilestoneSystem.UnlockAllBypass ? "Đã MỞ KHÓA TOÀN BỘ công trình (Freeplay)!" : "Đã bật lại khóa Cột mốc theo dân số.")
                : "Đã cập nhật Sắc lệnh Thị trưởng!");
        }

        private void UpdatePolicyCardState(VisualElement card, Label statusLbl, string id)
        {
            var sim = CitySimulationManager.Instance;
            bool on = id == "unlock"
                ? MilestoneSystem.UnlockAllBypass
                : (sim != null && (id == "agri" ? sim.PolicyAgriSubsidy : id == "truck" ? sim.PolicyTruckPriority : sim.PolicyFairLandAct));
            card.EnableInClassList("selected", on);
            statusLbl.text = on ? "ĐANG BẬT" : "ĐANG TẮT";
            statusLbl.style.color = on ? new Color(0.169f, 0.431f, 0.298f) : new Color(0.549f, 0.498f, 0.431f);
        }

        private void RefreshStats()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;

            bool paused = sim.IsPaused;
            _pauseFrame?.EnableInClassList("hidden", !paused);
            if (_dateBox != null)
            {
                _dateBox.EnableInClassList("paused", paused);
                _dateBox.EnableInClassList("running", !paused);
            }
            if (_btnPause != null)
            {
                _btnPause.text = paused ? "▶" : "||";
                _btnPause.EnableInClassList("active", paused);
            }
            if (_lblDate != null) _lblDate.text = sim.CurrentDate.ToString("dd/MM/yyyy");
            if (_txtCityName != null && _txtCityName.focusController?.focusedElement != _txtCityName && !string.IsNullOrEmpty(sim.CityName))
                _txtCityName.SetValueWithoutNotify(sim.CityName);
            _btnSpeed1?.EnableInClassList("active", !paused && Mathf.Approximately(sim.GameSpeed, 1f));
            _btnSpeed2?.EnableInClassList("active", !paused && Mathf.Approximately(sim.GameSpeed, 2f));
            _btnSpeed3?.EnableInClassList("active", !paused && Mathf.Approximately(sim.GameSpeed, 3f));

            int curTierIdx = Mathf.Clamp(sim.MilestoneTier, 0, MilestoneSystem.Tiers.Length - 1);
            if (_lblMilestoneBadge != null)
                _lblMilestoneBadge.text = $"{sim.MilestoneTier}";
            if (_lblMilestoneTitle != null)
            {
                string mTitle = MilestoneSystem.Tiers[curTierIdx].title ?? "";
                int parenIdx = mTitle.IndexOf(" (");
                if (parenIdx > 0) mTitle = mTitle.Substring(0, parenIdx);
                _lblMilestoneTitle.text = mTitle;
            }
            if (_milestoneFill != null)
            {
                float xpPct = 100f;
                if (curTierIdx < MilestoneSystem.Tiers.Length - 1)
                {
                    int curReq = MilestoneSystem.Tiers[curTierIdx].pop;
                    int nextReq = MilestoneSystem.Tiers[curTierIdx + 1].pop;
                    xpPct = Mathf.Clamp01((sim.Population - curReq) / (float)Mathf.Max(1, nextReq - curReq)) * 100f;
                }
                _milestoneFill.style.width = Length.Percent(Mathf.Max(6f, xpPct));
            }

            if (!_hasOdometerInit)
            {
                _hasOdometerInit = true;
                _displayedBudget = sim.Budget;
                _displayedPop = sim.Population;
                _lastObservedBudget = sim.Budget;
                _lastObservedTier = sim.MilestoneTier;
                if (_lblBudget != null) _lblBudget.text = $"${sim.Budget:N0}";
                if (_lblPop != null) _lblPop.text = $"{sim.Population:N0}";
            }
            else
            {
                if (sim.Budget != _lastObservedBudget)
                {
                    int diff = sim.Budget - _lastObservedBudget;
                    _lastObservedBudget = sim.Budget;
                    PunchElement(_lblBudget);
                    if (Mathf.Abs(diff) >= 10) SpawnBudgetFloat(diff);
                }
                if (sim.MilestoneTier > _lastObservedTier)
                {
                    _lastObservedTier = sim.MilestoneTier;
                    PunchElement(_hudBrandEmblem, "seal-celebrate", 450);
                    PunchElement(_lblMilestoneBadge);
                    CityAudioManager.Instance?.PlayBuild();
                }
            }

            if (_lblDelta != null)
            {
                string sign = sim.LastIncomeDelta >= 0 ? "+" : "-";
                _lblDelta.text = $"{sign}${Mathf.Abs(sim.LastIncomeDelta)}/ng";
                _lblDelta.style.color = sim.LastIncomeDelta >= 0 ? new Color(0.298f, 0.851f, 0.482f) : new Color(0.949f, 0.388f, 0.388f);
            }

            if (_lblTrafficShort != null) _lblTrafficShort.text = $"GT {sim.TrafficFlowPercent:0}%";
            if (_lblApproval != null) _lblApproval.text = sim.IsProtesting ? "ĐÌNH CÔNG!" : $"{sim.ApprovalRating:0}%";

            if (_rciRes != null) _rciRes.style.width = Length.Percent(Mathf.Clamp(sim.ResDemand * 0.68f, 4f, 68f));
            if (_rciResHigh != null)
            {
                float highRes = Mathf.Clamp(sim.ResDemand * 0.32f + (sim.Population >= 120 ? 4f : -4f), 0f, 32f);
                _rciResHigh.style.width = Length.Percent(highRes);
            }
            if (_rciCom != null) _rciCom.style.width = Length.Percent(Mathf.Clamp(sim.ComDemand * 0.68f, 4f, 68f));
            if (_rciAgri != null) _rciAgri.style.width = Length.Percent(Mathf.Clamp(sim.AgriDemand, 4f, 100f));
            if (_rciOffice != null)
            {
                float officeDem = Mathf.Clamp(sim.EducationLevel * 0.28f + sim.ComDemand * 0.08f, 0f, 32f);
                _rciOffice.style.width = Length.Percent(officeDem);
            }

            if (_economyModal != null && !_economyModal.ClassListContains("hidden"))
                RefreshEconomyModal();
            if (_statsModal != null && !_statsModal.ClassListContains("hidden"))
                RefreshStatsModal();
            if (_buildingInspector != null && !_buildingInspector.ClassListContains("hidden") && _inspectedTile != null)
                RefreshBuildingInspector();

            if (_lblInfoDetails != null && !_infoPanel.ClassListContains("hidden"))
            {
                if (_infoBars != null)
                {
                    _infoBars.Clear();
                    float pwrPct = sim.PowerProduced > 0 ? Mathf.Clamp01(sim.PowerUsed / (float)sim.PowerProduced) * 100f : 0f;
                    float wtrPct = sim.WaterProduced > 0 ? Mathf.Clamp01(sim.WaterUsed / (float)sim.WaterProduced) * 100f : 0f;
                    float sewPct = sim.SewageCapacity > 0 ? Mathf.Clamp01(sim.SewageProduced / (float)sim.SewageCapacity) * 100f : (sim.SewageProduced > 0 ? 100f : 0f);
                    AddMeterBar(_infoBars, "Điện tiêu thụ", $"{sim.PowerUsed}/{sim.PowerProduced} MW", pwrPct, pwrPct > 90f ? new Color(0.97f, 0.44f, 0.44f) : new Color(0.98f, 0.75f, 0.14f));
                    AddMeterBar(_infoBars, "Nước sạch", $"{sim.WaterUsed}/{sim.WaterProduced} m³", wtrPct, wtrPct > 90f ? new Color(0.97f, 0.44f, 0.44f) : new Color(0.22f, 0.74f, 0.97f));
                    AddMeterBar(_infoBars, "Xả thải", $"{sim.SewageProduced}/{sim.SewageCapacity} m³", sewPct, sewPct > 90f ? new Color(0.97f, 0.44f, 0.44f) : new Color(0.65f, 0.55f, 0.98f));
                    AddMeterBar(_infoBars, "Lưu thông", $"{sim.TrafficFlowPercent:0}%", sim.TrafficFlowPercent, sim.TrafficFlowPercent < 60f ? new Color(0.97f, 0.44f, 0.44f) : new Color(0.20f, 0.83f, 0.60f));
                    AddMeterBar(_infoBars, "Uy tín", $"{sim.ApprovalRating:0}%", sim.ApprovalRating, sim.ApprovalRating < 50f ? new Color(0.98f, 0.75f, 0.14f) : new Color(0.29f, 0.87f, 0.50f));
                    AddMeterBar(_infoBars, "Dân trí", $"{sim.EducationLevel:0}%", sim.EducationLevel, new Color(0.18f, 0.83f, 0.75f));
                }

                var pg = PowerGridManager.Instance;
                string pwrLine = pg != null
                    ? $"• Lưới 22kV→220V: {pg.PoweredConsumers}/{pg.TotalConsumers}" + (pg.BrownoutConsumers > 0 ? $" (Sụt áp: {pg.BrownoutConsumers})" : "") + $" · Trạm: {pg.EnergizedSubstations}/{pg.TotalSubstations}"
                    : "";

                string seedLine = CityGridManager.Instance != null
                    ? $"• Seed #{CityGridManager.Instance.MapSeed} ({CityGridManager.GetBiomeLabel(CityGridManager.Instance.PrimaryBiome)} + {CityGridManager.GetBiomeLabel(CityGridManager.Instance.SecondaryBiome)})\n"
                    : "";

                string envLine = DayNightSeasonManager.Instance != null
                    ? $"• Mùa {DayNightSeasonManager.Instance.CurrentSeasonLabel} · {DayNightSeasonManager.Instance.CurrentWeatherLabel} ({sim.TimeOfDay:00}:00)\n"
                    : "";

                _lblInfoDetails.text =
                    seedLine +
                    envLine +
                    $"• Cột mốc: {MilestoneSystem.Tiers[sim.MilestoneTier].title}\n" +
                    $"• Điện: {sim.PowerUsed}/{sim.PowerProduced} MW | Nước: {sim.WaterUsed}/{sim.WaterProduced} m³\n" +
                    $"• Xả thải: {sim.SewageProduced}/{sim.SewageCapacity} m³ | Ô nhiễm nước: {sim.WaterPollutionPercent:0}%\n" +
                    $"• Ô nhiễm đất: {sim.AvgGroundPollution:0}% | Tiếng ồn: {sim.AvgNoisePollution:0}%\n" +
                    $"• Rác: {sim.AverageGarbage:0}% | Tội phạm: {sim.CrimeRate:0}% | Tang lễ chờ: {sim.DeathsWaiting}\n" +
                    $"• Dân trí: {sim.EducationLevel:0}% | Giá đất: {sim.AverageLandValue:0} | Cháy: {sim.ActiveFires}\n" +
                    $"• Lúa: {sim.WheatStock}t | Thực phẩm: {sim.ProcessedFood} | Xuất khẩu: ${sim.TotalExportsEarned:N0}\n" +
                    $"• Văn phòng: {sim.OfficeCount} | Metro: {sim.MetroCount} | Thu phí: ${sim.TollIncome:N0}\n" +
                    $"• Du khách: {sim.TouristCount} (+${sim.TourismIncome:N0}/ngày) | Màu: {(DayNightSeasonManager.Instance != null ? DayNightSeasonManager.Instance.CurrentLuminaLabel : "Chuẩn")}\n" +
                    $"• Nợ NH: ${sim.LoanBalance:N0} | Lưu thông: {sim.TrafficFlowPercent:0}% | Uy tín: {sim.ApprovalRating:0}%\n" +
                    pwrLine;
            }
        }

        private void RefreshStatsModal()
        {
            var sim = CitySimulationManager.Instance;
            if (sim == null) return;
            BuildBarChart(_chartPop, sim.PopHistory, new Color(0.22f, 0.74f, 0.97f), allowNegative: false);
            BuildBarChart(_chartBudget, sim.BudgetHistory, new Color(0.29f, 0.87f, 0.50f), allowNegative: false);
            BuildBarChart(_chartNet, sim.NetIncomeHistory, new Color(0.98f, 0.80f, 0.18f), allowNegative: true);
        }

        private void BuildBarChart(VisualElement container, List<int> values, Color posColor, bool allowNegative)
        {
            if (container == null) return;
            container.Clear();
            if (values == null || values.Count == 0)
            {
                var empty = new Label("Chưa có dữ liệu — hãy để thành phố chạy vài ngày!");
                empty.style.color = new Color(0.38f, 0.34f, 0.29f);
                empty.style.fontSize = 11f;
                container.Add(empty);
                return;
            }

            int maxAbs = 1;
            foreach (int v in values)
            {
                int mag = allowNegative ? Mathf.Abs(v) : Mathf.Max(0, v);
                if (mag > maxAbs) maxAbs = mag;
            }

            foreach (int v in values)
            {
                var bar = new VisualElement();
                bar.AddToClassList("stats-bar");
                float pct = allowNegative
                    ? Mathf.Clamp(Mathf.Abs(v) / (float)maxAbs * 100f, 6f, 100f)
                    : Mathf.Clamp(Mathf.Max(0, v) / (float)maxAbs * 100f, 6f, 100f);
                bar.style.height = Length.Percent(pct);
                bar.style.backgroundColor = (allowNegative && v < 0) ? new Color(0.94f, 0.27f, 0.27f) : posColor;
                bar.tooltip = v.ToString("N0");
                container.Add(bar);
            }
        }

        private void ShowCompensationModal(CompensationRequest req)
        {
            if (_compModal == null) return;
            AnimateModalIn(_compModal);

            string propName = req.TargetTile.Zone == ZoneType.FarmPlot ? "Đất Nông Nghiệp của Dân" : "Nhà Ở của Hộ Dân";
            _lblCompDesc.text =
                $"Lô đất ({req.TargetTile.GridPos.x}, {req.TargetTile.GridPos.y}) hiện là [{propName}].\n\n" +
                $"• Đền bù 100% giá thị trường: ${req.MarketCompensation:N0} (+Chi phí xây ${req.BuildCost:N0})\n" +
                $"• Cưỡng chế thu hồi (45%): ${req.ForcedCompensation:N0} (+Chi phí xây ${req.BuildCost:N0})\n\n" +
                $"Chọn phương án giải phóng mặt bằng:";

            _btnCompFair.text = $"Đền bù 100% (${req.MarketCompensation + req.BuildCost:N0})";
            _btnCompForced.text = $"Cưỡng chế (${req.ForcedCompensation + req.BuildCost:N0})";
        }

        public void ShowBuildingInspector(CityTile tile)
        {
            if (tile == null || _buildingInspector == null) return;
            _inspectedTile = tile;
            _lastDiagSignature = null;
            AnimatePanelIn(_buildingInspector, "enter-from-right");
            CityAudioManager.Instance?.PlayClick();
            RefreshBuildingInspector();
        }

        public void HideBuildingInspector()
        {
            _inspectedTile = null;
            _lastDiagSignature = null;
            _buildingInspector?.AddToClassList("hidden");
        }

        private void RefreshBuildingInspector()
        {
            var t = _inspectedTile;
            if (t == null || _buildingInspector == null) return;

            var sim = CitySimulationManager.Instance;
            string customName = CitizenVoiceManager.Instance != null ? CitizenVoiceManager.Instance.GetCustomTileName(t.GridPos) : "";
            string baseTitle = !string.IsNullOrEmpty(customName) ? customName : GetVietnameseZoneName(t.Zone);
            if (t.Zone == ZoneType.Residential)
                baseTitle = $"{baseTitle} (Cấp {t.Level})";
            else if (t.Zone == ZoneType.EmptyGrass && t.LandUse != LandUseType.Unzoned)
                baseTitle = $"Đất quy hoạch ({t.LandUse})";
            if (_lblInspTitle != null) _lblInspTitle.text = baseTitle;

            string distName = (sim != null && t.DistrictId > 0 && t.DistrictId < sim.DistrictNames.Length)
                ? sim.DistrictNames[t.DistrictId]
                : "Trung tâm";
            string owner = t.Owner == LandOwner.Citizen ? "Của Dân" : "Công cộng";
            if (_lblInspSub != null) _lblInspSub.text = $"Ô ({t.GridPos.x}, {t.GridPos.y}) · {distName} · {owner}";

            bool isPowerConsumer = PowerGridManager.Instance != null && PowerGridManager.Instance.IsConsumer(t);
            bool isWaterConsumer = WaterSewageManager.Instance != null && WaterSewageManager.Instance.IsWaterConsumer(t);
            string pwrTxt = !isPowerConsumer ? "—" : (t.PowerState == PowerStatus.Unpowered ? "Mất điện" : (t.PowerState == PowerStatus.Brownout ? "Sụt áp" : "Đủ"));
            string wtrTxt = !isWaterConsumer ? "—" : (t.HasCleanWater ? "Đủ" : "Thiếu");
            if (_lblInspStats != null)
                _lblInspStats.text = $"Điện: {pwrTxt}  ·  Nước: {wtrTxt}";

            if (_inspMeters != null)
            {
                _inspMeters.Clear();
                AddMeterBar(_inspMeters, "Rác thải", $"{t.GarbageLevel:0}%", t.GarbageLevel, t.GarbageLevel >= 55f ? new Color(0.725f, 0.220f, 0.173f) : (t.GarbageLevel >= 30f ? new Color(0.722f, 0.490f, 0.133f) : new Color(0.169f, 0.431f, 0.298f)));
                AddMeterBar(_inspMeters, "Tội phạm", $"{t.CrimeLevel:0}%", t.CrimeLevel, t.CrimeLevel >= 55f ? new Color(0.725f, 0.220f, 0.173f) : (t.CrimeLevel >= 30f ? new Color(0.722f, 0.490f, 0.133f) : new Color(0.169f, 0.427f, 0.533f)));
                AddMeterBar(_inspMeters, "Giá đất", $"{t.LandValue:0}", Mathf.Clamp(t.LandValue, 0f, 100f), new Color(0.169f, 0.431f, 0.298f));
            }

            var diags = BuildingAlertIconManager.DiagnoseTile(t);
            string sig = $"{t.GridPos.x},{t.GridPos.y}|{t.Zone}|{t.LandUse}|{diags.Count}|";
            foreach (var d in diags)
                sig += $"{d.IconName}:{d.Title}:{d.Cause}|";

            if (_inspProblems != null && sig != _lastDiagSignature)
            {
                _lastDiagSignature = sig;
                _inspProblems.Clear();

                if (diags.Count == 0)
                {
                    var okCard = new VisualElement();
                    okCard.AddToClassList("diag-card");
                    okCard.AddToClassList("ok");

                    var okTitle = new Label("Mọi thứ hoạt động ổn định!");
                    okTitle.AddToClassList("diag-title");
                    okCard.Add(okTitle);

                    string tip = t.Zone == ZoneType.Residential
                        ? "Tăng giá đất bằng Công viên / Dịch vụ để nhà tự nâng cấp lên cấp cao hơn."
                        : (t.Zone == ZoneType.EmptyGrass
                            ? "Đất đã quy hoạch — đảm bảo có Đường, Điện và Nước để dân tự vào xây."
                            : "Không phát hiện sự cố nào tại công trình này.");
                    var okTip = new Label(tip);
                    okTip.AddToClassList("diag-cause");
                    okCard.Add(okTip);
                    _inspProblems.Add(okCard);
                }
                else
                {
                    foreach (var d in diags)
                    {
                        var diag = d;
                        var card = new VisualElement();
                        card.AddToClassList("diag-card");
                        if (diag.IsCritical) card.AddToClassList("critical");

                        var row = new VisualElement();
                        row.AddToClassList("diag-row");

                        var ico = new VisualElement();
                        ico.AddToClassList("diag-icon");
                        SetIcon(ico, diag.IconName);
                        row.Add(ico);

                        var textCol = new VisualElement();
                        textCol.AddToClassList("diag-text-col");

                        var titleLbl = new Label(diag.Title);
                        titleLbl.AddToClassList("diag-title");
                        textCol.Add(titleLbl);

                        var causeLbl = new Label(diag.Cause);
                        causeLbl.AddToClassList("diag-cause");
                        textCol.Add(causeLbl);

                        var solLbl = new Label($"→ {diag.Solution}");
                        solLbl.AddToClassList("diag-sol");
                        textCol.Add(solLbl);

                        if (!string.IsNullOrEmpty(diag.ActionLabel))
                        {
                            var fixBtn = new Button(() => JumpToFixTool(diag.FixCategoryId, diag.FixZone)) { text = diag.ActionLabel };
                            fixBtn.AddToClassList("diag-fix-btn");
                            textCol.Add(fixBtn);
                        }

                        row.Add(textCol);
                        card.Add(row);
                        _inspProblems.Add(card);
                    }
                }
            }

            if (_lblInspVoice != null)
            {
                string voice = (t.Zone != ZoneType.EmptyGrass && CitizenVoiceManager.Instance != null)
                    ? (CitizenVoiceManager.Instance.GetResidentStory(t)?.ToString() ?? "")
                    : "";
                _lblInspVoice.text = voice;
                _lblInspVoice.EnableInClassList("hidden", string.IsNullOrEmpty(voice));
            }
        }

        private void JumpToFixTool(string catId, ZoneType fixZone)
        {
            SetEditMode(true);
            if (catId == "bulldoze")
            {
                if (CityGridManager.Instance != null)
                    CityGridManager.Instance.IsBulldozerMode = true;
                _btnBulldoze?.EnableInClassList("active", true);
                _subDrawerWrap?.AddToClassList("hidden");
                SplineRoadGraph.Instance?.SetToolActive(false);
                CitySimulationManager.Instance?.Notify("XE ỦI (Phím B): Click hoặc kéo qua công trình bỏ hoang để phá dỡ!");
                return;
            }

            int foundSubIdx = 0;
            int foundItemIdx = -1;
            if (_catalog.TryGetValue(catId, out var groups))
            {
                for (int gi = 0; gi < groups.Length; gi++)
                {
                    var items = groups[gi].Items;
                    for (int ii = 0; ii < items.Length; ii++)
                    {
                        if (!items[ii].IsPolicy && !items[ii].IsSplineRoad && items[ii].Zone == fixZone)
                        {
                            foundSubIdx = gi;
                            foundItemIdx = ii;
                            break;
                        }
                    }
                    if (foundItemIdx >= 0) break;
                }
            }

            _activeSubTab[catId] = foundSubIdx;
            SelectCategory(catId);

            if (fixZone != ZoneType.EmptyGrass && catId != "catRoads" && CityGridManager.Instance != null)
            {
                SplineRoadGraph.Instance?.SetToolActive(false);
                CityGridManager.Instance.SelectedTool = fixZone;

                if (_catalog.TryGetValue(catId, out var gs) && foundSubIdx < gs.Length && foundItemIdx >= 0)
                {
                    var item = gs[foundSubIdx].Items[foundItemIdx];
                    if (_lblDrawerSpec != null) _lblDrawerSpec.text = item.Spec;
                    CitySimulationManager.Instance?.Notify($"{item.Title}: {item.Spec}");

                    int cardIdx = 0;
                    foreach (var child in _subDrawer.Children())
                    {
                        if (child is Button)
                        {
                            child.EnableInClassList("selected", cardIdx == foundItemIdx);
                            cardIdx++;
                        }
                    }
                }
            }
        }

        private void RefreshTimePhaseButton()
        {
            if (_btnTimePhase == null) return;
            var dn = DayNightSeasonManager.Instance;
            var sim = CitySimulationManager.Instance;
            if (dn == null || sim == null) return;

            int h = Mathf.FloorToInt(Mathf.Repeat(sim.TimeOfDay, 24f));
            int m = Mathf.FloorToInt((Mathf.Repeat(sim.TimeOfDay, 24f) - h) * 60f);
            _btnTimePhase.text = $"{h:00}:{m:00}";

            int idx = dn.CurrentTimePhaseIndex;
            _btnTimePhase.EnableInClassList("phase-morning", idx == 0);
            _btnTimePhase.EnableInClassList("phase-noon",    idx == 1);
            _btnTimePhase.EnableInClassList("phase-evening", idx == 2);
            _btnTimePhase.EnableInClassList("phase-night",   idx == 3);

            if (_btnSeasonChip != null)
                _btnSeasonChip.text = dn.CurrentSeasonLabel;

            if (_btnWeatherChip != null)
            {
                string wLbl = dn.CurrentWeatherLabel ?? "Nắng";
                int baseTemp = dn.CurrentSeason switch
                {
                    SeasonType.Spring => 22,
                    SeasonType.Summer => 30,
                    SeasonType.Autumn => 20,
                    SeasonType.Winter => 6,
                    _ => 22
                };
                if (wLbl.Contains("Mưa") || wLbl.Contains("Bão")) baseTemp -= 5;
                else if (wLbl.Contains("Tuyết")) baseTemp -= 6;
                string glyph = wLbl.Contains("Tuyết") ? "❄" : (wLbl.Contains("Mưa") || wLbl.Contains("Bão") ? "🌧" : (idx == 3 ? "☾" : "☀"));
                _btnWeatherChip.text = $"{glyph} {baseTemp}°C";
                _btnWeatherChip.tooltip = $"Thời tiết: {wLbl} (bấm để đổi)";
            }
        }

        private void AddMeterBar(VisualElement parent, string label, string valueText, float percent, Color fillColor)
        {
            var row = new VisualElement();
            row.AddToClassList("cs2-bar-row");

            var hdr = new VisualElement();
            hdr.AddToClassList("cs2-bar-header");

            var lbl = new Label(label);
            lbl.AddToClassList("cs2-bar-label");
            hdr.Add(lbl);

            var val = new Label(valueText);
            val.AddToClassList("cs2-bar-val");
            hdr.Add(val);

            var track = new VisualElement();
            track.AddToClassList("cs2-bar-track");

            var fill = new VisualElement();
            fill.AddToClassList("cs2-bar-fill");
            fill.style.width = Length.Percent(Mathf.Clamp(percent, 0f, 100f));
            fill.style.backgroundColor = fillColor;
            track.Add(fill);

            row.Add(hdr);
            row.Add(track);
            parent.Add(row);
        }

        private void TriggerUndo()
        {
            if (SplineRoadGraph.Instance != null && SplineRoadGraph.Instance.IsDrawingStroke)
            {
                SplineRoadGraph.Instance.CancelStroke();
                CitySimulationManager.Instance?.Notify("Đã hủy nét đường đang kéo (bấm Ctrl+Z lần nữa để hoàn tác thao tác trước).");
                return;
            }
            if (CityUndoManager.Instance != null && CityUndoManager.Instance.Undo())
                RefreshAfterUndoRedo();
        }

        private void TriggerRedo()
        {
            if (CityUndoManager.Instance != null && CityUndoManager.Instance.Redo())
                RefreshAfterUndoRedo();
        }

        private void RefreshUndoButton()
        {
            bool canUndo = CityUndoManager.Instance != null && CityUndoManager.Instance.CanUndo;
            _btnUndo?.EnableInClassList("disabled-pill", !canUndo);
        }

        private void RefreshAfterUndoRedo()
        {
            RefreshUndoButton();
            RefreshStats();
            if (_buildingInspector != null && !_buildingInspector.ClassListContains("hidden") && _inspectedTile != null)
            {
                _lastDiagSignature = null;
                RefreshBuildingInspector();
            }
        }

        private void ToggleQuickSearch()
        {
            if (_quickSearchBox == null) return;
            bool show = _quickSearchBox.ClassListContains("hidden");
            CityAudioManager.Instance?.PlayClick();
            if (show) AnimatePanelIn(_quickSearchBox, "enter-from-top");
            else _quickSearchBox.AddToClassList("hidden");
            if (show)
            {
                _txtQuickSearch?.SetValueWithoutNotify("");
                RefreshQuickSearchResults("");
                _txtQuickSearch?.Focus();
            }
        }

        private void RefreshQuickSearchResults(string query)
        {
            if (_quickSearchResults == null) return;
            _quickSearchResults.Clear();
            string q = (query ?? "").Trim().ToLowerInvariant();
            int shown = 0;

            foreach (var kv in _catalog)
            {
                string catId = kv.Key;
                var groups = kv.Value;
                for (int gi = 0; gi < groups.Length; gi++)
                {
                    var items = groups[gi].Items;
                    for (int ii = 0; ii < items.Length; ii++)
                    {
                        var item = items[ii];
                        string hay = $"{item.Title} {item.Spec} {groups[gi].TabName}".ToLowerInvariant();
                        if (!string.IsNullOrEmpty(q) && !hay.Contains(q)) continue;

                        string capCat = catId;
                        int capGroup = gi;
                        int capIdx = ii;
                        var capItem = item;
                        var row = new Button(() =>
                        {
                            _quickSearchBox?.AddToClassList("hidden");
                            SetEditMode(true);
                            _activeSubTab[capCat] = capGroup;
                            SelectCategory(capCat);
                            if (capItem.IsSplineRoad)
                            {
                                _selectedSplineType = capItem.SplineType;
                                var sp = GetSpline();
                                if (sp != null) { sp.SelectedRoadType = capItem.SplineType; sp.SetToolActive(true); }
                            }
                            else if (!capItem.IsPolicy && CityGridManager.Instance != null)
                            {
                                GetSpline()?.SetToolActive(false);
                                CityGridManager.Instance.SelectedTool = capItem.Zone;
                            }
                            int cardCursor = 0;
                            foreach (var ch in _subDrawer.Children())
                            {
                                if (ch is Button b)
                                {
                                    b.EnableInClassList("selected", cardCursor == capIdx);
                                    cardCursor++;
                                }
                            }
                            if (_lblDrawerSpec != null) _lblDrawerSpec.text = capItem.Spec;
                            CitySimulationManager.Instance?.Notify($"Tìm nhanh → {capItem.Title}: {capItem.Spec}");
                        }) { text = $"{capItem.Title}  —  {groups[gi].TabName}  ({(capItem.Cost > 0 ? $"${capItem.Cost}" : "Miễn phí")})" };
                        row.AddToClassList("qs-item");
                        _quickSearchResults.Add(row);
                        shown++;
                        if (shown >= 24) return;
                    }
                }
            }
        }

        private void SetPhotoMode(bool enabled)
        {
            _isPhotoMode = enabled;
            if (_photoBar != null)
            {
                if (enabled) AnimatePanelIn(_photoBar, "enter-from-bottom");
                else _photoBar.AddToClassList("hidden");
            }
            if (enabled)
            {
                _quickSearchBox?.AddToClassList("hidden");
                _buildingInspector?.AddToClassList("hidden");
                _infoPanel?.AddToClassList("hidden");
                _tutorialCard?.AddToClassList("hidden");
                _subDrawerWrap?.AddToClassList("hidden");
                _toolbarTier?.AddToClassList("hidden");
                _lblToast?.AddToClassList("hidden");
                _root.Q<VisualElement>(className: "top-left-cluster")?.AddToClassList("hidden");
                _root.Q<VisualElement>(className: "top-right-cluster")?.AddToClassList("hidden");
                _bottomDock?.AddToClassList("hidden");
                _subDrawerDock?.AddToClassList("hidden");
                _root.Q<VisualElement>(className: "cs-bottom-bar")?.AddToClassList("hidden");
                RefreshPhotoBarLabels();
            }
            else
            {
                _lblToast?.RemoveFromClassList("hidden");
                _root.Q<VisualElement>(className: "top-left-cluster")?.RemoveFromClassList("hidden");
                _root.Q<VisualElement>(className: "top-right-cluster")?.RemoveFromClassList("hidden");
                _bottomDock?.RemoveFromClassList("hidden");
                _subDrawerDock?.RemoveFromClassList("hidden");
                _root.Q<VisualElement>(className: "cs-bottom-bar")?.RemoveFromClassList("hidden");
                SetEditMode(CityGridManager.Instance != null && CityGridManager.Instance.IsEditMode);
            }
        }

        private void RefreshPhotoBarLabels()
        {
            if (_btnPhotoLumina != null && DayNightSeasonManager.Instance != null)
                _btnPhotoLumina.text = $"Màu: {DayNightSeasonManager.Instance.CurrentLuminaLabel}";
        }

        private void CaptureScreenshotPNG()
        {
            string fileName = $"AgriSkyline_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string fullPath = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            ScreenCapture.CaptureScreenshot(fullPath);
            CitySimulationManager.Instance?.Notify($"Đã chụp ảnh màn hình! Lưu tại: {fullPath}");
        }

        private static string GetVietnameseZoneName(ZoneType z)
        {
            switch (z)
            {
                case ZoneType.Residential:    return "Nhà Dân";
                case ZoneType.FarmPlot:       return "Nông Trại Lúa";
                case ZoneType.FoodFactory:    return "Nhà Máy Thực Phẩm";
                case ZoneType.AgriMarket:     return "Chợ Nông Sản";
                case ZoneType.OfficeBuilding: return "Cao Ốc Văn Phòng";
                case ZoneType.FireStation:    return "Trạm Cứu Hỏa";
                case ZoneType.Clinic:         return "Phòng Khám Y Tế";
                case ZoneType.PoliceStation:  return "Đồn Cảnh Sát";
                case ZoneType.Cemetery:       return "Nghĩa Trang";
                case ZoneType.AgriUniversity: return "Đại Học Nông Nghiệp";
                case ZoneType.Landfill:       return "Bãi Rác";
                case ZoneType.CompostPlant:   return "Nhà Máy Ủ Phân";
                case ZoneType.WindTurbine:    return "Tua-bin Gió";
                case ZoneType.HydroDam:       return "Đập Thủy Điện";
                case ZoneType.NuclearPlant:   return "Nhà Máy Hạt Nhân";
                case ZoneType.Substation:     return "Trạm Biến Áp";
                case ZoneType.WaterTower:     return "Tháp Nước";
                case ZoneType.WaterPump:      return "Trạm Bơm Nước";
                case ZoneType.SewageOutlet:   return "Cống Xả Thải";
                case ZoneType.WaterTreatment: return "Nhà Máy Xử Lý Nước Thải";
                case ZoneType.CargoTerminal:  return "Cảng Xuất Khẩu";
                case ZoneType.AgriSilo:       return "Kho Silo Nông Sản";
                case ZoneType.Park:           return "Công Viên";
                case ZoneType.MetroStation:   return "Ga Metro";
                case ZoneType.TrainStation:   return "Ga Tàu Hỏa";
                case ZoneType.Airport:        return "Sân Bay";
                case ZoneType.FerryPier:      return "Bến Phà";
                case ZoneType.SubmarineDock:  return "Cảng Tàu Ngầm";
                case ZoneType.BusDepot:       return "Bến Xe Buýt";
                case ZoneType.TollBooth:      return "Trạm Thu Phí";
                case ZoneType.FloatingMarket: return "Chợ Nổi";
                case ZoneType.ClockTower:     return "Tháp Đồng Hồ";
                case ZoneType.MayorStatue:    return "Tượng Đài Thị Trưởng";
                case ZoneType.Pagoda:           return "Chùa Cổ";
                case ZoneType.ElementarySchool: return "Trường Tiểu Học";
                case ZoneType.HighSchool:       return "Trường Trung Học";
                case ZoneType.Hospital:         return "Bệnh Viện Đa Khoa";
                case ZoneType.Crematorium:      return "Lò Hỏa Táng";
                case ZoneType.TouristHotel:     return "Khách Sạn Du Lịch";
                case ZoneType.BusStop:          return "Trạm Xe Buýt";
                case ZoneType.LowVoltageLine:   return "Cột Điện 220V";
                case ZoneType.WaterPipe:        return "Ống Nước Ngầm";
                case ZoneType.IrrigationCanal:  return "Kênh Tưới Ruộng";
                default:                        return z.ToString();
            }
        }
    }
}
