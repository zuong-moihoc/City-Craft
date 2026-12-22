using System.Collections.Generic;
using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;
using AgriSkyline3D.Visuals;

namespace AgriSkyline3D.Soul
{
    /// <summary>
    /// Brings the city streets, parks & rice fields to life with tiny stylized pedestrians
    /// strolling along sidewalks and farmers tending their crops!
    /// </summary>
    public class CityPedestrianManager : MonoBehaviour
    {
        public static CityPedestrianManager Instance { get; private set; }

        private class Ped
        {
            public GameObject Go;
            public CityTile HomeTile;
            public Vector3 Anchor;
            public float Phase;
            public float Speed;
            public float Radius;
            public bool IsFarmer;
        }

        private readonly List<Ped> _peds = new List<Ped>();
        private float _syncTimer;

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

            _syncTimer += dt;
            if (_syncTimer >= 3.0f)
            {
                _syncTimer = 0f;
                SyncPedestrians();
            }

            foreach (var p in _peds)
            {
                if (p.Go == null) continue;
                p.Phase += dt * p.Speed;
                float ox = Mathf.Cos(p.Phase) * p.Radius;
                float oz = Mathf.Sin(p.Phase * (p.IsFarmer ? 0.5f : 1f)) * p.Radius;
                float bob = Mathf.Abs(Mathf.Sin(p.Phase * 4f)) * 0.03f;
                Vector3 next = new Vector3(p.Anchor.x + ox, p.Anchor.y + bob, p.Anchor.z + oz);
                Vector3 dir = next - p.Go.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                    p.Go.transform.rotation = Quaternion.LookRotation(dir.normalized);
                p.Go.transform.position = next;
            }
        }

        private static bool IsValidHotspot(CityTile t)
        {
            return t != null && (t.Zone == ZoneType.Park || t.Zone == ZoneType.Residential || t.Zone == ZoneType.FarmPlot ||
                                 t.Zone == ZoneType.MayorStatue || t.Zone == ZoneType.ClockTower || t.Zone == ZoneType.Pagoda);
        }

        private void SyncPedestrians()
        {
            for (int i = _peds.Count - 1; i >= 0; i--)
            {
                var p = _peds[i];
                if (p.Go == null || !IsValidHotspot(p.HomeTile))
                {
                    if (p.Go != null) Destroy(p.Go);
                    _peds.RemoveAt(i);
                }
            }

            if (_peds.Count >= 32) return;
            var grid = CityGridManager.Instance;
            float ts = grid.TileSize;
            List<CityTile> hotspots = new List<CityTile>();

            foreach (var t in grid.AllTiles())
            {
                if (IsValidHotspot(t))
                    hotspots.Add(t);
            }
            if (hotspots.Count == 0) return;

            int toAdd = Mathf.Min(4, 32 - _peds.Count);
            for (int i = 0; i < toAdd; i++)
            {
                var tile = hotspots[Random.Range(0, hotspots.Count)];
                Vector3 anchor = new Vector3(tile.GridPos.x * ts, tile.ElevationY + 0.04f, tile.GridPos.y * ts);
                var go = CityAssetLoader.SpawnModel(null, "Models/char_pedestrian", transform, anchor);
                if (go == null)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.transform.SetParent(transform);
                    go.transform.localScale = new Vector3(0.10f, 0.14f, 0.10f);
                    Destroy(go.GetComponent<Collider>());
                }
                _peds.Add(new Ped
                {
                    Go = go,
                    HomeTile = tile,
                    Anchor = anchor,
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    Speed = Random.Range(0.7f, 1.3f),
                    Radius = Random.Range(0.32f, 0.62f),
                    IsFarmer = tile.Zone == ZoneType.FarmPlot
                });
            }
        }
    }
}
