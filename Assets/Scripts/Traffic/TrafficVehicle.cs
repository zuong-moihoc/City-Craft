using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;

namespace AgriSkyline3D.Traffic
{
    public enum VehicleKind
    {
        CargoTruck,
        ExportTruck,
        CommuterCar,
        GarbageTruck,
        FireTruck,
        Ambulance,
        PoliceCar,
        Hearse,
        CityBus
    }

    public class TrafficVehicle : MonoBehaviour
    {
        public VehicleKind Kind { get; private set; }
        public bool IsStuckInTraffic { get; private set; }

        private List<CityTile> _path;
        private int _index;
        private CityTile _currentTile;
        private CityTile _targetBuilding;
        private float _baseSpeed;
        private float _stuckSeconds;

        public void Init(VehicleKind kind, List<CityTile> path, CityTile targetBuilding = null)
        {
            Kind = kind;
            _path = path;
            _targetBuilding = targetBuilding;
            _index = 0;

            switch (kind)
            {
                case VehicleKind.FireTruck:
                case VehicleKind.Ambulance:
                case VehicleKind.PoliceCar:    _baseSpeed = 5.6f; break;
                case VehicleKind.CommuterCar:  _baseSpeed = 4.5f; break;
                case VehicleKind.CityBus:      _baseSpeed = 3.8f; break;
                case VehicleKind.ExportTruck:  _baseSpeed = 3.4f; break;
                case VehicleKind.Hearse:       _baseSpeed = 3.2f; break;
                case VehicleKind.GarbageTruck: _baseSpeed = 3.0f; break;
                default:                       _baseSpeed = 3.2f; break;
            }

            if (_path.Count > 0)
            {
                EnterTile(_path[0]);
                transform.position = TileWorldPos(_path[0]);
            }
        }

        private void Update()
        {
            if (_path == null || _index >= _path.Count - 1)
            {
                CompleteTrip();
                return;
            }

            float simSpeed = CitySimulationManager.Instance != null ? CitySimulationManager.Instance.EffectiveSpeed : 1f;
            if (simSpeed <= 0f) return;
            float dt = Time.deltaTime * simSpeed;

            CityTile nextTile = _path[_index + 1];
            bool jammed = (_currentTile != null && _currentTile.CurrentTrafficCount > _currentTile.RoadCapacity) ||
                          (nextTile.CurrentTrafficCount > nextTile.RoadCapacity);

            IsStuckInTraffic = jammed;
            if (jammed) _stuckSeconds += dt;

            float speedMult = jammed ? ((Kind == VehicleKind.FireTruck || Kind == VehicleKind.Ambulance) ? 0.45f : 0.18f) : 1.0f;
            if (!jammed && _currentTile != null)
            {
                if (_currentTile.Zone == ZoneType.HighwayRoad)
                    speedMult = 1.30f;
                else if (_currentTile.Zone == ZoneType.Overpass || _currentTile.Zone == ZoneType.Underpass || _currentTile.Zone == ZoneType.SeaTunnel)
                    speedMult = 1.20f;
            }
            Vector3 targetPos = TileWorldPos(nextTile);
            Vector3 dir = targetPos - transform.position;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 10f * dt);

            transform.position = Vector3.MoveTowards(transform.position, targetPos, _baseSpeed * speedMult * dt);

            if (Vector3.Distance(transform.position, targetPos) < 0.08f)
            {
                _index++;
                EnterTile(_path[_index]);
            }
        }

        private void EnterTile(CityTile tile)
        {
            if (_currentTile != null) _currentTile.CurrentTrafficCount = Mathf.Max(0, _currentTile.CurrentTrafficCount - 1);
            _currentTile = tile;
            if (_currentTile != null)
            {
                _currentTile.CurrentTrafficCount++;
                if (_currentTile.Zone == ZoneType.TollBooth && CitySimulationManager.Instance != null)
                {
                    CitySimulationManager.Instance.AddBudget(12);
                    CitySimulationManager.Instance.TollIncome += 12;
                }
            }
        }

        private void CompleteTrip()
        {
            if (_currentTile != null) _currentTile.CurrentTrafficCount = Mathf.Max(0, _currentTile.CurrentTrafficCount - 1);

            var sim = CitySimulationManager.Instance;
            if (sim != null)
            {
                if (Kind == VehicleKind.CargoTruck)
                {
                    bool delayed = _stuckSeconds > 3.5f;
                    sim.AddBudget(delayed ? 35 : 75);
                    sim.AddProcessedFood(1);
                    if (delayed) sim.ModifyApproval(-0.5f);
                }
                else if (Kind == VehicleKind.ExportTruck)
                {
                    bool delayed = _stuckSeconds > 4.0f;
                    int rev = delayed ? 110 : 185;
                    sim.AddBudget(rev);
                    sim.TotalExportsEarned += rev;
                    sim.AddExportGoods(-1);
                }
                else if (Kind == VehicleKind.GarbageTruck && _targetBuilding != null)
                {
                    _targetBuilding.GarbageLevel = Mathf.Max(0f, _targetBuilding.GarbageLevel - 55f);
                }
                else if (Kind == VehicleKind.FireTruck && _targetBuilding != null)
                {
                    if (_targetBuilding.IsOnFire)
                    {
                        _targetBuilding.IsOnFire = false;
                        sim.ModifyApproval(1.0f);
                        sim.Notify($"Xe Cứu Hỏa đã dập tắt đám cháy tại ({_targetBuilding.GridPos.x}, {_targetBuilding.GridPos.y})!");
                    }
                }
                else if (Kind == VehicleKind.Ambulance && _targetBuilding != null)
                {
                    if (_targetBuilding.IsSick)
                    {
                        _targetBuilding.IsSick = false;
                        sim.ModifyApproval(0.8f);
                    }
                }
                else if (Kind == VehicleKind.PoliceCar && _targetBuilding != null)
                {
                    _targetBuilding.CrimeLevel = Mathf.Max(0f, _targetBuilding.CrimeLevel - 65f);
                }
                else if (Kind == VehicleKind.Hearse && _targetBuilding != null)
                {
                    if (_targetBuilding.HasDeceased)
                    {
                        _targetBuilding.HasDeceased = false;
                        sim.ModifyApproval(0.6f);
                    }
                }
                else if (Kind == VehicleKind.CityBus)
                {
                    sim.AddBudget(18);
                }
            }

            TrafficManager.Instance?.UnregisterVehicle(this);
            Destroy(gameObject);
        }

        private Vector3 TileWorldPos(CityTile t)
        {
            if (t == null) return transform.position;
            float s = CityGridManager.Instance != null ? CityGridManager.Instance.TileSize : 2.0f;
            float laneOffset = (Kind == VehicleKind.CommuterCar || Kind == VehicleKind.Ambulance) ? -0.24f : 0.24f;
            float surfaceY = t.IsWaterRiver ? 0.26f : (t.ElevationY + 0.08f);
            return new Vector3(t.GridPos.x * s + laneOffset, surfaceY, t.GridPos.y * s);
        }

        private void OnDestroy()
        {
            if (_currentTile != null) _currentTile.CurrentTrafficCount = Mathf.Max(0, _currentTile.CurrentTrafficCount - 1);
        }
    }
}
