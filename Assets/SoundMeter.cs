using UnityEngine;

public class SoundMeter : MonoBehaviour
{
    internal const float DefaultMinimumImpactSpeed = 0.5f;
    internal const float DefaultImpactCooldownSeconds = 0.2f;
    private const float DayStartSettlingSeconds = 2f;
    private const float BedroomCostMultiplier = 1.1f;

    [Min(1f)] public float maxSoundPoints = 100f;
    [Min(0f)] public float openingCost = 3f;
    [Min(0f)] public float closingCost = 7f;
    [Tooltip("Points charged per unit of impact speed in Unity units per second.")]
    [Min(0f)] public float impactPointsPerSpeed = 4f;
    [Min(0f)] public float maxImpactCost = 25f;
    [Tooltip("Fraction of the normal impact cost charged when either object is held.")]
    [Range(0f, 1f)] public float heldImpactMultiplier = 0.1f;
    [Min(0f)] public float minimumImpactSpeed = DefaultMinimumImpactSpeed;
    [Tooltip("Seconds between impact charges for each object.")]
    [Min(0f)] public float impactCooldownSeconds = DefaultImpactCooldownSeconds;
    [Min(0f)] public float recoveryPerSecond = 3f;

    [SerializeField] private NightClock nightClock;
    [SerializeField] private ScoreZone bedroomZone;
    [SerializeField] private SoundSpectrum spectrum;
    [SerializeField] private ParanoiaGauge paranoiaGauge;
    [Tooltip("Optional one-shot particle prefab placed at the source of each sound.")]
    [SerializeField] private ParticleSystem soundWavePrefab;
    [SerializeField] private AudioClip dropImpactClip;
    [SerializeField] private AudioClip heldImpactClip;
    [SerializeField] private AudioClip boundaryImpactClip;
    [SerializeField] private AudioClip pickupClick;
    [SerializeField] private AudioClip openableClip;
    [SerializeField] private Color boundaryWaveColor = new Color(0.16f, 0.65f, 1f);

    private AudioSource soundEffectsAudio;
    private float noiseMultiplier = 1f;
    private double settlingEndsAt;

    public static SoundMeter Active { get; private set; }
    public float CurrentPoints { get; private set; }

    private float Capacity => Mathf.Max(1f, maxSoundPoints);

    private void Awake() => Refill();

    private void OnEnable()
    {
        if (nightClock == null)
        {
            Debug.LogError("Assign the Night Clock to Sound Meter.", this);
            enabled = false;
            return;
        }

        if (Active != null && Active != this)
        {
            Debug.LogError("Use one active Sound Meter component.", this);
            enabled = false;
            return;
        }

        Active = this;
        nightClock.NightStarted += BeginDay;
    }

    private void OnDisable()
    {
        if (Active != this)
            return;

        if (nightClock != null)
            nightClock.NightStarted -= BeginDay;
        Active = null;
    }

    private void Update()
    {
        if (nightClock != null && nightClock.IsPlayingNight)
            SetPoints(CurrentPoints + Mathf.Max(0f, recoveryPerSecond) * Time.deltaTime);

        if (paranoiaGauge != null)
            paranoiaGauge.ShowNoise(1f - CurrentPoints / Capacity, Time.unscaledDeltaTime);
    }

    public void RecordOpenableChange(bool opened, Vector3 position) =>
        Spend(opened ? openingCost : closingCost, position, openableClip);

    public void UnlockQuieter() => noiseMultiplier = 0.5f;

    internal void PlayPickupSound() => PlaySound(pickupClick);

    internal void RecordImpact(float speed, Vector3 position, bool involvesHeldItem, bool isHeld,
        bool isDropImpact, AudioClip itemDropClip)
    {
        bool isUnheldImpact = !involvesHeldItem && !isDropImpact;
        if (isUnheldImpact && Time.timeAsDouble < settlingEndsAt)
            return;

        float cost = Mathf.Min(speed * impactPointsPerSpeed, maxImpactCost);
        if (involvesHeldItem)
            cost *= Mathf.Clamp01(heldImpactMultiplier);
        else if (isUnheldImpact)
            cost *= 0.5f;

        AudioClip clip = null;
        if (isDropImpact && itemDropClip != null)
            clip = itemDropClip;
        else if (isHeld)
            clip = heldImpactClip;
        else if (!involvesHeldItem)
            clip = dropImpactClip;

        // Halving the cost already reduces loudness. Attenuate the clip further for bumps and bounces.
        Spend(cost, position, clip, isUnheldImpact ? 0.5f : 1f);
    }

    internal void PlayBoundaryFeedback(Vector3 position)
    {
        if (nightClock == null || !nightClock.IsPlayingNight)
            return;

        PlaySound(boundaryImpactClip, 0.5f);

        PlaySoundWave(position, boundaryWaveColor);
    }

    private void BeginDay()
    {
        // Returned items and the newly placed keys need time to settle.
        settlingEndsAt = Time.timeAsDouble + DayStartSettlingSeconds;
        Refill();
    }

    private void Refill()
    {
        SetPoints(Capacity);
        if (spectrum != null)
            spectrum.Clear();
        if (paranoiaGauge != null)
            paranoiaGauge.ShowNoise(0f, 0f);
    }

    private void Spend(float cost, Vector3 position, AudioClip clip = null, float volumeScale = 1f)
    {
        if (nightClock == null || !nightClock.IsPlayingNight || cost <= 0f)
            return;

        float roomMultiplier = bedroomZone != null && bedroomZone.Contains(position) ? BedroomCostMultiplier : 1f;
        SetPoints(CurrentPoints - cost * noiseMultiplier * roomMultiplier);
        float loudness = Mathf.Clamp01(cost / Mathf.Max(1f, maxImpactCost));
        if (spectrum != null)
            spectrum.PlayBurst(loudness * noiseMultiplier);

        if (clip != null)
        {
            // Keep light held impacts audible after the held-item cost reduction.
            float volume = clip == heldImpactClip ? Mathf.Sqrt(loudness) : loudness;
            PlaySound(clip, volume * volumeScale);
        }

        PlaySoundWave(position);

        if (CurrentPoints <= 0f)
            nightClock.WakeFromSound();
    }

    private void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        if (soundEffectsAudio == null)
        {
            soundEffectsAudio = gameObject.AddComponent<AudioSource>();
            soundEffectsAudio.playOnAwake = false;
        }

        soundEffectsAudio.PlayOneShot(clip, volume * noiseMultiplier);
    }

    private void PlaySoundWave(Vector3 position, Color? color = null)
    {
        if (soundWavePrefab == null)
            return;

        ParticleSystem wave = Instantiate(soundWavePrefab, position, Quaternion.identity);
        if (color.HasValue)
        {
            ParticleSystem.MainModule settings = wave.main;
            settings.startColor = color.Value;
        }

        wave.Play();
    }

    private void SetPoints(float points)
    {
        CurrentPoints = Mathf.Clamp(points, 0f, Capacity);
    }
}
