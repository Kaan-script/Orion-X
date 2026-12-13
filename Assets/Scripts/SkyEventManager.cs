// Assets/ORION-X/Scripts/SkyEventManager.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ORIONX
{
    public class SkyEvent
    {
        public string title;
        public string description;
        public string time;
        public Color color;
    }

    public class SkyEventManager : MonoBehaviour
    {
        public static SkyEventManager Instance { get; private set; }

        [Header("UI")]
        public GameObject eventPanel;
        public Button eventButton;
        public Button closeButton;
        public Transform eventContainer;
        public TextMeshProUGUI dateText;

        private const float CARD_H = 110f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            FixVLG(eventContainer);
            eventPanel.SetActive(false);
            eventButton.onClick.AddListener(OpenPanel);
            closeButton.onClick.AddListener(() => eventPanel.SetActive(false));
        }

        void FixVLG(Transform container)
        {
            if (container == null) return;

            var vlg = container.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = container.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 6, 6);
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;   // ZORLA FALSE
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = container.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = container.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        void OpenPanel()
        {
            eventPanel.SetActive(true);
            FixVLG(eventContainer);
            PopulateEvents();
        }

        void PopulateEvents()
        {
            if (eventContainer != null)
                foreach (Transform c in eventContainer)
                    Destroy(c.gameObject);

            if (dateText != null)
                dateText.text = DateTime.Now.ToString("dd MMMM yyyy");

            foreach (var ev in CalculateEvents())
                CreateCard(ev);
        }

        List<SkyEvent> CalculateEvents()
        {
            var list = new List<SkyEvent>();
            var now = DateTime.UtcNow;

            // Ay evresi
            list.Add(new SkyEvent
            {
                title = "Ay Evresi: " + GetMoonPhaseName(),
                description = GetMoonPhaseDesc(),
                time = "Tum gece",
                color = new Color(0.9f, 0.9f, 0.6f)
            });

            // Görünen gezegenler
            if (SolarSystemManager.Instance != null)
                foreach (var p in SolarSystemManager.Instance.Planets)
                    if (p.mag < 2f)
                        list.Add(new SkyEvent
                        {
                            title = p.name + " Gokyuzunde",
                            description = $"Gorunen kadir {p.mag:F1}. " +
                                          "AR modunda konumunu bul.",
                            time = "Gece boyunca",
                            color = new Color(1f, 0.75f, 0.35f)
                        });

            // Meteor yağmuru
            var meteor = GetActiveMeteorShower(now);
            if (meteor != null) list.Add(meteor);

            // Mevsim
            list.Add(new SkyEvent
            {
                title = GetSeasonName() + " Gokyuzu",
                description = GetSeasonStars(),
                time = "Tum gece",
                color = new Color(0.35f, 0.75f, 1f)
            });

            return list;
        }

        void CreateCard(SkyEvent ev)
        {
            var go = new GameObject("Card");
            go.transform.SetParent(eventContainer, false);

            // Yükseklik — doğrudan RectTransform'dan ver
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, CARD_H);

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = CARD_H;
            le.preferredHeight = CARD_H;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.10f, 0.12f, 0.24f, 0.96f);

            // Sol şerit
            {
                var s = new GameObject("Strip");
                s.transform.SetParent(go.transform, false);
                var srt = s.AddComponent<RectTransform>();
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = new Vector2(0f, 1f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = new Vector2(7f, 0f);
                s.AddComponent<Image>().color = ev.color;
            }

            // Başlık — üst %50
            {
                var tgo = new GameObject("Title");
                tgo.transform.SetParent(go.transform, false);
                var trt = tgo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.50f);
                trt.anchorMax = new Vector2(0.76f, 1f);
                trt.offsetMin = new Vector2(16f, 6f);
                trt.offsetMax = new Vector2(-6f, -6f);
                var tmp = tgo.AddComponent<TextMeshProUGUI>();
                tmp.text = ev.title;
                tmp.fontSize = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0.95f, 0.97f, 1f);
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }

            // Açıklama — alt %52
            {
                var dgo = new GameObject("Desc");
                dgo.transform.SetParent(go.transform, false);
                var drt = dgo.AddComponent<RectTransform>();
                drt.anchorMin = new Vector2(0f, 0f);
                drt.anchorMax = new Vector2(0.76f, 0.52f);
                drt.offsetMin = new Vector2(16f, 6f);
                drt.offsetMax = new Vector2(-6f, -4f);
                var tmp = dgo.AddComponent<TextMeshProUGUI>();
                tmp.text = ev.description;
                tmp.fontSize = 16f;
                tmp.color = new Color(0.62f, 0.72f, 0.88f);
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.enableWordWrapping = true;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }

            // Saat — sağ
            {
                var tgo = new GameObject("Time");
                tgo.transform.SetParent(go.transform, false);
                var trt = tgo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.76f, 0f);
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(4f, 8f);
                trt.offsetMax = new Vector2(-10f, -8f);
                var tmp = tgo.AddComponent<TextMeshProUGUI>();
                tmp.text = ev.time;
                tmp.fontSize = 14f;
                tmp.color = new Color(0.35f, 0.72f, 0.48f);
                tmp.alignment = TextAlignmentOptions.MidlineRight;
                tmp.enableWordWrapping = true;
            }

            // Ayırıcı
            {
                var dgo = new GameObject("Div");
                dgo.transform.SetParent(go.transform, false);
                var drt = dgo.AddComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.02f, 0f);
                drt.anchorMax = new Vector2(0.98f, 0f);
                drt.sizeDelta = new Vector2(0f, 1f);
                drt.anchoredPosition = Vector2.zero;
                dgo.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
            }
        }

        // ── Yardımcı metodlar ─────────────────────────────────────────

        float GetMoonPhase()
        {
            var now = DateTime.UtcNow;
            double jd = (now - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
            return (float)((jd % 29.53059) / 29.53059);
        }

        string GetMoonPhaseName()
        {
            float p = GetMoonPhase();
            if (p < 0.03f || p > 0.97f) return "Yeni Ay";
            if (p < 0.22f) return "Hilal (Artiyor)";
            if (p < 0.28f) return "Ilk Dordun";
            if (p < 0.47f) return "Dolunaya Yakin";
            if (p < 0.53f) return "Dolunay";
            if (p < 0.72f) return "Son Dordune Yakin";
            if (p < 0.78f) return "Son Dordun";
            return "Hilal (Azaliyor)";
        }

        string GetMoonPhaseDesc()
        {
            float p = GetMoonPhase();
            if (p < 0.03f || p > 0.97f)
                return "Yeni ay - gokyuzu en karanlik! Yildiz gozlemi icin ideal.";
            if (p > 0.47f && p < 0.53f)
                return "Dolunay - ay cok parlak, zayif yildizlar gormek zor.";
            if (p < 0.28f || p > 0.72f)
                return "Yari ay - gece icinde iyi gozlem yapilabilir.";
            return "Ceyrek ay - kismi gozlem kosullari mevcut.";
        }

        SkyEvent GetActiveMeteorShower(DateTime now)
        {
            int m = now.Month, d = now.Day;
            if ((m == 7 && d >= 17) || (m == 8 && d <= 24))
                return new SkyEvent
                {
                    title = "Perseid Meteor Yagmuru",
                    description = "Saatte 100+ meteor. Perseus burcuna bak.",
                    time = "22:00 - 04:00",
                    color = new Color(1f, 0.6f, 0.2f)
                };
            if (m == 12 && d >= 4 && d <= 17)
                return new SkyEvent
                {
                    title = "Geminid Meteor Yagmuru",
                    description = "Saatte 120+ meteor. Yilin en guzel yagmuru.",
                    time = "21:00 - 03:00",
                    color = new Color(1f, 0.6f, 0.2f)
                };
            if (m == 11 && d >= 15 && d <= 20)
                return new SkyEvent
                {
                    title = "Leonid Meteor Yagmuru",
                    description = "Aslan burcundan saatte 10-20 meteor.",
                    time = "01:00 - 05:00",
                    color = new Color(1f, 0.6f, 0.2f)
                };
            if ((m == 4 && d >= 19) || (m == 5 && d <= 28))
                return new SkyEvent
                {
                    title = "Eta Aquarid Meteor Yagmuru",
                    description = "Halley'in izinde saatte 50+ meteor.",
                    time = "02:00 - gun dogumu",
                    color = new Color(1f, 0.6f, 0.2f)
                };
            return null;
        }

        string GetSeasonName()
        {
            int m = DateTime.Now.Month;
            if (m >= 3 && m <= 5) return "Ilkbahar";
            if (m >= 6 && m <= 8) return "Yaz";
            if (m >= 9 && m <= 11) return "Sonbahar";
            return "Kis";
        }

        string GetSeasonStars()
        {
            int m = DateTime.Now.Month;
            if (m >= 3 && m <= 5)
                return "Leo, Virgo, Bootes yukseliyor. Regulus ve Spica parlak.";
            if (m >= 6 && m <= 8)
                return "Yaz Ucgeni: Vega, Altair, Deneb. Samanyolu en parlak.";
            if (m >= 9 && m <= 11)
                return "Pegasus, Andromeda, Perseus. M31 gozlemi icin ideal.";
            return "Orion, Taurus, Gemini. Kis gokyuzunun en parlak yildizlari.";
        }
    }
}