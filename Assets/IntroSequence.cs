using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

public class IntroSequence : MonoBehaviour
{
    internal const float HerStoryMaxFontSize = 56f;
    internal const float HisStoryMaxFontSize = 34f;

    private const float FadeSeconds = 1.2f;
    private const float CharactersPerSecond = 105f;
    private const float BlackoutFadeSeconds = 0.45f;
    private const float BlackoutHoldSeconds = 0.35f;

    private const string Objective = "Hide his keys and move his stuff, if he feels you are gone he'll move out.\n"
        + "If his paranoia drops to 0 he will leave.\n"
        + "Find clues to  figure out who you both are.\n"
        + "For every clue I find, something changes.";

    private static readonly string[] HerPages =
    {
        "I woke up one day, all alone in this house. I was trapped and couldn't leave.\n\n"
            + "And then you came along.\n\n"
            + "My arms would phase right through you and you couldn't hear me. I couldn't even see you in the day time.\n\n"
            + "At first, I could only move your house keys...",
        "Please pay attention to me.\n\nDon't leave me.\n\n...\n\nI won't let you leave."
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

    private enum Screen { Story, Blackout, Objective }

    private GameObject background;
    private CanvasGroup content;
    private TMP_Text herText;
    private TMP_Text hisText;
    private TMP_Text objectiveText;
    private TMP_Text prompt;
    private TMP_FontAsset herFace;
    private TMP_FontAsset hisFace;
    internal TMP_FontAsset HerFace => herFace;
    internal TMP_FontAsset HisFace => hisFace;
    private Screen screen;
    private int page;
    private bool storyRevealed;
    private float screenStartedAt;

    public void Play(TMP_FontAsset fallback)
    {
        if (background == null)
        {
            herFace = CreateFace(herFont, fallback);
            hisFace = CreateFace(hisFont, fallback);

            RectTransform panel = CreateRegion("Intro", transform, Vector2.zero, Vector2.one);
            background = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Color.black;
            RectTransform body = CreateRegion("Intro content", panel, Vector2.zero, Vector2.one);
            content = body.gameObject.AddComponent<CanvasGroup>();

            herText = CreateLabel("Her story", body, new(0.06f, 0.16f), new(0.49f, 0.84f),
                herFace != null ? herFace : fallback, HerBlue, HerStoryMaxFontSize, TextAlignmentOptions.TopLeft);
            hisText = CreateLabel("His story", body, new(0.53f, 0.2f), new(0.9f, 0.84f),
                hisFace != null ? hisFace : fallback, HisRed, HisStoryMaxFontSize, TextAlignmentOptions.TopLeft);
            objectiveText = CreateLabel("Objective", body, new(0.13f, 0.37f), new(0.87f, 0.63f),
                herText.font, HerBlue, 46f, TextAlignmentOptions.Center);
            prompt = CreateLabel("Continue prompt", body, new(0.1f, 0.06f), new(0.9f, 0.14f),
                fallback, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        }

        background.SetActive(true);
        objectiveText.gameObject.SetActive(false);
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
            case Screen.Objective:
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
            herText.alpha = Mathf.SmoothStep(0f, 1f, elapsed / FadeSeconds);
            hisText.maxVisibleCharacters = Mathf.FloorToInt(elapsed * CharactersPerSecond);
            if (elapsed >= FadeSeconds && hisText.maxVisibleCharacters >= HisPages[page].Length)
                RevealStory();
        }
        else if (screen == Screen.Blackout)
        {
            content.alpha = 1f - Mathf.SmoothStep(0f, 1f, elapsed / BlackoutFadeSeconds);
            if (elapsed >= BlackoutFadeSeconds + BlackoutHoldSeconds)
                ShowObjective();
        }
    }

    private void ShowStory(int index)
    {
        screen = Screen.Story;
        screenStartedAt = Time.unscaledTime;
        page = index;
        storyRevealed = false;
        content.alpha = 1f;
        herText.alpha = 0f;
        herText.text = HerPages[index];
        hisText.maxVisibleCharacters = 0;
        hisText.text = HisPages[index];
        prompt.text = "Click to reveal";
    }

    private void RevealStory()
    {
        storyRevealed = true;
        herText.alpha = 1f;
        hisText.maxVisibleCharacters = int.MaxValue;
        prompt.text = "Click to continue";
    }

    private void ShowObjective()
    {
        screen = Screen.Objective;
        herText.gameObject.SetActive(false);
        hisText.gameObject.SetActive(false);
        objectiveText.text = Objective;
        objectiveText.gameObject.SetActive(true);
        prompt.text = "Click to start";
        content.alpha = 1f;
    }

    private static TMP_FontAsset CreateFace(Font font, TMP_FontAsset fallback)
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
