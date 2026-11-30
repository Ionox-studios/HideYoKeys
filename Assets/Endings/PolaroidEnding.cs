using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

public sealed class PolaroidEnding : MonoBehaviour
{
    private const float PhotoFadeSeconds = 5f;
    private const float CharactersPerSecond = 34f;

    [SerializeField] private Texture2D[] pictures = Array.Empty<Texture2D>();
    [SerializeField, TextArea] private string opening = string.Empty;
    [SerializeField, TextArea] private string closing = string.Empty;
    [SerializeField] private bool useHerFont;
    [SerializeField] private bool useRedText;
    [SerializeField] private Color backgroundColor = Color.black;

    private GameObject background;
    private CanvasGroup[] photos;
    private TMP_Text openingText;
    private TMP_Text closingText;
    private TMP_Text prompt;
    private string formattedOpening;
    private int openingCharacterCount;
    private int closingCharacterCount;
    private float startedAt;

    internal bool CanContinue { get; private set; }
    internal Color BackgroundColor => backgroundColor;

    internal void FormatOpening(long value) => formattedOpening = string.Format(opening, value);
    internal void FormatOpening(string value) => formattedOpening = string.Format(opening, value);

    internal void Show(TMP_FontAsset uiFont, IntroSequence intro, bool galleryReplay)
    {
        if (background == null)
            BuildLayout(uiFont, intro, galleryReplay);

        background.SetActive(true);
        startedAt = Time.unscaledTime;
        CanContinue = false;
        openingText.text = formattedOpening ?? opening;
        openingText.ForceMeshUpdate();
        closingText.ForceMeshUpdate();
        openingCharacterCount = openingText.textInfo.characterCount;
        closingCharacterCount = closingText.textInfo.characterCount;
        openingText.maxVisibleCharacters = 0;
        closingText.maxVisibleCharacters = 0;
        prompt.gameObject.SetActive(false);
        foreach (CanvasGroup photo in photos)
            photo.alpha = 0f;
    }

    internal void Hide()
    {
        if (background != null)
            background.SetActive(false);
    }

    private void Update()
    {
        if (background == null || !background.activeInHierarchy || CanContinue)
            return;

        float elapsed = Time.unscaledTime - startedAt;
        for (int index = 0; index < photos.Length; index++)
        {
            float progress = (elapsed - index * PhotoFadeSeconds) / PhotoFadeSeconds;
            photos[index].alpha = Mathf.SmoothStep(0f, 1f, progress);
        }

        int characters = Mathf.FloorToInt(elapsed * CharactersPerSecond);
        openingText.maxVisibleCharacters = Mathf.Min(characters, openingCharacterCount);
        closingText.maxVisibleCharacters = Mathf.Clamp(characters - openingCharacterCount, 0, closingCharacterCount);

        CanContinue = elapsed >= photos.Length * PhotoFadeSeconds
            && characters >= openingCharacterCount + closingCharacterCount;
        if (CanContinue)
            prompt.gameObject.SetActive(true);
    }

    private void BuildLayout(TMP_FontAsset uiFont, IntroSequence intro, bool galleryReplay)
    {
        RectTransform panel = CreateRegion("Polaroid ending", transform, Vector2.zero, Vector2.one);
        background = panel.gameObject;
        panel.gameObject.AddComponent<Image>().color = backgroundColor;

        bool useHerFace = useHerFont || galleryReplay;
        TMP_FontAsset storyFont = (useHerFace ? intro?.HerFace : intro?.HisFace) ?? uiFont;
        Color32 storyColor = useHerFont && !useRedText ? new(124, 182, 255, 255) : new(255, 114, 114, 255);
        float storyMaxFontSize = useHerFace ? IntroSequence.HerStoryMaxFontSize : IntroSequence.HisStoryMaxFontSize;
        openingText = CreateLabel("Opening", panel, new(0.08f, 0.74f), new(0.92f, 0.97f),
            storyFont, storyColor, storyMaxFontSize, TextAlignmentOptions.Center);
        closingText = CreateLabel("Closing", panel, new(0.08f, 0.09f), new(0.92f, 0.28f),
            storyFont, storyColor, storyMaxFontSize, TextAlignmentOptions.Center);
        closingText.text = closing;
        prompt = CreateLabel("Continue prompt", panel, new(0.1f, 0.02f), new(0.9f, 0.08f),
            galleryReplay ? storyFont : uiFont, new Color32(176, 176, 176, 255),
            galleryReplay ? 32f : 18f, TextAlignmentOptions.Center);
        prompt.text = galleryReplay ? "Click to return to Gallery" : "Click to return to credits";

        RectTransform row = CreateRegion("Polaroids", panel, new(0.06f, 0.29f), new(0.94f, 0.73f));
        photos = new CanvasGroup[pictures.Length];
        for (int index = 0; index < pictures.Length; index++)
        {
            float left = (index + 0.05f) / pictures.Length;
            float right = (index + 0.95f) / pictures.Length;
            RectTransform slot = CreateRegion($"Photo slot {index + 1}", row, new(left, 0), new(right, 1));
            photos[index] = CreatePolaroid(slot, pictures[index]);
        }
    }

    internal static CanvasGroup CreatePolaroid(RectTransform slot, Texture2D picture)
    {
        RectTransform frame = CreateRegion("Polaroid", slot, Vector2.zero, Vector2.one);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 84f / 96f;

        var paper = frame.gameObject.AddComponent<Image>();
        paper.color = new Color32(255, 250, 239, 255);
        paper.raycastTarget = false;

        // Match the square backing and bottom margin of the in-game Polaroids.
        RectTransform backing = CreateRegion("Photo backing", frame,
            new(6f / 84f, 18f / 96f), new(78f / 84f, 90f / 96f));
        var mat = backing.gameObject.AddComponent<Image>();
        mat.color = new Color32(220, 210, 188, 255);
        mat.raycastTarget = false;

        RectTransform art = CreateRegion("Ending art", backing, new(4f / 72f, 4f / 72f), new(68f / 72f, 68f / 72f));
        var image = art.gameObject.AddComponent<RawImage>();
        image.texture = picture;
        image.raycastTarget = false;

        return frame.gameObject.AddComponent<CanvasGroup>();
    }
}
