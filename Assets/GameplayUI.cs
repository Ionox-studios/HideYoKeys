using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(2)]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(DayReset))]
[RequireComponent(typeof(MorningRecap))]
[RequireComponent(typeof(PolaroidEnding))]
public class GameplayUI : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    private enum DayPhase { Introduction, Night, Morning, EndingTransition, Ending }

    private const float WakeUpSeconds = 1f;

    [SerializeField] private NightClock nightClock;
    [Tooltip("Defaults to the TextMeshPro UI label under this panel.")]
    [SerializeField] private TMP_Text overlayText;
    [SerializeField] private IntroSequence intro;
    [SerializeField, TextArea] private string startingMessage = "Move stuff";
    [SerializeField] private AudioClip introMusic;
    [SerializeField] private AudioClip searchMusic;
    [SerializeField] private PolaroidEnding scoreFailEnding;
    [SerializeField] private AudioClip scoreFailMusic;
    [SerializeField] private RoomTransitions roomTransitions;
    [SerializeField] private Transform bedroomViewpoint;
    [SerializeField] private SpriteRenderer bedroomHead;
    [SerializeField] private Sprite awakeHeadSprite;

    public int Day { get; private set; } = 1;
    public long GameScore { get; private set; } = 2;

    private CanvasGroup overlay;
    private DayReset dayReset;
    private MorningRecap morningRecap;
    private PolaroidEnding activeEnding;
    private AudioClip endingMusic;
    private OfficeEnding officeEnding;
    private float hideAt;
    private float wakeUpEndsAt;
    private Sprite sleepingHeadSprite;
    private DayPhase phase;
    private bool showMorningResult;
    private bool galleryReplay;
    private bool returningToMenu;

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
            GalleryEnding? replay = MainMenu.TakeGalleryReplay();
            if (replay.HasValue)
            {
                galleryReplay = true;
                intro?.PrepareFaces(overlayText.font);
                if (replay == GalleryEnding.ScoreFail)
                    ShowPolaroidEnding(scoreFailEnding, scoreFailMusic);
                else
                    officeEnding.ReplayEnding(replay.Value);
            }
            else if (intro != null)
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

        FinishWakeUp();
        HideOverlay();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (wakeUpEndsAt > 0f || (phase == DayPhase.Morning && !morningRecap.CanContinue))
            eventData.eligibleForClick = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (phase is DayPhase.Night or DayPhase.EndingTransition || !overlay.blocksRaycasts || !nightClock.isActiveAndEnabled
            || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (phase == DayPhase.Ending)
        {
            if (activeEnding.CanContinue && !returningToMenu)
                returningToMenu = galleryReplay ? MainMenu.ReturnToGallery() : MainMenu.ReturnToCredits();
            return;
        }

        if (phase == DayPhase.Introduction && intro != null && !intro.Advance())
        {
            return;
        }

        if (phase == DayPhase.Morning)
        {
            if (!morningRecap.CanContinue)
                return;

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
        if (showMorningResult && Time.unscaledTime >= wakeUpEndsAt)
        {
            showMorningResult = false;
            FinishWakeUp();
            ShowMorningResult();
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
        TMP_FontAsset herFont = intro != null && intro.HerFace != null ? intro.HerFace : overlayText.font;
        morningRecap.Show(overlayText.font, hisFont, herFont, Day, GameScore);
        nightClock.PlayMusic(searchMusic, loop: true);
    }

    internal bool TryBeginBedroomEnding()
    {
        if (phase != DayPhase.Night || !nightClock.IsPlayingNight || roomTransitions == null
            || !roomTransitions.IsViewing(bedroomViewpoint))
            return false;

        phase = DayPhase.EndingTransition;
        DragAndDropEvents.ActiveDrag?.CancelDrag();
        roomTransitions.IsMovementPaused = true;
        ShowOverlay(string.Empty);
        if (TryGetComponent(out Image background))
            background.color = Color.clear;
        return true;
    }

    internal void ShowPolaroidEnding(PolaroidEnding ending, AudioClip music, bool startMusic = true)
    {
        activeEnding = ending;
        endingMusic = music;
        phase = DayPhase.Ending;
        ShowActiveEnding(startMusic);
    }

    private void ShowActiveEnding(bool startMusic = true)
    {
        ShowOverlay(string.Empty);
        activeEnding.Show(overlayText.font, intro, galleryReplay);
        if (startMusic)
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
        if (phase == DayPhase.EndingTransition)
            return;

        DragAndDropEvents.ActiveDrag?.CancelDrag();
        showMorningResult = true;

        if (nightClock.WokeFromSound && roomTransitions != null && roomTransitions.IsViewing(bedroomViewpoint)
            && bedroomHead != null && awakeHeadSprite != null)
        {
            sleepingHeadSprite = bedroomHead.sprite;
            bedroomHead.sprite = awakeHeadSprite;
            wakeUpEndsAt = Time.unscaledTime + WakeUpSeconds;
            roomTransitions.IsMovementPaused = true;
            ShowOverlay(string.Empty);
            overlay.alpha = 0f; // Keep the bedroom visible while the overlay blocks clicks.
        }
    }

    private void FinishWakeUp()
    {
        if (wakeUpEndsAt == 0f)
            return;

        wakeUpEndsAt = 0f;
        if (bedroomHead != null)
            bedroomHead.sprite = sleepingHeadSprite;
        if (roomTransitions != null)
            roomTransitions.IsMovementPaused = false;
    }

    private void ShowMorningResult()
    {
        if (officeEnding != null && officeEnding.isActiveAndEnabled && officeEnding.TryShowFinalNightEnding())
            return;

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
}
