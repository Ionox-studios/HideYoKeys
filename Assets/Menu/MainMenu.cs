using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    private const string MenuScene = "Assets/Scenes/MainMenu.unity";
    private static bool showCreditsOnLoad;

    [SerializeField] private string gameplayScene = "Assets/Scenes/SampleScene.unity";
    [SerializeField] private GameObject menuArtwork;
    [SerializeField] private GameObject creditsOverlay;
    [SerializeField] private GameObject creditsButton;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip creditsMusic;

    private AsyncOperation gameplayLoad;
    private AudioSource music;

    private void Start()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0.33f;

        if (showCreditsOnLoad)
        {
            showCreditsOnLoad = false;
            OpenCredits();
            return;
        }

        UpdateMusic();
    }

    internal static bool ReturnToCredits()
    {
        int buildIndex = SceneUtility.GetBuildIndexByScenePath(MenuScene);
        if (buildIndex < 0)
        {
            Debug.LogError($"The main menu is missing from the build scene list: {MenuScene}");
            return false;
        }

        showCreditsOnLoad = true;
        SceneManager.LoadSceneAsync(buildIndex);
        return true;
    }

    private void Update()
    {
        if (creditsOverlay.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            CloseCredits();
    }

    public void Play()
    {
        if (gameplayLoad != null)
            return;

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(gameplayScene);
        if (buildIndex < 0)
        {
            Debug.LogError($"The gameplay scene is missing from the build scene list: {gameplayScene}", this);
            return;
        }

        gameplayLoad = SceneManager.LoadSceneAsync(buildIndex);
    }

    public void OpenCredits()
    {
        menuArtwork.SetActive(false);
        creditsOverlay.SetActive(true);
        eventSystem.SetSelectedGameObject(creditsOverlay);
        UpdateMusic();
    }

    public void CloseCredits()
    {
        creditsOverlay.SetActive(false);
        menuArtwork.SetActive(true);
        eventSystem.SetSelectedGameObject(creditsButton);
        UpdateMusic();
    }

    private void UpdateMusic()
    {
        AudioClip clip = creditsOverlay.activeSelf && creditsMusic != null ? creditsMusic : menuMusic;
        if (music == null || music.clip == clip)
            return;

        music.Stop();
        music.clip = clip;
        if (clip != null)
            music.Play();
    }
}
