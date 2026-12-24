using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using AgriSkyline3D.CameraControl;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Planning;
using AgriSkyline3D.Power;
using AgriSkyline3D.UI;
using AgriSkyline3D.Visuals;
using AgriSkyline3D.Water;

namespace AgriSkyline3D.Roads
{
    [System.Serializable]
    public class SavedSplineRoadRecord
    {
        public Vector3 posA;
        public Vector3 ctrl;
        public Vector3 posB;
        public int typeInt;
        public bool isBridge;
    }
    public enum SplineRoadType
    {
        TwoLane,
        TwoLaneTree,
        FourLane,
        FourLaneTree,
        SixLane,
        OneWay,
        Highway
    }

    public enum RoadDrawMode
    {
        Straight,
        Curved
    }

    public class RoadNode
    {
        public int Id;
        public Vector3 Position;
        public readonly List<RoadSegment> Connected = new List<RoadSegment>();
    }

    public class RoadSegment
    {
        public int Id;
        public RoadNode NodeA;
        public RoadNode NodeB;
        public Vector3 ControlPoint;
        public SplineRoadType Type;
        public bool IsBridge;
        public bool HasMountainTunnel;
        public float Length;
        public GameObject RootGO;
        public readonly List<Vector2Int> CoveredTiles = new List<Vector2Int>();
        public readonly List<Vector2Int> SurfaceTiles = new List<Vector2Int>();
        public readonly List<Vector2Int> TunnelTiles = new List<Vector2Int>();

        public Vector3 Eval(float t)
        {
            float u = 1f - t;
            return u * u * NodeA.Position + 2f * u * t * ControlPoint + t * t * NodeB.Position;
        }

        public Vector3 EvalTangent(float t)
        {
            Vector3 d = 2f * (1f - t) * (ControlPoint - NodeA.Position) + 2f * t * (NodeB.Position - ControlPoint);
            if (d.sqrMagnitude < 0.0001f) d = (NodeB.Position - NodeA.Position);
            return d.normalized;
        }
    }

    /// <summary>
    /// Cities: Skylines style Free-Form Node/Segment Spline Road Graph:
    /// - Supports arbitrary diagonal, curved quadratic Bezier & elevated roads!
    /// - Automatic Y-junction & intersection node snapping (within SnapRadius).
    /// - Automatic Suspension Bridge piers & cables when crossing rivers or elevated!
    /// - Live translucent cyan preview ribbon + exact construction cost estimate.
    /// - Live spline traffic agents smoothly cruising along curves in real time!
    /// </summary>
    public class SplineRoadGraph : MonoBehaviour
    {
        public static SplineRoadGraph Instance { get; private set; }

        public bool IsActive { get; private set; }
        public bool IsUpgradeMode { get; private set; }
        public bool Is3DPinMode { get; private set; }
        public SplineRoadType SelectedRoadType = SplineRoadType.TwoLane;
        public RoadDrawMode DrawMode = RoadDrawMode.Straight;
        public float CurrentElevation = 0f; // 0m .. 12m (PageUp / PageDown)

        public const float SnapRadius = 1.6f;
        public int SegmentCount => _segments.Count;
        public bool IsDrawingStroke => _clickStage > 0;

        private readonly List<RoadNode> _nodes = new List<RoadNode>();
        private readonly List<RoadSegment> _segments = new List<RoadSegment>();
        private readonly List<SplineCar> _cars = new List<SplineCar>();
        private int _nextId = 1;

        private int _clickStage = 0; // 0=idle, 1=have A, 2=have bend control (Curved mode)
        private Vector3 _startPt;
        private Vector3 _ctrlPt;
        private RoadNode _startNode;
        private RoadSegment _startMidSeg;
        private float _startMidT;

        private GameObject _previewGO;
        private MeshFilter _previewMF;
        private MeshRenderer _previewMR;
        private Material _previewMat;
        private GameObject _tunnelGhostGO;
        private MeshFilter _tunnelGhostMF;
        private MeshRenderer _tunnelGhostMR;
        private GameObject _cursorMarkerGO;
        private Renderer _cursorMarkerRenderer;
        private GameObject _cursorPinHead;
        private Renderer _cursorPinHeadRenderer;
        private GameObject _cursorPinStem;
        private GameObject _nodePinRoot;
        private readonly List<GameObject> _nodePinGOs = new List<GameObject>();
        private GameObject _guideLineGO;
        private string _snapAngleLabel = "";
        private Vector3 _rightDownPos;
        private bool _trackingRightClick;
        private Transform _roadRoot;
        private Transform _carRoot;
        private float _spawnTimer = 0f;

        private class SplineCar
        {
            public GameObject Go;
            public RoadSegment Seg;
            public float T;
            public bool Forward;
            public float Speed;
            public float LaneOffset;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            EnsureRoots();
        }

        private void EnsureRoots()
        {
            if (_roadRoot == null)
            {
                var r = new GameObject("SplineRoads3D");
                r.transform.SetParent(transform);
                _roadRoot = r.transform;
            }
            if (_carRoot == null)
            {
                var c = new GameObject("SplineTraffic3D");
                c.transform.SetParent(transform);
                _carRoot = c.transform;
            }
            if (_previewGO == null)
            {
                _previewGO = new GameObject("SplineRoadPreview");
                _previewGO.transform.SetParent(transform);
                _previewMF = _previewGO.AddComponent<MeshFilter>();
                _previewMR = _previewGO.AddComponent<MeshRenderer>();
                _previewMat = CityAssetLoader.GetPaletteMaterial("CSPreviewCyan", new Color(0.18f, 0.72f, 1.0f, 0.75f), 0.35f, 0f, emissive: true);
                _previewMR.sharedMaterial = _previewMat;
                _previewGO.SetActive(false);
            }
            if (_tunnelGhostGO == null)
            {
                _tunnelGhostGO = new GameObject("SplineTunnelSurfaceGhost");
                _tunnelGhostGO.transform.SetParent(transform);
                _tunnelGhostMF = _tunnelGhostGO.AddComponent<MeshFilter>();
                _tunnelGhostMR = _tunnelGhostGO.AddComponent<MeshRenderer>();
                _tunnelGhostMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewTunnelGhost", new Color(0.18f, 0.82f, 1.0f, 0.85f), 0.35f, 0f, emissive: true);
                _tunnelGhostGO.SetActive(false);
            }
            if (_cursorMarkerGO == null)
            {
                _cursorMarkerGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _cursorMarkerGO.name = "SplineCursorMarker";
                _cursorMarkerGO.transform.SetParent(transform);
                _cursorMarkerGO.transform.localScale = new Vector3(1.4f, 0.05f, 1.4f);
                Destroy(_cursorMarkerGO.GetComponent<Collider>());
                _cursorMarkerRenderer = _cursorMarkerGO.GetComponent<Renderer>();
                _cursorMarkerRenderer.sharedMaterial = _previewMat;
                _cursorMarkerGO.SetActive(false);
            }
            if (_guideLineGO == null)
            {
                _guideLineGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _guideLineGO.name = "SplineSnapGuideLine";
                _guideLineGO.transform.SetParent(transform);
                Destroy(_guideLineGO.GetComponent<Collider>());
                _guideLineGO.GetComponent<Renderer>().sharedMaterial =
                    CityAssetLoader.GetPaletteMaterial("CSSnapGuideCyan", new Color(0.28f, 0.90f, 1.0f, 0.85f), 0.35f, 0f, emissive: true);
                _guideLineGO.SetActive(false);
            }
            if (_nodePinRoot == null)
            {
                _nodePinRoot = new GameObject("Spline3DNodePins");
                _nodePinRoot.transform.SetParent(transform);
                _nodePinRoot.SetActive(false);
            }
            if (_cursorPinHead == null)
            {
                _cursorPinHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _cursorPinHead.name = "SplineCursorPinHead";
                _cursorPinHead.transform.SetParent(transform);
                _cursorPinHead.transform.localScale = Vector3.one * 0.48f;
                Destroy(_cursorPinHead.GetComponent<Collider>());
                _cursorPinHeadRenderer = _cursorPinHead.GetComponent<Renderer>();
                _cursorPinHeadRenderer.sharedMaterial = _previewMat;
                _cursorPinHead.SetActive(false);
            }
            if (_cursorPinStem == null)
            {
                _cursorPinStem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _cursorPinStem.name = "SplineCursorPinStem";
                _cursorPinStem.transform.SetParent(transform);
                _cursorPinStem.transform.localScale = new Vector3(0.09f, 0.5f, 0.09f);
                Destroy(_cursorPinStem.GetComponent<Collider>());
                _cursorPinStem.GetComponent<Renderer>().sharedMaterial =
                    CityAssetLoader.GetPaletteMaterial("CSSnapGuideCyan", new Color(0.28f, 0.90f, 1.0f, 0.85f), 0.35f, 0f, emissive: true);
                _cursorPinStem.SetActive(false);
            }
        }

        private void SetPinVisualsVisible(bool visible)
        {
            if (_cursorPinHead != null) _cursorPinHead.SetActive(visible);
            if (_cursorPinStem != null) _cursorPinStem.SetActive(visible);
        }

        public void Set3DPinMode(bool enabled)
        {
            if (Is3DPinMode == enabled) return;
            Is3DPinMode = enabled;
            SkylineCameraController.Instance?.Set3DPinMode(enabled);
            if (enabled)
            {
                RebuildNodePins();
                CitySimulationManager.Instance?.Notify("CHẾ ĐỘ 3D CHẤM ĐIỂM (Phím V): Hạ góc thấp · Click thẳng vào chốt tròn vàng · Shift+Cuộn: Chỉnh cao ±0.5m · Chuột giữa: Xoay 3D");
            }
            else
            {
                SetPinVisualsVisible(false);
                if (_nodePinRoot != null) _nodePinRoot.SetActive(false);
                CitySimulationManager.Instance?.Notify("Đã thoát chế độ 3D Chấm Điểm — quay lại góc nhìn trên cao.");
            }
        }

        private void RebuildNodePins()
        {
            for (int i = 0; i < _nodePinGOs.Count; i++)
            {
                if (_nodePinGOs[i] != null) Destroy(_nodePinGOs[i]);
            }
            _nodePinGOs.Clear();

            if (!Is3DPinMode || _nodePinRoot == null)
            {
                if (_nodePinRoot != null) _nodePinRoot.SetActive(false);
                return;
            }

            Material pinMat = CityAssetLoader.GetPaletteMaterial("CS3DNodePinGold", new Color(1.0f, 0.85f, 0.18f, 0.95f), 0.25f, 0f, emissive: true);
            foreach (var n in _nodes)
            {
                if (n.Connected.Count == 0 && n != _startNode) continue;
                var pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pin.name = $"NodePin_{n.Id}";
                pin.transform.SetParent(_nodePinRoot.transform);
                pin.transform.position = n.Position + Vector3.up * 0.25f;
                pin.transform.localScale = Vector3.one * 0.55f;
                Destroy(pin.GetComponent<Collider>());
                pin.GetComponent<Renderer>().sharedMaterial = pinMat;
                _nodePinGOs.Add(pin);
            }
            _nodePinRoot.SetActive(true);
        }

        public void SetUpgradeMode(bool on)
        {
            IsUpgradeMode = on;
            if (on) CancelStroke();
        }

        public void SetToolActive(bool active)
        {
            IsActive = active;
            if (!active)
            {
                IsUpgradeMode = false;
                if (Is3DPinMode) Set3DPinMode(false);
                CancelStroke();
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                SetPinVisualsVisible(false);
            }
        }

