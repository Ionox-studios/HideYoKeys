using UnityEngine;

public class SoundMeter : MonoBehaviour
{
    internal const float DefaultMinimumImpactSpeed = 0.5f;
    internal const float DefaultImpactCooldownSeconds = 0.2f;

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
    [SerializeField] private SoundSpectrum spectrum;
    [SerializeField] private ParanoiaGauge paranoiaGauge;
    [Tooltip("Optional one-shot particle prefab placed at the source of each sound.")]
    [SerializeField] private ParticleSystem soundWavePrefab;
    [SerializeField] private AudioClip dropImpactClip;

    private AudioSource dropImpactAudio;

    public static SoundMeter Active { get; private set; }
    public float CurrentPoints { get; private set; }

    private float Capacity => Mathf.Max(1f, maxSoundPoints);

    private void Awake()
    {
        if (dropImpactClip != null)
        {
            dropImpactAudio = gameObject.AddComponent<AudioSource>();
            dropImpactAudio.playOnAwake = false;
        }

        Refill();
    }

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
        nightClock.NightStarted += Refill;
    }

    private void OnDisable()
    {
        if (Active != this)
            return;

        if (nightClock != null)
            nightClock.NightStarted -= Refill;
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
        Spend(opened ? openingCost : closingCost, position);

    internal void RecordImpact(float speed, Vector3 position, bool involvesHeldItem, bool isDropImpact)
    {
        float cost = Mathf.Min(speed * impactPointsPerSpeed, maxImpactCost);
        if (involvesHeldItem)
            cost *= Mathf.Clamp01(heldImpactMultiplier);

        Spend(cost, position, isDropImpact && !involvesHeldItem);
    }

    private void Refill()
    {
        SetPoints(Capacity);
        if (spectrum != null)
            spectrum.Clear();
        if (paranoiaGauge != null)
            paranoiaGauge.ShowNoise(0f, 0f);
    }

    private void Spend(float cost, Vector3 position, bool playDropSound = false)
    {
        if (nightClock == null || !nightClock.IsPlayingNight || cost <= 0f)
            return;

        SetPoints(CurrentPoints - cost);
        float loudness = Mathf.Clamp01(cost / Mathf.Max(1f, maxImpactCost));
        if (spectrum != null)
            spectrum.PlayBurst(loudness);

        if (playDropSound && dropImpactAudio != null && dropImpactClip != null)
            dropImpactAudio.PlayOneShot(dropImpactClip, loudness);

        if (soundWavePrefab != null)
        {
            ParticleSystem wave = Instantiate(soundWavePrefab, position, Quaternion.identity);
            wave.Play();
        }

        if (CurrentPoints <= 0f)
            nightClock.EndNight();
    }

    private void SetPoints(float points)
    {
        CurrentPoints = Mathf.Clamp(points, 0f, Capacity);
    }
}
