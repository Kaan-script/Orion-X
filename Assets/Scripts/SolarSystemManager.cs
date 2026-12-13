// Assets/ORION-X/Scripts/SolarSystemManager.cs
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ORIONX
{
    // Bir gezegenin anlık verisi
    [System.Serializable]
    public class PlanetData
    {
        public string name;
        public float ra;          // derece
        public float dec;         // derece
        public float mag;         // görünür kadir
        public string description;
        public Color color;
        public float sizeMult;    // yıldıza göre boyut carpanı (1=normal, 2=2x büyük)
    }

    public class SolarSystemManager : MonoBehaviour
    {
        public static SolarSystemManager Instance { get; private set; }

        // Diger scriptler buradan okur
        public List<PlanetData> Planets { get; private set; } = new();

        [Header("Guncelleme (sn) — gezegenler yavas hareket eder")]
        public float updateInterval = 60f;

        private float _timer = 0f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            Calculate();
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= updateInterval)
            {
                _timer = 0f;
                Calculate();
            }
        }

        // Tum gezegenleri hesapla
        void Calculate()
        {
            Planets.Clear();
            double jd = JulianDate(DateTime.UtcNow);

            Planets.Add(CalcMercury(jd));
            Planets.Add(CalcVenus(jd));
            Planets.Add(CalcMars(jd));
            Planets.Add(CalcJupiter(jd));
            Planets.Add(CalcSaturn(jd));
        }

        // ── Julian Date ────────────────────────────────────────────────
        double JulianDate(DateTime dt)
        {
            int y = dt.Year, m = dt.Month, d = dt.Day;
            double h = dt.Hour + dt.Minute / 60.0 + dt.Second / 3600.0;
            if (m <= 2) { y--; m += 12; }
            int A = y / 100;
            int B = 2 - A + A / 4;
            return Math.Floor(365.25 * (y + 4716))
                 + Math.Floor(30.6001 * (m + 1))
                 + d + h / 24.0 + B - 1524.5;
        }

        // J2000'den itibaren Julian yuzyil
        double T(double jd) => (jd - 2451545.0) / 36525.0;

        // Dereceyi 0-360 araligina getir
        double Rev(double x) => x - Math.Floor(x / 360.0) * 360.0;

        // Derece sin/cos
        double Sind(double d) => Math.Sin(d * Math.PI / 180.0);
        double Cosd(double d) => Math.Cos(d * Math.PI / 180.0);

        // Eliptik koordinatlardan RA/Dec hesapla (derece cinsinden)
        // L=ekliptik boylam, B=ekliptik enlem, R=AU
        (float ra, float dec) EclipticToEquatorial(double L, double B, double jd)
        {
            double t = T(jd);
            double eps = 23.439291111 - 0.013004167 * t; // ekliptik egiklik

            double sinL = Sind(L);
            double cosL = Cosd(L);
            double sinB = Sind(B);
            double cosB = Cosd(B);
            double sinEps = Sind(eps);
            double cosEps = Cosd(eps);

            double x = cosB * cosL;
            double y = cosB * sinL * cosEps - sinB * sinEps;
            double z = cosB * sinL * sinEps + sinB * cosEps;

            double ra = Math.Atan2(y, x) * 180.0 / Math.PI;
            double dec = Math.Asin(z) * 180.0 / Math.PI;

            if (ra < 0) ra += 360.0;
            return ((float)ra, (float)dec);
        }

        // ── MERKÜR ────────────────────────────────────────────────────
        PlanetData CalcMercury(double jd)
        {
            double t = T(jd);
            double L = Rev(252.250906 + 149474.0722491 * t);
            double a = 0.387098310;
            double e = 0.20563175 + 0.000020407 * t;
            double i = 7.004986 - 0.0018215 * t;
            double O = Rev(48.330893 - 0.1254229 * t);
            double w = Rev(77.456119 + 0.1588643 * t);
            double M = Rev(L - w);

            double E = SolveKepler(M, e);
            double v = 2.0 * Math.Atan2(
                Math.Sqrt(1 + e) * Math.Sin(E * Math.PI / 360.0),
                Math.Sqrt(1 - e) * Math.Cos(E * Math.PI / 360.0)) * 180.0 / Math.PI;

            double r = a * (1 - e * Math.Cos(E * Math.PI / 180.0));
            double Lh = Rev(v + w);

            double xh = r * (Cosd(O) * Cosd(Lh - O) - Sind(O) * Sind(Lh - O) * Cosd(i));
            double yh = r * (Sind(O) * Cosd(Lh - O) + Cosd(O) * Sind(Lh - O) * Cosd(i));
            double zh = r * Sind(Lh - O) * Sind(i);

            double lon = Math.Atan2(yh, xh) * 180.0 / Math.PI;
            double lat = Math.Atan2(zh, Math.Sqrt(xh * xh + yh * yh)) * 180.0 / Math.PI;
            if (lon < 0) lon += 360.0;

            var (ra, dec) = EclipticToEquatorial(lon, lat, jd);

            return new PlanetData
            {
                name = "Merkür",
                ra = ra,
                dec = dec,
                mag = 0.0f,
                description = "Merkür — Güneş'e en yakin gezegen. Cok hizli hareket eder, " +
                              "yalnizca sehafak veya alacakaranlikta gorulur.",
                color = new Color(0.75f, 0.72f, 0.65f),
                sizeMult = 1.2f
            };
        }

        // ── VENÜS ─────────────────────────────────────────────────────
        PlanetData CalcVenus(double jd)
        {
            double t = T(jd);
            double L = Rev(181.979801 + 58519.2130302 * t);
            double a = 0.723329820;
            double e = 0.00677192 - 0.000047765 * t;
            double i = 3.394662 - 0.0008568 * t;
            double O = Rev(76.679920 - 0.2780134 * t);
            double w = Rev(131.563703 + 0.0048746 * t);
            double M = Rev(L - w);

            double E = SolveKepler(M, e);
            double v = 2.0 * Math.Atan2(
                Math.Sqrt(1 + e) * Math.Sin(E * Math.PI / 360.0),
                Math.Sqrt(1 - e) * Math.Cos(E * Math.PI / 360.0)) * 180.0 / Math.PI;
            double r = a * (1 - e * Math.Cos(E * Math.PI / 180.0));
            double Lh = Rev(v + w);

            double xh = r * (Cosd(O) * Cosd(Lh - O) - Sind(O) * Sind(Lh - O) * Cosd(i));
            double yh = r * (Sind(O) * Cosd(Lh - O) + Cosd(O) * Sind(Lh - O) * Cosd(i));
            double zh = r * Sind(Lh - O) * Sind(i);

            double lon = Math.Atan2(yh, xh) * 180.0 / Math.PI;
            double lat = Math.Atan2(zh, Math.Sqrt(xh * xh + yh * yh)) * 180.0 / Math.PI;
            if (lon < 0) lon += 360.0;

            var (ra, dec) = EclipticToEquatorial(lon, lat, jd);

            return new PlanetData
            {
                name = "Venüs",
                ra = ra,
                dec = dec,
                mag = -4.0f,
                description = "Venüs — Sabah veya aksam yildizi. Ayin ardindan gokuzunun " +
                              "en parlak cisimidir.",
                color = new Color(1.0f, 0.95f, 0.8f),
                sizeMult = 2.0f
            };
        }

        // ── MARS ──────────────────────────────────────────────────────
        PlanetData CalcMars(double jd)
        {
            double t = T(jd);
            double L = Rev(355.433000 + 19141.6964471 * t);
            double a = 1.523679342;
            double e = 0.09340065 + 0.000090484 * t;
            double i = 1.849726 - 0.0006010 * t;
            double O = Rev(49.558093 - 0.2950250 * t);
            double w = Rev(336.060234 + 0.4439016 * t);
            double M = Rev(L - w);

            double E = SolveKepler(M, e);
            double v = 2.0 * Math.Atan2(
                Math.Sqrt(1 + e) * Math.Sin(E * Math.PI / 360.0),
                Math.Sqrt(1 - e) * Math.Cos(E * Math.PI / 360.0)) * 180.0 / Math.PI;
            double r = a * (1 - e * Math.Cos(E * Math.PI / 180.0));
            double Lh = Rev(v + w);

            double xh = r * (Cosd(O) * Cosd(Lh - O) - Sind(O) * Sind(Lh - O) * Cosd(i));
            double yh = r * (Sind(O) * Cosd(Lh - O) + Cosd(O) * Sind(Lh - O) * Cosd(i));
            double zh = r * Sind(Lh - O) * Sind(i);

            double lon = Math.Atan2(yh, xh) * 180.0 / Math.PI;
            double lat = Math.Atan2(zh, Math.Sqrt(xh * xh + yh * yh)) * 180.0 / Math.PI;
            if (lon < 0) lon += 360.0;

            var (ra, dec) = EclipticToEquatorial(lon, lat, jd);

            return new PlanetData
            {
                name = "Mars",
                ra = ra,
                dec = dec,
                mag = 0.5f,
                description = "Mars — Kizil Gezegen. Demir oksit tozu nedeniyle kirmizi " +
                              "gorunur. Gunes sisteminin en yuksek dagi Olympus Mons burada.",
                color = new Color(1.0f, 0.35f, 0.15f),
                sizeMult = 1.5f
            };
        }

        // ── JÜPITER ───────────────────────────────────────────────────
        PlanetData CalcJupiter(double jd)
        {
            double t = T(jd);
            double L = Rev(34.351519 + 3036.3027748 * t);
            double a = 5.202603209;
            double e = 0.04849793 + 0.000163225 * t;
            double i = 1.303267 - 0.0054965 * t;
            double O = Rev(100.464407 + 1.0209774 * t);
            double w = Rev(14.331207 + 1.6126352 * t);
            double M = Rev(L - w);

            double E = SolveKepler(M, e);
            double v = 2.0 * Math.Atan2(
                Math.Sqrt(1 + e) * Math.Sin(E * Math.PI / 360.0),
                Math.Sqrt(1 - e) * Math.Cos(E * Math.PI / 360.0)) * 180.0 / Math.PI;
            double r = a * (1 - e * Math.Cos(E * Math.PI / 180.0));
            double Lh = Rev(v + w);

            double xh = r * (Cosd(O) * Cosd(Lh - O) - Sind(O) * Sind(Lh - O) * Cosd(i));
            double yh = r * (Sind(O) * Cosd(Lh - O) + Cosd(O) * Sind(Lh - O) * Cosd(i));
            double zh = r * Sind(Lh - O) * Sind(i);

            double lon = Math.Atan2(yh, xh) * 180.0 / Math.PI;
            double lat = Math.Atan2(zh, Math.Sqrt(xh * xh + yh * yh)) * 180.0 / Math.PI;
            if (lon < 0) lon += 360.0;

            var (ra, dec) = EclipticToEquatorial(lon, lat, jd);

            return new PlanetData
            {
                name = "Jüpiter",
                ra = ra,
                dec = dec,
                mag = -2.0f,
                description = "Jüpiter — Gunes sisteminin en buyuk gezegeni. " +
                              "Buyuk Kizil Leke adli firtinayi 300 yildir surdurmektedir.",
                color = new Color(1.0f, 0.85f, 0.65f),
                sizeMult = 2.5f
            };
        }

        // ── SATÜRN ────────────────────────────────────────────────────
        PlanetData CalcSaturn(double jd)
        {
            double t = T(jd);
            double L = Rev(50.077444 + 1223.5110686 * t);
            double a = 9.554909192;
            double e = 0.05554814 - 0.000346641 * t;
            double i = 2.488879 - 0.0037362 * t;
            double O = Rev(113.665503 - 0.2566722 * t);
            double w = Rev(93.057237 + 0.5665415 * t);
            double M = Rev(L - w);

            double E = SolveKepler(M, e);
            double v = 2.0 * Math.Atan2(
                Math.Sqrt(1 + e) * Math.Sin(E * Math.PI / 360.0),
                Math.Sqrt(1 - e) * Math.Cos(E * Math.PI / 360.0)) * 180.0 / Math.PI;
            double r = a * (1 - e * Math.Cos(E * Math.PI / 180.0));
            double Lh = Rev(v + w);

            double xh = r * (Cosd(O) * Cosd(Lh - O) - Sind(O) * Sind(Lh - O) * Cosd(i));
            double yh = r * (Sind(O) * Cosd(Lh - O) + Cosd(O) * Sind(Lh - O) * Cosd(i));
            double zh = r * Sind(Lh - O) * Sind(i);

            double lon = Math.Atan2(yh, xh) * 180.0 / Math.PI;
            double lat = Math.Atan2(zh, Math.Sqrt(xh * xh + yh * yh)) * 180.0 / Math.PI;
            if (lon < 0) lon += 360.0;

            var (ra, dec) = EclipticToEquatorial(lon, lat, jd);

            return new PlanetData
            {
                name = "Satürn",
                ra = ra,
                dec = dec,
                mag = 0.8f,
                description = "Satürn — Halka sistemiyle taninan dev gezegen. " +
                              "Halkalari buzdan ve kayadan olusmaktadir.",
                color = new Color(0.95f, 0.90f, 0.65f),
                sizeMult = 2.2f
            };
        }

        // Kepler denklemini cozmek icin iterasyon (E = M + e*sin(E))
        double SolveKepler(double M, double e)
        {
            double Mrad = M * Math.PI / 180.0;
            double E = Mrad;
            for (int iter = 0; iter < 10; iter++)
                E = E - (E - e * Math.Sin(E) - Mrad) / (1.0 - e * Math.Cos(E));
            return E * 180.0 / Math.PI;
        }
    }
}