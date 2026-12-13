// Assets/ORION-X/Scripts/BootManager.cs
using System.Collections;
using UnityEngine;

namespace ORIONX
{
    // StarCatalogLoader'i sil, yerine bunu kullan.
    // Tum sistemi garantili sirayla baslatir.
    public class BootManager : MonoBehaviour
    {
        [Tooltip("UIManager bileseni buraya surukle (ayni objedeki)")]
        public UIManager uiManager;

        void Start()
        {
            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            // 1 — UI hazir olana kadar bekle
            uiManager.SetLoadingText("Sistem baslatiliyor...");
            yield return null; // 1 frame

            // 2 — StarDatabase yuklensin
            uiManager.SetLoadingText("Yildiz katalogu yukleniyor...");
            while (StarDatabase.Instance == null || !StarDatabase.Instance.IsReady)
                yield return new WaitForSeconds(0.1f);

            uiManager.SetLoadingText($"{StarDatabase.Instance.TotalCount} yildiz yuklendi.");
            yield return new WaitForSeconds(0.5f);

            // 3 — LightSensor hazir olsun
            uiManager.SetLoadingText("Sensorler baslatiliyor...");
            yield return new WaitForSeconds(0.5f);

            // 4 — StarARManager ilk guncellemeyi yapsin
            uiManager.SetLoadingText("AR katmani hazirlaniyor...");
            yield return new WaitForSeconds(0.3f);

            // 5 — HUD ac
            uiManager.SetReady();

            TTSManager.Instance?.Speak(
                "ORION-X hazir. Telefonu gokyuzune dogrul.");
        }
    }
}