using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

public class IntroSequence : MonoBehaviour
{
    internal const float HerStoryMaxFontSize = 56f;
    internal const float HisStoryMaxFontSize = 34f;

    private const float MinimumStorySeconds = 1.2f;
    private const float CharactersPerSecond = 42.5f;
    private const float BlackoutFadeSeconds = 0.45f;
    private const float BlackoutHoldSeconds = 0.35f;

    private static readonly string[] HerPages =
    {
        "I woke up one day, all alone in this house.\n\n"
            + "I'm trapped here.\n\n"
            + "Then I learned that you live here.\n\n"
            + "My voice and touch couldn't reach you. It feels lonely.\n\n"
            + "At first I could only move your house keys, but now I could move a little more.",
        "Please pay attention to me.\n\nDon't leave me.\n\n...\n\nI'll miss you."
    };

    private static readonly string[] HisPages =
    {
        "I woke up, and I was alone. Still. In this damn house. I know I trapped myself here. Why can't I get myself to leave?\n\n"
            + "I either drank too much or there's a ghost living in my apartment...\n\n"
            + "But sometimes I feel chills. Maybe that’s what your absence feels like.\n\n"
            + "It took me two hours to find my keys yesterday...",
        "I should really clean up my space...\n\nOr maybe it’s time for me to finally move away.\n\n...\n\n"
            + "Why did you have to leave me? I miss you."
    };

    private static readonly Color32 HerBlue = new(124, 182, 255, 255);
    private static readonly Color32 HisRed = new(255, 114, 114, 255);

    [SerializeField] private Font herFont;
    [SerializeField] private Font hisFont;
    [SerializeField] private Sprite tutorialArtwork;

    private enum Screen { Story, Blackout, Tutorial }

    private GameObject background;
    private CanvasGroup content;
    private TMP_Text herText;
    private TMP_Text hisText;
    private Image tutorialImage;
    private TMP_Text tutorialPrompt;
    private TMP_Text prompt;
    private TMP_FontAsset herFace;
    private TMP_FontAsset hisFace;
    internal TMP_FontAsset HerFace => herFace;
    internal TMP_FontAsset HisFace => hisFace;
    private Screen screen;
    private int page;
    private bool storyRevealed;
    private float screenStartedAt;
    private float storyDuration;
    private float herRevealProgress;

