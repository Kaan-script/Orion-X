// Assets/ORION-X/Scripts/UIManager.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ORIONX
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("━━ PANELLER ━━")]
        public GameObject loadingPanel;
        public GameObject mainHUD;
        public GameObject starInfoPanel;
        public GameObject settingsPanel;

        [Header("━━ LOADING ━━")]
        public TextMeshProUGUI loadingStatusText;

        [Header("━━ TOP BAR ━━")]
        public Button settingsButton;
        public Button helpButton;

        [Header("━━ NİŞANGAH ━━")]
        public TextMeshProUGUI crosshairNameText;
        public Button detailsButton;
        public TextMeshProUGUI detailsButtonText;

        [Header("━━ COMPASS ROW ━━")]
        public TextMeshProUGUI azimutText;
        public TextMeshProUGUI altitudeText;
        public TextMeshProUGUI cardinalText;

        [Header("━━ INFO ROW ━━")]
        public Image luxDot;
        public TextMeshProUGUI luxText;
        public TextMeshProUGUI pollutionText;
        public TextMeshProUGUI starCountText;

        [Header("━━ STAR INFO PANEL ━━")]
        public TextMeshProUGUI starNameText;
        public TextMeshProUGUI starDescText;
        public TextMeshProUGUI starMagText;
        public Button starInfoCloseBtn;

        [Header("━━ SETTINGS ━━")]
        public Toggle ttsToggle;
        public Button settingsCloseBtn;
        public Slider editorLuxSlider;
        public TextMeshProUGUI editorLuxLabel;

        private bool _ready = false;
        private StarData _lastTarget = null;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            // Baslangiç durumu
            loadingPanel.SetActive(true);
            mainHUD.SetActive(false);
            starInfoPanel.SetActive(false);
            settingsPanel.SetActive(false);
            detailsButton.gameObject.SetActive(false);

            if (crosshairNameText != null) crosshairNameText.enabled = false;

            // Butonlar
            settingsButton.onClick.AddListener(OpenSettings);
            settingsCloseBtn.onClick.AddListener(CloseSettings);
            starInfoCloseBtn.onClick.AddListener(CloseStarInfo);

            detailsButton.onClick.AddListener(() =>
            {
                var target = StarARManager.Instance.CrosshairTargetStar;
                if (target != null) ShowStarInfo(target);
            });

            helpButton.onClick.AddListener(() => ShowStarInfo(new StarData
            {
                name = "Nasil Kullanilir?",
                description = "Telefonu gokyuzune dogrul. Isik kirliligi nedeniyle " +
                              "gorulemeyen yildizlar AR ile belirir. Nisangahi yildiza " +
                              "getir, Detaylar butonuna bas.",
                mag = 0f
            }));

            ttsToggle.onValueChanged.AddListener(v => {
                if (TTSManager.Instance != null && TTSManager.Instance.AutoSpeak != v)
                    TTSManager.Instance.Toggle();
            });

#if UNITY_EDITOR
            editorLuxSlider.onValueChanged.AddListener(v => {
                if (LightSensorManager.Instance != null)
                    LightSensorManager.Instance.simulatedLux = v;
                if (editorLuxLabel != null) editorLuxLabel.text = $"Lux: {v:F1}";
            });
#else
            editorLuxSlider.gameObject.SetActive(false);
            editorLuxLabel.gameObject.SetActive(false);
#endif
        }

        // BootManager cagirır
        public void SetReady()
        {
            _ready = true;
            loadingPanel.SetActive(false);
            mainHUD.SetActive(true);
            Debug.Log("[UIManager] MainHUD acildi.");
        }

        public void SetLoadingText(string msg)
        {
            if (loadingStatusText != null) loadingStatusText.text = msg;
            Debug.Log($"[Boot] {msg}");  // konsola da yaz, takip etmek icin
        }

        void Update()
        {
            if (!_ready) return;
            UpdateCompassRow();
            UpdateInfoRow();
            UpdateCrosshairUI();
        }

        // ── Compass Row ──────────────────────────────────────────────
        void UpdateCompassRow()
        {
            var ori = DeviceOrientationManager.Instance;
            if (ori == null) return;

            if (azimutText != null) azimutText.text = $"Az: {ori.HeadingDegrees:F0}°";
            if (altitudeText != null) altitudeText.text = $"Alt: {ori.AltitudeDegrees:F0}°";
            if (cardinalText != null) cardinalText.text = Cardinal(ori.HeadingDegrees);
        }

        string Cardinal(float deg)
        {
            string[] d = { "K", "KD", "D", "GD", "G", "GB", "B", "KB" };
            return d[Mathf.RoundToInt(deg / 45f) % 8];
        }

        // ── Info Row ─────────────────────────────────────────────────
        void UpdateInfoRow()
        {
            var ls = LightSensorManager.Instance;
            var ar = StarARManager.Instance;
            if (ls == null || ar == null) return;

            if (luxText != null) luxText.text = $"{ls.CurrentLux:F1} lux";
            if (pollutionText != null) pollutionText.text = ls.PollutionLabel;
            if (luxDot != null) luxDot.color = ls.PollutionColor;
            if (starCountText != null) starCountText.text = $"{ar.VisibleStarCount} yildiz";
        }

        // ── Crosshair ────────────────────────────────────────────────
        void UpdateCrosshairUI()
        {
            var ar = StarARManager.Instance;
            if (ar == null) return;

            StarData target = ar.CrosshairTargetStar;
            if (target == _lastTarget) return;
            _lastTarget = target;

            if (target != null)
            {
                if (crosshairNameText != null)
                {
                    crosshairNameText.text = target.name;
                    crosshairNameText.enabled = true;
                }
                if (detailsButton != null)
                {
                    detailsButton.gameObject.SetActive(true);
                    if (detailsButtonText != null)
                        detailsButtonText.text = $"Detaylar  •  {target.name}";
                }
            }
            else
            {
                if (crosshairNameText != null) crosshairNameText.enabled = false;
                detailsButton.gameObject.SetActive(false);
            }
        }

        // ── Star Info Panel ──────────────────────────────────────────
        public void ShowStarInfo(StarData star)
        {
            if (star == null) return;
            starInfoPanel.SetActive(true);
            if (starNameText != null) starNameText.text = star.name;
            if (starDescText != null) starDescText.text = star.description;
            if (starMagText != null) starMagText.text = star.mag != 0f ? $"Kadir: {star.mag:F2}" : "";
            TTSManager.Instance.Speak(star.description);
        }

        public void CloseStarInfo() => starInfoPanel.SetActive(false);
        public void OpenSettings() => settingsPanel.SetActive(true);
        public void CloseSettings() => settingsPanel.SetActive(false);
    }
}