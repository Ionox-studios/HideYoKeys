using TMPro;
using UnityEngine;

[DefaultExecutionOrder(1)]
[RequireComponent(typeof(TextMeshProUGUI))]
public class MetaScore : MonoBehaviour
{
    [SerializeField] private GameplayUI gameplayUI;

    private TextMeshProUGUI scoreText;
    private int? lastTotal;
    private int lastDay;
    private long lastGameScore;

    private void Awake()
    {
        scoreText = GetComponent<TextMeshProUGUI>();
        scoreText.raycastTarget = false;
    }

    private void Start()
    {
        SceneScore.RefreshItems();
    }

    private void LateUpdate()
    {
        int total = SceneScore.GetTotal();
        int day = gameplayUI != null ? gameplayUI.Day : 0;
        long gameScore = gameplayUI != null ? gameplayUI.GameScore : 0;
        if (lastTotal == total && lastDay == day && lastGameScore == gameScore)
        {
            return;
        }

        lastTotal = total;
        lastDay = day;
        lastGameScore = gameScore;
        string itemScore = SceneScore.ToDisplayScore(total).ToString("0.#");
        scoreText.text = gameplayUI != null
            ? $"Day {day}\nItem score {itemScore}\nGame score {gameScore}"
            : itemScore;
    }
}
