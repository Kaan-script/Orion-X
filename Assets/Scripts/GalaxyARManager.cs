// Assets/ORION-X/Scripts/GalaxyARManager.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace ORIONX
{
    public class GalaxyARManager : MonoBehaviour
    {
        public static GalaxyARManager Instance { get; private set; }

        [Header("Prefab — StarPrefab ile aynýsýný kullanabilirsin")]
        public GameObject galaxyPrefab;
        public Transform galaxyContainer;

        [Header("Ayarlar")]
        public float starDistance = 7.9f; // yýldýzlarýn biraz önünde
        public float fieldOfView = 60f;
        public float updateInterval = 3f;
        public float maxMagnitude = 10f;  // daha sönük galaksileri gizle

        public int VisibleGalaxyCount { get; private set; } = 0;

        private readonly List<(GameObject obj, GalaxyData data)> _pool = new();
        private float _timer = 0f;
        private Camera _cam;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            _cam = Camera.main;
            StartCoroutine(WaitAndRefresh());
        }

        IEnumerator WaitAndRefresh()
        {
            while (GalaxyDatabase.Instance == null || !GalaxyDatabase.Instance.IsReady)
                yield return new WaitForSeconds(0.1f);
            Refresh();
        }

        void Update()
        {
            if (_cam == null) _cam = Camera.main;
            _timer += Time.deltaTime;
            if (_timer >= updateInterval) { _timer = 0f; Refresh(); }
        }

        void Refresh()
        {
            if (GalaxyDatabase.Instance == null || !GalaxyDatabase.Instance.IsReady) return;
            if (_cam == null || galaxyPrefab == null) return;

            foreach (var (obj, _) in _pool)
                if (obj != null) obj.SetActive(false);

            var ori = DeviceOrientationManager.Instance;
            if (ori == null) return;

            float ra = ori.RightAscension;
            float dec = ori.Declination;

            var inView = GalaxyDatabase.Instance.GetInView(ra, dec, fieldOfView);
            VisibleGalaxyCount = inView.Count;

            int idx = 0;
            foreach (var gal in inView)
            {
                Vector3 pos = CalcPos(gal.ra, gal.dec, ra, dec);
                GameObject obj = GetOrCreate(idx);
                idx++;

                obj.SetActive(true);
                obj.transform.position = pos;

                // Galaksi boyutu — mag küçük = büyük
                float t = Mathf.InverseLerp(12f, 3f, gal.mag);
                float scale = Mathf.Lerp(0.04f, 0.22f, t);
                obj.transform.localScale = Vector3.one * scale;

                // Renk tipine göre
                var sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = TypeColor(gal.type);

                // TouchHandler
                var h = obj.GetComponent<StarTouchHandler>();
                if (h != null)
                    h.starData = new StarData
                    {
                        name = gal.DisplayName,
                        ra = gal.ra,
                        dec = gal.dec,
                        mag = gal.mag,
                        description = gal.description
                    };
            }
        }

        Vector3 CalcPos(float ra, float dec, float cRA, float cDec)
        {
            float dRA = Mathf.DeltaAngle(cRA, ra);
            float dDec = Mathf.DeltaAngle(cDec, dec);
            Vector3 dir = _cam.transform.forward
                         + _cam.transform.right * (-dRA / (fieldOfView * 0.5f))
                         + _cam.transform.up * (dDec / (fieldOfView * 0.5f));
            return _cam.transform.position + dir.normalized * starDistance;
        }

        Color TypeColor(string type)
        {
            if (string.IsNullOrEmpty(type)) return Color.white;
            return type switch
            {
                "Gx" => new Color(1.0f, 0.85f, 0.5f),   // sarý-turuncu: galaksi
                "Nb" => new Color(0.6f, 0.9f, 1.0f),    // açýk mavi: nebula
                "GC" => new Color(1.0f, 1.0f, 0.6f),    // sarý: küresel küme
                "OC" => new Color(0.7f, 1.0f, 0.8f),    // açýk yeþil: açýk küme
                _ => Color.white
            };
        }

        GameObject GetOrCreate(int idx)
        {
            if (idx < _pool.Count)
            {
                var (obj, _) = _pool[idx];
                if (obj != null) return obj;
                var no = Instantiate(galaxyPrefab, galaxyContainer);
                _pool[idx] = (no, null);
                return no;
            }
            var n = Instantiate(galaxyPrefab, galaxyContainer);
            _pool.Add((n, null));
            return n;
        }
    }
}