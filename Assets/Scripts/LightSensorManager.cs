// Assets/Scripts/LightSensorManager.cs
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ORIONX
{
    public class LightSensorManager : MonoBehaviour
    {
        public static LightSensorManager Instance { get; private set; }

        public float CurrentLux { get; private set; } = 1f;
        public float LimitingMag { get; private set; } = 5f;
        public string PollutionLabel { get; private set; } = "Olcuyor...";
        public Color PollutionColor { get; private set; } = Color.white;

        [Header("AR Kamera (AR Session Origin > AR Camera uzerindeki ARCameraManager)")]
        public ARCameraManager cameraManager;

        [Header("Kalibrasyon")]
        [Tooltip("Okunan degeri lux'e yaklastirmak icin carpan. Bir lux olcer uygulamayla karsilastirip ayarla.")]
        public float lumensToLux = 1f;
        [Range(0.05f, 1f)]
        [Tooltip("Dusuk = daha yumusak, yavas degisir")]
        public float smoothing = 0.3f;
        public float updateInterval = 2f;

        [Header("Editor Test / Yedek Deger")]
        [Range(0.01f, 50000f)]
        public float simulatedLux = 50f;

        private float _arLux;
        private bool _hasArReading = false;
        private float _smoothed = -1f;
        private float _timer = 0f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            Refresh();
        }

        void OnEnable()
        {
            if (cameraManager == null) return;
            cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity;
            cameraManager.frameReceived += OnFrame;
        }

        void OnDisable()
        {
            if (cameraManager != null)
                cameraManager.frameReceived -= OnFrame;
        }

        void OnFrame(ARCameraFrameEventArgs args)
        {
            var le = args.lightEstimation;

            // ARKit (iPhone): averageIntensityInLumens
            if (le.averageIntensityInLumens.HasValue)
            {
                _arLux = le.averageIntensityInLumens.Value * lumensToLux;
            }
            // ARCore (Android): averageBrightness 0..1 -> yaklasik 1..10000
            else if (le.averageBrightness.HasValue)
            {
                _arLux = Mathf.Pow(10f, le.averageBrightness.Value * 4f) * lumensToLux;
            }
            else return;

            _hasArReading = true;
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < updateInterval) return;
            _timer = 0f;
            Refresh();
        }

        void Refresh()
        {
#if UNITY_EDITOR
            CurrentLux = simulatedLux;
#else
            if (_hasArReading)
            {
                _smoothed  = _smoothed < 0f ? _arLux : Mathf.Lerp(_smoothed, _arLux, smoothing);
                CurrentLux = _smoothed;
            }
            else
            {
                CurrentLux = simulatedLux;
            }
#endif
            LimitingMag = StarData.CalculateLimitingMagnitude(CurrentLux);
            PollutionLabel = GetLabel(CurrentLux);
            PollutionColor = GetColor(CurrentLux);
        }

        string GetLabel(float lux)
        {
            if (lux < 1f) return "Karanlik Gokyuzu";
            if (lux < 5f) return "Kirsal";
            if (lux < 20f) return "Banliyö";
            if (lux < 100f) return "Sehir";
            if (lux < 500f) return "Sehir Merkezi";
            return "Cok Kirli";
        }

        Color GetColor(float lux)
        {
            if (lux < 1f) return new Color(0.29f, 0.87f, 0.50f);
            if (lux < 20f) return new Color(1.00f, 0.92f, 0.23f);
            if (lux < 100f) return new Color(1.00f, 0.60f, 0.20f);
            return new Color(0.95f, 0.30f, 0.30f);
        }
    }
}