        public void CancelStroke()
        {
            _clickStage = 0;
            _startNode = null;
            _startMidSeg = null;
            _startMidT = 0f;
            _snapAngleLabel = "";
            if (_previewGO != null) _previewGO.SetActive(false);
            if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
            if (_guideLineGO != null) _guideLineGO.SetActive(false);
            AgriSkyline3D.UI.CityHUDController.Instance?.HideBuildCostPill();
        }

        public void AdjustElevation(float delta)
        {
            CurrentElevation = Mathf.Clamp(CurrentElevation + delta, -6f, 10f);
            string label = CurrentElevation < -0.5f ? $"Đường hầm {CurrentElevation:0.#}m" : $"Cao độ +{CurrentElevation:0.#}m";
            CitySimulationManager.Instance?.Notify($"{label} (PageUp / PageDown)");
        }

        public static float GetRoadWidth(SplineRoadType t)
        {
            switch (t)
            {
                case SplineRoadType.SixLane: return 2.8f;
                case SplineRoadType.FourLane:
                case SplineRoadType.FourLaneTree:
                case SplineRoadType.Highway: return 2.2f;
                default: return 1.5f;
            }
        }

        public static int GetCostPerMeter(SplineRoadType t)
        {
            switch (t)
            {
                case SplineRoadType.Highway:      return 95;
                case SplineRoadType.SixLane:      return 80;
                case SplineRoadType.FourLaneTree: return 65;
                case SplineRoadType.FourLane:     return 55;
                case SplineRoadType.OneWay:       return 40;
                case SplineRoadType.TwoLaneTree:  return 45;
                default:                          return 35;
            }
        }

        public static int GetSplineCapacity(SplineRoadType t)
        {
            switch (t)
            {
                case SplineRoadType.Highway:      return 14;
                case SplineRoadType.SixLane:      return 11;
                case SplineRoadType.FourLane:
                case SplineRoadType.FourLaneTree: return 9;
                case SplineRoadType.OneWay:       return 5;
                default:                          return 4;
            }
        }

        private void Update()
        {
            if (Instance == null) Instance = this;
            EnsureRoots();
            UpdateSplineCars();

            if (CityGridManager.Instance == null || !CityGridManager.Instance.IsEditMode)
            {
                if (_previewGO != null) _previewGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                SetPinVisualsVisible(false);
                if (_nodePinRoot != null) _nodePinRoot.SetActive(false);
                return;
            }

            // Bulldoze spline road segments when Bulldozer is active!
            if (CityGridManager.Instance.IsBulldozerMode)
            {
                if (_previewGO != null) _previewGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                SetPinVisualsVisible(false);
                if (_nodePinRoot != null) _nodePinRoot.SetActive(false);
                if (AgriInput.GetMouseButtonDown(0) && !IsBlockedByHUD())
                    TryBulldozeSegmentAtCursor();
                return;
            }

            if (!IsActive)
            {
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                SetPinVisualsVisible(false);
                if (_nodePinRoot != null) _nodePinRoot.SetActive(false);
                return;
            }

            if (AgriInput.GetKeyDown(Key.PageUp)) AdjustElevation(2.0f);
            if (AgriInput.GetKeyDown(Key.PageDown)) AdjustElevation(-2.0f);
            if (Is3DPinMode && AgriInput.IsShiftHeld())
            {
                float sc = AgriInput.GetMouseScroll();
                if (Mathf.Abs(sc) > 0.01f)
                    AdjustElevation(sc > 0f ? 0.5f : -0.5f);
            }
            if (AgriInput.GetMouseButtonDown(1))
            {
                _rightDownPos = AgriInput.MousePosition;
                _trackingRightClick = true;
            }
            if (AgriInput.GetMouseButtonUp(1) && _trackingRightClick)
            {
                _trackingRightClick = false;
                if ((AgriInput.MousePosition - _rightDownPos).sqrMagnitude < 64f)
                {
                    CancelStroke();
                    return;
                }
            }

            if (IsBlockedByHUD())
            {
                if (_previewGO != null) _previewGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                SetPinVisualsVisible(false);
                return;
            }

            if (!TryGetCursorWorldPoint(out Vector3 cursorPt, out RoadNode snappedNode, out bool snappedToGrid, out RoadSegment snappedMidSeg, out float snappedMidT))
            {
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_cursorMarkerGO != null) _cursorMarkerGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                SetPinVisualsVisible(false);
                return;
            }

            Vector3 pt = snappedNode != null
                ? snappedNode.Position
                : (snappedMidSeg != null
                    ? cursorPt
                    : new Vector3(cursorPt.x, cursorPt.y + CurrentElevation, cursorPt.z));

            // In-Place Road Upgrade Mode!
            if (IsUpgradeMode)
            {
                if (_previewGO != null) _previewGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (_guideLineGO != null) _guideLineGO.SetActive(false);
                if (_cursorMarkerGO != null)
                {
                    float mw = Mathf.Max(1.4f, GetRoadWidth(SelectedRoadType));
                    _cursorMarkerGO.SetActive(true);
                    _cursorMarkerGO.transform.position = pt + Vector3.up * 0.12f;
                    _cursorMarkerGO.transform.localScale = new Vector3(mw, 0.06f, mw);
                    if (_cursorMarkerRenderer != null)
                        _cursorMarkerRenderer.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewUpgradeGold", new Color(1.0f, 0.78f, 0.18f, 0.88f), 0.35f, 0f, emissive: true);
                }
                if (AgriInput.GetMouseButtonDown(0))
                    TryUpgradeRoadAtCursor(pt);
                return;
            }

            // 90° / 45° Snapping Guideline Beam during drawing stroke (hold Alt for free angle)
            _snapAngleLabel = "";
            bool freeAlt = AgriInput.IsAltHeld();
            if (_clickStage >= 1 && snappedNode == null && !snappedToGrid && snappedMidSeg == null && !freeAlt)
            {
                Vector3 anchor = _clickStage == 2 ? _ctrlPt : _startPt;
                Vector3 diff = new Vector3(pt.x - anchor.x, 0f, pt.z - anchor.z);
                float dist = diff.magnitude;
                if (dist > 1.2f)
                {
                    float angle = Mathf.Atan2(diff.z, diff.x) * Mathf.Rad2Deg;
                    float snappedDeg = Mathf.Round(angle / 45f) * 45f;
                    if (Mathf.Abs(Mathf.DeltaAngle(angle, snappedDeg)) <= 7.5f)
                    {
                        float rad = snappedDeg * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                        pt = new Vector3(anchor.x + dir.x * dist, pt.y, anchor.z + dir.z * dist);
                        bool is90 = Mathf.Abs(Mathf.Repeat(snappedDeg, 90f)) < 1f;
                        _snapAngleLabel = is90 ? " · Gióng 90°" : " · Gióng 45°";
                        if (_guideLineGO != null)
                        {
                            float gLen = dist + 6f;
                            _guideLineGO.SetActive(true);
                            _guideLineGO.transform.position = new Vector3(anchor.x + dir.x * gLen * 0.5f, Mathf.Max(anchor.y, pt.y) + 0.14f, anchor.z + dir.z * gLen * 0.5f);
                            _guideLineGO.transform.rotation = Quaternion.LookRotation(dir);
                            _guideLineGO.transform.localScale = new Vector3(0.09f, 0.03f, gLen);
                        }
                    }
                    else if (_guideLineGO != null) _guideLineGO.SetActive(false);
                }
                else if (_guideLineGO != null) _guideLineGO.SetActive(false);
            }
            else if (_guideLineGO != null) _guideLineGO.SetActive(false);

            if (_cursorMarkerGO != null)
            {
                float mw = Mathf.Max(1.2f, GetRoadWidth(SelectedRoadType));
                _cursorMarkerGO.SetActive(true);
                _cursorMarkerGO.transform.position = pt + Vector3.up * 0.08f;
                _cursorMarkerGO.transform.localScale = new Vector3(mw, 0.05f, mw);
                if (_cursorMarkerRenderer != null)
                {
                    _cursorMarkerRenderer.sharedMaterial = (snappedNode != null || snappedToGrid || snappedMidSeg != null)
                        ? CityAssetLoader.GetPaletteMaterial("CSPreviewSnapGreen", new Color(0.25f, 0.95f, 0.45f, 0.85f), 0.35f, 0f, emissive: true)
                        : _previewMat;
                }
            }
            if (Is3DPinMode && _cursorPinHead != null && _cursorPinStem != null)
            {
                bool snappedAny = snappedNode != null || snappedToGrid || snappedMidSeg != null;
                float groundY = CityGridManager.Instance != null ? SampleSmoothGroundY(CityGridManager.Instance, pt.x, pt.z) : 0f;
                float topY = pt.y + 0.65f;
                float botY = Mathf.Min(groundY, pt.y);
                float halfH = Mathf.Max(0.32f, (topY - botY) * 0.5f);
                _cursorPinHead.SetActive(true);
                _cursorPinHead.transform.position = new Vector3(pt.x, topY, pt.z);
                _cursorPinHead.transform.localScale = Vector3.one * (snappedAny ? 0.56f : 0.44f);
                if (_cursorPinHeadRenderer != null)
                {
                    _cursorPinHeadRenderer.sharedMaterial = snappedAny
                        ? CityAssetLoader.GetPaletteMaterial("CSPreviewSnapGreen", new Color(0.25f, 0.95f, 0.45f, 0.85f), 0.35f, 0f, emissive: true)
                        : _previewMat;
                }
                _cursorPinStem.SetActive(true);
                _cursorPinStem.transform.position = new Vector3(pt.x, botY + halfH, pt.z);
                _cursorPinStem.transform.localScale = new Vector3(0.08f, halfH, 0.08f);
            }
            else
            {
                SetPinVisualsVisible(false);
            }

