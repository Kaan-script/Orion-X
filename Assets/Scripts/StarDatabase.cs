// Assets/ORION-X/Scripts/StarDatabase.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ORIONX
{
    public class StarDatabase : MonoBehaviour
    {
        public static StarDatabase Instance { get; private set; }

        [Header("Katalog CSV")]
        [Tooltip("hygdata_v3.csv dosyasini buraya surukle")]
        public TextAsset catalogCsv;

        private List<StarData> _stars = new();
        public bool IsReady { get; private set; } = false;
        public int TotalCount => _stars.Count;

        // Awake'de Instance'i set et — diger scriptler Start'ta bulsun
        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        // Start'ta CSV oku
        void Start()
        {
            if (catalogCsv != null)
            {
                _stars = ParseCSV(catalogCsv.text);
            }

            if (_stars.Count == 0)
            {
                Debug.LogWarning("[StarDatabase] CSV bos/hatali — yerlesik 10 yildiz kullaniliyor.");
                _stars = BuiltInStars();
            }
            else
            {
                Debug.Log($"[StarDatabase] {_stars.Count} yildiz yuklendi.");
            }

            IsReady = true;
        }

        List<StarData> ParseCSV(string raw)
        {
            // StarDatabase.cs — ParseCSV metodunun başına ekle (for döngüsünden önce):

            var result = new List<StarData>();
            string[] lines = raw.Split('\n');
            if (lines.Length < 2) return result;

            string[] headers = lines[0].Trim().Split(',');

            int iId = Col(headers, "id");
            int iName = Col(headers, "proper");
            int iBf = Col(headers, "bf");
            int iRa = Col(headers, "ra");
            int iDec = Col(headers, "dec");
            int iMag = Col(headers, "mag");
            int iSpect = Col(headers, "spect");
            int iDist = Col(headers, "dist");

            if (iRa < 0 || iDec < 0 || iMag < 0)
            {
                Debug.LogError($"[StarDatabase] Baslik satirinda 'ra/dec/mag' yok: {lines[0]}");
                return result;
            }

            var cult = System.Globalization.CultureInfo.InvariantCulture;
            var style = System.Globalization.NumberStyles.Float;

            Debug.Log("[StarDatabase] CSV Basliklar: " + lines[0]);

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;

                string[] col = line.Split(',');
                int maxIdx = Mathf.Max(iRa, iDec, iMag);
                if (col.Length <= maxIdx) continue;

                if (!float.TryParse(col[iMag], style, cult, out float mag)) continue;
                if (mag > 7.0f) continue;
                if (!float.TryParse(col[iRa], style, cult, out float ra)) continue;
                if (!float.TryParse(col[iDec], style, cult, out float dec)) continue;

                // RA: saat -> derece
                float raDeg = ra * 15f;

                // Isim
                string name = "";
                if (iName >= 0 && iName < col.Length) name = col[iName].Trim();
                if (string.IsNullOrEmpty(name) && iBf >= 0 && iBf < col.Length)
                    name = col[iBf].Trim();

                // Spektral tip (sadece ilk harf)
                string spect = "";
                if (iSpect >= 0 && iSpect < col.Length)
                    spect = col[iSpect].Trim();
                if (spect.Length > 1) spect = spect.Substring(0, 1);

                // Mesafe
                string distStr = "";
                if (iDist >= 0 && iDist < col.Length &&
                    float.TryParse(col[iDist], style, cult, out float dist) && dist < 100000f)
                    distStr = $"{dist:F0} parsek uzaklikta.";

                int id = i;
                if (iId >= 0 && iId < col.Length) int.TryParse(col[iId], out id);

                string displayName = string.IsNullOrEmpty(name) ? $"HYG-{id}" : name;
                string desc = $"{displayName}. Kadir {mag:F1}." +
                              (spect.Length > 0 ? $" Tip {spect}." : "") +
                              (distStr.Length > 0 ? $" {distStr}" : "");

                result.Add(new StarData
                {
                    id = id,
                    name = displayName,
                    ra = raDeg,
                    dec = dec,
                    mag = mag,
                    spect = spect,
                    description = desc
                });
            }

            Debug.Log($"[StarDatabase] CSV parser bitti: {result.Count} yildiz");
            return result;
        }

        int Col(string[] h, string name)
        {
            for (int i = 0; i < h.Length; i++)
                if (h[i].Trim().ToLowerInvariant() == name.ToLowerInvariant()) return i;
            return -1;
        }

        public List<StarData> GetHiddenStars(float cRA, float cDec, float fov, float lux)
        {
            float limitMag = StarData.CalculateLimitingMagnitude(lux);
            float darkLimit = 6.5f;
            return _stars.Where(s =>
            {
                float dRA = Mathf.Abs(s.ra - cRA);
                if (dRA > 180f) dRA = 360f - dRA;
                float dDec = Mathf.Abs(s.dec - cDec);
                bool inFOV = dRA < fov / 2f && dDec < fov / 2f;
                bool hidden = s.mag <= darkLimit && s.mag > limitMag;
                return inFOV && hidden;
            }).ToList();
        }

        public StarData GetBrightest(float cRA, float cDec, float fov)
        {
            return _stars.Where(s => {
                float dRA = Mathf.Abs(s.ra - cRA);
                if (dRA > 180f) dRA = 360f - dRA;
                float dDec = Mathf.Abs(s.dec - cDec);
                return dRA < fov / 2f && dDec < fov / 2f;
            }).OrderBy(s => s.mag).FirstOrDefault();
        }

        // StarDatabase.cs icine ekle — GetBrightest metodunun altina

        // ID ile yildiz bul (ConstellationManager icin)
        public StarData GetById(int id)
        {
            foreach (var s in _stars)
                if (s.id == id) return s;
            return null;
        }

        // StarDatabase.cs — GetById'nin altına ekle

        public StarData GetByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string nl = name.Trim().ToLowerInvariant();

            // Önce tam eşleşme dene
            foreach (var s in _stars)
                if (!string.IsNullOrEmpty(s.name) &&
                    s.name.ToLowerInvariant() == nl)
                    return s;

            // Tam eşleşme yoksa içeren ilki
            foreach (var s in _stars)
                if (!string.IsNullOrEmpty(s.name) &&
                    s.name.ToLowerInvariant().Contains(nl))
                    return s;

            return null;
        }
        // StarDatabase.cs — GetById'nin altına ekle

        public List<StarData> SearchByName(string query, int maxCount)
        {
            if (string.IsNullOrEmpty(query))
            {
                // Boş sorgu — en parlak yıldızları döndür
                return _stars
                    .Where(s => !string.IsNullOrEmpty(s.name) && !s.name.StartsWith("HYG"))
                    .OrderBy(s => s.mag)
                    .Take(maxCount)
                    .ToList();
            }

            string q = query.ToLowerInvariant();
            return _stars
                .Where(s => !string.IsNullOrEmpty(s.name) &&
                            s.name.ToLowerInvariant().Contains(q))
                .OrderBy(s => s.mag)
                .Take(maxCount)
                .ToList();
        }

        List<StarData> BuiltInStars() => new()
        {
            new StarData{id=1, name="Sirius",     ra=101.3f, dec=-16.7f, mag=-1.46f, spect="A",
                description="Gokuzunun en parlak yildizi. 8.6 isik yili uzakta."},
            new StarData{id=2, name="Canopus",    ra=95.9f,  dec=-52.7f, mag=-0.72f, spect="F",
                description="Karina takim yildizinin en parlak yildizi."},
            new StarData{id=3, name="Arcturus",   ra=213.9f, dec=19.2f,  mag=-0.05f, spect="K",
                description="Coban takim yildizinin turuncu devi."},
            new StarData{id=4, name="Vega",       ra=279.2f, dec=38.8f,  mag=0.03f,  spect="A",
                description="Lir takim yildizinin mavi-beyaz yildizi."},
            new StarData{id=5, name="Rigel",      ra=78.6f,  dec=-8.2f,  mag=0.13f,  spect="B",
                description="Orion'un mavi superdevi Rigel."},
            new StarData{id=6, name="Betelgeuse", ra=88.8f,  dec=7.4f,   mag=0.42f,  spect="M",
                description="Orion'un kirmizi superdevi Betelgeuse."},
            new StarData{id=7, name="Aldebaran",  ra=68.9f,  dec=16.5f,  mag=0.87f,  spect="K",
                description="Boga takim yildizinin kirmizi devi."},
            new StarData{id=8, name="Antares",    ra=247.4f, dec=-26.4f, mag=1.09f,  spect="M",
                description="Akrep takim yildizinin kalbi."},
            new StarData{id=9, name="Polaris",    ra=37.9f,  dec=89.3f,  mag=1.98f,  spect="F",
                description="Kutup Yildizi, kuzey yon bulmaya yarar."},
            new StarData{id=10,name="Spica",      ra=201.3f, dec=-11.2f, mag=1.04f,  spect="B",
                description="Basak takim yildizinin cift yildizi."},
        };
    }
}