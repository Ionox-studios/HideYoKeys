using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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

    private void Start()
    {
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
