// Assets/Scripts/TTSManager.cs
using System.Collections;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ORIONX
{
    public class TTSManager : MonoBehaviour
    {
        public static TTSManager Instance { get; private set; }

        [Header("Ayarlar")]
        public float cooldown = 10f;
        public bool AutoSpeak { get; private set; } = false;

        private float _lastSpeak = -999f;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _tts;
        private bool _ttsReady = false;

        private class TtsListener : AndroidJavaProxy
        {
            public System.Action<bool> onReady;
            public TtsListener() : base("android.speech.tts.TextToSpeech$OnInitListener") { }

            void onInit(int status)
            {
                onReady?.Invoke(status == 0);
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void _OrionSpeak(string text, string lang);
        [DllImport("__Internal")] private static extern void _OrionStopSpeaking();
#endif

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(InitTTS());
#elif UNITY_IOS && !UNITY_EDITOR
            Debug.Log("[TTS] iOS AVSpeechSynthesizer hazir.");
#else
            Debug.Log("[TTS] Editor modu — metinler konsola yazilir.");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        IEnumerator InitTTS()
        {
            yield return new WaitForSeconds(0.5f);
            try
            {
                using var player   = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");

                var listener = new TtsListener();
                listener.onReady = (ok) =>
                {
                    if (!ok) { Debug.LogError("[TTS] Baslatma basarisiz."); return; }
                    try
                    {
                        using var localeClass = new AndroidJavaClass("java.util.Locale");
                        var tr = localeClass.CallStatic<AndroidJavaObject>("forLanguageTag", "tr-TR");
                        _tts.Call<int>("setLanguage", tr);
                        _ttsReady = true;
                        Debug.Log("[TTS] Turkce TTS hazir.");
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError("[TTS] Dil ayari hatasi: " + ex.Message);
                    }
                };

                _tts = new AndroidJavaObject(
                    "android.speech.tts.TextToSpeech", activity, listener);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[TTS] Init hatasi: " + ex.Message);
            }

            yield return new WaitUntil(() => _ttsReady);
        }

        void OnDestroy()
        {
            try { _tts?.Call("shutdown"); } catch { }
        }
#endif

        public void SpeakStar(StarData star)
        {
            if (!AutoSpeak) return;
            if (Time.time - _lastSpeak < cooldown) return;
            string text = !string.IsNullOrEmpty(star.description)
                ? star.description : $"{star.name}. Kadir {star.mag:F1}.";
            Speak(text);
        }

        public void Speak(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _lastSpeak = Time.time;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_ttsReady) return;
            _tts.Call<int>("speak", text, 0, null, null);
#elif UNITY_IOS && !UNITY_EDITOR
            _OrionSpeak(text, "tr-TR");
#else
            Debug.Log($"[TTS] {text}");
#endif
        }

        public void Stop()
        {
#if UNITY_IOS && !UNITY_EDITOR
            _OrionStopSpeaking();
#endif
        }

        public void Toggle()
        {
            AutoSpeak = !AutoSpeak;
            Speak(AutoSpeak ? "Sesli asistan acildi." : "Sesli asistan kapatildi.");
        }
    }
}