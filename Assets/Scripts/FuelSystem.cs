using System;
using UnityEngine;

/// <summary>
/// Manages vehicle fuel capacity, consumption while driving, and refueling.
/// </summary>
public class FuelSystem : MonoBehaviour
{
    [SerializeField] private float idleConsumptionPerSecond = 0.4f;
    [SerializeField] private float lowFuelThreshold = 0.25f;

    private float maxFuel = 100f;
    private float currentFuel = 100f;
    private float throttleConsumptionPerSecond = 7.5f;
    private bool notifiedEmpty;

    public event Action<float, float> OnFuelChanged;
    public event Action OnFuelEmpty;

    public float CurrentFuel => currentFuel;
    public float MaxFuel => maxFuel;
    public float NormalizedFuel => maxFuel > 0f ? Mathf.Clamp01(currentFuel / maxFuel) : 0f;
    public bool IsLowFuel => NormalizedFuel <= lowFuelThreshold;
    public bool IsOutOfFuel => currentFuel <= 0.001f;

    private void OnEnable()
    {
        UpgradeManager.OnProgressChanged += HandleUpgradesChanged;
    }

    private void OnDisable()
    {
        UpgradeManager.OnProgressChanged -= HandleUpgradesChanged;
    }

    private void Start()
    {
        ApplyUpgradeStats(refillToFull: true);
    }

    public void ApplyUpgradeStats(bool refillToFull)
    {
        float previousMax = maxFuel;
        maxFuel = UpgradeManager.GetMaxFuel();
        throttleConsumptionPerSecond = UpgradeManager.GetFuelConsumptionPerSecond();

        if (refillToFull)
        {
            currentFuel = maxFuel;
            notifiedEmpty = false;
        }
        else if (maxFuel > previousMax)
        {
            currentFuel = Mathf.Min(maxFuel, currentFuel + (maxFuel - previousMax));
        }

        OnFuelChanged?.Invoke(currentFuel, maxFuel);
    }

    /// <summary>
    /// Consumes fuel for the current simulation step based on throttle usage.
    /// </summary>
    public void ConsumeStep(bool isApplyingThrottle, float deltaTime)
    {
        if (IsOutOfFuel) return;

        float rate = isApplyingThrottle ? throttleConsumptionPerSecond : idleConsumptionPerSecond;
        if (rate <= 0f) return;

        currentFuel = Mathf.Max(0f, currentFuel - rate * deltaTime);
        OnFuelChanged?.Invoke(currentFuel, maxFuel);

        if (IsOutOfFuel && !notifiedEmpty)
        {
            notifiedEmpty = true;
            OnFuelEmpty?.Invoke();
        }
    }

    public void Refuel(float amount)
    {
        if (amount <= 0f) return;

        currentFuel = Mathf.Min(maxFuel, currentFuel + amount);
        if (currentFuel > 0.001f)
        {
            notifiedEmpty = false;
        }

        OnFuelChanged?.Invoke(currentFuel, maxFuel);
    }

    public void RefillFull()
    {
        currentFuel = maxFuel;
        notifiedEmpty = false;
        OnFuelChanged?.Invoke(currentFuel, maxFuel);
    }

    private void HandleUpgradesChanged()
    {
        ApplyUpgradeStats(refillToFull: false);
    }
}
