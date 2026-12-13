// Assets/ORION-X/Scripts/ConstellationRenderer.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ORIONX
{
    // ── JSON yapıları ──────────────────────────────────────────────────
    [System.Serializable]
    public class ConstellationStarPair
    {
        public string a; // birinci yıldız adı
        public string b; // ikinci yıldız adı
    }

    [System.Serializable]
    public class ConstellationJson
    {
        public string name;
        public string nameTR;
        public List<ConstellationStarPair> starPairs;
    }

    [System.Serializable]
    public class ConstellationCatalog
    {
        public List<ConstellationJson> constellations;
    }
    // ──────────────────────────────────────────────────────────────────

    public class ConstellationRenderer : MonoBehaviour
    {
        public static ConstellationRenderer Instance { get; private set; }

        [Header("JSON")]
        public TextAsset constellationJson;

        [Header("Gorunum")]
        public Color lineColor = new Color(0.5f, 0.72f, 1f, 0.7f);
        public float lineWidth = 0.03f;
        public float starDistance = 8f;
        public float fieldOfView = 60f;

        [Header("Manuel Material (bos = otomatik)")]
        public Material overrideMaterial;

        private struct Seg { public Vector2 p1, p2; }

        private List<Seg> _segs = new();
        private List<LineRenderer> _lrs = new();
        private Material _mat;
        private bool _ready = false;
        private float _logTimer = 0f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            BuildMat();
            StartCoroutine(WaitAndLoad());
        }

        void BuildMat()
        {
            if (overrideMaterial != null)
            {
                _mat = overrideMaterial;
                Debug.Log("[Constellation] Override mat: " + _mat.shader.name);
                return;
            }
            var sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _mat = new Material(sh);
            _mat.color = lineColor;
            Debug.Log("[Constellation] Shader: " + _mat.shader.name);
        }

        IEnumerator WaitAndLoad()
        {
            while (StarDatabase.Instance == null || !StarDatabase.Instance.IsReady)
                yield return new WaitForSeconds(0.1f);

            LoadSegs();
            SpawnRenderers();
            _ready = true;
            Debug.Log($"[Constellation] HAZIR — {_segs.Count} segment.");
        }

        void LoadSegs()
        {
            if (constellationJson == null)
            {
                Debug.LogError("[Constellation] JSON atanmamis!");
                return;
            }

            ConstellationCatalog cat;
            try
            {
                cat = JsonUtility.FromJson<ConstellationCatalog>(constellationJson.text);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[Constellation] JSON parse: " + ex.Message);
                return;
            }

            if (cat?.constellations == null)
            {
                Debug.LogError("[Constellation] JSON bos.");
                return;
            }

            Debug.Log($"[Constellation] {cat.constellations.Count} takimyildiz bulundu.");

            int ok = 0, miss = 0;
            foreach (var c in cat.constellations)
            {
                if (c.starPairs == null || c.starPairs.Count == 0) continue;

                foreach (var pair in c.starPairs)
                {
                    // İsim bazlı arama — büyük/küçük harf duyarsız
                    StarData s1 = StarDatabase.Instance.GetByName(pair.a);
                    StarData s2 = StarDatabase.Instance.GetByName(pair.b);

                    if (s1 == null || s2 == null)
                    {
                        miss++;
                        if (miss <= 8)
                            Debug.LogWarning(
                                $"[Constellation] Bulunamadi: " +
                                $"'{pair.a}'={(s1 == null ? "YOK" : "ok")} / " +
                                $"'{pair.b}'={(s2 == null ? "YOK" : "ok")} " +
                                $"({c.name})");
                        continue;
                    }

                    _segs.Add(new Seg
                    {
                        p1 = new Vector2(s1.ra, s1.dec),
                        p2 = new Vector2(s2.ra, s2.dec)
                    });
                    ok++;
                }
            }

            Debug.Log($"[Constellation] {ok} cizgi OK, {miss} eksik isim.");

            if (ok == 0)
                Debug.LogError("[Constellation] Hic segment yok! " +
                    "JSON'daki yildiz isimleri CSV'dekilerle uyusmuyor. " +
                    "NameChecker ile gercek isimleri listele.");
        }

        void SpawnRenderers()
        {
            foreach (var lr in _lrs) if (lr) Destroy(lr.gameObject);
            _lrs.Clear();

            for (int i = 0; i < _segs.Count; i++)
            {
                var go = new GameObject($"CL_{i}");
                go.transform.SetParent(transform, false);

                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.material = _mat;
                lr.startColor = lineColor;
                lr.endColor = lineColor;
                lr.startWidth = lineWidth;
                lr.endWidth = lineWidth;
                lr.numCapVertices = 4;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.sortingOrder = 100;
                lr.enabled = false;
                _lrs.Add(lr);
            }
        }

        void Update()
        {
            if (!_ready || _lrs.Count == 0) return;

            var cam = Camera.main;
            if (cam == null) return;

            var ori = DeviceOrientationManager.Instance;
            if (ori == null) return;

            float cRA = ori.RightAscension;
            float cDec = ori.Declination;
            float half = fieldOfView * 0.5f * 1.5f;

            int active = 0;
            for (int i = 0; i < _segs.Count && i < _lrs.Count; i++)
            {
                var seg = _segs[i];
                var lr = _lrs[i];
                if (lr == null) continue;

                bool v1 = InFOV(seg.p1.x, seg.p1.y, cRA, cDec, half);
                bool v2 = InFOV(seg.p2.x, seg.p2.y, cRA, cDec, half);

                if (!v1 && !v2) { lr.enabled = false; continue; }

                lr.enabled = true;
                active++;
                lr.SetPosition(0, ToWorld(cam, seg.p1.x, seg.p1.y, cRA, cDec));
                lr.SetPosition(1, ToWorld(cam, seg.p2.x, seg.p2.y, cRA, cDec));
            }

            _logTimer += Time.deltaTime;
            if (_logTimer > 5f)
            {
                _logTimer = 0f;
                Debug.Log($"[Constellation] Aktif: {active}/{_segs.Count} " +
                          $"RA={cRA:F0} Dec={cDec:F0}");
            }
        }

        bool InFOV(float ra, float dec, float cRA, float cDec, float half)
            => Mathf.Abs(Mathf.DeltaAngle(cRA, ra)) < half
            && Mathf.Abs(Mathf.DeltaAngle(cDec, dec)) < half;

        Vector3 ToWorld(Camera cam, float ra, float dec, float cRA, float cDec)
        {
            float dRA = Mathf.DeltaAngle(cRA, ra);
            float dDec = Mathf.DeltaAngle(cDec, dec);
            Vector3 dir = cam.transform.forward
                         + cam.transform.right * (-dRA / (fieldOfView * 0.5f))
                         + cam.transform.up * (dDec / (fieldOfView * 0.5f));
            return cam.transform.position + dir.normalized * (starDistance - 0.1f);
        }
    }
}