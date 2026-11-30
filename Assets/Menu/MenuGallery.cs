using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

internal enum GalleryEnding { ScoreFail, Worse, Prison, Murder, Insanity }

internal sealed class MenuGallery
{
    [Serializable]
    internal struct Entry
    {
        public GalleryEnding ending;
        public Texture2D photo;
    }

    private static readonly Color32 Ink = new(255, 249, 235, 255);
    private readonly TMP_FontAsset face;
    private readonly RectTransform panel;
    private readonly Button back;
    private readonly Button firstPhoto;

    internal GameObject TitleButton { get; }
    internal bool IsOpen => panel.gameObject.activeSelf;

    internal MenuGallery(RectTransform artwork, Font herFont, Entry[] entries,
        Action open, Action close, Action<GalleryEnding> replay)
    {
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        face = IntroSequence.CreateFace(herFont, fallback);
        TMP_FontAsset font = face != null ? face : fallback;

        RectTransform title = CreateRegion("Gallery button", artwork, new(0.41f, 0.89f), new(0.59f, 0.98f));
        TitleButton = AddTextButton(title, "Gallery", font, 56f, open).gameObject;

        panel = CreateRegion("Gallery overlay", artwork.parent, Vector2.zero, Vector2.one);
        panel.gameObject.AddComponent<Image>().color = new Color32(24, 18, 20, 255);
        RectTransform content = CreateRegion("Gallery content", panel, Vector2.zero, Vector2.one);
        var fit = content.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;

        TMP_Text heading = CreateLabel("Gallery title", content, new(0.25f, 0.77f), new(0.75f, 0.95f),
            font, Ink, 90f, TextAlignmentOptions.Center);
        heading.text = "Gallery";

        RectTransform backRegion = CreateRegion("Back button", content, new(0.78f, 0.83f), new(0.94f, 0.92f));
        back = AddTextButton(backRegion, "Back", font, 48f, close);

        RectTransform photos = CreateRegion("Ending photos", content, new(0.06f, 0.21f), new(0.94f, 0.72f));
        for (int index = 0; index < entries.Length; index++)
        {
            Entry entry = entries[index];
            float left = (index + 0.06f) / entries.Length;
            float right = (index + 0.94f) / entries.Length;
            RectTransform slot = CreateRegion($"{entry.ending} ending", photos, new(left, 0f), new(right, 1f));
            Image paper = PolaroidEnding.CreatePolaroid(slot, entry.photo).GetComponent<Image>();
            Button button = AddButton(paper, () => replay(entry.ending));
            firstPhoto ??= button;
        }

        RectTransform insanity = CreateRegion("Tell-Tale Keys button", content, new(0.34f, 0.07f), new(0.66f, 0.18f));
        AddTextButton(insanity, "Tell-Tale Keys", font, 48f, () => replay(GalleryEnding.Insanity));

        Close();
    }

    internal GameObject Open()
    {
        panel.gameObject.SetActive(true);
        return (firstPhoto ?? back).gameObject;
    }

    internal void Close() => panel.gameObject.SetActive(false);

    internal void Dispose()
    {
        if (face != null)
            UnityEngine.Object.Destroy(face);
    }

    private static Button AddTextButton(RectTransform rect, string text, TMP_FontAsset font, float size,
        Action click)
    {
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color32(61, 43, 40, 255);
        Button button = AddButton(background, click);
        TMP_Text label = CreateLabel(text, rect, new(0.06f, 0.1f), new(0.94f, 0.9f),
            font, Ink, size, TextAlignmentOptions.Center);
        label.text = text;
        return button;
    }

    private static Button AddButton(Image image, Action click)
    {
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => click());
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 226, 172, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(221, 178, 126, 255);
        button.colors = colors;
        return button;
    }
}
