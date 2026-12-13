// Assets/ORION-X/Scripts/DeviceOrientationManager.cs
using System.Collections;
using UnityEngine;

namespace ORIONX
{
    public class DeviceOrientationManager : MonoBehaviour
    {
        public static DeviceOrientationManager Instance { get; private set; }

        public float HeadingDegrees { get; private set; } = 0f;
        public float AltitudeDegrees { get; private set; } = 45f;
        public float RightAscension { get; private set; } = 0f;
        public float Declination { get; private set; } = 0f;
        public float Latitude { get; private set; } = 36.88f;
        public float Longitude { get; private set; } = 30.70f;

        [Header("Editor Simulasyon")]
        [Range(0f, 360f)] public float editorHeading = 100f;
        [Range(-90f, 90f)] public float editorAltitude = 40f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            // Awake'de bir kez hesapla
            HeadingDegrees = editorHeading;
            AltitudeDegrees = editorAltitude;
            CalcSkyCoords();
        }

        void Start()
        {
            StartCoroutine(InitSensors());
            StartCoroutine(RequestGPS());
        }

        IEnumerator InitSensors()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Input.gyro.enabled    = true;
            Input.compass.enabled = true;
#endif
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator RequestGPS()
        {
            if (!Input.location.isEnabledByUser) yield break;
            Input.location.Start(10f, 5f);
            int t = 20;
            while (Input.location.status == LocationServiceStatus.Initializing && t-- > 0)
                yield return new WaitForSeconds(1f);
            if (Input.location.status == LocationServiceStatus.Running)
            {
                Latitude = Input.location.lastData.latitude;
                Longitude = Input.location.lastData.longitude;
            }
        }

        void Update()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            HeadingDegrees = Input.compass.trueHeading;
            if (SystemInfo.supportsGyroscope)
            {
                var att   = Input.gyro.attitude;
                var world = new Quaternion(att.x,att.y,-att.z,-att.w);
                float x   = world.eulerAngles.x;
                AltitudeDegrees = x > 180f ? x - 360f : x;
            }
#else
            // Editörde Inspector kaydýrýcýlarý gerçek zamanlý takip et
            HeadingDegrees = editorHeading;
            AltitudeDegrees = editorAltitude;
#endif
            CalcSkyCoords();
        }

        void CalcSkyCoords()
        {
            float lst = LST();
            float az = HeadingDegrees * Mathf.Deg2Rad;
            float alt = AltitudeDegrees * Mathf.Deg2Rad;
            float lat = Latitude * Mathf.Deg2Rad;

            float sinDec = Mathf.Sin(alt) * Mathf.Sin(lat) + Mathf.Cos(alt) * Mathf.Cos(lat) * Mathf.Cos(az);
            float decRad = Mathf.Asin(Mathf.Clamp(sinDec, -1f, 1f));
            Declination = decRad * Mathf.Rad2Deg;

            float cosHA = (Mathf.Sin(alt) - Mathf.Sin(lat) * sinDec)
                        / (Mathf.Cos(lat) * Mathf.Cos(decRad) + 0.0001f);
            float ha = Mathf.Acos(Mathf.Clamp(cosHA, -1f, 1f)) * Mathf.Rad2Deg;
            if (Mathf.Sin(az) > 0f) ha = 360f - ha;

            RightAscension = (lst - ha + 360f) % 360f;
        }

        float LST()
        {
            var now = System.DateTime.UtcNow;
            double jd = 367.0 * now.Year
                - System.Math.Floor(7.0 * (now.Year + System.Math.Floor((now.Month + 9.0) / 12.0)) / 4.0)
                + System.Math.Floor(275.0 * now.Month / 9.0)
                + now.Day + 1721013.5
                + (now.Hour + now.Minute / 60.0 + now.Second / 3600.0) / 24.0;
            double d = jd - 2451545.0;
            double gmst = 280.46061837 + 360.98564736629 * d;
            return (float)((gmst + Longitude + 36000.0) % 360.0);
        }
    }
}