using UnityEngine;
using UnityEngine.UI;

public class ItemDescriptionNote : MonoBehaviour
{
    internal static readonly Color32 AlternateStoryPaperColor = new Color32(218, 192, 250, 255);

    private const float StoryHoldSeconds = 1f;
    private const float StoryFlickerSeconds = 0.7f;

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
    private string alternateStoryMessage;
    private float storyShownAt;
    private bool showingStory;

    private void Awake()
    {
        var bottomRight = new Vector2(1f, 0f);
        panel = OverlayLayout.CreateRegion("Item description note", transform, bottomRight, bottomRight);
        panel.pivot = bottomRight;
        panel.anchoredPosition = new Vector2(-50f, 421f);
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
        ClickToOpen.NoteRequested += Show;
        DragAndDropEvents.NoteRequested += ShowItem;
        ProtectionZone.ItemRejected += Show;
        nightClock.NightStarted += ShowStoryMessage;
        nightClock.NightEnded += Hide;
        ShowStoryMessage();
    }

    private void OnDisable()
    {
        ClickToOpen.NoteRequested -= Show;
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
        {
            panel.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.unscaledTime * 5f));
            if (alternateStoryMessage != null)
            {
                float elapsed = Time.unscaledTime - storyShownAt - StoryHoldSeconds;
                bool showAlternate = elapsed >= 0f
                    && Mathf.Repeat(elapsed, StoryFlickerSeconds * 2f) < StoryFlickerSeconds;
                SetStoryAppearance(showAlternate);
            }
        }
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

    internal void Show(string message) => Show(message, false);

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

    internal void SetStoryMessage(string message, string alternateMessage = null)
    {
        storyMessage = message;
        alternateStoryMessage = alternateMessage;
        if (!note.activeSelf || showingStory)
            ShowStoryMessage();
    }

    private void ShowStoryMessage()
    {
        if (storyMessage == null || !nightClock.IsPlayingNight)
            return;

        showingStory = true;
        storyShownAt = Time.unscaledTime;
        SetStoryAppearance(showAlternate: false);
        note.SetActive(true);
    }

    private void SetStoryAppearance(bool showAlternate)
    {
        backingImage.color = showAlternate ? new Color32(136, 98, 180, 255) : new Color32(138, 18, 31, 255);
        paperImage.color = showAlternate ? AlternateStoryPaperColor : new Color32(244, 65, 74, 255);
        description.text = showAlternate ? alternateStoryMessage : storyMessage;
    }

    private void Hide() => note.SetActive(false);
}
