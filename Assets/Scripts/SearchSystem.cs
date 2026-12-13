// Assets/ORION-X/Scripts/SearchSystem.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ORIONX
{
    public class SearchSystem : MonoBehaviour
    {
        public static SearchSystem Instance { get; private set; }

        [Header("Arama UI")]
        public GameObject searchPanel;
        public TMP_InputField searchInput;
        public Transform resultsContainer;
        public Button searchButton;
        public Button searchCloseButton;

        [Header("Yon Oku")]
        public RectTransform directionArrow;
        public TextMeshProUGUI directionLabel;
        public Button cancelSearchButton;

        [Header("Ok Yari Capi (px)")]
        public float arrowOrbitRadius = 90f;

        private StarData _target = null;
        private Camera _cam;
        private readonly List<GameObject> _items = new();
        private const float StarDist = 8f;
        private const float FOV = 60f;

        // Item yüksekliği — sabit, değiştirme

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            _cam = Camera.main;

            // VLG'yi zorla doğru ayarla
            FixVLG(resultsContainer);

            searchPanel.SetActive(false);
            directionArrow.gameObject.SetActive(false);
            cancelSearchButton.gameObject.SetActive(false);
            if (directionLabel) directionLabel.gameObject.SetActive(false);

            searchButton.onClick.AddListener(OpenSearch);
            searchCloseButton.onClick.AddListener(CloseSearch);
            cancelSearchButton.onClick.AddListener(CancelSearch);
            searchInput.onValueChanged.AddListener(ShowResults);
        }

        // VLG ayarlarını kod tarafından zorla — Inspector'a güvenme
        void FixVLG(Transform container)
        {
            if (container == null) return;
            var vlg = container.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = container.gameObject.AddComponent<VerticalLayoutGroup>();

            vlg.padding = new RectOffset(0, 0, 4, 4);
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;   // KESİN FALSE — item yüksekliğine dokunma
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = container.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = container.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        void Update()
        {
            if (_cam == null) _cam = Camera.main;
            if (_target != null) UpdateArrow();
        }

        void OpenSearch()
        {
            searchPanel.SetActive(true);
            FixVLG(resultsContainer); // panel açılınca tekrar uygula
            searchInput.ActivateInputField();
            ShowResults("");
        }

        void CloseSearch()
        {
            searchPanel.SetActive(false);
            ClearItems();
        }

        void CancelSearch()
        {
            _target = null;
            directionArrow.gameObject.SetActive(false);
            cancelSearchButton.gameObject.SetActive(false);
            if (directionLabel) directionLabel.gameObject.SetActive(false);
        }

        void ShowResults(string query)
        {
            ClearItems();
            if (resultsContainer == null) { Debug.LogError("resultsContainer NULL!"); return; }
            var list = BuildResults(query.Trim(), 12);
            Debug.Log($"BuildResults döndü: {list.Count} item");
            foreach (var r in list) CreateItem(r);
            Debug.Log($"_items sayısı: {_items.Count}");

            // Container'ın child sayısını da kontrol et
            Debug.Log($"Container child count: {resultsContainer.childCount}");
        }

        void ClearItems()
        {
            foreach (var g in _items) if (g) Destroy(g);
            _items.Clear();
        }

        private const float ITEM_H = 64f;

        void CreateItem(Result r)
        {
            var go = new GameObject("Item");
            go.transform.SetParent(resultsContainer, false);

            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, ITEM_H);

            var le = go.AddComponent<LayoutElement>();
            le.minWidth = 200f;
            le.minHeight = ITEM_H;
            le.preferredHeight = ITEM_H;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.10f, 0.12f, 0.24f, 0.96f);

            var btn = go.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor = Color.clear;
            cols.highlightedColor = new Color(1f, 1f, 1f, 0.10f);
            cols.pressedColor = new Color(1f, 1f, 1f, 0.22f);
            btn.colors = cols;

            AddStrip(go.transform, TypeColor(r.typeLabel));

            // İsim — üst yarı
            AddLabel(go.transform, r.name,
                anchorMin: new Vector2(0.00f, 0.50f),
                anchorMax: new Vector2(0.68f, 1.00f),  // 0.72 → 0.68
                left: 20f, right: 8f, bottom: 2f, top: 4f,  // left artır, right artır
                fontSize: 22f,
                color: new Color(0.95f, 0.97f, 1f),
                bold: true);

            // Tip — alt yarı
            AddLabel(go.transform, r.typeLabel,
                anchorMin: new Vector2(0.00f, 0.00f),
                anchorMax: new Vector2(0.68f, 0.50f),  // 0.72 → 0.68
                left: 20f, right: 8f, bottom: 4f, top: 2f,  // left artır
                fontSize: 17f,
                color: new Color(0.50f, 0.65f, 0.90f),
                bold: false);

            // Magnitude — sağ, ortalı
            if (r.mag < 90f)
                AddLabel(go.transform, $"★ {r.mag:F1}",
                    anchorMin: new Vector2(0.70f, 0.00f),
                    anchorMax: new Vector2(1.00f, 1.00f),
                    left: 2f, right: 10f, bottom: 0f, top: 0f,
                    fontSize: 17f,
                    color: new Color(0.38f, 0.60f, 1f),
                    bold: false,
                    align: TextAlignmentOptions.MidlineRight);

            AddDivider(go.transform);

            var cap = r;
            btn.onClick.AddListener(() => SelectTarget(cap));
            _items.Add(go);
        }

        void AddStrip(Transform parent, Color color)
        {
            var go = new GameObject("Strip");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(5f, 0f);
            go.AddComponent<Image>().color = color;
        }

        // left/right/bottom/top = offsetMin.x, offsetMax.x(negatif), offsetMin.y, offsetMax.y(negatif)
        void AddLabel(Transform parent, string text,
            Vector2 anchorMin, Vector2 anchorMax,
            float left, float right, float bottom, float top,
            float fontSize, Color color, bool bold,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var go = new GameObject("Lbl");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(left, bottom);   // sol, alt kenar iç boşluk
            rt.offsetMax = new Vector2(-right, -top);      // sağ, üst kenar iç boşluk (negatif!)

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.enableWordWrapping = false;
        }

        void AddDivider(Transform parent)
        {
            var go = new GameObject("Div");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0f);
            rt.anchorMax = new Vector2(0.98f, 0f);
            rt.sizeDelta = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0.5f);
            go.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
        }

        Color TypeColor(string t) => t switch
        {
            "Gezegen" => new Color(1.0f, 0.72f, 0.15f),
            "Yildiz" => new Color(0.85f, 0.90f, 1.00f),
            "Galaksi" => new Color(1.0f, 0.55f, 0.15f),
            "Nebula" => new Color(0.25f, 0.80f, 1.00f),
            "Gezegen Nebula" => new Color(0.15f, 0.70f, 0.90f),
            "Kur.Kume" => new Color(1.0f, 1.00f, 0.35f),
            "Ac.Kume" => new Color(0.35f, 1.00f, 0.55f),
            "Galaksi Kumesi" => new Color(1.0f, 0.65f, 0.25f),
            _ => new Color(0.55f, 0.55f, 0.75f)
        };

        // ── Arama mantığı ──────────────────────────────────────────────

        struct Result
        {
            public string name, typeLabel, desc;
            public float ra, dec, mag;
            public StarData data;
        }

        List<Result> BuildResults(string q, int max)
        {
            var list = new List<Result>();
            string ql = q.ToLowerInvariant();

            if (SolarSystemManager.Instance != null)
                foreach (var p in SolarSystemManager.Instance.Planets)
                    if (ql == "" || p.name.ToLowerInvariant().Contains(ql))
                        list.Add(new Result
                        {
                            name = p.name,
                            typeLabel = "Gezegen",
                            ra = p.ra,
                            dec = p.dec,
                            mag = p.mag,
                            desc = p.description,
                            data = new StarData
                            {
                                name = p.name,
                                ra = p.ra,
                                dec = p.dec,
                                mag = p.mag,
                                description = p.description
                            }
                        });

            if (StarDatabase.Instance.IsReady == true)
                foreach (var s in StarDatabase.Instance.SearchByName(ql, max / 2))
                    list.Add(new Result
                    {
                        name = s.name,
                        typeLabel = "Yildiz",
                        ra = s.ra,
                        dec = s.dec,
                        mag = s.mag,
                        desc = s.description,
                        data = s
                    });

            if (GalaxyDatabase.Instance.IsReady == true)
                foreach (var g in GalaxyDatabase.Instance.SearchByName(ql, max / 2))
                {
                    string tl = g.typeTR ?? (g.type switch
                    {
                        "G" or "GPair" or "GTrpl" or "GGroup" => "Galaksi",
                        "GCl" => "Galaksi Kumesi",
                        "OCl" => "Ac.Kume",
                        "PN" => "Gezegen Nebula",
                        "Neb" or "HII" or "Cl+N" or "RfN" or "EmN" or "SNR" => "Nebula",
                        _ => "Derin Uzay"
                    });
                    list.Add(new Result
                    {
                        name = g.DisplayName,
                        typeLabel = tl,
                        ra = g.ra,
                        dec = g.dec,
                        mag = g.mag,
                        desc = g.description,
                        data = new StarData
                        {
                            name = g.DisplayName,
                            ra = g.ra,
                            dec = g.dec,
                            mag = g.mag,
                            description = g.description
                        }
                    });
                }

            list.Sort((a, b) => a.mag.CompareTo(b.mag));
            return list.Take(max).ToList();
        }

        void SelectTarget(Result r)
        {
            _target = r.data;
            CloseSearch();
            directionArrow.gameObject.SetActive(true);
            cancelSearchButton.gameObject.SetActive(true);
            if (directionLabel)
            {
                directionLabel.gameObject.SetActive(true);
                directionLabel.text = _target.name;
            }
        }

        // ── Yön Oku ───────────────────────────────────────────────────

        void UpdateArrow()
        {
            if (directionArrow == null || _target == null || _cam == null) return;
            var ori = DeviceOrientationManager.Instance;
            if (ori == null) return;

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            float dRA = Mathf.DeltaAngle(ori.RightAscension, _target.ra);
            float dDec = Mathf.DeltaAngle(ori.Declination, _target.dec);
            Vector3 dir3D = _cam.transform.forward
                          + _cam.transform.right * (-dRA / (FOV * 0.5f))
                          + _cam.transform.up * (dDec / (FOV * 0.5f));
            Vector3 world = _cam.transform.position + dir3D.normalized * StarDist;
            Vector3 spos = _cam.WorldToScreenPoint(world);

            Vector2 toTarget = spos.z > 0
                ? new Vector2(spos.x, spos.y) - center
                : center - new Vector2(spos.x, spos.y);

            if (toTarget.sqrMagnitude < 1f)
            {
                directionArrow.gameObject.SetActive(false);
                return;
            }

            directionArrow.gameObject.SetActive(true);
            toTarget.Normalize();

            Vector2 arrowPos = center + toTarget * arrowOrbitRadius;
            directionArrow.position = new Vector3(arrowPos.x, arrowPos.y, 0f);
            float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f;
            directionArrow.localRotation = Quaternion.Euler(0f, 0f, angle);

            bool onScreen = spos.z > 0
                         && spos.x > 0 && spos.x < Screen.width
                         && spos.y > 0 && spos.y < Screen.height;
            directionArrow.localScale = onScreen ? Vector3.one * 0.6f : Vector3.one;

            if (directionLabel != null && directionLabel.gameObject.activeSelf)
            {
                Vector2 labelOff = -toTarget * 55f + Vector2.up * 26f;
                directionLabel.rectTransform.position = new Vector3(
                    arrowPos.x + labelOff.x,
                    arrowPos.y + labelOff.y, 0f);
            }
        }

        Vector2 EdgePos(Vector2 c, Vector2 d)
        {
            float m = 70f;
            float hw = Screen.width * 0.5f - m, hh = Screen.height * 0.5f - m;
            float tx = d.x != 0 ? hw / Mathf.Abs(d.x) : float.MaxValue;
            float ty = d.y != 0 ? hh / Mathf.Abs(d.y) : float.MaxValue;
            return c + d * Mathf.Min(tx, ty);
        }
    }
}