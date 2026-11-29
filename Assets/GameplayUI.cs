using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(2)]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(DayReset))]
[RequireComponent(typeof(MorningRecap))]
public class GameplayUI : MonoBehaviour, IPointerClickHandler
{
    private enum DayPhase { Introduction, Night, Morning }

    [SerializeField] private NightClock nightClock;
    [Tooltip("Defaults to the TextMeshPro UI label under this panel.")]
    [SerializeField] private TMP_Text overlayText;
    [SerializeField] private IntroSequence intro;
    [SerializeField, TextArea] private string startingMessage = "Move stuff";
    [SerializeField] private AudioClip introMusic;
    [SerializeField] private AudioClip searchMusic;

    public int Day { get; private set; } = 1;
    public long GameScore { get; private set; }

    private CanvasGroup overlay;
    private DayReset dayReset;
    private MorningRecap morningRecap;
    private OfficeEnding officeEnding;
    private float hideAt;
    private DayPhase phase;
    private bool showMorningResult;

    private void Awake()
    {
        overlay = GetComponent<CanvasGroup>();
        dayReset = GetComponent<DayReset>();
        morningRecap = GetComponent<MorningRecap>();
        officeEnding = GetComponent<OfficeEnding>();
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
                nightClock.PlayMusic(introMusic, loop: true);
            }
            else
            {
                ShowOverlay($"Day {Day}\n{startingMessage}\n\nClick to start");
            }
        }
        else if (phase == DayPhase.Morning)
        {
            ShowMorningRecap();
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

        dayReset.PlaceKeysForDay();
        SceneScore.BeginDay();
        morningRecap.CaptureStart();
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
            GameScore += morningRecap.Record(nightClock.WokeFromSound);
            phase = DayPhase.Morning;
            ShowMorningRecap();
        }

        if (Time.unscaledTime >= hideAt)
        {
            HideOverlay();
        }
    }

    private void ShowMorningRecap()
    {
        ShowOverlay(string.Empty);
        TMP_FontAsset hisFont = intro != null && intro.HisFace != null ? intro.HisFace : overlayText.font;
        morningRecap.Show(overlayText.font, hisFont, Day + 1, GameScore);
        nightClock.PlayMusic(searchMusic, loop: true);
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

        morningRecap.Hide();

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
        if (officeEnding != null && officeEnding.isActiveAndEnabled && officeEnding.TryShowFinalNightEnding())
            return;

        DragAndDropEvents.ActiveDrag?.CancelDrag();
        showMorningResult = true;
    }
}
