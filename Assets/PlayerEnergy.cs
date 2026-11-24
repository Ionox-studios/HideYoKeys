using UnityEngine;
using UnityEngine.UI;

public class PlayerEnergy : MonoBehaviour
{
    [Min(1f)] public float maxEnergy = 100f;
    [Min(0f)] public float openingCost = 10f;
    [Min(0f)] public float holdDrainPerSecond = 15f;
    [Min(0f)] public float roomSwapCost = 10f;
    [Min(0f)] public float recoveryPerSecond = 12f;
    [Range(0f, 1f)] public float minimumActionFraction = 0.1f;

    [SerializeField] private Image fillImage;
    [SerializeField] private Color fillColor = new Color(0.35f, 0.8f, 0.4f);
    [SerializeField] private Color lowEnergyColor = new Color(0.9f, 0.25f, 0.25f);
    [Tooltip("Optional background for the low-energy portion of the bar.")]
    [SerializeField] private RectTransform lowEnergyZone;
    [Tooltip("Optional Filled Image inside Low Energy Zone that displays the remaining energy in that section.")]
    [SerializeField] private Image lowEnergyFillImage;

    public static PlayerEnergy Active { get; private set; }
    public float CurrentEnergy { get; private set; }
    public float Fraction => Mathf.Clamp01(CurrentEnergy / Mathf.Max(1f, maxEnergy));
    public bool CanStartAction => CurrentEnergy > 0f && Fraction >= minimumActionFraction;

    private void Awake()
    {
        CurrentEnergy = Mathf.Max(1f, maxEnergy);
    }

    private void OnEnable()
    {
        if (Active != null && Active != this)
        {
            Debug.LogError("Use one active Player Energy component.", this);
            enabled = false;
            return;
        }

        Active = this;
        RefreshBar();
    }

    private void OnDisable()
    {
        if (Active == this)
            Active = null;
    }

    private void Update()
    {
        if (DragAndDropEvents.ActiveDrag != null)
            Spend(holdDrainPerSecond * Time.deltaTime);
        else
            SetEnergy(CurrentEnergy + Mathf.Max(0f, recoveryPerSecond) * Time.deltaTime);
    }

    public bool TrySpendForOpening()
    {
        if (!CanStartAction)
            return false;

        Spend(openingCost);
        return true;
    }

    public void SpendForRoomSwap()
    {
        Spend(roomSwapCost);
    }

    private void Spend(float amount)
    {
        SetEnergy(CurrentEnergy - Mathf.Max(0f, amount));

        if (CurrentEnergy <= 0f)
            DragAndDropEvents.ActiveDrag?.CancelDrag();
    }

    private void SetEnergy(float amount)
    {
        CurrentEnergy = Mathf.Clamp(amount, 0f, Mathf.Max(1f, maxEnergy));
        RefreshBar();
    }

    private void RefreshBar()
    {
        float fraction = Fraction;
        float threshold = Mathf.Clamp01(minimumActionFraction);
        bool hasSeparateLowEnergyFill = lowEnergyZone != null && lowEnergyFillImage != null;

        if (fillImage != null)
        {
            if (hasSeparateLowEnergyFill)
            {
                SetHorizontalRange(fillImage.rectTransform, threshold, 1f);
                fillImage.fillAmount = Mathf.InverseLerp(threshold, 1f, fraction);
                fillImage.color = fillColor;
            }
            else
            {
                fillImage.fillAmount = fraction;
                fillImage.color = CanStartAction ? fillColor : lowEnergyColor;
            }
        }

        if (lowEnergyZone != null)
            SetHorizontalRange(lowEnergyZone, 0f, threshold);

        if (!hasSeparateLowEnergyFill)
            return;

        lowEnergyFillImage.fillAmount = Mathf.InverseLerp(0f, threshold, fraction);
        lowEnergyFillImage.color = lowEnergyColor;
    }

    private static void SetHorizontalRange(RectTransform rect, float start, float end)
    {
        rect.anchorMin = new Vector2(start, rect.anchorMin.y);
        rect.anchorMax = new Vector2(end, rect.anchorMax.y);
        rect.offsetMin = new Vector2(0f, rect.offsetMin.y);
        rect.offsetMax = new Vector2(0f, rect.offsetMax.y);
    }
}
