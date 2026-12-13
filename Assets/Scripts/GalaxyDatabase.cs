// Assets/ORION-X/Scripts/GalaxyDatabase.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ORIONX
{
    [System.Serializable]
    public class GalaxyData
    {
        public string name;
        public string rawName;
        public string type;
        public string typeTR;
        public float ra;
        public float dec;
        public float mag;
        public string constellation;
        public string description;

        public string DisplayName => name;
    }

    [System.Serializable]
    public class GalaxyCatalog
    {
        public List<GalaxyData> objects;
    }

    public class GalaxyDatabase : MonoBehaviour
    {
        public static GalaxyDatabase Instance { get; private set; }

        [Header("Katalog JSON")]
        [Tooltip("Assets/ORION-X/Data/ngc_catalog.json buraya surukle")]
        public TextAsset catalogJson;

        [Header("Filtre")]
        [Tooltip("Bu kadirden parlak nesneleri goster (dusurun: cok nesne = yavaslama)")]
        public float maxMagToShow = 11f;

        private List<GalaxyData> _objects = new();
        public bool IsReady { get; private set; } = false;
        public int TotalCount => _objects.Count;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            if (catalogJson != null)
            {
                try
                {
                    var cat = JsonUtility.FromJson<GalaxyCatalog>(catalogJson.text);
                    if (cat?.objects != null && cat.objects.Count > 0)
                    {
                        _objects = cat.objects;
                        Debug.Log($"[GalaxyDB] {_objects.Count} nesne yuklendi.");
                        IsReady = true;
                        return;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("[GalaxyDB] JSON hatasi: " + ex.Message);
                }
            }

            Debug.LogWarning("[GalaxyDB] JSON yok/hatali — yerlesik 15 nesne kullaniliyor.");
            _objects = BuiltIn();
            IsReady = true;
        }

        public List<GalaxyData> GetInView(float cRA, float cDec, float fov)
        {
            float half = fov * 0.5f;
            return _objects.Where(g =>
            {
                float dRA = Mathf.Abs(Mathf.DeltaAngle(cRA, g.ra));
                float dDec = Mathf.Abs(Mathf.DeltaAngle(cDec, g.dec));
                return dRA < half && dDec < half && g.mag <= maxMagToShow;
            }).ToList();
        }

        public List<GalaxyData> SearchByName(string query, int max)
        {
            if (string.IsNullOrEmpty(query))
                return _objects.OrderBy(g => g.mag).Take(max).ToList();

            string q = query.ToLowerInvariant();
            return _objects
                .Where(g => g.name.ToLowerInvariant().Contains(q) ||
                            g.rawName.ToLowerInvariant().Contains(q))
                .OrderBy(g => g.mag)
                .Take(max)
                .ToList();
        }

        List<GalaxyData> BuiltIn() => new()
        {
            new GalaxyData { name="M31 Andromeda", rawName="NGC0224", type="G",
                typeTR="Galaksi", ra=10.68f, dec=41.27f, mag=3.4f, constellation="And",
                description="Andromeda Galaksisi. En yakin buyuk galaksi, 2.5 milyon isik yili uzakta." },
            new GalaxyData { name="M42 Orion Bulutsusu", rawName="NGC1976", type="HII",
                typeTR="Nebula", ra=83.82f, dec=-5.39f, mag=4.0f, constellation="Ori",
                description="Orion Nebulasi. Aktif yildiz olusumu bolgesi." },
            new GalaxyData { name="M13 Herkul Kumesi", rawName="NGC6205", type="GC",
                typeTR="Kur.Kume", ra=250.42f, dec=36.46f, mag=5.8f, constellation="Her",
                description="Buyuk Herkul Kuresel Kumesi. 300.000 yildiz icerir." },
            new GalaxyData { name="M45 Pleiadlar", rawName="", type="OCl",
                typeTR="Ac.Kume", ra=56.75f, dec=24.12f, mag=1.6f, constellation="Tau",
                description="Yedi Kizkardesler. Gozle gorulur acik kume." },
            new GalaxyData { name="M57 Halka Nebulasi", rawName="NGC6720", type="PN",
                typeTR="Gezegen Nebula", ra=283.40f, dec=33.03f, mag=8.8f, constellation="Lyr",
                description="Halka Nebulasi. Lir takim yildizinda." },
        };
    }
}