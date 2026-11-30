using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays live fuel level, coin counters, speed/level info, and low-fuel warning.
/// </summary>
public class RaceHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FuelSystem fuelSystem;
    [SerializeField] private Rigidbody2D carRigidbody;

    [Header("Fuel UI")]
    [SerializeField] private Image fuelFillImage;
    [SerializeField] private Text fuelValueText;
    [SerializeField] private GameObject lowFuelWarning;
    [SerializeField] private Color normalFuelColor = new Color(0.22f, 0.78f, 0.35f, 1f);
    [SerializeField] private Color lowFuelColor = new Color(0.92f, 0.25f, 0.2f, 1f);

    [Header("Coins & Info UI")]
    [SerializeField] private Text totalCoinsText;
    [SerializeField] private Text runCoinsText;
    [SerializeField] private Text speedText;

    private void Awake()
    {
        // Ensure the full-screen HUD container never intercepts pointer clicks meant for menus underneath.
        Image containerImage = GetComponent<Image>();
        if (containerImage != null)
        {
            containerImage.raycastTarget = false;
        }

        if (fuelSystem == null)
        {
            fuelSystem = FindObjectOfType<FuelSystem>();
        }

        if (carRigidbody == null && fuelSystem != null)
        {
            carRigidbody = fuelSystem.GetComponent<Rigidbody2D>();
        }
    }

    private void OnEnable()
    {
        if (fuelSystem != null)
        {
            fuelSystem.OnFuelChanged += HandleFuelChanged;
        }
        UpgradeManager.OnProgressChanged += RefreshCoins;

        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.OnRunCoinsChanged += HandleRunCoinsChanged;
        }
    }

    private void OnDisable()
    {
        if (fuelSystem != null)
        {
            fuelSystem.OnFuelChanged -= HandleFuelChanged;
        }
        UpgradeManager.OnProgressChanged -= RefreshCoins;

        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.OnRunCoinsChanged -= HandleRunCoinsChanged;
        }
    }

    private void Start()
    {
        if (fuelSystem != null)
        {
            HandleFuelChanged(fuelSystem.CurrentFuel, fuelSystem.MaxFuel);
        }
        RefreshCoins();
        HandleRunCoinsChanged(RaceGameManager.Instance != null ? RaceGameManager.Instance.RunCoins : 0);
    }

    private void Update()
    {
        if (speedText != null && carRigidbody != null)
        {
            int kmh = Mathf.RoundToInt(carRigidbody.velocity.magnitude * 3.6f);
            speedText.text = $"{kmh} км/год";
        }
    }

    private void HandleFuelChanged(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (fuelFillImage != null)
        {
            fuelFillImage.fillAmount = ratio;
            bool isLow = fuelSystem != null && fuelSystem.IsLowFuel;
            fuelFillImage.color = isLow ? lowFuelColor : normalFuelColor;
        }

        if (fuelValueText != null)
        {
            fuelValueText.text = $"Паливо: {Mathf.CeilToInt(current)}/{Mathf.RoundToInt(max)}";
        }

        if (lowFuelWarning != null && fuelSystem != null)
        {
            lowFuelWarning.SetActive(fuelSystem.IsLowFuel && !fuelSystem.IsOutOfFuel);
        }
    }

    private void RefreshCoins()
    {
        if (totalCoinsText != null)
        {
            totalCoinsText.text = $"Монети: {UpgradeManager.Coins}";
        }
    }

    private void HandleRunCoinsChanged(int runCoins)
    {
        if (runCoinsText != null)
        {
            runCoinsText.text = $"+{runCoins} за заїзд";
        }
        RefreshCoins();
    }
}
