using UnityEngine;
using AgriSkyline3D.Core;
using AgriSkyline3D.Map;

namespace AgriSkyline3D.Soul
{
    /// <summary>
    /// Renders floating 3D billboarded district name labels (like Cities: Skylines'
    /// "Green District" / "Cong Nghiep Pewnoy!") above the centroid of each district.
    /// </summary>
    public class DistrictLabelManager : MonoBehaviour
    {
        public static DistrictLabelManager Instance { get; private set; }

        private TextMesh[] _labels = new TextMesh[4];
        private TextMesh[] _shadows = new TextMesh[4];
        private float _refreshTimer = 0f;
        private bool _dirty = true;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            _dirty = true;
        }

        public void MarkDirty() => _dirty = true;

        private void EnsureLabels()
        {
            Font font = Font.CreateDynamicFontFromOSFont("Segoe UI", 48)
                     ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int id = 1; id <= 3; id++)
            {
                if (_labels[id] != null) continue;

                GameObject go = new GameObject($"DistrictLabel_{id}");
                go.transform.SetParent(transform);
                var tm = go.AddComponent<TextMesh>();
                tm.font = font;
                tm.fontSize = 48;
                tm.characterSize = 0.14f;
                tm.fontStyle = FontStyle.Bold;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Color.white;
                if (font != null)
                    go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                go.SetActive(false);
                _labels[id] = tm;

                GameObject shGo = new GameObject($"DistrictLabelShadow_{id}");
                shGo.transform.SetParent(go.transform, false);
                shGo.transform.localPosition = new Vector3(0.06f, -0.06f, 0.04f);
                var sh = shGo.AddComponent<TextMesh>();
                sh.font = font;
                sh.fontSize = 48;
                sh.characterSize = 0.14f;
                sh.fontStyle = FontStyle.Bold;
                sh.anchor = TextAnchor.MiddleCenter;
                sh.alignment = TextAlignment.Center;
                sh.color = new Color(0f, 0f, 0f, 0.72f);
                if (font != null)
                    shGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                _shadows[id] = sh;
            }
        }

        private void Update()
        {
            _refreshTimer += Time.unscaledDeltaTime;
            if (_dirty || _refreshTimer >= 2.0f)
            {
                _dirty = false;
                _refreshTimer = 0f;
                RebuildLabels();
            }

            Camera cam = Camera.main;
            if (cam == null) return;
            for (int id = 1; id <= 3; id++)
            {
                if (_labels[id] != null && _labels[id].gameObject.activeSelf)
                    _labels[id].transform.rotation = cam.transform.rotation;
            }
        }

        private void RebuildLabels()
        {
            var grid = CityGridManager.Instance;
            var sim = CitySimulationManager.Instance;
            if (grid == null || sim == null) return;

            EnsureLabels();

            Vector3[] sums = new Vector3[4];
            int[] counts = new int[4];
            float ts = grid.TileSize;

            foreach (var t in grid.AllTiles())
            {
                if (t.DistrictId >= 1 && t.DistrictId <= 3)
                {
                    sums[t.DistrictId] += new Vector3(t.GridPos.x * ts, t.ElevationY, t.GridPos.y * ts);
                    counts[t.DistrictId]++;
                }
            }

            for (int id = 1; id <= 3; id++)
            {
                if (_labels[id] == null) continue;
                if (counts[id] == 0)
                {
                    _labels[id].gameObject.SetActive(false);
                    continue;
                }

                Vector3 center = sums[id] / counts[id];
                _labels[id].transform.position = center + Vector3.up * 4.5f;
                string txt = $"{sim.DistrictNames[id]}\n(Thuế {sim.DistrictTaxRate[id]}%)";
                _labels[id].text = txt;
                if (_shadows[id] != null) _shadows[id].text = txt;
                _labels[id].gameObject.SetActive(true);
            }
        }
    }
}
