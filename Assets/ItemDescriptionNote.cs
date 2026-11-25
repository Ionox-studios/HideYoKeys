using UnityEngine;
using UnityEngine.UI;

public class ItemDescriptionNote : MonoBehaviour
{
    [SerializeField] private NightClock nightClock;
    [SerializeField] private Font descriptionFont;
    [SerializeField, Min(1f)] private float displaySeconds = 6f;

    private GameObject note;
    private Text description;
    private float hideAt;

    private void Awake()
    {
        var bottomRight = new Vector2(1f, 0f);
        RectTransform panel = OverlayLayout.CreateRegion("Item description note", transform, bottomRight, bottomRight);
        panel.pivot = bottomRight;
        panel.anchoredPosition = new Vector2(-79f, 421f);
        panel.sizeDelta = new Vector2(208f, 202f);
        panel.localRotation = Quaternion.Euler(0f, 0f, 4f);

        RectTransform backing = OverlayLayout.CreateRegion("Paper backing", panel, Vector2.zero, Vector2.one);
        backing.anchoredPosition = new Vector2(6f, -8f);
        Image backingImage = backing.gameObject.AddComponent<Image>();
        backingImage.color = new Color32(216, 163, 17, 255);
        backingImage.raycastTarget = false;

        RectTransform paper = OverlayLayout.CreateRegion("Paper", panel, Vector2.zero, Vector2.one);
        Image paperImage = paper.gameObject.AddComponent<Image>();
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
        DragAndDropEvents.NoteRequested += Show;
        ProtectionZone.ItemRejected += Show;
        nightClock.NightEnded += Hide;
    }

    private void OnDisable()
    {
        DragAndDropEvents.NoteRequested -= Show;
        ProtectionZone.ItemRejected -= Show;
        nightClock.NightEnded -= Hide;
        Hide();
    }

    private void Update()
    {
        if (note.activeSelf && Time.unscaledTime >= hideAt)
            Hide();
    }

    private void Show(string message)
    {
        if (!nightClock.IsPlayingNight)
            return;

        description.text = message;
        hideAt = Time.unscaledTime + displaySeconds;
        note.SetActive(true);
    }

    private void Hide() => note.SetActive(false);
}
