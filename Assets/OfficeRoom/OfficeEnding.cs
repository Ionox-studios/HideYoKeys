using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(GameplayUI))]
public class OfficeEnding : MonoBehaviour, IPointerClickHandler
{
    private const string DoorMessage = "Something is wrong. I'm remembering. The door in the office.";
    private const string Revenge = "Revenge....\nFreedom....\nIt's finally over";
    private const string Justice = "Called the cops.\nJustice.\nFinally Free\nIt's over.";
    private const string Memory = "Oh god down here is that.... my body.\n"
        + "I remember everything.\n"
        + "He... killed me.\n\n"
        + "We had such a good life.\n"
        + "But why.\n"
        + "The divorce.... the cat....\n"
        + "I had to leave.";

    [SerializeField] private NightClock nightClock;
    [SerializeField] private ItemDescriptionNote note;
    [SerializeField] private ClickToOpen officeDoor;
    [SerializeField] private EndingPhone bedroomPhone;
    [SerializeField] private DragAndDropEvents[] keyObjects;
    [SerializeField] private AudioClip endHimMusic;
    [SerializeField] private AudioClip justiceMusic;
    [SerializeField] private PolaroidEnding worseEnding;
    [SerializeField] private AudioClip freshStartMusic;

    private readonly HashSet<DragAndDropEvents> undiscovered = new();
    private GameplayUI gameplayUI;
    private IntroSequence intro;
    private GameObject blackout;
    private TMP_Text storyText;
    private TMP_Text prompt;
    private int finaleStartFrame = -1;
    private bool endingShown;
    private bool returningToCredits;

    private void Awake()
    {
        gameplayUI = GetComponent<GameplayUI>();
        intro = GetComponent<IntroSequence>();
        undiscovered.UnionWith(keyObjects);
        undiscovered.Remove(null);
    }

    private void OnEnable() => DragAndDropEvents.ItemGrabbed += FindKeyObject;

    private void OnDisable() => DragAndDropEvents.ItemGrabbed -= FindKeyObject;

    private void FindKeyObject(DragAndDropEvents item)
    {
        if (!nightClock.IsPlayingNight || !undiscovered.Remove(item) || undiscovered.Count != 0)
            return;

        officeDoor.enabled = true;
        note.SetStoryMessage(DoorMessage);
    }

    internal void ShowMemory()
    {
        if (blackout != null || !nightClock.IsPlayingNight)
            return;

        DragAndDropEvents.ActiveDrag?.CancelDrag();
        gameplayUI.ShowOverlay(string.Empty);

        TMP_FontAsset font = GetComponentInChildren<TMP_Text>().font;
        RectTransform panel = OverlayLayout.CreateRegion("Office memory", transform, Vector2.zero, Vector2.one);
        blackout = panel.gameObject;
        panel.gameObject.AddComponent<Image>().color = Color.black;
        storyText = OverlayLayout.CreateLabel("Story", panel, new(0.1f, 0.18f), new(0.9f, 0.84f),
            intro?.HerFace ?? font, new Color32(255, 65, 76, 255), 46f, TextAlignmentOptions.Center);
        storyText.text = Memory;

        prompt = OverlayLayout.CreateLabel("Continue prompt", panel, new(0.1f, 0.06f), new(0.9f, 0.14f),
            font, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        prompt.text = "Click to continue";
    }

    internal bool ProtectionLifted => finaleStartFrame >= 0;

    internal void CheckRevengeDrop(DragAndDropEvents item)
    {
        if (nightClock.IsPlayingNight && item.LastDropFrame >= finaleStartFrame)
            ShowEnding(Revenge, intro?.HerFace, new Color32(255, 65, 76, 255), endHimMusic);
    }

    internal void CallPolice()
    {
        if (ProtectionLifted && nightClock.IsPlayingNight)
            ShowEnding(Justice, intro?.HerFace, new Color32(124, 182, 255, 255), justiceMusic);
    }

    internal bool TryShowFinalNightEnding()
    {
        if (!ProtectionLifted)
            return false;

        if (!endingShown)
        {
            endingShown = true;
            DragAndDropEvents.ActiveDrag?.CancelDrag();
            gameplayUI.ShowPolaroidEnding(worseEnding, freshStartMusic);
        }
        return true;
    }

    private void ShowEnding(string message, TMP_FontAsset font, Color32 color, AudioClip music)
    {
        endingShown = true;
        DragAndDropEvents.ActiveDrag?.CancelDrag();
        gameplayUI.ShowOverlay(string.Empty);
        nightClock.EndNightWithMusic(music);
        blackout.SetActive(true);
        storyText.font = font ?? prompt.font;
        storyText.color = color;
        storyText.text = message;
        prompt.text = "Click to return to credits";
    }

    private void Update()
    {
        if (!endingShown && blackout != null && blackout.activeSelf)
            storyText.alpha = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (blackout == null || !blackout.activeSelf || eventData.button != PointerEventData.InputButton.Left)
            return;

        if (endingShown)
        {
            if (!returningToCredits)
                returningToCredits = MainMenu.ReturnToCredits();
            return;
        }

        blackout.SetActive(false);
        finaleStartFrame = Time.frameCount;
        if (bedroomPhone != null)
            bedroomPhone.MakeAvailable(this, GetComponent<DayReset>());
        gameplayUI.HideOverlay();
        nightClock.RestartFromMidnight();
        nightClock.PlayMusic(endHimMusic, loop: true);
        note.SetStoryMessage("END HIM");
    }
}
