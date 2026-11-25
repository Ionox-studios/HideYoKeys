using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(2)]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(DayReset))]
public class GameplayUI : MonoBehaviour, IPointerClickHandler
{
    private const string DefaultMorningMessage = "He shrugs it off.";

    private enum DayPhase { Introduction, Night, Morning }

    [Serializable]
    private class SuspicionOutcome
    {
        [Min(0)] public int minimumScore;
        [TextArea] public string message;
        [Tooltip("Points added to the cumulative game score when this ending is reached.")]
        public int gameScoreChange;
    }

    [SerializeField] private NightClock nightClock;
    [Tooltip("Defaults to the TextMeshPro UI label under this panel.")]
    [SerializeField] private TMP_Text overlayText;
    [SerializeField] private IntroSequence intro;
    [SerializeField, TextArea] private string startingMessage = "Move stuff";

    [Tooltip("Uses the ending with the highest minimum item score reached.")]
    [SerializeField] private List<SuspicionOutcome> suspicionThresholds = new List<SuspicionOutcome>
    {
        new SuspicionOutcome { minimumScore = 0, message = DefaultMorningMessage },
        new SuspicionOutcome { minimumScore = 250, message = "He suspects a ghost.", gameScoreChange = 1 }
    };

    public int Day { get; private set; } = 1;
    public long GameScore { get; private set; }

    private CanvasGroup overlay;
    private DayReset dayReset;
    private float hideAt;
    private DayPhase phase;
    private bool showMorningResult;
    private string morningMessage;

    private void Awake()
    {
        overlay = GetComponent<CanvasGroup>();
        dayReset = GetComponent<DayReset>();
        HideOverlay();
    }

    private void OnEnable()
    {
        if (overlayText == null)
        {
            overlayText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (overlayText == null)
        {
            Debug.LogError("Add a TextMeshPro UI label under the Gameplay UI panel or assign Overlay Text.", this);
            enabled = false;
            return;
        }

        if (nightClock == null)
        {
            Debug.LogError("Assign the Night Clock to Gameplay UI.", this);
            enabled = false;
            return;
        }

        nightClock.NightEnded += QueueMorningResult;

        if (phase == DayPhase.Introduction)
        {
            if (intro != null)
            {
                ShowOverlay(string.Empty);
                intro.Play(overlayText.font);
            }
            else
            {
                ShowOverlay($"Day {Day}\n{startingMessage}\n\nClick to start");
            }
        }
        else if (phase == DayPhase.Morning)
        {
            ShowOverlay(morningMessage);
        }
    }

    private void OnDisable()
    {
        if (nightClock != null)
        {
            nightClock.NightEnded -= QueueMorningResult;
        }

        HideOverlay();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (phase == DayPhase.Night || !overlay.blocksRaycasts || !nightClock.isActiveAndEnabled
            || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (phase == DayPhase.Introduction && intro != null && !intro.Advance())
        {
            return;
        }

        if (phase == DayPhase.Morning)
        {
            dayReset.ReturnMovedItems();
            Day++;
        }

        SceneScore.BeginDay();
        phase = DayPhase.Night;
        HideOverlay();
        nightClock.StartNight();
    }

    private void LateUpdate()
    {
        if (showMorningResult)
        {
            showMorningResult = false;
            SceneScore.RefreshItems();
            int score = SceneScore.GetTotal();
            SuspicionOutcome outcome = GetMorningOutcome(score);
            int scoreChange = outcome?.gameScoreChange ?? 0;
            GameScore += scoreChange;
            phase = DayPhase.Morning;
            morningMessage = $"Day {Day} · Morning\n{outcome?.message ?? DefaultMorningMessage}\n\n"
                + $"Item score {score}\nGame score {GameScore} ({scoreChange:+0;-0;0})\n\n"
                + $"Click to start Day {Day + 1}";
            ShowOverlay(morningMessage);
        }

        if (Time.unscaledTime >= hideAt)
        {
            HideOverlay();
        }
    }

    private SuspicionOutcome GetMorningOutcome(int score)
    {
        SuspicionOutcome best = null;

        foreach (SuspicionOutcome outcome in suspicionThresholds)
        {
            if (outcome != null && score >= outcome.minimumScore
                && (best == null || outcome.minimumScore > best.minimumScore))
            {
                best = outcome;
            }
        }

        return best;
    }

    public void ShowOverlay(string message, float durationSeconds = 0f)
    {
        overlayText.text = message;
        overlay.alpha = 1f;
        overlay.blocksRaycasts = true;
        nightClock.IsPaused = true;
        hideAt = durationSeconds > 0f ? Time.unscaledTime + durationSeconds : float.PositiveInfinity;
    }

    public void HideOverlay()
    {
        if (intro != null)
        {
            intro.Hide();
        }

        overlay.alpha = 0f;
        overlay.blocksRaycasts = false;
        hideAt = float.PositiveInfinity;

        if (nightClock != null)
        {
            nightClock.IsPaused = false;
        }
    }

    private void QueueMorningResult()
    {
        DragAndDropEvents.ActiveDrag?.CancelDrag();
        showMorningResult = true;
    }
}
