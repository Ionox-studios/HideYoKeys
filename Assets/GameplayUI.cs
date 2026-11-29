using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(2)]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(DayReset))]
[RequireComponent(typeof(MorningRecap))]
[RequireComponent(typeof(PolaroidEnding))]
public class GameplayUI : MonoBehaviour, IPointerClickHandler
{
    private enum DayPhase { Introduction, Night, Morning, Ending }

    [SerializeField] private NightClock nightClock;
    [Tooltip("Defaults to the TextMeshPro UI label under this panel.")]
    [SerializeField] private TMP_Text overlayText;
    [SerializeField] private IntroSequence intro;
    [SerializeField, TextArea] private string startingMessage = "Move stuff";
    [SerializeField] private AudioClip introMusic;
    [SerializeField] private AudioClip searchMusic;
    [SerializeField] private PolaroidEnding scoreFailEnding;
    [SerializeField] private AudioClip scoreFailMusic;

    public int Day { get; private set; } = 1;
    public long GameScore { get; private set; } = 2;

    private CanvasGroup overlay;
    private DayReset dayReset;
    private MorningRecap morningRecap;
    private PolaroidEnding activeEnding;
    private AudioClip endingMusic;
    private OfficeEnding officeEnding;
    private float hideAt;
    private DayPhase phase;
    private bool showMorningResult;
    private bool returningToCredits;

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
        else if (phase == DayPhase.Ending)
        {
            ShowActiveEnding();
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

        if (phase == DayPhase.Ending)
        {
            if (activeEnding.CanContinue && !returningToCredits)
                returningToCredits = MainMenu.ReturnToCredits();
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

        dayReset.PlaceKeysForDay(Day);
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
            GameScore += morningRecap.Record(Day, nightClock.WokeFromSound);
            if (GameScore <= 0)
            {
                ShowPolaroidEnding(scoreFailEnding, scoreFailMusic);
            }
            else
            {
                phase = DayPhase.Morning;
                ShowMorningRecap();
            }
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
        morningRecap.Show(overlayText.font, hisFont, Day, GameScore);
        nightClock.PlayMusic(searchMusic, loop: true);
    }

    internal void ShowPolaroidEnding(PolaroidEnding ending, AudioClip music)
    {
        activeEnding = ending;
        endingMusic = music;
        phase = DayPhase.Ending;
        ShowActiveEnding();
    }

    private void ShowActiveEnding()
    {
        ShowOverlay(string.Empty);
        TMP_FontAsset hisFont = intro != null && intro.HisFace != null ? intro.HisFace : overlayText.font;
        activeEnding.Show(overlayText.font, hisFont);
        nightClock.PlayMusic(endingMusic, loop: false);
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
        activeEnding?.Hide();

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
