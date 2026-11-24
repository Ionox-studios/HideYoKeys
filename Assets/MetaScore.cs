using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1)]
[RequireComponent(typeof(Text))]
public class MetaScore : MonoBehaviour
{
    private Text scoreText;
    private int? lastTotal;

    private void Awake()
    {
        scoreText = GetComponent<Text>();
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
        scoreText.text = total.ToString(CultureInfo.InvariantCulture);
    }
}
