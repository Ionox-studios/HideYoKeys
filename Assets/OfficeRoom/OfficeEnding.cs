using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

[RequireComponent(typeof(GameplayUI))]
public class OfficeEnding : MonoBehaviour, IPointerClickHandler
{
    private const string DoorMessage = "Something is wrong. I'm remembering. The door in the office.";
    private const string Memory = "Oh god down here is that.... my body.\n"
        + "I remember everything.\n"
        + "He... killed me.\n\n"
        + "We had such a good life.\n"
        + "But why.\n"
        + "The divorce.... the cat....\n"
        + "I had to leave.";

    [SerializeField] private NightClock nightClock;
    [SerializeField] private ItemDescriptionNote note;
    [SerializeField] private OpenVisuals officeDoor;
    [SerializeField] private MeshRenderer openDoorRenderer;
    [SerializeField] private GameObject hisKeys;
    [SerializeField] private GameObject herKeys;
    [SerializeField] private KeyItemPhotos keyItemPhotos;
    [SerializeField] private EndingPhone bedroomPhone;
    [SerializeField] private DragAndDropEvents[] keyObjects;
    [SerializeField] private AudioClip endHimMusic;
    [FormerlySerializedAs("justiceMusic")]
    [SerializeField] private AudioClip prisonMusic;
    [SerializeField] private PolaroidEnding prisonEnding;
    [SerializeField] private PolaroidEnding worseEnding;
    [SerializeField] private AudioClip freshStartMusic;
    [SerializeField] private MurderEnding murderEnding;

    private readonly HashSet<DragAndDropEvents> undiscovered = new();
    private GameplayUI gameplayUI;
    private IntroSequence intro;
    private GameObject blackout;
    private TMP_Text storyText;
    private TMP_Text prompt;
    private GameObject herKeysHalo;
    private bool officeDoorOpen;
    private int finaleStartFrame = -1;
    private bool endingShown;

    private void Awake()
    {
        gameplayUI = GetComponent<GameplayUI>();
        intro = GetComponent<IntroSequence>();
        undiscovered.UnionWith(keyObjects);
        undiscovered.Remove(null);
    }

    private void OnEnable() => DragAndDropEvents.ItemGrabbed += FindKeyObject;

    private void OnDisable() => DragAndDropEvents.ItemGrabbed -= FindKeyObject;

    private void OnDestroy() => Destroy(herKeysHalo);

    private void FindKeyObject(DragAndDropEvents item)
    {
        if (!nightClock.IsPlayingNight || !undiscovered.Remove(item) || undiscovered.Count != 0)
            return;

        // When the door is closed, the panel stays hidden until her keys open it.
        var doorColor = new MaterialPropertyBlock();
        doorColor.SetColor("_BaseColor", new Color(0.85f, 0.015f, 0.035f));
        openDoorRenderer.SetPropertyBlock(doorColor);

        if (!officeDoorOpen)
            herKeysHalo = keyItemPhotos.CreateGlow(herKeys, new Color32(88, 255, 108, 255));
        note.SetStoryMessage(DoorMessage);
    }

    internal GameObject DoorHoverVisual => nightClock.IsPlayingNight && (officeDoorOpen || keyItemPhotos.HasDiscovered(herKeys))
        ? officeDoor.GetVisual(officeDoorOpen)
        : null;

    internal void ClickOfficeDoor()
    {
        if (!nightClock.IsPlayingNight)
            return;

        if (!officeDoorOpen)
        {
            if (OpenablePowers.Active?.CanOpen(isDrawer: false) == true)
                note.Show("This is locked");
            return;
        }

        if (undiscovered.Count == 0 && blackout == null)
            ShowMemory();
        else
            note.Show("I don't want to go there yet");
    }

    internal void TouchOfficeDoor(GameObject item)
    {
        if (!nightClock.IsPlayingNight)
            return;

        if (item == hisKeys)
        {
            note.Show("wrong keys");
            return;
        }

        if (item != herKeys || officeDoorOpen)
            return;

        officeDoorOpen = true;
        Destroy(herKeysHalo);
        herKeysHalo = null;
        officeDoor.Apply(true);
        SoundMeter.Active?.RecordOpenableChange(true, officeDoor.transform.position);
    }

    private void ShowMemory()
    {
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

    internal void CheckRevengeDrop(DragAndDropEvents item, BoxCollider zone)
    {
        if (ProtectionLifted && !endingShown && item.LastDropFrame >= finaleStartFrame && murderEnding != null)
            endingShown = murderEnding.TryPlay(item, zone);
    }

    internal void CallPolice()
    {
        if (!ProtectionLifted || !nightClock.IsPlayingNight || endingShown)
            return;

        endingShown = true;
        DragAndDropEvents.ActiveDrag?.CancelDrag();
        prisonEnding.FormatOpening(gameplayUI.GameScore * 5);
        nightClock.EndNightWithMusic(prisonMusic);
        gameplayUI.ShowPolaroidEnding(prisonEnding, prisonMusic);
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

    internal void ReplayEnding(GalleryEnding ending)
    {
        switch (ending)
        {
            case GalleryEnding.Worse:
                gameplayUI.ShowPolaroidEnding(worseEnding, freshStartMusic);
                break;
            case GalleryEnding.Prison:
                prisonEnding.FormatOpening("several");
                gameplayUI.ShowPolaroidEnding(prisonEnding, prisonMusic);
                break;
            case GalleryEnding.Murder:
                murderEnding.ReplayPolaroids();
                break;
        }
    }

    private void Update()
    {
        if (!endingShown && blackout != null && blackout.activeSelf)
            storyText.alpha = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (endingShown || blackout == null || !blackout.activeSelf || eventData.button != PointerEventData.InputButton.Left)
            return;

        blackout.SetActive(false);
        finaleStartFrame = Time.frameCount;
        if (bedroomPhone != null)
            bedroomPhone.MakeAvailable(this, GetComponent<DayReset>(), keyItemPhotos);
        gameplayUI.HideOverlay();
        nightClock.RestartFromMidnight();
        nightClock.PlayMusic(endHimMusic, loop: true);
        note.SetStoryMessage("END HIM", "Turn Him In");
    }
}
