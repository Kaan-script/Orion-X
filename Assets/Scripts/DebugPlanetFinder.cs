// Assets/ORION-X/Scripts/DebugPlanetFinder.cs
// Sadece gelistirme sirasinda kullan, build'e dahil etme.
// ORION-X Manager'a ekle, gezegenleri bulduktan sonra kaldir.
using System.Collections;
using UnityEngine;

namespace ORIONX
{
    public class DebugPlanetFinder : MonoBehaviour
    {
        [Header("Kac saniyede bir yazsin")]
        public float interval = 3f;

        void Start()
        {
            StartCoroutine(PrintLoop());
        }

        IEnumerator PrintLoop()
        {
            // Sistemlerin hazir olmasini bekle
            while (SolarSystemManager.Instance == null ||
                   SolarSystemManager.Instance.Planets.Count == 0 ||
                   DeviceOrientationManager.Instance == null)
                yield return new WaitForSeconds(0.5f);

            while (true)
            {
                yield return new WaitForSeconds(interval);
                PrintPlanets();
            }
        }

        void PrintPlanet()
        {
            var solar = SolarSystemManager.Instance;
            var ori = DeviceOrientationManager.Instance;

            Debug.Log("━━━ GEZEGEN KONUMLARI (Editör) ━━━");

            foreach (var p in solar.Planets)
            {
                // Gezegenden kameranin mevcut yonune acısal mesafe
                float dRA = Mathf.DeltaAngle(ori.RightAscension, p.ra);
                float dDec = Mathf.DeltaAngle(ori.Declination, p.dec);

                // Ekrana gelmesi icin Editor Heading/Altitude'u ne yapmaliyiz
                // Mevcut Heading ve Altitude + delta
                float targetHeading = ori.HeadingDegrees - dRA;
                float targetAltitude = ori.AltitudeDegrees + dDec;

                // 0-360 araligina getir
                targetHeading = (targetHeading + 360f) % 360f;
                targetAltitude = Mathf.Clamp(targetAltitude, -90f, 90f);

                Debug.Log($"🪐 {p.name,-10} | " +
                          $"Editor Heading: {targetHeading:F1}  " +
                          $"Editor Altitude: {targetAltitude:F1}  | " +
                          $"RA: {p.ra:F1}  Dec: {p.dec:F1}  Mag: {p.mag:F1}");
            }

            Debug.Log($"(Mevcut kamera: Heading={ori.HeadingDegrees:F1} " +
                      $"Altitude={ori.AltitudeDegrees:F1})");
        }

        // PrintLoop'ta PrintPlanet yerine bunu cagir
        void PrintPlanets() => PrintPlanet();
    }
}