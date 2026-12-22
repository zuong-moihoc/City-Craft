using System;
using UnityEngine;
using AgriSkyline3D.Environment;

namespace AgriSkyline3D.Audio
{
    /// <summary>
    /// Procedural audio engine for Agri-Skyline 3D. Generates lightweight ambient
    /// breeze/city hum, dynamic rain hiss, sparse pentatonic wind-chime notes,
    /// and crisp UI/build/alert SFX with zero external audio files.
    /// </summary>
    public class CityAudioManager : MonoBehaviour
    {
        public static CityAudioManager Instance { get; private set; }

        [Header("Audio Settings")]
        public bool Muted = false;
        [Range(0f, 1f)] public float MasterVolume = 0.75f;
        [Range(0f, 0.4f)] public float BreezeBaseVolume = 0.10f;
        [Range(0f, 0.5f)] public float RainMaxVolume = 0.22f;
        [Range(0f, 0.4f)] public float ChimeVolume = 0.14f;
        [Range(0f, 1f)] public float SfxVolume = 0.35f;

        private const int SampleRate = 22050;

        // Audio sources
        private AudioSource _breezeSource;
        private AudioSource _rainSource;
        private AudioSource _chimeSource;
        private AudioSource _sfxSource;

        // Procedurally generated clips
        private AudioClip _breezeClip;
        private AudioClip _rainClip;
        private AudioClip _chimeClip;
        private AudioClip _clickClip;
        private AudioClip _buildClip;
        private AudioClip _alertClip;

        // Pentatonic pitch multipliers (C5, D5, E5, G5, A5, C6)
        private static readonly float[] PentatonicRatios =
        {
            1.0f,
            1.12246f,
            1.25992f,
            1.49831f,
            1.68179f,
            2.0f
        };

        private float _chimeTimer = 5f;
        private float _currentRainVolume = 0f;
        private bool _initialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeAudio();
        }

        private void OnEnable()
        {
            if (Instance == null)
                Instance = this;
            if (!_initialized)
                InitializeAudio();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            DestroyClip(ref _breezeClip);
            DestroyClip(ref _rainClip);
            DestroyClip(ref _chimeClip);
            DestroyClip(ref _clickClip);
            DestroyClip(ref _buildClip);
            DestroyClip(ref _alertClip);
        }

        private static void DestroyClip(ref AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            ApplyVolumeLevels(immediate: true);
        }

        public void PlayClick()
        {
            if (Muted || _sfxSource == null || _clickClip == null) return;
            _sfxSource.PlayOneShot(_clickClip, SfxVolume * MasterVolume * 0.85f);
        }

        public void PlayBuild()
        {
            if (Muted || _sfxSource == null || _buildClip == null) return;
            _sfxSource.PlayOneShot(_buildClip, SfxVolume * MasterVolume);
        }

        public void PlayAlert()
        {
            if (Muted || _sfxSource == null || _alertClip == null) return;
            _sfxSource.PlayOneShot(_alertClip, SfxVolume * MasterVolume * 0.95f);
        }

        private void InitializeAudio()
        {
            if (_initialized) return;
            _initialized = true;

            _breezeSource = CreateSource("BreezeLoopSource", loop: true);
            _rainSource = CreateSource("RainLoopSource", loop: true);
            _chimeSource = CreateSource("WindChimeSource", loop: false);
            _sfxSource = CreateSource("SfxSource", loop: false);

            _breezeClip = CreateBreezeClip(3.5f);
            _rainClip = CreateRainClip(3.0f);
            _chimeClip = CreateChimeClip(2.4f, 523.25f); // C5 base
            _clickClip = CreateClickClip();
            _buildClip = CreateBuildClip();
            _alertClip = CreateAlertClip();

            _breezeSource.clip = _breezeClip;
            _breezeSource.volume = Muted ? 0f : BreezeBaseVolume * MasterVolume;
            _breezeSource.Play();

            _rainSource.clip = _rainClip;
            _rainSource.volume = 0f;
            _rainSource.Play();

            _chimeTimer = UnityEngine.Random.Range(7f, 12f);
        }

