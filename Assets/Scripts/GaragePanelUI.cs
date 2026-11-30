using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the in-scene Garage / Car Upgrades panel.
/// </summary>
public class GaragePanelUI : MonoBehaviour
{
    [Serializable]
    public class UpgradeRowUI
    {
        public UpgradeType upgradeType;
        public Text titleText;
        public Text descriptionText;
        public Text levelText;
        public Text costText;
        public Button buyButton;
    }

    [SerializeField] private Text coinsText;
    [SerializeField] private UpgradeRowUI[] rows;

    private bool listenersBound;

    private void Awake()
    {
        BindButtons();
    }

    private void OnEnable()
    {
        UpgradeManager.OnProgressChanged += RefreshUI;
        BindButtons();
        RefreshUI();
    }

    private void OnDisable()
    {
        UpgradeManager.OnProgressChanged -= RefreshUI;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        RefreshUI();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void CloseFromButton()
    {
        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.CloseGarage();
        }
        else
        {
            Close();
            Time.timeScale = 1f;
        }
    }

    public void RestartFromButton()
    {
        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.RestartLevel();
        }
    }

    public void ResetProgressFromButton()
    {
        UpgradeManager.ResetProgress();
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (coinsText != null)
        {
            coinsText.text = $"Баланс: {UpgradeManager.Coins} монет";
        }

        if (rows == null) return;

        foreach (UpgradeRowUI row in rows)
        {
            if (row == null) continue;

            UpgradeMetadata meta = UpgradeManager.GetMetadata(row.upgradeType);
            int level = UpgradeManager.GetLevel(row.upgradeType);
            bool isMax = UpgradeManager.IsMaxLevel(row.upgradeType);
            int cost = UpgradeManager.GetUpgradeCost(row.upgradeType);

            if (row.titleText != null) row.titleText.text = meta.DisplayName;
            if (row.descriptionText != null) row.descriptionText.text = meta.Description;
            if (row.levelText != null) row.levelText.text = $"Рів. {level}/{meta.MaxLevel}";

            if (row.costText != null)
            {
                row.costText.text = isMax ? "МАКС" : $"{cost}";
            }

            if (row.buyButton != null)
            {
                row.buyButton.interactable = !isMax && UpgradeManager.Coins >= cost;
            }
        }
    }

    private void BindButtons()
    {
        if (listenersBound || rows == null) return;

        foreach (UpgradeRowUI row in rows)
        {
            if (row == null || row.buyButton == null) continue;
            UpgradeType capturedType = row.upgradeType;
            row.buyButton.onClick.AddListener(() =>
            {
                UpgradeManager.TryPurchaseUpgrade(capturedType);
                RefreshUI();
            });
        }

        listenersBound = true;
    }
}