            if (_clickStage == 0)
            {
                if (_previewGO != null) _previewGO.SetActive(false);
                if (_tunnelGhostGO != null) _tunnelGhostGO.SetActive(false);
                if (AgriInput.GetMouseButtonDown(0))
                {
                    if (IsLockedOutsideBorder(pt))
                    {
                        CitySimulationManager.Instance?.Notify("Viền quy hoạch đang KHÓA — không thể đặt đường ngoài vùng quy hoạch!");
                        return;
                    }
                    bool onMtn = IsMountainAtWorld(pt);
                    _startPt = pt;
                    _startNode = snappedNode;
                    _startMidSeg = snappedNode == null ? snappedMidSeg : null;
                    _startMidT = snappedMidT;
                    _clickStage = 1;
                    CitySimulationManager.Instance?.Notify(onMtn
                        ? "Đường Đèo: Đang đặt điểm trên núi — kéo xuống/lên để mở đèo (Chuột phải: Hủy)"
                        : (DrawMode == RoadDrawMode.Curved
                            ? "Đường Cong: Click điểm UỐN cong (Chuột phải: Hủy)"
                            : "Đường Thẳng: Click điểm CUỐI để dựng đường (Chuột phải: Hủy)"));
                }
            }
            else if (_clickStage == 1)
            {
                // Cities: Skylines II "Slope Assist": auto-clamp smooth <=16% grade when dragging over hills/mountains!
                Vector3 assistedPt = ClampPointToSmoothPassGrade(_startPt, pt, snappedNode != null || snappedMidSeg != null);
                Vector3 previewCtrl = DrawMode == RoadDrawMode.Straight
                    ? new Vector3((_startPt.x + assistedPt.x) * 0.5f, Mathf.Lerp(_startPt.y, assistedPt.y, 0.5f), (_startPt.z + assistedPt.z) * 0.5f)
                    : new Vector3(assistedPt.x, Mathf.Lerp(_startPt.y, assistedPt.y, 0.5f), assistedPt.z);
                UpdatePreviewRibbon(_startPt, previewCtrl, assistedPt, SelectedRoadType);

                if (AgriInput.GetMouseButtonDown(0))
                {
                    if (DrawMode == RoadDrawMode.Straight)
                    {
                        if (CommitSegment(_startNode, _startPt, previewCtrl, snappedNode, assistedPt, SelectedRoadType,
                            _startMidSeg, _startMidT, snappedNode == null ? snappedMidSeg : null, snappedMidT))
                        {
                            // Chain smoothly ONLY when segment succeeded (never teleport anchor on rejected clicks!)
                            _startNode = FindNearestNode(assistedPt, SnapRadius);
                            _startPt = _startNode != null ? _startNode.Position : assistedPt;
                            _startMidSeg = null;
                            _startMidT = 0f;
                        }
                    }
                    else
                    {
                        _ctrlPt = previewCtrl;
                        _clickStage = 2;
                        CitySimulationManager.Instance?.Notify("Đường Cong: Click điểm CUỐI để uốn cua mượt (Chuột phải: Hủy)");
                    }
                }
            }
            else if (_clickStage == 2)
            {
                Vector3 assistedPt = ClampPointToSmoothPassGrade(_startPt, pt, snappedNode != null || snappedMidSeg != null);
                Vector3 smoothCtrl = new Vector3(_ctrlPt.x, Mathf.Lerp(_startPt.y, assistedPt.y, 0.5f), _ctrlPt.z);
                UpdatePreviewRibbon(_startPt, smoothCtrl, assistedPt, SelectedRoadType);
                if (AgriInput.GetMouseButtonDown(0))
                {
                    if (CommitSegment(_startNode, _startPt, smoothCtrl, snappedNode, assistedPt, SelectedRoadType,
                        _startMidSeg, _startMidT, snappedNode == null ? snappedMidSeg : null, snappedMidT))
                    {
                        _startNode = FindNearestNode(assistedPt, SnapRadius);
                        _startPt = _startNode != null ? _startNode.Position : assistedPt;
                        _startMidSeg = null;
                        _startMidT = 0f;
                        _clickStage = 1;
                    }
                }
            }
        }

        private void UpdatePreviewRibbon(Vector3 a, Vector3 ctrl, Vector3 b, SplineRoadType type)
        {
            if (_previewGO == null) return;
            _previewGO.SetActive(true);
            float w = GetRoadWidth(type);
            Mesh m = BuildRibbonMesh(a, ctrl, b, w, 0.08f, 18);
            if (_previewMF.sharedMesh != null) Destroy(_previewMF.sharedMesh);
            _previewMF.sharedMesh = m;

            float estLen = EstimateCurveLength(a, ctrl, b);
            float maxGrade = EstimateMaxGrade(a, ctrl, b);
            int gradePct = Mathf.RoundToInt(maxGrade * 100f);
            bool tooSteep = maxGrade > MaxRoadGrade;
            bool hasTunnel = CurveHasMountainTunnel(a, ctrl, b);
            bool crossesMountain = CurveCrossesMountain(a, ctrl, b);
            bool lockedOut = IsLockedOutsideBorder(a) || IsLockedOutsideBorder(b);
            bool bridge = IsBridgeSpan(a, ctrl, b);
            float mult = bridge ? 1.5f : (hasTunnel ? 1.8f : (crossesMountain ? 1.4f : 1.0f));
            int estCost = Mathf.RoundToInt(estLen * GetCostPerMeter(type) * mult);
            string kind = bridge ? "CẦU TREO" : (hasTunnel ? "HẦM XUYÊN NÚI" : (crossesMountain ? "ĐƯỜNG ĐÈO" : (CurrentElevation > 0.5f ? "CẦU VƯỢT" : "ĐƯỜNG")));
            bool affordable = CitySimulationManager.Instance == null || CitySimulationManager.Instance.Budget >= estCost;

            if (_tunnelGhostGO != null)
            {
                if (hasTunnel && CityGridManager.Instance != null)
                {
                    _tunnelGhostGO.SetActive(true);
                    Mesh gm = BuildSurfaceTraceRibbonMesh(CityGridManager.Instance, a, ctrl, b, 0.36f, 0.16f, 24);
                    if (_tunnelGhostMF.sharedMesh != null) Destroy(_tunnelGhostMF.sharedMesh);
                    _tunnelGhostMF.sharedMesh = gm;
                }
                else
                {
                    _tunnelGhostGO.SetActive(false);
                }
            }

            if (lockedOut)
            {
                if (_previewMR != null)
                    _previewMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewRed", new Color(0.95f, 0.24f, 0.22f, 0.78f), 0.35f, 0f, emissive: true);
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill("VIỀN ĐANG KHÓA", false);
                CitySimulationManager.Instance?.Notify("Viền quy hoạch đang KHÓA — mở khóa trong Cài đặt để xây ra ngoài!");
            }
            else if (tooSteep)
            {
                if (_previewMR != null)
                    _previewMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewRed", new Color(0.95f, 0.24f, 0.22f, 0.78f), 0.35f, 0f, emissive: true);
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill($"QUÁ DỐC · {gradePct}% (Tối đa 22%)", false);
                CitySimulationManager.Instance?.Notify($"Quá dốc ({gradePct}% > 22%)! Hãy kéo dài hơn hoặc uốn cong ôm theo sườn đồi!");
            }
            else
            {
                if (_previewMR != null)
                {
                    if (!affordable)
                        _previewMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewRed", new Color(0.95f, 0.24f, 0.22f, 0.78f), 0.35f, 0f, emissive: true);
                    else if (hasTunnel)
                        _previewMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewTunnelBlue", new Color(0.14f, 0.66f, 1.0f, 0.85f), 0.35f, 0f, emissive: true);
                    else if (crossesMountain || gradePct >= 4)
                        _previewMR.sharedMaterial = CityAssetLoader.GetPaletteMaterial("CSPreviewPassGold", new Color(0.98f, 0.76f, 0.20f, 0.78f), 0.35f, 0f, emissive: true);
                    else
                        _previewMR.sharedMaterial = _previewMat;
                }
                string slopeTag = gradePct >= 4 ? $" · Dốc {gradePct}%" : "";
                AgriSkyline3D.UI.CityHUDController.Instance?.ShowBuildCostPill($"{kind}{slopeTag} · {estLen:0.0}m · -${estCost:N0}", affordable);
                CitySimulationManager.Instance?.Notify(hasTunnel
                    ? $"HẦM XUYÊN NÚI{slopeTag} · Giữ nguyên đỉnh núi & rừng cây · Dài {estLen:0.0}m · Chi phí (+80% khoan hầm): ${estCost:N0}{_snapAngleLabel}"
                    : (crossesMountain
                        ? $"ĐƯỜNG ĐÈO qua núi{slopeTag} · Tự san taluy · Dài {estLen:0.0}m · Chi phí (+40% kè đá): ${estCost:N0}{_snapAngleLabel}"
                        : $"{kind}{slopeTag} · Dài {estLen:0.0}m · Chi phí dự kiến: ${estCost:N0} · Cao độ: +{CurrentElevation:0}m{_snapAngleLabel}"));
            }
        }

        private static CityTile SampleTileAtWorld(CityGridManager grid, Vector3 p)
        {
            int gx = Mathf.RoundToInt(p.x / grid.TileSize);
            int gy = Mathf.RoundToInt(p.z / grid.TileSize);
            return grid.GetTile(gx, gy);
        }