        private AudioSource CreateSource(string childName, bool loop)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f; // 2D non-positional
            return src;
        }

        private void Update()
        {
            if (!_initialized) return;

            ApplyVolumeLevels(immediate: false);

            if (Muted) return;

            // Sparse pentatonic wind-chime every ~7-12 seconds
            _chimeTimer -= Time.unscaledDeltaTime;
            if (_chimeTimer <= 0f)
            {
                _chimeTimer = UnityEngine.Random.Range(7f, 12f);
                PlayRandomWindChime();
            }
        }

        private void ApplyVolumeLevels(bool immediate)
        {
            float breezeTarget = Muted ? 0f : BreezeBaseVolume * MasterVolume;
            if (_breezeSource != null)
            {
                _breezeSource.volume = immediate
                    ? breezeTarget
                    : Mathf.Lerp(_breezeSource.volume, breezeTarget, Time.unscaledDeltaTime * 2.5f);
            }

            bool isRaining = DayNightSeasonManager.Instance != null && DayNightSeasonManager.Instance.IsRaining;
            float rainTarget = (!Muted && isRaining) ? RainMaxVolume * MasterVolume : 0f;
            if (immediate)
                _currentRainVolume = rainTarget;
            else
                _currentRainVolume = Mathf.Lerp(_currentRainVolume, rainTarget, Time.unscaledDeltaTime * 1.4f);

            if (_rainSource != null)
                _rainSource.volume = _currentRainVolume;
        }

        private void PlayRandomWindChime()
        {
            if (_chimeSource == null || _chimeClip == null) return;
            float ratio = PentatonicRatios[UnityEngine.Random.Range(0, PentatonicRatios.Length)];
            _chimeSource.pitch = ratio;
            _chimeSource.PlayOneShot(_chimeClip, ChimeVolume * MasterVolume);
        }

        private static AudioClip CreateBreezeClip(float durationSeconds)
        {
            int samples = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] data = new float[samples];
            System.Random rng = new System.Random(1024);

            // Soft pink-ish filtered noise + gentle city hum
            float b0 = 0f, b1 = 0f, b2 = 0f;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                b0 = 0.997f * b0 + white * 0.029f;
                b1 = 0.985f * b1 + white * 0.032f;
                b2 = 0.950f * b2 + white * 0.048f;
                float pink = (b0 + b1 + b2 + white * 0.02f) * 0.65f;

                // One-pole low-pass for warm breeze
                lp += (pink - lp) * 0.06f;

                // Subtle slow amplitude swell + very soft low hum
                float t = (float)i / samples;
                float swell = 0.80f + 0.20f * Mathf.Sin(t * Mathf.PI * 2f);
                float hum = Mathf.Sin(t * Mathf.PI * 2f * 210f) * 0.015f;

                data[i] = Mathf.Clamp((lp * 1.4f * swell) + hum, -1f, 1f);
            }

            ApplyLoopCrossfade(data, Mathf.Min(SampleRate / 5, samples / 6));
            AudioClip clip = AudioClip.Create("ProceduralBreeze", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateRainClip(float durationSeconds)
        {
            int samples = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] data = new float[samples];
            System.Random rng = new System.Random(2048);

            // Band-shaped hiss for gentle falling rain
            float lpFast = 0f;
            float lpSlow = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * 0.32f;
                lpSlow += (white - lpSlow) * 0.04f;
                float band = (lpFast - lpSlow) * 0.85f;
                data[i] = Mathf.Clamp(band * 0.55f, -1f, 1f);
            }

            ApplyLoopCrossfade(data, Mathf.Min(SampleRate / 5, samples / 6));
            AudioClip clip = AudioClip.Create("ProceduralRain", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(float durationSeconds, float baseFreq)
        {
            int samples = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 2.4f) * Mathf.Clamp01(t / 0.015f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 2.002f * t) * 0.22f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 3.01f * t) * 0.08f;
                data[i] = Mathf.Clamp(tone * env * 0.55f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralWindChime", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClickClip()
        {
            float duration = 0.055f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 75f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1150f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 2200f * t) * 0.20f;
                data[i] = Mathf.Clamp(tone * env * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralClick", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBuildClip()
        {
            float duration = 0.20f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                // Crisp wooden/stone thud + pleasant upward confirmation ping
                float thudEnv = Mathf.Exp(-t * 28f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 95f, Mathf.Clamp01(t / 0.12f)) * t) * thudEnv * 0.55f;

                float pingT = Mathf.Max(0f, t - 0.03f);
                float pingEnv = t >= 0.03f ? Mathf.Exp(-pingT * 18f) : 0f;
                float ping = Mathf.Sin(2f * Mathf.PI * 523.25f * pingT) * pingEnv * 0.30f;

                data[i] = Mathf.Clamp(thud + ping, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralBuild", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAlertClip()
        {
            float duration = 0.36f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float tone;
                float env;
                if (t < 0.16f)
                {
                    env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.01f);
                    tone = Mathf.Sin(2f * Mathf.PI * 660f * t);
                }
                else
                {
                    float t2 = t - 0.16f;
                    env = Mathf.Exp(-t2 * 12f) * Mathf.Clamp01(t2 / 0.01f);
                    tone = Mathf.Sin(2f * Mathf.PI * 880f * t2);
                }
                data[i] = Mathf.Clamp(tone * env * 0.45f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralAlert", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void ApplyLoopCrossfade(float[] data, int fadeSamples)
        {
            int len = data.Length;
            if (fadeSamples <= 0 || fadeSamples * 2 >= len) return;

            for (int i = 0; i < fadeSamples; i++)
            {
                float a = (float)i / fadeSamples;
                int tailIdx = len - fadeSamples + i;
                float mixed = data[tailIdx] * (1f - a) + data[i] * a;
                data[i] = mixed;
            }
        }
    }
}
