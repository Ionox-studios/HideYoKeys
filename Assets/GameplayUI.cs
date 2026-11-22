using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(2)]
[RequireComponent(typeof(CanvasGroup))]
public class GameplayUI : MonoBehaviour, IPointerClickHandler
{
    private const string DefaultMorningMessage = "He shrugs it off.";

    [Serializable]
    private class SuspicionOutcome
    {
        [Min(0)] public int minimumScore;
        [TextArea] public string message;
    }

    [SerializeField] private NightClock nightClock;
    [Tooltip("Defaults to the TextMeshPro UI label under this panel.")]
    [SerializeField] private TMP_Text overlayText;
    [SerializeField, TextArea] private string startingMessage = "Move stuff";

    [Tooltip("Shows the outcome with the highest minimum score reached on the HUD.")]
    [SerializeField] private List<SuspicionOutcome> suspicionThresholds = new List<SuspicionOutcome>
    {
        new SuspicionOutcome { minimumScore = 0, message = DefaultMorningMessage },
        new SuspicionOutcome { minimumScore = 25, message = "He suspects a ghost." }
    };

    private CanvasGroup overlay;
    private float hideAt;
    private bool nightStarted;
    private bool showMorningResult;

    private void Awake()
    {
        overlay = GetComponent<CanvasGroup>();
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

        if (!nightStarted)
        {
            ShowOverlay($"{startingMessage}\n\nClick to start");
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
        if (nightStarted || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        nightStarted = true;
        HideOverlay();
        nightClock.StartNight();
    }

    private void LateUpdate()
    {
        if (showMorningResult)
        {
            showMorningResult = false;
            SceneScore.RefreshItems();
            double score = SceneScore.ToDisplayScore(SceneScore.GetTotal());
            ShowOverlay($"Morning\n{GetMorningMessage(score)}");
        }

        if (Time.unscaledTime >= hideAt)
        {
            HideOverlay();
        }
    }

    private string GetMorningMessage(double score)
    {
        string message = DefaultMorningMessage;
        int bestMinimumScore = -1;

        foreach (SuspicionOutcome outcome in suspicionThresholds)
        {
            if (outcome.minimumScore > bestMinimumScore && score >= outcome.minimumScore)
            {
                bestMinimumScore = outcome.minimumScore;
                message = outcome.message;
            }
        }

        return message;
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
        overlay.alpha = 0f;
        overlay.blocksRaycasts = false;
        hideAt = float.PositiveInfinity;

        if (nightClock != null)
        {
            nightClock.IsPaused = false;
        }
    }

    private void QueueMorningResult() => showMorningResult = true;
}
