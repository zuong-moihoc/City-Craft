using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Transit
{
    /// <summary>
    /// Animates live modern mega-transit fleets:
    /// - Commercial Airplanes circling high above Airports (+income & tourism!)
    /// - Ferries gliding between Ferry Piers / River channels
    /// - Submarines patrolling deep water around Submarine Docks
    /// - High-Speed Trains gliding back and forth along RailTrack tiles
    /// </summary>
    public class MegaTransitManager : MonoBehaviour
    {
        public static MegaTransitManager Instance { get; private set; }

        private class MovingCraft
        {
            public GameObject Go;
            public string Kind; // "plane", "ferry", "sub", "train"
            public Vector3 Center;
            public float Phase;
            public float Speed;
            public float Radius;
            public List<Vector3> TrackPoints;
        }

        private readonly List<MovingCraft> _crafts = new List<MovingCraft>();
        private float _rebuildTimer = 0f;
        private float _incomeTimer = 0f;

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
            if (CityGridManager.Instance == null || CitySimulationManager.Instance == null) return;
            float dt = Time.deltaTime * CitySimulationManager.Instance.EffectiveSpeed;
            if (dt <= 0f) return;

            _rebuildTimer += dt;
            if (_rebuildTimer >= 2.5f)
            {
                _rebuildTimer = 0f;
                SyncFleets();
            }

            _incomeTimer += dt;
            if (_incomeTimer >= 6.0f && _crafts.Count > 0)
            {
                _incomeTimer = 0f;
                int bonus = 0;
                foreach (var c in _crafts)
                    bonus += c.Kind == "plane" ? 95 : (c.Kind == "train" ? 45 : (c.Kind == "ferry" ? 30 : 25));
                if (bonus > 0) CitySimulationManager.Instance.AddBudget(bonus);
            }

            foreach (var c in _crafts)
            {
                if (c.Go == null) continue;
                c.Phase += dt * c.Speed;

                if (c.Kind == "plane")
                {
                    float x = c.Center.x + Mathf.Cos(c.Phase) * c.Radius;
                    float z = c.Center.z + Mathf.Sin(c.Phase) * c.Radius;
                    float y = c.Center.y + Mathf.Sin(c.Phase * 2f) * 0.6f;
                    Vector3 next = new Vector3(x, y, z);
                    Vector3 dir = next - c.Go.transform.position;
                    if (dir.sqrMagnitude > 0.001f)
                        c.Go.transform.rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 0f, -18f);
                    c.Go.transform.position = next;
                }
                else if (c.Kind == "ferry" || c.Kind == "sub")
                {
                    float zOff = Mathf.Sin(c.Phase) * c.Radius;
                    float xOff = Mathf.Cos(c.Phase * 0.5f) * 0.8f;
                    float y = c.Kind == "sub" ? -0.02f + Mathf.Sin(c.Phase * 2f) * 0.04f : 0.02f;
                    Vector3 next = new Vector3(c.Center.x + xOff, y, c.Center.z + zOff);
                    Vector3 dir = next - c.Go.transform.position;
                    if (dir.sqrMagnitude > 0.0005f)
                        c.Go.transform.rotation = Quaternion.LookRotation(dir.normalized);
                    c.Go.transform.position = next;
                }
                else if (c.Kind == "train" && c.TrackPoints != null && c.TrackPoints.Count >= 2)
                {
                    float t = Mathf.PingPong(c.Phase * 0.35f, 1f);
                    float fIdx = t * (c.TrackPoints.Count - 1);
                    int i0 = Mathf.Clamp(Mathf.FloorToInt(fIdx), 0, c.TrackPoints.Count - 2);
                    Vector3 next = Vector3.Lerp(c.TrackPoints[i0], c.TrackPoints[i0 + 1], fIdx - i0);
                    Vector3 dir = next - c.Go.transform.position;
                    if (dir.sqrMagnitude > 0.0005f)
                        c.Go.transform.rotation = Quaternion.LookRotation(dir.normalized);
                    c.Go.transform.position = next;
                }
            }
        }

        private void SyncFleets()
        {
            var grid = CityGridManager.Instance;
            var cat = CityPrefabCatalog.Instance;
            float ts = grid.TileSize;

            int desiredPlanes = 0, desiredFerries = 0, desiredSubs = 0, desiredTrains = 0;
            Vector3 planeHome = Vector3.zero, ferryHome = Vector3.zero, subHome = Vector3.zero;
            List<Vector3> railPts = new List<Vector3>();

            foreach (var t in grid.AllTiles())
            {
                Vector3 wp = new Vector3(t.GridPos.x * ts, t.ElevationY, t.GridPos.y * ts);
                if (t.Zone == ZoneType.Airport) { desiredPlanes++; planeHome = wp + Vector3.up * 8.5f; }
                else if (t.Zone == ZoneType.FerryPier) { desiredFerries++; ferryHome = wp; }
                else if (t.Zone == ZoneType.SubmarineDock) { desiredSubs++; subHome = wp; }
                else if (t.Zone == ZoneType.TrainStation || t.Zone == ZoneType.RailTrack)
                {
                    railPts.Add(wp + Vector3.up * 0.14f);
                    if (t.Zone == ZoneType.TrainStation) desiredTrains++;
                }
            }

            if (CountKind("plane") < Mathf.Min(desiredPlanes, 2))
                SpawnCraft("plane", cat?.Airplane, "Models/vehicle_airplane", planeHome, 11.5f, 0.55f, 1.35f, null);
            if (CountKind("ferry") < Mathf.Min(desiredFerries, 2))
                SpawnCraft("ferry", cat?.Ferry, "Models/vehicle_ferry", ferryHome, 4.5f, 0.45f, 1.0f, null);
            if (CountKind("sub") < Mathf.Min(desiredSubs, 2))
                SpawnCraft("sub", cat?.Submarine, "Models/vehicle_submarine", subHome, 4.0f, 0.35f, 1.0f, null);
            if (CountKind("train") < Mathf.Min(desiredTrains, 2) && railPts.Count >= 2)
                SpawnCraft("train", cat?.Train, "Models/vehicle_train", railPts[0], 0f, 0.85f, 1.1f, railPts);
        }

        private int CountKind(string kind)
        {
            int c = 0;
            foreach (var x in _crafts) if (x.Kind == kind) c++;
            return c;
        }

        private void SpawnCraft(string kind, GameObject custom, string resPath, Vector3 center, float radius, float speed, float scale, List<Vector3> pts)
        {
            GameObject go = CityAssetLoader.SpawnModel(custom, resPath, transform, center);
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(transform);
                Destroy(go.GetComponent<Collider>());
            }
            go.name = "Transit_" + kind;
            go.transform.localScale = Vector3.one * scale;
            _crafts.Add(new MovingCraft
            {
                Go = go,
                Kind = kind,
                Center = center,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Speed = speed,
                Radius = radius,
                TrackPoints = pts
            });
        }
    }
}