    public void Play(TMP_FontAsset fallback)
    {
        if (background == null)
        {
            PrepareFaces(fallback);

            RectTransform panel = CreateRegion("Intro", transform, Vector2.zero, Vector2.one);
            background = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Color.black;
            RectTransform body = CreateRegion("Intro content", panel, Vector2.zero, Vector2.one);
            content = body.gameObject.AddComponent<CanvasGroup>();

            herText = CreateLabel("Her story", body, new(0.06f, 0.16f), new(0.49f, 0.84f),
                herFace != null ? herFace : fallback, HerBlue, HerStoryMaxFontSize, TextAlignmentOptions.TopLeft);
            herText.OnPreRenderText += ApplyHerLineFade;
            hisText = CreateLabel("His story", body, new(0.53f, 0.2f), new(0.9f, 0.84f),
                hisFace != null ? hisFace : fallback, HisRed, HisStoryMaxFontSize, TextAlignmentOptions.TopLeft);
            RectTransform tutorial = CreateRegion("Tutorial artwork", body, new(0f, 0.09f), Vector2.one);
            tutorialImage = tutorial.gameObject.AddComponent<Image>();
            tutorialImage.sprite = tutorialArtwork;
            tutorialImage.preserveAspect = true;
            tutorialImage.raycastTarget = false;
            tutorialPrompt = CreateLabel("Tutorial continue prompt", body, new(0.1f, 0.01f), new(0.9f, 0.08f),
                fallback, Color.white, 18f, TextAlignmentOptions.Center);
            tutorialPrompt.text = "Click to continue";
            prompt = CreateLabel("Continue prompt", body, new(0.1f, 0.06f), new(0.9f, 0.14f),
                fallback, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        }

        background.SetActive(true);
        prompt.font = fallback;
        prompt.gameObject.SetActive(true);
        tutorialImage.gameObject.SetActive(false);
        tutorialPrompt.gameObject.SetActive(false);
        herText.gameObject.SetActive(true);
        hisText.gameObject.SetActive(true);
        ShowStory(0);
    }

    public bool Advance()
    {
        switch (screen)
        {
            case Screen.Story when !storyRevealed:
                RevealStory();
                break;
            case Screen.Story when page + 1 < HerPages.Length:
                ShowStory(page + 1);
                break;
            case Screen.Story:
                screen = Screen.Blackout;
                screenStartedAt = Time.unscaledTime;
                break;
            case Screen.Tutorial:
                return true;
        }

        return false;
    }

    public void Hide()
    {
        if (background != null)
            background.SetActive(false);
    }

    private void Update()
    {
        if (background == null || !background.activeInHierarchy)
            return;

        float elapsed = Time.unscaledTime - screenStartedAt;
        if (screen == Screen.Story && !storyRevealed)
        {
            if (elapsed >= storyDuration)
            {
                RevealStory();
            }
            else
            {
                SetHerRevealProgress(elapsed / storyDuration);
                hisText.maxVisibleCharacters = Mathf.FloorToInt(elapsed * CharactersPerSecond);
            }
        }
        else if (screen == Screen.Blackout)
        {
            content.alpha = 1f - Mathf.SmoothStep(0f, 1f, elapsed / BlackoutFadeSeconds);
            if (elapsed >= BlackoutFadeSeconds + BlackoutHoldSeconds)
                ShowTutorial();
        }
    }

    private void ShowStory(int index)
    {
        screen = Screen.Story;
        screenStartedAt = Time.unscaledTime;
        page = index;
        storyRevealed = false;
        storyDuration = Mathf.Max(MinimumStorySeconds, HisPages[index].Length / CharactersPerSecond);
        content.alpha = 1f;
        herRevealProgress = 0f;
        herText.text = HerPages[index];
        herText.ForceMeshUpdate();
        hisText.maxVisibleCharacters = 0;
        hisText.text = HisPages[index];
        prompt.text = "Click to reveal";
    }

    private void RevealStory()
    {
        storyRevealed = true;
        SetHerRevealProgress(1f);
        hisText.maxVisibleCharacters = int.MaxValue;
        prompt.text = "Click to continue";
    }

    private void SetHerRevealProgress(float progress)
    {
        herRevealProgress = progress;
        ApplyHerLineFade(herText.textInfo);
        herText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private void ApplyHerLineFade(TMP_TextInfo textInfo)
    {
        float lineProgress = herRevealProgress * textInfo.lineCount;
        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[i];
            if (!character.isVisible)
                continue;

            byte alpha = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0f, 255f, lineProgress - character.lineNumber));
            Color32[] colors = textInfo.meshInfo[character.materialReferenceIndex].colors32;
            for (int vertex = character.vertexIndex; vertex < character.vertexIndex + 4; vertex++)
                colors[vertex].a = alpha;
        }
    }

    private void ShowTutorial()
    {
        screen = Screen.Tutorial;
        herText.gameObject.SetActive(false);
        hisText.gameObject.SetActive(false);
        prompt.gameObject.SetActive(false);
        tutorialImage.gameObject.SetActive(true);
        tutorialPrompt.gameObject.SetActive(true);
        content.alpha = 1f;
    }

    internal void PrepareFaces(TMP_FontAsset fallback)
    {
        herFace ??= CreateFace(herFont, fallback);
        hisFace ??= CreateFace(hisFont, fallback);
    }

    internal static TMP_FontAsset CreateFace(Font font, TMP_FontAsset fallback)
    {
        if (font == null)
            return null;

        TMP_FontAsset face = TMP_FontAsset.CreateFontAsset(font);
        if (face != null && fallback != null)
            face.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        return face;
    }

    private void OnDestroy()
    {
        if (herFace != null)
            Destroy(herFace);
        if (hisFace != null)
            Destroy(hisFace);
    }
}

internal static class OverlayLayout
{
    internal static RectTransform CreateRegion(string name, Transform parent, Vector2 min, Vector2 max)
    {
        RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static TMP_Text CreateLabel(string name, Transform parent, Vector2 min, Vector2 max,
        TMP_FontAsset font, Color32 color, float maxSize, TextAlignmentOptions alignment)
    {
        var label = CreateRegion(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.color = color;
        label.raycastTarget = false;
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12f;
        label.fontSizeMax = maxSize;
        return label;
    }

}
