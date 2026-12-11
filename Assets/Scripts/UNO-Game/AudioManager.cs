using System;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const int SampleRate = 44100;
    private const string MutePrefKey = "UNO_SFX_Muted";

    [Header("Optional SFX Clip Overrides")]
    [SerializeField] private AudioClip cardPlayClip;
    [SerializeField] private AudioClip cardDrawClip;
    [SerializeField] private AudioClip skipClip;
    [SerializeField] private AudioClip reverseClip;
    [SerializeField] private AudioClip penaltyClip;
    [SerializeField] private AudioClip unoClip;
    [SerializeField] private AudioClip challengeWinClip;
    [SerializeField] private AudioClip challengeLoseClip;
    [SerializeField] private AudioClip victoryClip;
    [SerializeField] private AudioClip buttonClickClip;

    private AudioSource sfxSource;
    private bool initialized;

    public bool IsMuted { get; private set; }

    public AudioClip CardPlayClip => cardPlayClip;
    public AudioClip CardDrawClip => cardDrawClip;
    public AudioClip SkipClip => skipClip;
    public AudioClip ReverseClip => reverseClip;
    public AudioClip PenaltyClip => penaltyClip;
    public AudioClip UnoClip => unoClip;
    public AudioClip ChallengeWinClip => challengeWinClip;
    public AudioClip ChallengeLoseClip => challengeLoseClip;
    public AudioClip VictoryClip => victoryClip;
    public AudioClip ButtonClickClip => buttonClickClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Ensures the AudioSource, mute preference, and fallback procedural clips are ready.
    /// Safe to invoke from EditMode tests.
    /// </summary>
    public void EnsureInitialized()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
        }

        sfxSource.playOnAwake = false;

        if (!initialized)
        {
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            initialized = true;
        }

        sfxSource.mute = IsMuted;
        GenerateDefaultClips();
    }

    /// <summary>
    /// Synthesizes procedural fallback AudioClips for any unassigned serialized slot.
    /// </summary>
    public void GenerateDefaultClips()
    {
        if (cardPlayClip == null)
        {
            // Crisp percussive tap with rapid downward pitch envelope
            cardPlayClip = CreateClip("CardPlay_SFX", 0.075f, (t, norm) =>
            {
                float freq = Mathf.Lerp(420f, 150f, norm);
                float env = Mathf.Exp(-38f * t);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            });
        }

        if (cardDrawClip == null)
        {
            // Soft quick slide/tick
            cardDrawClip = CreateClip("CardDraw_SFX", 0.085f, (t, norm) =>
            {
                float freq = Mathf.Lerp(520f, 880f, norm);
                float env = Mathf.Exp(-30f * t);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.35f;
            });
        }

        if (skipClip == null)
        {
            skipClip = CreateSequenceClip("Skip_SFX", new[] { 587.33f, 440f }, 0.09f, 22f, 0.42f);
        }

        if (reverseClip == null)
        {
            // Quick pitch-sweep chime
            reverseClip = CreateClip("Reverse_SFX", 0.20f, (t, norm) =>
            {
                float freq = norm < 0.5f
                    ? Mathf.Lerp(392f, 784f, norm * 2f)
                    : Mathf.Lerp(784f, 523.25f, (norm - 0.5f) * 2f);
                float env = Mathf.Exp(-11f * t);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * 0.38f;
            });
        }

        if (penaltyClip == null)
        {
            penaltyClip = CreateSequenceClip("Penalty_SFX", new[] { 196f, 155.56f }, 0.13f, 16f, 0.48f, 0.25f);
        }

        if (unoClip == null)
        {
            unoClip = CreateSequenceClip("Uno_SFX", new[] { 523.25f, 783.99f }, 0.12f, 14f, 0.45f);
        }

        if (challengeWinClip == null)
        {
            challengeWinClip = CreateSequenceClip("ChallengeWin_SFX", new[] { 523.25f, 659.25f, 783.99f }, 0.10f, 16f, 0.44f);
        }

        if (challengeLoseClip == null)
        {
            challengeLoseClip = CreateSequenceClip("ChallengeLose_SFX", new[] { 246.94f, 185f }, 0.15f, 12f, 0.46f, 0.35f);
        }

        if (victoryClip == null)
        {
            victoryClip = CreateSequenceClip("Victory_SFX", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.12f, 12f, 0.45f);
        }

        if (buttonClickClip == null)
        {
            buttonClickClip = CreateClip("ButtonClick_SFX", 0.045f, (t, norm) =>
            {
                float freq = Mathf.Lerp(860f, 520f, norm);
                float env = Mathf.Exp(-55f * t);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.35f;
            });
        }
    }

    public void PlayCard() { EnsureInitialized(); PlayClip(cardPlayClip, 0.85f); }
    public void PlayDraw() { EnsureInitialized(); PlayClip(cardDrawClip, 0.75f); }
    public void PlaySkip() { EnsureInitialized(); PlayClip(skipClip, 0.85f); }
    public void PlayReverse() { EnsureInitialized(); PlayClip(reverseClip, 0.85f); }
    public void PlayPenalty() { EnsureInitialized(); PlayClip(penaltyClip, 0.9f); }
    public void PlayUno() { EnsureInitialized(); PlayClip(unoClip, 0.95f); }
    public void PlayChallengeResult(bool blufferCaught) { EnsureInitialized(); PlayClip(blufferCaught ? challengeWinClip : challengeLoseClip, 0.95f); }
    public void PlayVictory() { EnsureInitialized(); PlayClip(victoryClip, 1f); }
    public void PlayButtonClick() { EnsureInitialized(); PlayClip(buttonClickClip, 0.65f); }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
    }

    public void SetMuted(bool muted)
    {
        EnsureInitialized();
        IsMuted = muted;
        if (sfxSource != null)
        {
            sfxSource.mute = muted;
        }
        PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void PlayClip(AudioClip clip, float volumeScale)
    {
        EnsureInitialized();
        if (clip == null || sfxSource == null || IsMuted) return;
        if (!sfxSource.enabled || !gameObject.activeInHierarchy) return;
        sfxSource.PlayOneShot(clip, volumeScale);
    }

    private static AudioClip CreateClip(string clipName, float durationSeconds, Func<float, float, float> sampleGenerator)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSeconds));
        float[] samples = new float[sampleCount];

        int fadeInSamples = Mathf.Min(sampleCount / 4, Mathf.RoundToInt(SampleRate * 0.002f));
        int fadeOutSamples = Mathf.Min(sampleCount / 4, Mathf.RoundToInt(SampleRate * 0.004f));

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float norm = sampleCount > 1 ? i / (float)(sampleCount - 1) : 1f;
            float sample = sampleGenerator(t, norm);

            if (fadeInSamples > 0 && i < fadeInSamples)
            {
                sample *= i / (float)fadeInSamples;
            }
            if (fadeOutSamples > 0 && i >= sampleCount - fadeOutSamples)
            {
                sample *= (sampleCount - 1 - i) / (float)fadeOutSamples;
            }

            samples[i] = Mathf.Clamp(sample, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateSequenceClip(
        string clipName,
        float[] frequencies,
        float noteDuration,
        float decayRate,
        float amplitude,
        float secondHarmonicWeight = 0.15f)
    {
        if (frequencies == null || frequencies.Length == 0) return null;

        int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
        int totalSamples = samplesPerNote * frequencies.Length;
        float[] samples = new float[totalSamples];

        int fadeInSamples = Mathf.Min(samplesPerNote / 4, Mathf.RoundToInt(SampleRate * 0.002f));
        int fadeOutSamples = Mathf.Min(samplesPerNote / 4, Mathf.RoundToInt(SampleRate * 0.004f));

        for (int noteIdx = 0; noteIdx < frequencies.Length; noteIdx++)
        {
            float freq = frequencies[noteIdx];
            int offset = noteIdx * samplesPerNote;

            for (int i = 0; i < samplesPerNote; i++)
            {
                float localT = i / (float)SampleRate;
                float env = Mathf.Exp(-decayRate * localT);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) +
                             secondHarmonicWeight * Mathf.Sin(4f * Mathf.PI * freq * localT);
                float sample = wave * env * amplitude;

                if (fadeInSamples > 0 && i < fadeInSamples)
                {
                    sample *= i / (float)fadeInSamples;
                }
                if (fadeOutSamples > 0 && i >= samplesPerNote - fadeOutSamples)
                {
                    sample *= (samplesPerNote - 1 - i) / (float)fadeOutSamples;
                }

                samples[offset + i] = Mathf.Clamp(sample, -1f, 1f);
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
