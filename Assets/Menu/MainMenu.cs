using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameplayScene = "Assets/Scenes/SampleScene.unity";
    [SerializeField] private GameObject menuArtwork;
    [SerializeField] private GameObject creditsOverlay;
    [SerializeField] private GameObject creditsButton;
    [SerializeField] private EventSystem eventSystem;

    private AsyncOperation gameplayLoad;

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
    }

    public void CloseCredits()
    {
        creditsOverlay.SetActive(false);
        menuArtwork.SetActive(true);
        eventSystem.SetSelectedGameObject(creditsButton);
    }
}
