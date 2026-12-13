// Assets/ORION-X/Scripts/StarARManager.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ORIONX
{
    public class StarARManager : MonoBehaviour
    {
        public static StarARManager Instance { get; private set; }

        [Header("Prefab ve Konteyner")]
        public GameObject starPrefab;
        public Transform starContainer;

        [Header("AR Ayarlari")]
        public float starDistance = 8f;
        public float fieldOfView = 60f;
        public float updateInterval = 2f;
        public float crosshairRadiusPx = 80f;

        public int VisibleStarCount { get; private set; } = 0;
        public StarData CrosshairTargetStar { get; private set; } = null;

        private readonly List<(GameObject obj, StarData data)> _pool = new();
        private float _timer = 0f;
        private Camera _cam;

        // EDITORDE gokyuzu simülasyonu icin — Star Container'i kameraya dogru tasir
        [Header("Editor Simulasyon")]
        [Tooltip("Editorde yildizlar gorunmuyor mu? Bu true yapinca kameraya gore konumlanir")]
        public bool editorForceUpdate = true;

        Camera GetCam()
        {
            return Camera.main;
        }
        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            _cam = GetCam();

            if (_cam == null)
                Debug.LogError("[StarARManager] Main Camera bulunamadi! " +
                               "AR Camera'nin Tag'i 'MainCamera' mi?");

            // StarDatabase hazir olana kadar bekle, sonra ilk guncellemeyi yap
            StartCoroutine(WaitAndRefresh());
        }

        IEnumerator WaitAndRefresh()
        {
            while (StarDatabase.Instance == null || !StarDatabase.Instance.IsReady)
                yield return new WaitForSeconds(0.1f);

            // Hemen bir guncelleme yap — ilk yildizlari goster
            RefreshStars();
            Debug.Log("[StarARManager] Ilk yildiz guncelleme yapildi.");
        }

        void Update()
        {
            if (_cam == null) _cam = GetCam();

            _timer += Time.deltaTime;
            if (_timer >= updateInterval)
            {
                _timer = 0f;
                RefreshStars();
            }

            UpdateCrosshairTarget();
        }

        void RefreshStars()
        {
            if (StarDatabase.Instance == null || !StarDatabase.Instance.IsReady) return;
            if (_cam == null) return;
            if (starPrefab == null)
            {
                Debug.LogError("[StarARManager] starPrefab atanmamis!");
                return;
            }

            foreach (var (obj, _) in _pool)
                if (obj != null) obj.SetActive(false);

            var ls = LightSensorManager.Instance;
            var ori = DeviceOrientationManager.Instance;

            if (ls == null || ori == null)
            {
                Debug.LogWarning("[StarARManager] LightSensor veya OrientationManager henuz hazir degil.");
                return;
            }

            float lux = ls.CurrentLux;
            float ra = ori.RightAscension;
            float dec = ori.Declination;

            var hiddenStars = StarDatabase.Instance.GetHiddenStars(ra, dec, fieldOfView, lux);
            VisibleStarCount = hiddenStars.Count;

            int idx = 0;
            foreach (var star in hiddenStars)
            {
                Vector3 worldPos = CalcWorldPos(star, ra, dec);

                GameObject obj;
                if (idx < _pool.Count)
                {
                    var entry = _pool[idx];
                    entry = (entry.obj, star);
                    _pool[idx] = entry;
                    obj = entry.obj;
                    if (obj == null)
                    {
                        obj = Instantiate(starPrefab, starContainer);
                        _pool[idx] = (obj, star);
                    }
                    obj.SetActive(true);
                }
                else
                {
                    obj = Instantiate(starPrefab, starContainer);
                    _pool.Add((obj, star));
                }
                idx++;

                ApplyStar(obj, star, worldPos);

                var handler = obj.GetComponent<StarTouchHandler>();
                if (handler != null) handler.starData = star;
            }

            // TTS
            var brightest = StarDatabase.Instance.GetBrightest(ra, dec, fieldOfView);
            if (brightest != null) TTSManager.Instance.SpeakStar(brightest);
        }

        void UpdateCrosshairTarget()
        {
            if (_cam == null) return;

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float bestDist = float.MaxValue;
            StarData bestStar = null;

            foreach (var (obj, data) in _pool)
            {
                if (obj == null || !obj.activeSelf) continue;
                Vector3 sp = _cam.WorldToScreenPoint(obj.transform.position);
                if (sp.z < 0f) continue;

                float dist = Vector2.Distance(center, new Vector2(sp.x, sp.y));
                if (dist < bestDist) { bestDist = dist; bestStar = data; }
            }

            CrosshairTargetStar = bestDist <= crosshairRadiusPx ? bestStar : null;
        }

        Vector3 CalcWorldPos(StarData star, float cRA, float cDec)
        {
            float dRA = Mathf.DeltaAngle(cRA, star.ra);
            float dDec = Mathf.DeltaAngle(cDec, star.dec);

            Vector3 dir = _cam.transform.forward
                        + _cam.transform.right * (-dRA / (fieldOfView * 0.5f))
                        + _cam.transform.up * (dDec / (fieldOfView * 0.5f));

            return _cam.transform.position + dir.normalized * starDistance;
        }

        void ApplyStar(GameObject obj, StarData star, Vector3 pos)
        {
            obj.transform.position = pos;
            float t = Mathf.InverseLerp(7f, -2f, star.mag);
            float scale = Mathf.Lerp(0.04f, 0.18f, t);
            obj.transform.localScale = Vector3.one * scale;

            var sr = obj.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = SpectColor(star.spect);
        }

        Color SpectColor(string s)
        {
            if (string.IsNullOrEmpty(s)) return Color.white;
            return s[0] switch
            {
                'O' => new Color(0.60f, 0.70f, 1.00f),
                'B' => new Color(0.75f, 0.85f, 1.00f),
                'A' => Color.white,
                'F' => new Color(1.00f, 1.00f, 0.90f),
                'G' => new Color(1.00f, 1.00f, 0.50f),
                'K' => new Color(1.00f, 0.70f, 0.30f),
                'M' => new Color(1.00f, 0.35f, 0.20f),
                _ => Color.white,
            };
        }
    }
}