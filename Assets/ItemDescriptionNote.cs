using UnityEngine;
using UnityEngine.UI;

public class ItemDescriptionNote : MonoBehaviour
{
    [SerializeField] private NightClock nightClock;
    [SerializeField] private KeyItemPhotos keyItemPhotos;
    [SerializeField] private Font descriptionFont;
    [SerializeField, Min(1f)] private float displaySeconds = 6f;

    private GameObject note;
    private RectTransform panel;
    private Image backingImage;
    private Image paperImage;
    private Text description;
    private float hideAt;
    private string storyMessage;
    private bool showingStory;

    private void Awake()
    {
        var bottomRight = new Vector2(1f, 0f);
        panel = OverlayLayout.CreateRegion("Item description note", transform, bottomRight, bottomRight);
        panel.pivot = bottomRight;
        panel.anchoredPosition = new Vector2(-79f, 421f);
        panel.sizeDelta = new Vector2(208f, 202f);
        panel.localRotation = Quaternion.Euler(0f, 0f, 4f);

        RectTransform backing = OverlayLayout.CreateRegion("Paper backing", panel, Vector2.zero, Vector2.one);
        backing.anchoredPosition = new Vector2(6f, -8f);
        backingImage = backing.gameObject.AddComponent<Image>();
        backingImage.color = new Color32(216, 163, 17, 255);
        backingImage.raycastTarget = false;

        RectTransform paper = OverlayLayout.CreateRegion("Paper", panel, Vector2.zero, Vector2.one);
        paperImage = paper.gameObject.AddComponent<Image>();
        paperImage.color = new Color32(255, 233, 0, 255);
        paperImage.raycastTarget = false;

        RectTransform label = OverlayLayout.CreateRegion("Description", paper, Vector2.zero, Vector2.one);
        label.offsetMin = new Vector2(14f, 14f);
        label.offsetMax = new Vector2(-14f, -14f);
        description = label.gameObject.AddComponent<Text>();
        description.font = descriptionFont;
        description.color = new Color32(28, 14, 13, 255);
        description.alignment = TextAnchor.MiddleCenter;
        description.resizeTextForBestFit = true;
        description.resizeTextMinSize = 16;
        description.resizeTextMaxSize = 30;
        description.raycastTarget = false;

        note = panel.gameObject;
        Hide();
    }

    private void OnEnable()
    {
        DragAndDropEvents.NoteRequested += ShowItem;
        ProtectionZone.ItemRejected += Show;
        nightClock.NightStarted += ShowStoryMessage;
        nightClock.NightEnded += Hide;
        ShowStoryMessage();
    }

    private void OnDisable()
    {
        DragAndDropEvents.NoteRequested -= ShowItem;
        ProtectionZone.ItemRejected -= Show;
        nightClock.NightStarted -= ShowStoryMessage;
        nightClock.NightEnded -= Hide;
        Hide();
    }

    private void Update()
    {
        if (!note.activeSelf)
            return;

        if (showingStory)
            panel.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.unscaledTime * 5f));
        else if (Time.unscaledTime >= hideAt)
        {
            Hide();
            ShowStoryMessage();
        }
    }

    private void ShowItem(DragAndDropEvents item, string message)
    {
        Show(message, keyItemPhotos != null && keyItemPhotos.IsKeyItem(item.gameObject));
    }

    private void Show(string message) => Show(message, false);

    private void Show(string message, bool isKeyItem)
    {
        if (!nightClock.IsPlayingNight)
            return;

        showingStory = false;
        panel.localScale = Vector3.one;
        backingImage.color = isKeyItem ? new Color32(158, 172, 39, 255) : new Color32(216, 163, 17, 255);
        paperImage.color = isKeyItem ? new Color32(215, 240, 86, 255) : new Color32(255, 233, 0, 255);
        description.text = message;
        hideAt = Time.unscaledTime + displaySeconds;
        note.SetActive(true);
    }

    internal void SetStoryMessage(string message)
    {
        storyMessage = message;
        if (!note.activeSelf || showingStory)
            ShowStoryMessage();
    }

    private void ShowStoryMessage()
    {
        if (storyMessage == null || !nightClock.IsPlayingNight)
            return;

        showingStory = true;
        backingImage.color = new Color32(138, 18, 31, 255);
        paperImage.color = new Color32(244, 65, 74, 255);
        description.text = storyMessage;
        note.SetActive(true);
    }

    private void Hide() => note.SetActive(false);
}
