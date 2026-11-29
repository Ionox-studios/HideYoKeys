using UnityEngine;
using UnityEngine.UI;

public class PlayerEnergy : MonoBehaviour
{
    private const float StrengthMultiplier = 2f;

    [Min(1f)] public float maxEnergy = 100f;
    [Min(0f)] public float openingCost = 10f;
    [Min(0f)] public float holdDrainPerSecond = 15f;
    [Min(0f)] public float roomSwapCost = 10f;
    [Min(0f)] public float recoveryPerSecond = 12f;
    [Range(0f, 1f)] public float minimumActionFraction = 0.1f;

    [SerializeField] private Image fillImage;

    private bool isStronger;

    public static PlayerEnergy Active { get; private set; }
    public float CurrentEnergy { get; private set; }
    public float Fraction => Mathf.Clamp01(CurrentEnergy / Capacity);
    public bool CanStartAction => CurrentEnergy > 0f && Fraction >= minimumActionFraction;

    private float Capacity => Mathf.Max(1f, maxEnergy) * (isStronger ? StrengthMultiplier : 1f);

    private void Awake()
    {
        CurrentEnergy = Capacity;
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

    public void UnlockStronger()
    {
        if (isStronger)
            return;

        isStronger = true;
        SetEnergy(CurrentEnergy * StrengthMultiplier);
    }

    private void Spend(float amount)
    {
        SetEnergy(CurrentEnergy - Mathf.Max(0f, amount));

        if (CurrentEnergy <= 0f)
            DragAndDropEvents.ActiveDrag?.CancelDrag();
    }

    private void SetEnergy(float amount)
    {
        CurrentEnergy = Mathf.Clamp(amount, 0f, Capacity);
        RefreshBar();
    }

    private void RefreshBar()
    {
        if (fillImage != null)
            fillImage.fillAmount = Fraction;
    }
}
