using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [SerializeField] private ClickToOpen officeDoor;
    [SerializeField] private DragAndDropEvents[] keyObjects;

    private readonly HashSet<DragAndDropEvents> undiscovered = new();
    private GameplayUI gameplayUI;
    private GameObject blackout;
    private TMP_Text memoryText;

    private void Awake()
    {
        gameplayUI = GetComponent<GameplayUI>();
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
        TMP_FontAsset herFont = GetComponent<IntroSequence>()?.HerFace;
        RectTransform panel = OverlayLayout.CreateRegion("Office memory", transform, Vector2.zero, Vector2.one);
        blackout = panel.gameObject;
        panel.gameObject.AddComponent<Image>().color = Color.black;
        memoryText = OverlayLayout.CreateLabel("Memory", panel, new(0.1f, 0.18f), new(0.9f, 0.84f),
            herFont != null ? herFont : font, new Color32(255, 65, 76, 255), 46f, TextAlignmentOptions.Center);
        memoryText.text = Memory;

        TMP_Text prompt = OverlayLayout.CreateLabel("Continue prompt", panel, new(0.1f, 0.06f), new(0.9f, 0.14f),
            font, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        prompt.text = "Click to continue";
    }

    private void Update()
    {
        if (blackout != null && blackout.activeSelf)
            memoryText.alpha = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (blackout == null || !blackout.activeSelf || eventData.button != PointerEventData.InputButton.Left)
            return;

        blackout.SetActive(false);
        gameplayUI.HideOverlay();
        nightClock.RestartFromMidnight();
        note.SetStoryMessage("END HIM");
    }
}
