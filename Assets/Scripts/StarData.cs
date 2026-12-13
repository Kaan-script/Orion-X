// Assets/ORION-X/Scripts/StarData.cs
using System.Collections.Generic;
using UnityEngine;

namespace ORIONX
{
    [System.Serializable]
    public class StarData
    {
        public int id;
        public string name;
        public float ra;          // Sag aciklik (derece, 0-360)
        public float dec;         // Sapma (derece, -90/+90)
        public float mag;         // Gorunen kadir (kucuk = parlak)
        public string spect;       // Spektral tip (A, B, G, K, M...)
        public string description; // TTS metni

        // Verilen lux seviyesinde gozle gorulebilecek en sonuk yildizin kadiri
        public static float CalculateLimitingMagnitude(float lux)
        {
            if (lux <= 0f) lux = 0.001f;
            float sqm = 21.58f - 2.5f * Mathf.Log10(lux + 0.001f);
            sqm = Mathf.Clamp(sqm, 10f, 22f);
            return Mathf.Clamp(sqm - 15f, 1f, 7f);
        }
    }

    [System.Serializable]
    public class StarCatalog
    {
        public List<StarData> stars;
    }
}