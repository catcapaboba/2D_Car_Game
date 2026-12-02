using System;
using UnityEngine;

/// <summary>
/// Procedural sound effects and dynamic engine audio controller.
/// Generates lightweight clips at runtime so audio works out of the box without external audio assets.
/// </summary>
public class RaceAudioManager : MonoBehaviour
{
    private const string MutePrefKey = "Race2D_Muted_v1";
    private const int SampleRate = 22050;

    public static RaceAudioManager Instance { get; private set; }

    private AudioSource sfxSource;
    private AudioSource engineSource;
    private CarController trackedCar;

    private AudioClip coinClip;
    private AudioClip fuelClip;
    private AudioClip crashClip;
    private AudioClip winClip;
    private AudioClip upgradeClip;

    private bool isMuted;

    public event Action<bool> OnMuteChanged;

    public bool IsMuted => isMuted;

    public static RaceAudioManager EnsureExists()
    {
        if (Instance != null) return Instance;

        RaceAudioManager existing = FindObjectOfType<RaceAudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("RaceAudioManager");
        return go.AddComponent<RaceAudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.playOnAwake = false;
        engineSource.loop = true;
        engineSource.spatialBlend = 0f;
        engineSource.volume = 0.08f;

        BuildClips();
        ApplyMuteState();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (engineSource == null) return;

        if (Time.timeScale <= 0.01f || isMuted)
        {
            if (engineSource.isPlaying) engineSource.Pause();
            return;
        }

        if (trackedCar == null)
        {
            trackedCar = FindObjectOfType<CarController>();
            if (trackedCar == null) return;
        }

        if (!engineSource.isPlaying && engineSource.clip != null)
        {
            engineSource.Play();
        }

        float speedRatio = Mathf.Clamp01(trackedCar.CurrentSpeedKmh / 55f);
        float targetPitch = 0.65f + speedRatio * 0.95f + (trackedCar.IsThrottling ? 0.16f : 0f);
        float targetVolume = trackedCar.IsThrottling ? 0.12f : 0.055f;

        engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 8f);
        engineSource.volume = Mathf.Lerp(engineSource.volume, targetVolume, Time.deltaTime * 6f);
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        PlayerPrefs.SetInt(MutePrefKey, isMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMuteState();
        OnMuteChanged?.Invoke(isMuted);
    }

    public void PlayCoin() => PlaySfx(coinClip, 0.35f);
    public void PlayFuel() => PlaySfx(fuelClip, 0.4f);
    public void PlayCrash() => PlaySfx(crashClip, 0.45f);
    public void PlayWin() => PlaySfx(winClip, 0.45f);
    public void PlayUpgrade() => PlaySfx(upgradeClip, 0.38f);

    private void PlaySfx(AudioClip clip, float volume)
    {
        if (isMuted || sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    private void ApplyMuteState()
    {
        if (sfxSource != null) sfxSource.mute = isMuted;
        if (engineSource != null) engineSource.mute = isMuted;
    }

    private void BuildClips()
    {
        coinClip = CreateTwoToneClip("CoinSFX", 880f, 1318.5f, 0.14f);
        fuelClip = CreateSweepClip("FuelSFX", 320f, 680f, 0.24f);
        crashClip = CreateCrashClip("CrashSFX", 0.32f);
        winClip = CreateArpeggioClip("WinSFX", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f);
        upgradeClip = CreateTwoToneClip("UpgradeSFX", 587.33f, 880f, 0.16f);
        engineSource.clip = CreateEngineLoopClip("EngineLoop");
    }

    private static AudioClip CreateTwoToneClip(string name, float f1, float f2, float duration)
    {
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];
        int half = samples / 2;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float freq = i < half ? f1 : f2;
            float env = 1f - ((float)i / samples);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateSweepClip(string name, float startFreq, float endFreq, float duration)
    {
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float progress = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float env = Mathf.Sin(progress * Mathf.PI);
            data[i] = Mathf.Sin(phase) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateCrashClip(string name, float duration)
    {
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(42);

        for (int i = 0; i < samples; i++)
        {
            float progress = (float)i / samples;
            float env = Mathf.Pow(1f - progress, 2f);
            float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 45f, progress) * ((float)i / SampleRate));
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[i] = (thud * 0.65f + noise * 0.35f) * env * 0.6f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateArpeggioClip(string name, float[] freqs, float noteDuration)
    {
        int noteSamples = Mathf.RoundToInt(SampleRate * noteDuration);
        int totalSamples = noteSamples * freqs.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            for (int i = 0; i < noteSamples; i++)
            {
                float progress = (float)i / noteSamples;
                float env = (1f - progress) * Mathf.Min(1f, progress * 12f);
                float sample = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / SampleRate)) * env * 0.5f;
                data[n * noteSamples + i] = sample;
            }
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateEngineLoopClip(string name)
    {
        // Integer number of cycles at 55 Hz over ~0.4s ensures seamless looping without clicks.
        float baseFreq = 55f;
        int cycles = 22;
        int samples = Mathf.RoundToInt(SampleRate * (cycles / baseFreq));
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float phase = 2f * Mathf.PI * cycles * i / samples;
            float wave = 0.55f * Mathf.Sin(phase)
                + 0.30f * Mathf.Sin(phase * 2f)
                + 0.15f * Mathf.Sin(phase * 3f);
            data[i] = wave * 0.35f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