        private static bool IsMountainAtWorld(Vector3 p)
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return false;
            var t = SampleTileAtWorld(grid, p);
            return t != null && t.Terrain == TerrainKind.Mountain;
        }

        // Target auto-assisted smooth slope for mountain pass roads (16%): dragging uphill auto-grades smoothly!
        private const float TargetPassGrade = 0.16f;
        // Hard safety slope limit when snapping between two existing nodes at different heights (22%).
        private const float MaxRoadGrade = 0.22f;
        // Minimum mountain rock cover above a road deck to bore an automatic Mountain Tunnel instead of cutting the peak.
        private const float TunnelCoverThreshold = 1.55f;

        private static bool IsSampleInMountainTunnel(CityGridManager grid, Vector3 p)
        {
            if (p.y < -0.45f) return true;
            return grid != null && SmoothTerrainMesh.SampleOriginalWorldHeight(grid, p.x, p.z) - p.y >= TunnelCoverThreshold;
        }

        private static bool CurveHasMountainTunnel(Vector3 a, Vector3 ctrl, Vector3 b)
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return false;
            const int samples = 18;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                float u = 1f - t;
                Vector3 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                if (IsSampleInMountainTunnel(grid, p))
                    return true;
            }
            return false;
        }

        private Vector3 ClampPointToSmoothPassGrade(Vector3 anchor, Vector3 targetPt, bool snappedToExisting)
        {
            if (snappedToExisting) return targetPt;
            float horiz = Vector2.Distance(new Vector2(anchor.x, anchor.z), new Vector2(targetPt.x, targetPt.z));
            if (horiz < 0.25f) return new Vector3(targetPt.x, anchor.y, targetPt.z);

            float maxDeltaY = horiz * TargetPassGrade;
            float clampedY = Mathf.Clamp(targetPt.y, anchor.y - maxDeltaY, anchor.y + maxDeltaY);
            if (CurrentElevation >= 0f) clampedY = Mathf.Max(0f, clampedY);
            return new Vector3(targetPt.x, clampedY, targetPt.z);
        }

        private static float EstimateMaxGrade(Vector3 a, Vector3 ctrl, Vector3 b)
        {
            float maxGrade = 0f;

            // Measure the ACTUAL spline road deck slope (terrain is automatically graded/carved to meet the deck!)
            float totalHoriz = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            if (totalHoriz > 0.25f)
                maxGrade = Mathf.Abs(b.y - a.y) / totalHoriz;

            const int samples = 14;
            Vector3 prev = a;
            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                float u = 1f - t;
                Vector3 cur = u * u * a + 2f * u * t * ctrl + t * t * b;
                float horiz = Vector2.Distance(new Vector2(prev.x, prev.z), new Vector2(cur.x, cur.z));
                if (horiz > 0.25f)
                {
                    float g = Mathf.Abs(cur.y - prev.y) / horiz;
                    if (g > maxGrade) maxGrade = g;
                }
                prev = cur;
            }
            return maxGrade;
        }

        private static bool CurveCrossesMountain(Vector3 a, Vector3 ctrl, Vector3 b)
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return false;
            const int samples = 14;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 p = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * ctrl + t * t * b;
                var tile = SampleTileAtWorld(grid, p);
                if (tile != null && tile.Terrain == TerrainKind.Mountain)
                    return true;
            }
            return false;
        }

        private static bool IsLockedOutsideBorder(Vector3 p)
        {
            var grid = CityGridManager.Instance;
            if (grid == null || !grid.LockCityBorder) return false;
            var tile = SampleTileAtWorld(grid, p);
            return tile != null && !grid.IsInsideCityLimits(tile.GridPos.x, tile.GridPos.y);
        }

        private bool CommitSegment(RoadNode nA, Vector3 pA, Vector3 ctrl, RoadNode nB, Vector3 pB, SplineRoadType type,
            RoadSegment midSegA = null, float midTA = 0f, RoadSegment midSegB = null, float midTB = 0f)
        {
            float len = EstimateCurveLength(pA, ctrl, pB);
            if (len < 0.8f) return false;

            bool crossesMountain = CurveCrossesMountain(pA, ctrl, pB);
            if (IsLockedOutsideBorder(pA) || IsLockedOutsideBorder(pB))
            {
                CitySimulationManager.Instance?.Notify("Viền quy hoạch đang KHÓA — không thể kéo đường ra ngoài!");
                return false;
            }

            bool bridge = IsBridgeSpan(pA, ctrl, pB);
            bool hasTunnel = CurveHasMountainTunnel(pA, ctrl, pB);
            float maxGrade = EstimateMaxGrade(pA, ctrl, pB);
            if (maxGrade > MaxRoadGrade)
            {
                int pct = Mathf.RoundToInt(maxGrade * 100f);
                CitySimulationManager.Instance?.Notify($"Không thể xây! Độ dốc {pct}% vượt giới hạn 22% — hãy kéo dài hơn hoặc uốn vòng theo sườn núi!");
                return false;
            }
            float mult = bridge ? 1.5f : (hasTunnel ? 1.8f : (crossesMountain ? 1.4f : 1.0f));
            int cost = Mathf.RoundToInt(len * GetCostPerMeter(type) * mult);

            RoadNode nodeA = nA;
            if (nodeA == null && midSegA != null && _segments.Contains(midSegA))
                nodeA = SplitSegmentAt(midSegA, midTA, pA);
            if (nodeA == null)
                nodeA = GetOrCreateNode(pA);

            RoadNode nodeB = nB;
            if (nodeB == null && midSegB != null && midSegB != midSegA && _segments.Contains(midSegB))
                nodeB = SplitSegmentAt(midSegB, midTB, pB);
            if (nodeB == null)
            {
                RoadNode nearB = FindNearestNode(pB, SnapRadius);
                if (nearB != null && nearB != nodeA)
                    nodeB = nearB;
                else
                {
                    nodeB = new RoadNode { Id = _nextId++, Position = pB };
                    _nodes.Add(nodeB);
                }
            }
            if (nodeA == nodeB) return false;

            if (CitySimulationManager.Instance != null && !CitySimulationManager.Instance.TrySpendBudget(cost))
                return false;

            var seg = new RoadSegment
            {
                Id = _nextId++,
                NodeA = nodeA,
                NodeB = nodeB,
                ControlPoint = ctrl,
                Type = type,
                IsBridge = bridge,
                HasMountainTunnel = hasTunnel,
                Length = len
            };

            nodeA.Connected.Add(seg);
            nodeB.Connected.Add(seg);
            _segments.Add(seg);

            RegisterSegmentTiles(seg);
            BuildSegmentVisual(seg);
            if (Is3DPinMode) RebuildNodePins();
            CityUndoManager.Instance?.RecordSplineAdded(new SavedSplineRoadRecord
            {
                posA = nodeA.Position,
                ctrl = ctrl,
                posB = nodeB.Position,
                typeInt = (int)type,
                isBridge = bridge
            }, cost, bridge ? "Xây Cầu Treo" : (hasTunnel ? "Đào Hầm Xuyên Núi" : (crossesMountain ? "Mở Đường Đèo" : "Vẽ đường tự do")));
            CitySimulationManager.Instance?.Notify(bridge
                ? $"Đã xây Cầu Treo cong ({len:0.0}m) · -${cost:N0}"
                : (hasTunnel
                    ? $"Đã đào HẦM XUYÊN NÚI ({len:0.0}m · giữ nguyên đỉnh núi!) · -${cost:N0}"
                    : (crossesMountain
                        ? $"Đã mở ĐƯỜNG ĐÈO ({len:0.0}m, tự san taluy) · -${cost:N0}"
                        : $"Đã dựng đường cong tự do ({len:0.0}m) · -${cost:N0}")));
            return true;
        }

        private void RegisterSegmentTiles(RoadSegment seg)
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return;

            seg.CoveredTiles.Clear();
            seg.SurfaceTiles.Clear();
            seg.TunnelTiles.Clear();
            float ts = grid.TileSize;
            int cap = GetSplineCapacity(seg.Type);
            HashSet<Vector2Int> unique = new HashSet<Vector2Int>();

            const int samples = 28;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 p = seg.Eval(t);
                int gx = Mathf.RoundToInt(p.x / ts);
                int gy = Mathf.RoundToInt(p.z / ts);
                var coord = new Vector2Int(gx, gy);
                if (!unique.Add(coord)) continue;

                var tile = grid.GetTile(gx, gy);
                if (tile == null) continue;

                seg.CoveredTiles.Add(coord);
                tile.SplineRoadCount++;
                if (cap > tile.SplineRoadCapacity)
                    tile.SplineRoadCapacity = cap;

                bool inTunnel = IsSampleInMountainTunnel(grid, p);
                if (inTunnel)
                {
                    // Bore safely underground: NEVER flatten elevation or remove mountain trees/rocks overhead!
                    seg.TunnelTiles.Add(coord);
                    continue;
                }

                if (!seg.IsBridge && !tile.IsWaterRiver)
                {
                    seg.SurfaceTiles.Add(coord);
                    tile.SurfaceRoadCount++;

                    if (tile.Terrain == TerrainKind.Mountain || tile.Terrain == TerrainKind.Hill || tile.Terrain == TerrainKind.RockOutcrop)
                    {
                        tile.ElevationY = Mathf.Lerp(tile.ElevationY, Mathf.Max(0f, p.y), 0.72f);
                        grid.SyncTileColliderElevation(tile);
                    }

                    tile.HasWildForest = false;
                    grid.RefreshTileVisual(tile);
                }
            }

            // Refresh neighboring grid road tiles so junctions visually connect!
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            HashSet<Vector2Int> refreshed = new HashSet<Vector2Int>();
            foreach (var coord in seg.CoveredTiles)
            {
                var self = grid.GetTile(coord.x, coord.y);
                if (self != null && self.Zone != ZoneType.EmptyGrass && self.IsRoad && refreshed.Add(coord))
                    grid.RefreshTileVisual(self);
                foreach (var d in dirs)
                {
                    Vector2Int nc = coord + d;
                    if (!refreshed.Add(nc)) continue;
                    var n = grid.GetTile(nc.x, nc.y);
                    if (n != null && n.Zone != ZoneType.EmptyGrass && n.IsRoad)
                        grid.RefreshTileVisual(n);
                }
            }

            WaterSewageManager.Instance?.MarkDirty();
            PowerGridManager.Instance?.MarkDirty();
            SmoothTerrainMesh.Instance?.MarkDirty();
        }

        private void UnregisterSegmentTiles(RoadSegment seg)
        {
            var grid = CityGridManager.Instance;
            if (grid == null) return;

            var oldCoords = new List<Vector2Int>(seg.CoveredTiles);
            var oldSurface = new List<Vector2Int>(seg.SurfaceTiles);
            foreach (var coord in oldCoords)
            {
                var tile = grid.GetTile(coord.x, coord.y);
                if (tile == null) continue;
                tile.SplineRoadCount = Mathf.Max(0, tile.SplineRoadCount - 1);
                if (tile.SplineRoadCount == 0)
                    tile.SplineRoadCapacity = 0;
            }
            foreach (var coord in oldSurface)
            {
                var tile = grid.GetTile(coord.x, coord.y);
                if (tile == null) continue;
                tile.SurfaceRoadCount = Mathf.Max(0, tile.SurfaceRoadCount - 1);
                if (tile.SurfaceRoadCount == 0 && (tile.Terrain == TerrainKind.Mountain || tile.Terrain == TerrainKind.Hill || tile.Terrain == TerrainKind.RockOutcrop))
                {
                    tile.ElevationY = tile.OriginalElevationY;
                    grid.SyncTileColliderElevation(tile);
                    grid.RefreshTileVisual(tile);
                }
            }
            seg.CoveredTiles.Clear();
            seg.SurfaceTiles.Clear();
            seg.TunnelTiles.Clear();

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            HashSet<Vector2Int> refreshed = new HashSet<Vector2Int>();
            foreach (var coord in oldCoords)
            {
                var self = grid.GetTile(coord.x, coord.y);
                if (self != null && self.Zone != ZoneType.EmptyGrass && self.IsRoad && refreshed.Add(coord))
                    grid.RefreshTileVisual(self);
                foreach (var d in dirs)
                {
                    Vector2Int nc = coord + d;
                    if (!refreshed.Add(nc)) continue;
                    var n = grid.GetTile(nc.x, nc.y);
                    if (n != null && n.Zone != ZoneType.EmptyGrass && n.IsRoad)
                        grid.RefreshTileVisual(n);
                }
            }

            WaterSewageManager.Instance?.MarkDirty();
            SmoothTerrainMesh.Instance?.MarkDirty();
        }

        public List<SavedSplineRoadRecord> ExportSavedSegments()
        {
            var list = new List<SavedSplineRoadRecord>(_segments.Count);
            foreach (var seg in _segments)
            {
                if (seg == null || seg.NodeA == null || seg.NodeB == null) continue;
                list.Add(new SavedSplineRoadRecord
                {
                    posA = seg.NodeA.Position,
                    ctrl = seg.ControlPoint,
                    posB = seg.NodeB.Position,
                    typeInt = (int)seg.Type,
                    isBridge = seg.IsBridge
                });
            }
            return list;
        }

        public void ClearAllSegments()
        {
            CancelStroke();
            foreach (var seg in _segments)
            {
                UnregisterSegmentTiles(seg);
                if (seg.RootGO != null) Destroy(seg.RootGO);
            }
            _segments.Clear();
            _nodes.Clear();

            for (int i = _cars.Count - 1; i >= 0; i--)
            {
                if (_cars[i].Go != null) Destroy(_cars[i].Go);
            }
            _cars.Clear();
        }

        public void ClearAndRestoreSegments(List<SavedSplineRoadRecord> records)
        {
            ClearAllSegments();
            if (records == null || records.Count == 0) return;

            foreach (var rec in records)
            {
                if (rec == null) continue;
                RestoreSegment(rec);
            }
        }

        private void RestoreSegment(SavedSplineRoadRecord rec)
        {
            float len = EstimateCurveLength(rec.posA, rec.ctrl, rec.posB);
            if (len < 1.2f) return;

            RoadNode nodeA = GetOrCreateNode(rec.posA);
            RoadNode nodeB = GetOrCreateNode(rec.posB);
            if (nodeA == nodeB) return;

            var seg = new RoadSegment
            {
                Id = _nextId++,
                NodeA = nodeA,
                NodeB = nodeB,
                ControlPoint = rec.ctrl,
                Type = (SplineRoadType)rec.typeInt,
                IsBridge = rec.isBridge,
                Length = len
            };

            nodeA.Connected.Add(seg);
            nodeB.Connected.Add(seg);
            _segments.Add(seg);

            RegisterSegmentTiles(seg);
            BuildSegmentVisual(seg);
        }

        private void BuildSegmentVisual(RoadSegment seg)
        {
            EnsureRoots();
            GameObject root = new GameObject($"SplineSeg_{seg.Id}_{seg.Type}");
            root.transform.SetParent(_roadRoot);
            seg.RootGO = root;

            float w = GetRoadWidth(seg.Type);
            int steps = Mathf.Clamp(Mathf.CeilToInt(seg.Length * 1.6f), 8, 36);

            bool isTunnel = seg.NodeA.Position.y < -0.5f || seg.NodeB.Position.y < -0.5f;

            // 1. Wide Sidewalk Curb Deck (or dark Highway/Tunnel concrete rim)
            Material curbMat = isTunnel
                ? CityAssetLoader.GetPaletteMaterial("TunnelSlate", new Color(0.16f, 0.22f, 0.30f), 0.25f)
                : seg.Type == SplineRoadType.Highway
                    ? CityAssetLoader.GetPaletteMaterial("MetalDark", new Color(0.24f, 0.27f, 0.32f), 0.3f)
                    : CityAssetLoader.GetPaletteMaterial("Sidewalk", new Color(0.76f, 0.78f, 0.80f), 0.2f);
            GameObject curbGo = new GameObject("Curb");
            curbGo.transform.SetParent(root.transform);
            curbGo.AddComponent<MeshFilter>().sharedMesh = BuildRibbonMesh(seg.NodeA.Position, seg.ControlPoint, seg.NodeB.Position, w + 0.36f, 0.04f, steps);
            curbGo.AddComponent<MeshRenderer>().sharedMaterial = curbMat;

            // 2. Smooth Asphalt Roadway Surface
            Material asphaltMat = isTunnel
                ? CityAssetLoader.GetPaletteMaterial("TunnelFloor", new Color(0.22f, 0.32f, 0.42f), 0.3f, 0f, emissive: true)
                : CityAssetLoader.GetPaletteMaterial("Asphalt", new Color(0.20f, 0.22f, 0.26f), 0.16f);
            GameObject roadGo = new GameObject("Asphalt");
            roadGo.transform.SetParent(root.transform);
            roadGo.AddComponent<MeshFilter>().sharedMesh = BuildRibbonMesh(seg.NodeA.Position, seg.ControlPoint, seg.NodeB.Position, w, 0.08f, steps);
            roadGo.AddComponent<MeshRenderer>().sharedMaterial = asphaltMat;

            // 2b. Flush circular Junction Caps at both endpoints to seamlessly blend angled & T-junction seams
            foreach (Vector3 endPos in new[] { seg.NodeA.Position, seg.NodeB.Position })
            {
                var curbCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                curbCap.name = "CurbCap";
                curbCap.transform.SetParent(root.transform);
                curbCap.transform.position = endPos + Vector3.up * 0.035f;
                curbCap.transform.localScale = new Vector3(w + 0.36f, 0.008f, w + 0.36f);
                Destroy(curbCap.GetComponent<Collider>());
                curbCap.GetComponent<Renderer>().sharedMaterial = curbMat;

                var asphaltCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                asphaltCap.name = "AsphaltCap";
                asphaltCap.transform.SetParent(root.transform);
                asphaltCap.transform.position = endPos + Vector3.up * 0.075f;
                asphaltCap.transform.localScale = new Vector3(w, 0.008f, w);
                Destroy(asphaltCap.GetComponent<Collider>());
                asphaltCap.GetComponent<Renderer>().sharedMaterial = asphaltMat;
            }

            // 3. Distinct road markings by type (centerline / double yellow / lane dividers / one-way chevrons / highway guardrails)
            bool isYellowDouble = (seg.Type == SplineRoadType.FourLane || seg.Type == SplineRoadType.SixLane);
            Material markMat = isTunnel
                ? CityAssetLoader.GetPaletteMaterial("MarkWhite", new Color(0.95f, 0.96f, 0.98f), 0.5f, 0f, emissive: true)
                : CityAssetLoader.GetPaletteMaterial(isYellowDouble ? "MarkYellow" : "MarkWhite",
                    isYellowDouble ? new Color(0.98f, 0.82f, 0.18f) : new Color(0.95f, 0.96f, 0.98f), 0.2f);
            Material whiteMat = CityAssetLoader.GetPaletteMaterial("MarkWhite", new Color(0.95f, 0.96f, 0.98f), 0.2f);
            Material railMat = CityAssetLoader.GetPaletteMaterial("MetalDark", new Color(0.28f, 0.32f, 0.38f), 0.45f, 0.4f);

            int dashes = Mathf.Max(2, Mathf.FloorToInt(seg.Length / 1.4f));
            for (int i = 0; i < dashes; i++)
            {
                float t = (i + 0.5f) / dashes;
                Vector3 pos = seg.Eval(t) + Vector3.up * 0.105f;
                Vector3 tan = seg.EvalTangent(t);
                Vector3 side = Vector3.Cross(Vector3.up, tan).normalized;
                Quaternion rot = Quaternion.LookRotation(tan);

                if (isYellowDouble)
                {
                    foreach (float off in new[] { -0.08f, 0.08f })
                    {
                        var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        dash.transform.SetParent(root.transform);
                        dash.transform.position = pos + side * off;
                        dash.transform.rotation = rot;
                        dash.transform.localScale = new Vector3(0.06f, 0.02f, 0.56f);
                        Destroy(dash.GetComponent<Collider>());
                        dash.GetComponent<Renderer>().sharedMaterial = markMat;
                    }
                    if (seg.Type == SplineRoadType.SixLane)
                    {
                        foreach (float laneOff in new[] { -0.68f, 0.68f })
                        {
                            var laneDash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            laneDash.transform.SetParent(root.transform);
                            laneDash.transform.position = pos + side * laneOff;
                            laneDash.transform.rotation = rot;
                            laneDash.transform.localScale = new Vector3(0.05f, 0.02f, 0.44f);
                            Destroy(laneDash.GetComponent<Collider>());
                            laneDash.GetComponent<Renderer>().sharedMaterial = whiteMat;
                        }
                    }
                }
                else if (seg.Type == SplineRoadType.OneWay)
                {
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        var chev = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        chev.transform.SetParent(root.transform);
                        chev.transform.position = pos + side * (sgn * 0.14f);
                        chev.transform.rotation = rot * Quaternion.Euler(0f, sgn * -32f, 0f);
                        chev.transform.localScale = new Vector3(0.06f, 0.02f, 0.34f);
                        Destroy(chev.GetComponent<Collider>());
                        chev.GetComponent<Renderer>().sharedMaterial = whiteMat;
                    }
                }
                else
                {
                    var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    dash.transform.SetParent(root.transform);
                    dash.transform.position = pos;
                    dash.transform.rotation = rot;
                    dash.transform.localScale = new Vector3(0.08f, 0.02f, 0.52f);
                    Destroy(dash.GetComponent<Collider>());
                    dash.GetComponent<Renderer>().sharedMaterial = markMat;
                }

                if (seg.Type == SplineRoadType.Highway)
                {
                    float railOff = w * 0.5f + 0.08f;
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rail.transform.SetParent(root.transform);
                        rail.transform.position = pos + side * (sgn * railOff) + Vector3.up * 0.08f;
                        rail.transform.rotation = rot;
                        rail.transform.localScale = new Vector3(0.08f, 0.18f, 1.38f);
                        Destroy(rail.GetComponent<Collider>());
                        rail.GetComponent<Renderer>().sharedMaterial = railMat;
                    }
                }
            }

            var visGrid = CityGridManager.Instance;

            // 4. Boulevard Trees on Tree Road variants (open-air only)
            if (seg.Type == SplineRoadType.TwoLaneTree || seg.Type == SplineRoadType.FourLaneTree)
            {
                int treeCount = Mathf.Max(2, Mathf.FloorToInt(seg.Length / 2.8f));
                Material leaf = CityAssetLoader.GetPaletteMaterial("LeafBright", new Color(0.32f, 0.72f, 0.28f), 0.2f);
                Material wood = CityAssetLoader.GetPaletteMaterial("Wood", new Color(0.48f, 0.31f, 0.18f), 0.15f);
                for (int i = 0; i < treeCount; i++)
                {
                    float t = (i + 0.5f) / treeCount;
                    Vector3 p = seg.Eval(t);
                    if (IsSampleInMountainTunnel(visGrid, p)) continue;
                    Vector3 side = Vector3.Cross(Vector3.up, seg.EvalTangent(t)).normalized;
                    foreach (float s in (seg.Type == SplineRoadType.FourLaneTree ? new[] { 0f } : new[] { -(w * 0.5f + 0.12f), w * 0.5f + 0.12f }))
                    {
                        Vector3 tp = p + side * s;
                        SpawnMiniTree(root.transform, tp + Vector3.up * 0.08f, wood, leaf);
                    }
                }
            }

            // 5. Warm Emissive Night Streetlamps along open-air spline curbs
            if (!isTunnel)
            {
                int lampCount = Mathf.Max(1, Mathf.FloorToInt(seg.Length / 4.5f));
                Material poleMat = CityAssetLoader.GetPaletteMaterial("MetalDark", new Color(0.24f, 0.27f, 0.32f), 0.55f, 0.6f);
                Material lampMat = CityAssetLoader.GetPaletteMaterial("StreetLampGlow", new Color(1.0f, 0.86f, 0.56f), 0.7f, 0f, emissive: true);
                for (int i = 0; i < lampCount; i++)
                {
                    float t = (i + 0.5f) / lampCount;
                    Vector3 p = seg.Eval(t);
                    if (IsSampleInMountainTunnel(visGrid, p)) continue;
                    Vector3 side = Vector3.Cross(Vector3.up, seg.EvalTangent(t)).normalized;
                    float sgn = (i % 2 == 0) ? 1f : -1f;
                    Vector3 lp = p + side * (sgn * (w * 0.5f + 0.14f));

                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pole.transform.SetParent(root.transform);
                    pole.transform.position = lp + Vector3.up * 0.52f;
                    pole.transform.localScale = new Vector3(0.05f, 0.52f, 0.05f);
                    Destroy(pole.GetComponent<Collider>());
                    pole.GetComponent<Renderer>().sharedMaterial = poleMat;

                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.transform.SetParent(root.transform);
                    Vector3 bulbPos = lp + Vector3.up * 1.08f;
                    bulb.transform.position = bulbPos;
                    bulb.transform.localScale = Vector3.one * 0.16f;
                    Destroy(bulb.GetComponent<Collider>());
                    bulb.GetComponent<Renderer>().sharedMaterial = lampMat;

                    Vector3 poolPos = Vector3.Lerp(lp, p, 0.58f) + Vector3.up * 0.115f;
                    StreetLampGlowFx.AttachToLamp(root.transform, bulbPos, poolPos,
                        withPointLight: (i % 2 == 0), haloScale: 1.45f, poolScale: Mathf.Max(3.4f, w * 1.85f));
                }
            }

            // 6. Mountain Pass Retaining Walls & Guardrails (open-air only), Bridge Piers (open-air over water/elevated),
            //    and Concrete Mountain Tunnel Bore + Portals when boring beneath a mountain ridge!
            bool isMountainPass = !seg.IsBridge && CurveCrossesMountain(seg.NodeA.Position, seg.ControlPoint, seg.NodeB.Position);
            if (isMountainPass)
            {
                int modCount = Mathf.Max(2, Mathf.CeilToInt(seg.Length / 3.2f));
                float stepLen = seg.Length / modCount;
                float zScale = (stepLen + 0.14f) / 4.0f;

                for (int i = 0; i < modCount; i++)
                {
                    float tMid = (i + 0.5f) / modCount;
                    Vector3 midPos = seg.Eval(tMid);
                    if (IsSampleInMountainTunnel(visGrid, midPos)) continue;
                    Vector3 tan = seg.EvalTangent(tMid);
                    Vector3 flatTan = new Vector3(tan.x, 0f, tan.z).normalized;
                    if (flatTan.sqrMagnitude < 0.001f) flatTan = Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, flatTan).normalized;
                    Quaternion rot = Quaternion.LookRotation(flatTan);
                    float yaw = rot.eulerAngles.y;

                    var wall = CityAssetLoader.SpawnModel(null, "Models/Terrain/Pass_RetainingWall", root.transform, midPos + Vector3.down * 0.04f, yaw);
                    if (wall != null)
                        wall.transform.localScale = new Vector3(Mathf.Max(0.95f, (w + 0.35f) / 1.15f), 0.92f, zScale);

                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        Vector3 railPos = midPos + side * (sgn * (w * 0.5f + 0.12f));
                        float railYaw = sgn > 0f ? yaw : yaw + 180f;
                        var gr = CityAssetLoader.SpawnModel(null, "Models/Terrain/Pass_Guardrail", root.transform, railPos, railYaw);
                        if (gr != null)
                            gr.transform.localScale = new Vector3(1.0f, 0.95f, zScale);
                    }
                }
            }
            else if (seg.IsBridge)
            {
                Material pierMat = CityAssetLoader.GetPaletteMaterial("RockGrey", new Color(0.46f, 0.49f, 0.52f), 0.2f);
                Material cableMat = CityAssetLoader.GetPaletteMaterial("SteelBlue", new Color(0.35f, 0.46f, 0.58f), 0.5f, 0.4f);

                int piers = Mathf.Max(2, Mathf.FloorToInt(seg.Length / 4.2f));
                for (int i = 1; i < piers; i++)
                {
                    float t = i / (float)piers;
                    Vector3 top = seg.Eval(t);
                    if (IsSampleInMountainTunnel(visGrid, top)) continue;
                    var pTile = visGrid != null ? SampleTileAtWorld(visGrid, top) : null;
                    bool overWater = pTile != null && pTile.IsWaterRiver;
                    float clearance = top.y - SampleSmoothGroundY(visGrid, top.x, top.z);
                    if (!overWater && clearance < 0.85f) continue;

                    float h = Mathf.Max(0.8f, overWater ? top.y + 0.5f : clearance + 0.35f);

                    var pier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pier.transform.SetParent(root.transform);
                    pier.transform.position = new Vector3(top.x, top.y - h * 0.5f, top.z);
                    pier.transform.rotation = Quaternion.LookRotation(seg.EvalTangent(t));
                    pier.transform.localScale = new Vector3(w * 0.72f, h, 0.42f);
                    Destroy(pier.GetComponent<Collider>());
                    pier.GetComponent<Renderer>().sharedMaterial = pierMat;

                    if (seg.Length >= 8f && (i == 1 || i == piers - 1))
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, seg.EvalTangent(t)).normalized;
                        foreach (float s in new[] { -w * 0.52f, w * 0.52f })
                        {
                            var pylon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            pylon.transform.SetParent(root.transform);
                            pylon.transform.position = top + side * s + Vector3.up * 1.4f;
                            pylon.transform.localScale = new Vector3(0.24f, 2.8f, 0.24f);
                            Destroy(pylon.GetComponent<Collider>());
                            pylon.GetComponent<Renderer>().sharedMaterial = cableMat;
                        }
                    }
                }
            }

            // 7. Automatic Mountain Tunnel Bore & Concrete Wing-Wall Portals ("Hầm Xuyên Núi")
            if (CurveHasMountainTunnel(seg.NodeA.Position, seg.ControlPoint, seg.NodeB.Position))
            {
                int probeSteps = Mathf.Clamp(Mathf.CeilToInt(seg.Length * 2.2f), 18, 64);
                bool[] inTun = new bool[probeSteps + 1];
                Vector3[] pts = new Vector3[probeSteps + 1];
                for (int i = 0; i <= probeSteps; i++)
                {
                    float t = i / (float)probeSteps;
                    pts[i] = seg.Eval(t);
                    inTun[i] = IsSampleInMountainTunnel(visGrid, pts[i]);
                }

                Material boreWallMat = CityAssetLoader.GetPaletteMaterial("TunnelConcreteDark", new Color(0.22f, 0.24f, 0.27f), 0.22f);
                Material stripGlowMat = CityAssetLoader.GetPaletteMaterial("TunnelCeilingGlow", new Color(1.0f, 0.88f, 0.62f), 0.8f, 0f, emissive: true);

                Vector3 lastPortalPos = new Vector3(-9999f, -9999f, -9999f);
                for (int i = 1; i <= probeSteps; i++)
                {
                    if (inTun[i] && inTun[i - 1])
                    {
                        Vector3 a = pts[i - 1];
                        Vector3 b = pts[i];
                        Vector3 mid = (a + b) * 0.5f;
                        Vector3 dir = b - a;
                        float segLen = dir.magnitude;
                        if (segLen < 0.05f) continue;
                        Quaternion rot = Quaternion.LookRotation(dir.normalized);
                        Vector3 side = Vector3.Cross(Vector3.up, dir.normalized).normalized;

                        // Interior concrete tunnel sidewalls & ceiling slab
                        foreach (float sgn in new[] { -1f, 1f })
                        {
                            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            wall.name = "TunnelWall";
                            wall.transform.SetParent(root.transform);
                            wall.transform.position = mid + side * (sgn * (w * 0.5f + 0.16f)) + Vector3.up * 0.85f;
                            wall.transform.rotation = rot;
                            wall.transform.localScale = new Vector3(0.24f, 1.85f, segLen + 0.12f);
                            Destroy(wall.GetComponent<Collider>());
                            wall.GetComponent<Renderer>().sharedMaterial = boreWallMat;
                        }
                        var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        roof.name = "TunnelRoof";
                        roof.transform.SetParent(root.transform);
                        roof.transform.position = mid + Vector3.up * 1.72f;
                        roof.transform.rotation = rot;
                        roof.transform.localScale = new Vector3(w + 0.62f, 0.24f, segLen + 0.14f);
                        Destroy(roof.GetComponent<Collider>());
                        roof.GetComponent<Renderer>().sharedMaterial = boreWallMat;

                        if (i % 3 == 0)
                        {
                            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            strip.name = "TunnelStripLight";
                            strip.transform.SetParent(root.transform);
                            strip.transform.position = mid + Vector3.up * 1.56f;
                            strip.transform.rotation = rot;
                            strip.transform.localScale = new Vector3(0.18f, 0.06f, Mathf.Min(0.8f, segLen));
                            Destroy(strip.GetComponent<Collider>());
                            strip.GetComponent<Renderer>().sharedMaterial = stripGlowMat;
                        }
                    }

                    // Entry portal (outside -> inside)
                    if (!inTun[i - 1] && inTun[i])
                    {
                        Vector3 portalPos = Vector3.Lerp(pts[i - 1], pts[i], 0.5f);
                        if (Vector3.Distance(portalPos, lastPortalPos) >= 2.2f)
                        {
                            Vector3 outDir = pts[i - 1] - pts[i];
                            SpawnTunnelPortal(root.transform, portalPos, outDir, w);
                            lastPortalPos = portalPos;
                        }
                    }
                    // Exit portal (inside -> outside)
                    else if (inTun[i - 1] && !inTun[i])
                    {
                        Vector3 portalPos = Vector3.Lerp(pts[i - 1], pts[i], 0.5f);
                        if (Vector3.Distance(portalPos, lastPortalPos) >= 2.2f)
                        {
                            Vector3 outDir = pts[i] - pts[i - 1];
                            SpawnTunnelPortal(root.transform, portalPos, outDir, w);
                            lastPortalPos = portalPos;
                        }
                    }
                }
            }
        }

        private void SpawnTunnelPortal(Transform parent, Vector3 portalPos, Vector3 outwardDir, float roadWidth)
        {
            Vector3 flatOut = new Vector3(outwardDir.x, 0f, outwardDir.z);
            if (flatOut.sqrMagnitude < 0.0001f) flatOut = Vector3.forward;
            flatOut.Normalize();

            var portalRoot = new GameObject("MountainTunnelPortal");
            portalRoot.transform.SetParent(parent, false);
            portalRoot.transform.position = portalPos;
            portalRoot.transform.rotation = Quaternion.LookRotation(flatOut);

            Material concreteMat = CityAssetLoader.GetPaletteMaterial("TunnelPortalConcrete", new Color(0.62f, 0.64f, 0.66f), 0.25f);
            Material recessMat = CityAssetLoader.GetPaletteMaterial("TunnelMouthVoid", new Color(0.04f, 0.05f, 0.07f), 0.05f);
            Material stripeMat = CityAssetLoader.GetPaletteMaterial("TunnelHazardYellow", new Color(0.96f, 0.78f, 0.16f), 0.4f, 0f, emissive: true);
            Material lampMat = CityAssetLoader.GetPaletteMaterial("StreetLampGlow", new Color(1.0f, 0.86f, 0.56f), 0.75f, 0f, emissive: true);

            float openingW = roadWidth + 0.36f;
            float headW = roadWidth + 1.6f;

            // Left & right retaining wing-wall pillars anchored into the mountain slope
            foreach (float sgn in new[] { -1f, 1f })
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.transform.SetParent(portalRoot.transform, false);
                pillar.transform.localPosition = new Vector3(sgn * (openingW * 0.5f + 0.31f), 1.15f, 0f);
                pillar.transform.localScale = new Vector3(0.64f, 2.5f, 0.68f);
                Destroy(pillar.GetComponent<Collider>());
                pillar.GetComponent<Renderer>().sharedMaterial = concreteMat;
            }

            // Concrete top lintel & cornice beam spanning the full portal headwall
            var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.transform.SetParent(portalRoot.transform, false);
            lintel.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            lintel.transform.localScale = new Vector3(headW, 0.68f, 0.68f);
            Destroy(lintel.GetComponent<Collider>());
            lintel.GetComponent<Renderer>().sharedMaterial = concreteMat;

            var cornice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cornice.transform.SetParent(portalRoot.transform, false);
            cornice.transform.localPosition = new Vector3(0f, 2.48f, 0.08f);
            cornice.transform.localScale = new Vector3(headW + 0.24f, 0.18f, 0.82f);
            Destroy(cornice.GetComponent<Collider>());
            cornice.GetComponent<Renderer>().sharedMaterial = concreteMat;

            // Safety warning stripe beam above the cave opening
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.transform.SetParent(portalRoot.transform, false);
            stripe.transform.localPosition = new Vector3(0f, 1.82f, 0.36f);
            stripe.transform.localScale = new Vector3(openingW + 0.18f, 0.14f, 0.08f);
            Destroy(stripe.GetComponent<Collider>());
            stripe.GetComponent<Renderer>().sharedMaterial = stripeMat;

            // Deep dark tunnel mouth backing frame (recessed slightly inward)
            var recess = GameObject.CreatePrimitive(PrimitiveType.Cube);
            recess.transform.SetParent(portalRoot.transform, false);
            recess.transform.localPosition = new Vector3(0f, 0.96f, -0.36f);
            recess.transform.localScale = new Vector3(openingW, 1.78f, 0.24f);
            Destroy(recess.GetComponent<Collider>());
            recess.GetComponent<Renderer>().sharedMaterial = recessMat;

            // Two warm glowing portal entrance lamps beneath the lintel
            foreach (float sgn in new[] { -1f, 1f })
            {
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.transform.SetParent(portalRoot.transform, false);
                lamp.transform.localPosition = new Vector3(sgn * (openingW * 0.36f), 1.66f, 0.28f);
                lamp.transform.localScale = Vector3.one * 0.16f;
                Destroy(lamp.GetComponent<Collider>());
                lamp.GetComponent<Renderer>().sharedMaterial = lampMat;
            }
        }

        private Mesh BuildSurfaceTraceRibbonMesh(CityGridManager grid, Vector3 a, Vector3 ctrl, Vector3 b, float width, float yOff, int steps)
        {
            Vector3[] verts = new Vector3[(steps + 1) * 2];
            int[] tris = new int[steps * 6];
            float hw = width * 0.5f;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector3 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                Vector3 tan = 2f * u * (ctrl - a) + 2f * t * (b - ctrl);
                if (tan.sqrMagnitude < 0.0001f) tan = (b - a);
                tan.y = 0f;
                Vector3 right = Vector3.Cross(Vector3.up, tan.normalized).normalized;

                Vector3 pl = p - right * hw;
                Vector3 pr = p + right * hw;
                pl.y = SmoothTerrainMesh.SampleOriginalWorldHeight(grid, pl.x, pl.z) + yOff;
                pr.y = SmoothTerrainMesh.SampleOriginalWorldHeight(grid, pr.x, pr.z) + yOff;

                verts[i * 2] = pl;
                verts[i * 2 + 1] = pr;

                if (i < steps)
                {
                    int vi = i * 2;
                    int ti = i * 6;
                    tris[ti] = vi;
                    tris[ti + 1] = vi + 2;
                    tris[ti + 2] = vi + 1;
                    tris[ti + 3] = vi + 1;
                    tris[ti + 4] = vi + 2;
                    tris[ti + 5] = vi + 3;
                }
            }

            Mesh m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        private void SpawnMiniTree(Transform parent, Vector3 pos, Material trunkMat, Material leafMat)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(parent);
            trunk.transform.position = pos + Vector3.up * 0.16f;
            trunk.transform.localScale = new Vector3(0.08f, 0.16f, 0.08f);
            Destroy(trunk.GetComponent<Collider>());
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.transform.SetParent(parent);
            crown.transform.position = pos + Vector3.up * 0.42f;
            crown.transform.localScale = new Vector3(0.32f, 0.34f, 0.32f);
            Destroy(crown.GetComponent<Collider>());
            crown.GetComponent<Renderer>().sharedMaterial = leafMat;
        }

        private Mesh BuildRibbonMesh(Vector3 a, Vector3 ctrl, Vector3 b, float width, float yOff, int steps)
        {
            Vector3[] verts = new Vector3[(steps + 1) * 2];
            int[] tris = new int[steps * 6];
            float hw = width * 0.5f;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector3 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                Vector3 tan = 2f * u * (ctrl - a) + 2f * t * (b - ctrl);
                if (tan.sqrMagnitude < 0.0001f) tan = (b - a);
                tan.y = 0f;
                Vector3 right = Vector3.Cross(Vector3.up, tan.normalized).normalized;

                verts[i * 2]     = p - right * hw + Vector3.up * yOff;
                verts[i * 2 + 1] = p + right * hw + Vector3.up * yOff;

                if (i < steps)
                {
                    int vi = i * 2;
                    int ti = i * 6;
                    tris[ti]     = vi;
                    tris[ti + 1] = vi + 2;
                    tris[ti + 2] = vi + 1;
                    tris[ti + 3] = vi + 1;
                    tris[ti + 4] = vi + 2;
                    tris[ti + 5] = vi + 3;
                }
            }

            Mesh m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        private void UpdateSplineCars()
        {
            if (_segments.Count == 0 || CitySimulationManager.Instance == null) return;
            float dt = Time.deltaTime * CitySimulationManager.Instance.EffectiveSpeed;
            if (dt <= 0f) return;

            _spawnTimer += dt;
            if (_spawnTimer >= 1.2f && _cars.Count < Mathf.Min(28, _segments.Count * 3))
            {
                _spawnTimer = 0f;
                var seg = _segments[Random.Range(0, _segments.Count)];
                bool fwd = seg.Type == SplineRoadType.OneWay || Random.value < 0.5f;
                Color[] colors = {
                    new Color(0.24f, 0.72f, 0.96f),
                    new Color(0.95f, 0.34f, 0.30f),
                    new Color(0.98f, 0.82f, 0.22f),
                    new Color(0.95f, 0.96f, 0.98f)
                };
                var go = CityAssetLoader.SpawnModel(null, Random.value < 0.3f ? "Models/vehicle_truck" : "Models/vehicle_car",
                    _carRoot, seg.Eval(fwd ? 0f : 1f), 0f, colors[Random.Range(0, colors.Length)]);
                if (go == null) return;
                _cars.Add(new SplineCar
                {
                    Go = go,
                    Seg = seg,
                    T = fwd ? 0f : 1f,
                    Forward = fwd,
                    Speed = seg.Type == SplineRoadType.Highway ? 8.5f : 5.2f,
                    LaneOffset = fwd ? 0.34f : -0.34f
                });
            }

            for (int i = _cars.Count - 1; i >= 0; i--)
            {
                var c = _cars[i];
                if (c.Go == null || c.Seg == null) { _cars.RemoveAt(i); continue; }

                float dT = (c.Speed / Mathf.Max(1f, c.Seg.Length)) * dt;
                c.T += c.Forward ? dT : -dT;

                if (c.T > 1f || c.T < 0f)
                {
                    RoadNode endNode = c.T > 1f ? c.Seg.NodeB : c.Seg.NodeA;
                    List<RoadSegment> options = new List<RoadSegment>();
                    foreach (var next in endNode.Connected)
                        if (next != c.Seg) options.Add(next);

                    if (options.Count > 0)
                    {
                        c.Seg = options[Random.Range(0, options.Count)];
                        c.Forward = (c.Seg.NodeA == endNode);
                        c.T = c.Forward ? 0f : 1f;
                        c.LaneOffset = c.Forward ? 0.34f : -0.34f;
                    }
                    else
                    {
                        Destroy(c.Go);
                        _cars.RemoveAt(i);
                        continue;
                    }
                }

                Vector3 tan = c.Seg.EvalTangent(c.T) * (c.Forward ? 1f : -1f);
                Vector3 side = Vector3.Cross(Vector3.up, tan).normalized;
                c.Go.transform.position = c.Seg.Eval(c.T) + side * c.LaneOffset + Vector3.up * 0.12f;
                if (tan.sqrMagnitude > 0.001f)
                    c.Go.transform.rotation = Quaternion.LookRotation(tan);
            }
        }

        public void RestoreSegmentPublic(SavedSplineRoadRecord rec)
        {
            if (rec == null) return;
            RestoreSegment(rec);
            WaterSewageManager.Instance?.MarkDirty();
            PowerGridManager.Instance?.MarkDirty();
            SmoothTerrainMesh.Instance?.MarkDirty();
        }

        public bool RemoveSegmentMatching(SavedSplineRoadRecord rec)
        {
            if (rec == null) return false;
            for (int i = _segments.Count - 1; i >= 0; i--)
            {
                var s = _segments[i];
                if (s == null || s.NodeA == null || s.NodeB == null || (int)s.Type != rec.typeInt) continue;
                bool matchFwd = Vector3.Distance(s.NodeA.Position, rec.posA) < 0.08f &&
                                Vector3.Distance(s.NodeB.Position, rec.posB) < 0.08f;
                bool matchRev = Vector3.Distance(s.NodeA.Position, rec.posB) < 0.08f &&
                                Vector3.Distance(s.NodeB.Position, rec.posA) < 0.08f;
                if (!matchFwd && !matchRev) continue;

                UnregisterSegmentTiles(s);
                s.NodeA.Connected.Remove(s);
                s.NodeB.Connected.Remove(s);
                for (int ci = _cars.Count - 1; ci >= 0; ci--)
                {
                    if (_cars[ci].Seg == s)
                    {
                        if (_cars[ci].Go != null) Destroy(_cars[ci].Go);
                        _cars.RemoveAt(ci);
                    }
                }
                if (s.RootGO != null) Destroy(s.RootGO);
                _segments.RemoveAt(i);
                PowerGridManager.Instance?.MarkDirty();
                WaterSewageManager.Instance?.MarkDirty();
                return true;
            }
            return false;
        }

        private void TryUpgradeRoadAtCursor(Vector3 pt)
        {
            // 1. Check nearby spline road segment
            RoadSegment best = null;
            float bestD = 2.2f;
            foreach (var s in _segments)
            {
                for (int i = 0; i <= 8; i++)
                {
                    float d = Vector3.Distance(pt, s.Eval(i / 8f));
                    if (d < bestD) { bestD = d; best = s; }
                }
            }

            if (best != null)
            {
                if (best.Type == SelectedRoadType)
                {
                    CitySimulationManager.Instance?.Notify("Đoạn đường này đã đúng loại đang chọn!");
                    return;
                }
                int diffCost = Mathf.Max(20, Mathf.RoundToInt(best.Length * (GetCostPerMeter(SelectedRoadType) - GetCostPerMeter(best.Type))));
                if (CitySimulationManager.Instance != null && !CitySimulationManager.Instance.TrySpendBudget(diffCost))
                    return;

                var oldRec = new SavedSplineRoadRecord
                {
                    posA = best.NodeA.Position,
                    ctrl = best.ControlPoint,
                    posB = best.NodeB.Position,
                    typeInt = (int)best.Type,
                    isBridge = best.IsBridge
                };
                UnregisterSegmentTiles(best);
                best.Type = SelectedRoadType;
                RegisterSegmentTiles(best);
                if (best.RootGO != null) Destroy(best.RootGO);
                BuildSegmentVisual(best);
                var newRec = new SavedSplineRoadRecord
                {
                    posA = best.NodeA.Position,
                    ctrl = best.ControlPoint,
                    posB = best.NodeB.Position,
                    typeInt = (int)best.Type,
                    isBridge = best.IsBridge
                };
                CityUndoManager.Instance?.RecordSplineUpgraded(oldRec, newRec, diffCost, $"Nâng cấp đường ({SelectedRoadType})");
                CitySimulationManager.Instance?.Notify($"Đã nâng cấp đường lên [{SelectedRoadType}]! (-${diffCost:N0})");
                return;
            }

            // 2. Otherwise upgrade grid road tile in place
            var grid = CityGridManager.Instance;
            if (grid == null) return;
            var tile = grid.GetTile(Mathf.RoundToInt(pt.x / grid.TileSize), Mathf.RoundToInt(pt.z / grid.TileSize));
            if (tile == null || !tile.IsRoad || tile.SplineRoadCount > 0) return;

            ZoneType nextZone;
            int cost;
            if (tile.Zone == ZoneType.DirtRoad) { nextZone = ZoneType.SmallRoad; cost = 80; }
            else if (tile.Zone == ZoneType.SmallRoad) { nextZone = ZoneType.AvenueRoad; cost = 200; }
            else if (tile.Zone == ZoneType.AvenueRoad) { nextZone = ZoneType.HighwayRoad; cost = 250; }
            else
            {
                CitySimulationManager.Instance?.Notify("Ô đường này đã ở cấp tối đa!");
                return;
            }

            CityUndoManager.Instance?.BeginBatch($"Nâng cấp đường lưới ({nextZone})");
            CityUndoManager.Instance?.CaptureTile(tile);
            try
            {
                if (CitySimulationManager.Instance != null && !CitySimulationManager.Instance.TrySpendBudget(cost))
                    return;
                grid.ForceSetTile(tile.GridPos.x, tile.GridPos.y, nextZone, LandOwner.PublicCity);
                CitySimulationManager.Instance?.Notify($"Đã nâng cấp ô đường lên [{nextZone}]! (-${cost:N0})");
            }
            finally
            {
                CityUndoManager.Instance?.EndBatch();
            }
        }

        private void TryBulldozeSegmentAtCursor()
        {
            if (!TryGetCursorWorldPoint(out Vector3 pt, out _, out _, out _, out _)) return;
            RoadSegment best = null;
            float bestD = 2.0f;
            foreach (var s in _segments)
            {
                for (int i = 0; i <= 8; i++)
                {
                    float d = Vector3.Distance(pt, s.Eval(i / 8f));
                    if (d < bestD) { bestD = d; best = s; }
                }
            }
            if (best == null) return;

            var removedRec = new SavedSplineRoadRecord
            {
                posA = best.NodeA.Position,
                ctrl = best.ControlPoint,
                posB = best.NodeB.Position,
                typeInt = (int)best.Type,
                isBridge = best.IsBridge
            };
            int refund = Mathf.RoundToInt(best.Length * GetCostPerMeter(best.Type) * 0.5f);
            UnregisterSegmentTiles(best);
            best.NodeA.Connected.Remove(best);
            best.NodeB.Connected.Remove(best);
            for (int ci = _cars.Count - 1; ci >= 0; ci--)
            {
                if (_cars[ci].Seg == best)
                {
                    if (_cars[ci].Go != null) Destroy(_cars[ci].Go);
                    _cars.RemoveAt(ci);
                }
            }
            if (best.RootGO != null) Destroy(best.RootGO);
            _segments.Remove(best);
            if (Is3DPinMode) RebuildNodePins();
            CitySimulationManager.Instance?.AddBudget(refund);
            CityUndoManager.Instance?.RecordSplineRemoved(removedRec, refund, best.IsBridge ? "Xóa Cầu Treo" : "Xóa đường tự do");
            CitySimulationManager.Instance?.Notify($"Đã xóa đường cong! (+${refund:N0} hoàn tiền)");
        }

        private RoadNode GetOrCreateNode(Vector3 pos)
        {
            var existing = FindNearestNode(pos, SnapRadius);
            if (existing != null) return existing;
            var n = new RoadNode { Id = _nextId++, Position = pos };
            _nodes.Add(n);
            return n;
        }

        private RoadNode FindNearestNode(Vector3 pos, float radius)
        {
            RoadNode best = null;
            float bestD = radius;
            foreach (var n in _nodes)
            {
                float d = Vector3.Distance(n.Position, pos);
                if (d < bestD) { bestD = d; best = n; }
            }
            return best;
        }

        private bool FindNearestSegmentPoint(Vector3 pos, float radius, out RoadSegment hitSeg, out float hitT, out Vector3 hitPt)
        {
            hitSeg = null;
            hitT = 0f;
            hitPt = pos;
            float bestD = radius;
            const int samples = 16;
            foreach (var s in _segments)
            {
                if (s == null || s.NodeA == null || s.NodeB == null) continue;
                for (int i = 2; i <= samples - 2; i++)
                {
                    float t = i / (float)samples;
                    Vector3 p = s.Eval(t);
                    float d = Vector3.Distance(p, pos);
                    if (d < bestD)
                    {
                        bestD = d;
                        hitSeg = s;
                        hitT = t;
                        hitPt = p;
                    }
                }
            }
            return hitSeg != null;
        }

        private RoadNode SplitSegmentAt(RoadSegment seg, float t, Vector3 splitPos)
        {
            if (seg == null || seg.NodeA == null || seg.NodeB == null) return null;
            Vector3 p0 = seg.NodeA.Position;
            Vector3 p1 = seg.ControlPoint;
            Vector3 p2 = seg.NodeB.Position;

            // De Casteljau quadratic Bezier subdivision
            Vector3 q0 = Vector3.Lerp(p0, p1, t);
            Vector3 q1 = Vector3.Lerp(p1, p2, t);
            Vector3 r = Vector3.Lerp(q0, q1, t);

            if (Vector3.Distance(r, p0) < 0.4f) return seg.NodeA;
            if (Vector3.Distance(r, p2) < 0.4f) return seg.NodeB;

            RoadNode oldA = seg.NodeA;
            RoadNode oldB = seg.NodeB;
            SplineRoadType segType = seg.Type;
            bool segBridge = seg.IsBridge;

            // Remove old segment cleanly
            UnregisterSegmentTiles(seg);
            oldA.Connected.Remove(seg);
            oldB.Connected.Remove(seg);
            for (int ci = _cars.Count - 1; ci >= 0; ci--)
            {
                if (_cars[ci].Seg == seg)
                {
                    if (_cars[ci].Go != null) Destroy(_cars[ci].Go);
                    _cars.RemoveAt(ci);
                }
            }
            if (seg.RootGO != null) Destroy(seg.RootGO);
            _segments.Remove(seg);

            RoadNode splitNode = new RoadNode { Id = _nextId++, Position = r };
            _nodes.Add(splitNode);

            var seg1 = new RoadSegment
            {
                Id = _nextId++,
                NodeA = oldA,
                NodeB = splitNode,
                ControlPoint = q0,
                Type = segType,
                IsBridge = segBridge,
                Length = Mathf.Max(0.5f, EstimateCurveLength(oldA.Position, q0, r))
            };
            var seg2 = new RoadSegment
            {
                Id = _nextId++,
                NodeA = splitNode,
                NodeB = oldB,
                ControlPoint = q1,
                Type = segType,
                IsBridge = segBridge,
                Length = Mathf.Max(0.5f, EstimateCurveLength(r, q1, oldB.Position))
            };

            oldA.Connected.Add(seg1);
            splitNode.Connected.Add(seg1);
            splitNode.Connected.Add(seg2);
            oldB.Connected.Add(seg2);
            _segments.Add(seg1);
            _segments.Add(seg2);

            RegisterSegmentTiles(seg1);
            RegisterSegmentTiles(seg2);
            BuildSegmentVisual(seg1);
            BuildSegmentVisual(seg2);

            return splitNode;
        }

        private bool IsBridgeSpan(Vector3 a, Vector3 ctrl, Vector3 b)
        {
            if (a.y < -0.5f || b.y < -0.5f) return false; // Subterranean tunnel!
            // Only treat as suspension bridge when explicitly elevated (manual overpass) or crossing water —
            // NOT simply because the road lies on natural high mountain terrain!
            if (CurrentElevation >= 1.2f) return true;
            var grid = CityGridManager.Instance;
            if (grid == null) return false;
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 6f;
                float u = 1f - t;
                Vector3 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                var tile = grid.GetTile(Mathf.RoundToInt(p.x / grid.TileSize), Mathf.RoundToInt(p.z / grid.TileSize));
                if (tile != null && tile.IsWaterRiver) return true;
            }
            return false;
        }

        private float EstimateCurveLength(Vector3 a, Vector3 ctrl, Vector3 b)
        {
            float sum = 0f;
            Vector3 prev = a;
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f;
                float u = 1f - t;
                Vector3 cur = u * u * a + 2f * u * t * ctrl + t * t * b;
                sum += Vector3.Distance(prev, cur);
                prev = cur;
            }
            return sum;
        }

        private static float SampleSmoothGroundY(CityGridManager grid, float wx, float wz)
        {
            return SmoothTerrainMesh.SampleWorldHeight(grid, wx, wz);
        }

        private bool TryGetCursorWorldPoint(out Vector3 pt, out RoadNode snappedNode, out bool snappedToGrid,
            out RoadSegment snappedMidSeg, out float snappedMidT)
        {
            pt = Vector3.zero;
            snappedNode = null;
            snappedToGrid = false;
            snappedMidSeg = null;
            snappedMidT = 0f;
            if (Camera.main == null) return false;
            Ray ray = Camera.main.ScreenPointToRay(AgriInput.MousePosition);
            if (Is3DPinMode && _nodes.Count > 0)
            {
                RoadNode bestRayNode = null;
                float bestRayDist = 1.15f;
                float bestCamDepth = float.MaxValue;
                foreach (var n in _nodes)
                {
                    if (n.Connected.Count == 0 && n != _startNode) continue;
                    Vector3 nodeCenter = n.Position + Vector3.up * 0.25f;
                    float along = Vector3.Dot(nodeCenter - ray.origin, ray.direction);
                    if (along < 0.5f || along > 260f) continue;
                    Vector3 closestOnRay = ray.origin + ray.direction * along;
                    float perpDist = Vector3.Distance(nodeCenter, closestOnRay);
                    if (perpDist <= bestRayDist && (perpDist < bestRayDist - 0.1f || along < bestCamDepth))
                    {
                        bestRayDist = perpDist;
                        bestCamDepth = along;
                        bestRayNode = n;
                    }
                }
                if (bestRayNode != null)
                {
                    pt = bestRayNode.Position;
                    snappedNode = bestRayNode;
                    return true;
                }
            }
            var grid = CityGridManager.Instance;

            bool gotPoint = false;
            // Analytic raymarch against sculpted SmoothTerrainMesh first (never adds a MeshCollider that blocks tile clicks!)
            if (grid != null && SmoothTerrainMesh.RaycastSurface(grid, ray, out Vector3 terrainHit))
            {
                pt = terrainHit;
                gotPoint = true;
            }
            // Fallback to actual 3D CityTile colliders
            if (!gotPoint && Physics.Raycast(ray, out RaycastHit hit, 420f))
            {
                var hitTile = hit.collider.GetComponentInParent<CityTile>();
                if (hitTile != null)
                {
                    pt = hit.point;
                    gotPoint = true;
                }
            }
            if (!gotPoint)
            {
                Plane ground = new Plane(Vector3.up, Vector3.zero);
                if (!ground.Raycast(ray, out float enter))
                    return false;
                pt = ray.GetPoint(enter);
            }

            CityTile tile = null;
            if (grid != null)
            {
                pt.y = SampleSmoothGroundY(grid, pt.x, pt.z);
                tile = grid.GetTile(Mathf.RoundToInt(pt.x / grid.TileSize), Mathf.RoundToInt(pt.z / grid.TileSize));
            }
            {
                Vector3 probe = new Vector3(pt.x, pt.y + CurrentElevation, pt.z);
                snappedNode = FindNearestNode(probe, SnapRadius);
                if (snappedNode != null)
                    return true;

                if (FindNearestSegmentPoint(probe, 2.0f, out RoadSegment hitSeg, out float hitT, out Vector3 hitPt))
                {
                    snappedMidSeg = hitSeg;
                    snappedMidT = hitT;
                    pt = hitPt;
                    return true;
                }

                if (grid != null)
                {
                    CityTile bestGrid = null;
                    float bestD = 1.6f;
                    if (tile != null && tile.Zone != ZoneType.EmptyGrass && tile.IsRoad)
                    {
                        bestGrid = tile;
                    }
                    else if (tile != null)
                    {
                        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
                        foreach (var d in dirs)
                        {
                            var n = grid.GetTile(tile.GridPos.x + d.x, tile.GridPos.y + d.y);
                            if (n == null || n.Zone == ZoneType.EmptyGrass || !n.IsRoad) continue;
                            Vector3 nc = new Vector3(n.GridPos.x * grid.TileSize, pt.y, n.GridPos.y * grid.TileSize);
                            float dist = Vector3.Distance(new Vector3(pt.x, pt.y, pt.z), nc);
                            if (dist < bestD) { bestD = dist; bestGrid = n; }
                        }
                    }

                    if (bestGrid != null)
                    {
                        pt.x = bestGrid.GridPos.x * grid.TileSize;
                        pt.z = bestGrid.GridPos.y * grid.TileSize;
                        snappedToGrid = true;
                    }
                }
                return true;
            }
        }

        private bool IsBlockedByHUD()
        {
            if (CompensationSystem.Instance != null && CompensationSystem.Instance.HasPendingRequest) return true;
            return CityHUDController.Instance != null && CityHUDController.Instance.IsPointerOverUI();
        }
    }
}
