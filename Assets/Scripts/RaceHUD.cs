using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Displays live fuel gauge, coins, bottom speedometer, track route progress, run timer, and audio toggle.
/// </summary>
public class RaceHUD : MonoBehaviour
{
    private static readonly string[] LevelDisplayNames =
    {
        "ТРАСА 1 • ПАГОРБИ",
        "ТРАСА 2 • ЗОЛОТИЙ КАНЬЙОН",
        "ТРАСА 3 • ВИСОКІ ВЕРШИНИ"
    };

    [Header("References")]
    [SerializeField] private FuelSystem fuelSystem;
    [SerializeField] private Rigidbody2D carRigidbody;

    [Header("Fuel UI")]
    [SerializeField] private Image fuelFillImage;
    [SerializeField] private Text fuelValueText;
    [SerializeField] private GameObject lowFuelWarning;
    [SerializeField] private Color normalFuelColor = new Color(0.22f, 0.80f, 0.40f, 1f);
    [SerializeField] private Color midFuelColor = new Color(0.95f, 0.72f, 0.18f, 1f);
    [SerializeField] private Color lowFuelColor = new Color(0.94f, 0.27f, 0.24f, 1f);

    [Header("Coins & Speed UI")]
    [SerializeField] private Text totalCoinsText;
    [SerializeField] private Text runCoinsText;
    [SerializeField] private Text speedText;
    [SerializeField] private Image speedFillImage;

    [Header("Progress, Timer & Audio UI")]
    [SerializeField] private Image progressFillImage;
    [SerializeField] private RectTransform progressTrackRect;
    [SerializeField] private RectTransform progressCarMarker;
    [SerializeField] private Text progressText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text levelTitleText;
    [SerializeField] private Text muteButtonLabel;

    private float startX;
    private float finishX;
    private bool hasTrackBounds;
    private Text lowFuelWarningText;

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

        if (lowFuelWarning != null)
        {
            lowFuelWarningText = lowFuelWarning.GetComponentInChildren<Text>(true);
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

        if (RaceAudioManager.Instance != null)
        {
            RaceAudioManager.Instance.OnMuteChanged += HandleMuteChanged;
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

        if (RaceAudioManager.Instance != null)
        {
            RaceAudioManager.Instance.OnMuteChanged -= HandleMuteChanged;
        }
    }

    private void Start()
    {
        ResolveTrackBounds();

        if (fuelSystem != null)
        {
            HandleFuelChanged(fuelSystem.CurrentFuel, fuelSystem.MaxFuel);
        }
        RefreshCoins();
        HandleRunCoinsChanged(RaceGameManager.Instance != null ? RaceGameManager.Instance.RunCoins : 0);

        if (levelTitleText != null)
        {
            int idx = SceneManager.GetActiveScene().buildIndex;
            levelTitleText.text = idx >= 0 && idx < LevelDisplayNames.Length
                ? LevelDisplayNames[idx]
                : $"ТРАСА {idx + 1}";
        }

        if (RaceAudioManager.Instance != null)
        {
            HandleMuteChanged(RaceAudioManager.Instance.IsMuted);
        }
    }

    private void Update()
    {
        if (carRigidbody != null)
        {
            int kmh = Mathf.RoundToInt(carRigidbody.velocity.magnitude * 3.6f);
            if (speedText != null)
            {
                speedText.text = $"{kmh} км/год";
            }
            if (speedFillImage != null)
            {
                speedFillImage.fillAmount = Mathf.Clamp01(kmh / 70f);
            }
        }

        if (timerText != null && RaceGameManager.Instance != null)
        {
            timerText.text = RaceGameManager.FormatTime(RaceGameManager.Instance.RunTimeSeconds);
        }

        if (hasTrackBounds && carRigidbody != null)
        {
            float progress = Mathf.Clamp01(Mathf.InverseLerp(startX, finishX, carRigidbody.position.x));
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = progress;
            }
            if (progressCarMarker != null && progressTrackRect != null)
            {
                float width = progressTrackRect.rect.width;
                progressCarMarker.anchoredPosition = new Vector2(width * progress, 0f);
            }
            if (progressText != null)
            {
                progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
            }
        }

        if (lowFuelWarning != null && lowFuelWarning.activeSelf && lowFuelWarningText != null)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f);
            Color c = lowFuelWarningText.color;
            lowFuelWarningText.color = new Color(c.r, c.g, c.b, pulse);
        }
    }

    private void ResolveTrackBounds()
    {
        FinishZone finish = FindObjectOfType<FinishZone>();
        if (carRigidbody != null && finish != null)
        {
            startX = carRigidbody.position.x;
            finishX = finish.transform.position.x;
            hasTrackBounds = finishX > startX + 1f;
        }
    }

    private void HandleFuelChanged(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (fuelFillImage != null)
        {
            fuelFillImage.fillAmount = ratio;
            bool isLow = fuelSystem != null && fuelSystem.IsLowFuel;
            if (isLow)
            {
                fuelFillImage.color = lowFuelColor;
            }
            else if (ratio < 0.5f)
            {
                fuelFillImage.color = Color.Lerp(midFuelColor, normalFuelColor, (ratio - 0.25f) / 0.25f);
            }
            else
            {
                fuelFillImage.color = normalFuelColor;
            }
        }

        if (fuelValueText != null)
        {
            fuelValueText.text = $"{Mathf.CeilToInt(current)}/{Mathf.RoundToInt(max)}";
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
            totalCoinsText.text = $"{UpgradeManager.Coins}";
        }
    }

    private void HandleRunCoinsChanged(int runCoins)
    {
        if (runCoinsText != null)
        {
            runCoinsText.text = $"+{runCoins} заїзд";
        }
        RefreshCoins();
    }

    private void HandleMuteChanged(bool isMuted)
    {
        if (muteButtonLabel != null)
        {
            muteButtonLabel.text = isMuted ? "ТИХО" : "ЗВУК";
        }
    }
}
