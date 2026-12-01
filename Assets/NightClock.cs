using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NightClock : MonoBehaviour
{
    private const int MinutesPerDay = 24 * 60;

    [Tooltip("Start time in 24-hour HH:mm format, such as 23:30.")]
    public string startTime = "00:00";

    [Tooltip("End time in 24-hour HH:mm format, such as 06:00.")]
    public string endTime = "06:00";

    [Min(1f)] public float nightDurationSeconds = 60f;

    [Tooltip("Optional music source. Its starting clip is the nightly hiding music.")]
    public AudioSource nightMusic;

    [SerializeField] private Text clockDigits;
    [SerializeField] private Graphic amIndicator;

    public event Action NightStarted;
    public event Action NightEnded;
    public bool IsPaused { get; set; }
    public bool IsPlayingNight => isActiveAndEnabled && isRunning && !IsPaused;
    public bool WokeFromSound { get; private set; }

    private TextMeshProUGUI clockText;
    private int startMinute;
    private int currentStartMinute;
    private int endMinute;
    private int nightMinutes;
    private float elapsedSeconds;
    private bool isRunning;
    private RoomTransitions firstNightRooms;
    private AudioClip hidingMusic;
    private bool loopHidingMusic;

    private void Awake()
    {
        if (clockDigits == null && !TryGetComponent(out clockText))
        {
            Debug.LogError("Assign the clock digits or add a TextMeshPro UI label to the Night Clock.", this);
            enabled = false;
            return;
        }

        if (nightMusic == null)
        {
            nightMusic = GetComponent<AudioSource>();
        }

        if (nightMusic != null)
        {
            hidingMusic = nightMusic.clip;
            loopHidingMusic = nightMusic.loop;
            nightMusic.playOnAwake = false;
            nightMusic.Stop();
        }

        if (!TryParseTime(startTime, out TimeSpan start)
            || !TryParseTime(endTime, out TimeSpan end))
        {
            Debug.LogError("Night Clock times must use 24-hour HH:mm format.", this);
            enabled = false;
            return;
        }

        startMinute = (int)start.TotalMinutes;
        endMinute = (int)end.TotalMinutes;
        ResetTime(startMinute);
    }

    private void Update()
    {
        if (!IsPlayingNight || (firstNightRooms != null && !firstNightRooms.HasChangedRoom))
        {
            return;
        }

        elapsedSeconds += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedSeconds / Mathf.Max(1f, nightDurationSeconds));
        DisplayTime(currentStartMinute + Mathf.FloorToInt(progress * nightMinutes));

        if (progress >= 1f)
            EndNight();
    }

    public void StartNight() => StartNight(null);

    internal void StartNight(RoomTransitions waitForFirstExit)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        ResetTime(startMinute);
        firstNightRooms = waitForFirstExit;
        WokeFromSound = false;
        isRunning = true;
        PlayMusic(hidingMusic, loopHidingMusic);
        NightStarted?.Invoke();
    }

    internal void PlayMusic(AudioClip clip, bool loop)
    {
        if (nightMusic == null)
            return;

        nightMusic.loop = loop;
        if (clip != null && nightMusic.clip == clip && nightMusic.isPlaying)
            return;

        nightMusic.Stop();
        nightMusic.clip = clip;
        if (clip != null)
            nightMusic.Play();
    }

    internal void RestartFromMidnight() => ResetTime(0);

    private void ResetTime(int minute)
    {
        elapsedSeconds = 0f;
        currentStartMinute = minute;
        nightMinutes = (endMinute - minute + MinutesPerDay) % MinutesPerDay;
        DisplayTime(minute);
    }

    public void EndNight() => FinishNight(false);

    internal void EndNightWithMusic(AudioClip music)
    {
        PlayMusic(music, loop: false);
        FinishNight(false, stopMusic: false);
    }

    internal void WakeFromSound() => FinishNight(true);

    private void FinishNight(bool wokeFromSound, bool stopMusic = true)
    {
        if (!isRunning)
            return;

        isRunning = false;
        WokeFromSound = wokeFromSound;
        if (stopMusic && nightMusic != null)
            nightMusic.Stop();

        NightEnded?.Invoke();
    }

    private static bool TryParseTime(string value, out TimeSpan time)
    {
        return TimeSpan.TryParseExact(value, @"hh\:mm", CultureInfo.InvariantCulture, out time);
    }

    private void DisplayTime(int totalMinutes)
    {
        int hour = totalMinutes % MinutesPerDay / 60;
        int minute = totalMinutes % 60;
        int displayHour = (hour + 11) % 12 + 1;
        bool isAm = hour < 12;
        if (clockDigits != null)
        {
            clockDigits.text = $"{displayHour}:{minute:00}";
        }
        else
        {
            clockText.text = $"{displayHour}:{minute:00} {(isAm ? "AM" : "PM")}";
        }

        if (amIndicator != null)
        {
            amIndicator.enabled = isAm;
        }
    }
}
