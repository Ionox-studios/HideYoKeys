using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static OverlayLayout;

public sealed class MainMenu : MonoBehaviour
{
    private enum MenuDestination { Title, Credits, Gallery }

    private const string MenuScene = "Assets/Scenes/MainMenu.unity";
    private static MenuDestination destination;
    private static bool galleryUnlocked;
    private static GalleryEnding? requestedReplay;

    [SerializeField] private string gameplayScene = "Assets/Scenes/SampleScene.unity";
    [SerializeField] private GameObject menuArtwork;
    [SerializeField] private GameObject creditsOverlay;
    [SerializeField] private GameObject creditsButton;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private Font herFont;
    [SerializeField] private Sprite volumeHandle;
    [SerializeField] private MenuGallery.Entry[] galleryPhotos = Array.Empty<MenuGallery.Entry>();

    private AsyncOperation gameplayLoad;
    private MenuGallery gallery;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMenuState()
    {
        destination = MenuDestination.Title;
        galleryUnlocked = false;
        requestedReplay = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeMasterVolume() => AudioListener.volume = 0.8f;

    private void Start()
    {
        CreateVolumeSlider();
        AudioSource music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0.33f;
        music.clip = menuMusic;
        if (menuMusic != null)
            music.Play();

        if (galleryUnlocked)
            UnlockGallery();

        if (destination == MenuDestination.Credits)
            OpenCredits();
        else if (destination == MenuDestination.Gallery)
            OpenGallery();
        destination = MenuDestination.Title;
    }

    private void CreateVolumeSlider()
    {
        RectTransform panel = CreateRegion("Master volume", menuArtwork.transform,
            new(0.018f, 0.86f), new(0.175f, 0.975f));
        panel.gameObject.AddComponent<Image>().color = new Color32(45, 32, 33, 225);

        RectTransform caption = CreateRegion("Volume label", panel, new(0.08f, 0.45f), new(0.92f, 0.95f));
        Text label = caption.gameObject.AddComponent<Text>();
        label.font = herFont;
        label.text = "Volume";
        label.alignment = TextAnchor.MiddleLeft;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 1;
        label.resizeTextMaxSize = 80;
        label.color = new Color32(255, 249, 235, 255);
        label.raycastTarget = false;

        RectTransform control = CreateRegion("Slider", panel, Vector2.zero, new(1f, 0.48f));
        control.gameObject.AddComponent<Image>().color = Color.clear;
        RectTransform track = CreateRegion("Track", control, new(0.1f, 0.44f), new(0.9f, 0.56f));
        track.gameObject.AddComponent<Image>().color = label.color;
        RectTransform travel = CreateRegion("Handle area", control, new(0.1f, 0.14f), new(0.9f, 0.86f));
        RectTransform handle = CreateRegion("Cacophony light", travel, Vector2.zero, Vector2.up);
        var aspect = handle.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        Image lamp = handle.gameObject.AddComponent<Image>();
        lamp.sprite = volumeHandle;
        lamp.preserveAspect = true;

        Slider slider = control.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.handleRect = handle;
        slider.targetGraphic = lamp;
        slider.SetValueWithoutNotify(AudioListener.volume);
        slider.onValueChanged.AddListener(value => AudioListener.volume = value);
    }

    private void OnDestroy() => gallery?.Dispose();

    internal static bool ReturnToCredits() => ReturnToMenu(MenuDestination.Credits);

    internal static bool ReturnToGallery() => ReturnToMenu(MenuDestination.Gallery);

    private static bool ReturnToMenu(MenuDestination nextDestination)
    {
        int buildIndex = SceneUtility.GetBuildIndexByScenePath(MenuScene);
        if (buildIndex < 0)
        {
            Debug.LogError($"The main menu is missing from the build scene list: {MenuScene}");
            return false;
        }

        destination = nextDestination;
        SceneManager.LoadSceneAsync(buildIndex);
        return true;
    }

    internal static GalleryEnding? TakeGalleryReplay()
    {
        GalleryEnding? ending = requestedReplay;
        requestedReplay = null;
        return ending;
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || gameplayLoad != null)
            return;

        if (creditsOverlay.activeSelf)
            CloseCredits();
        else if (gallery?.IsOpen == true)
            CloseGallery();
    }

    public void Play() => LoadGameplay(null);

    private void LoadGameplay(GalleryEnding? ending)
    {
        if (gameplayLoad != null)
            return;

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(gameplayScene);
        if (buildIndex < 0)
        {
            Debug.LogError($"The gameplay scene is missing from the build scene list: {gameplayScene}", this);
            return;
        }

        requestedReplay = ending;
        gameplayLoad = SceneManager.LoadSceneAsync(buildIndex);
    }

    internal void UnlockGallery()
    {
        galleryUnlocked = true;
        gallery ??= new MenuGallery((RectTransform)menuArtwork.transform, herFont, galleryPhotos,
            OpenGallery, CloseGallery, ending => LoadGameplay(ending));
    }

    private void OpenGallery()
    {
        menuArtwork.SetActive(false);
        eventSystem.SetSelectedGameObject(gallery.Open());
    }

    private void CloseGallery()
    {
        gallery.Close();
        menuArtwork.SetActive(true);
        eventSystem.SetSelectedGameObject(gallery.TitleButton);
    }

    public void OpenCredits()
    {
        menuArtwork.SetActive(false);
        creditsOverlay.SetActive(true);
        eventSystem.SetSelectedGameObject(creditsOverlay);
    }

    public void CloseCredits()
    {
        creditsOverlay.SetActive(false);
        menuArtwork.SetActive(true);
        eventSystem.SetSelectedGameObject(creditsButton);
    }
}
