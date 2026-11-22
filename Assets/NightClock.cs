using System;
using System.Globalization;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class NightClock : MonoBehaviour
{
    private const int MinutesPerDay = 24 * 60;

    [Tooltip("Start time in 24-hour HH:mm format, such as 23:30.")]
    public string startTime = "00:00";

    [Tooltip("End time in 24-hour HH:mm format, such as 06:00.")]
    public string endTime = "06:00";

    [Min(1f)] public float nightDurationSeconds = 60f;

    public event Action NightEnded;

    private TextMeshProUGUI clockText;
    private int startMinute;
    private int nightMinutes;
    private float elapsedSeconds;

    private void Awake()
    {
        clockText = GetComponent<TextMeshProUGUI>();

        if (!TryParseTime(startTime, out TimeSpan start)
            || !TryParseTime(endTime, out TimeSpan end))
        {
            Debug.LogError("Night Clock times must use 24-hour HH:mm format.", this);
            enabled = false;
            return;
        }

        startMinute = (int)start.TotalMinutes;
        nightMinutes = (int)(end - start).TotalMinutes;
        if (nightMinutes < 0)
        {
            nightMinutes += MinutesPerDay;
        }

        DisplayTime(startMinute);
    }

    private void Update()
    {
        elapsedSeconds += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedSeconds / Mathf.Max(1f, nightDurationSeconds));
        DisplayTime(startMinute + Mathf.FloorToInt(progress * nightMinutes));

        if (progress >= 1f)
        {
            enabled = false;
            NightEnded?.Invoke();
        }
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
        string period = hour < 12 ? "AM" : "PM";
        clockText.text = $"{displayHour}:{minute:00} {period}";
    }
}
