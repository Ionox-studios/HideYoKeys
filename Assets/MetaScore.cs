using TMPro;
using UnityEngine;

[DefaultExecutionOrder(1)]
[RequireComponent(typeof(TextMeshProUGUI))]
public class MetaScore : MonoBehaviour
{
    private TextMeshProUGUI scoreText;
    private int? lastTotal;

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
        if (lastTotal == total)
        {
            return;
        }

        lastTotal = total;
        scoreText.text = SceneScore.ToDisplayScore(total).ToString("0.#");
    }
}
