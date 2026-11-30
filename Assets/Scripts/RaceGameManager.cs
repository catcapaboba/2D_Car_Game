using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Central race state coordinator for run coins, win/lose panels, and garage access.
/// </summary>
public class RaceGameManager : MonoBehaviour
{
    public static RaceGameManager Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text gameOverReasonText;
    [SerializeField] private GaragePanelUI garagePanel;

    [Header("Settings")]
    [SerializeField] private int levelFinishBonusCoins = 25;

    private bool isRaceEnded;
    private int runCoins;

    public event Action<int> OnRunCoinsChanged;

    public bool IsRaceEnded => isRaceEnded;
    public int RunCoins => runCoins;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        if (hudPanel == null)
        {
            RaceHUD hud = FindObjectOfType<RaceHUD>(true);
            if (hud != null)
            {
                hudPanel = hud.gameObject;
            }
        }
        if (hudPanel != null)
        {
            hudPanel.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        Time.timeScale = 1f;
    }

    public void CollectCoins(int amount)
    {
        if (amount <= 0) return;
        runCoins += amount;
        UpgradeManager.AddCoins(amount);
        OnRunCoinsChanged?.Invoke(runCoins);
    }

    public void TriggerLevelComplete()
    {
        if (isRaceEnded) return;
        isRaceEnded = true;

        CollectCoins(levelFinishBonusCoins);
        Time.timeScale = 0f;

        if (hudPanel != null)
        {
            hudPanel.SetActive(false);
        }

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true);
        }
    }

    public void TriggerGameOver(string reason)
    {
        if (isRaceEnded) return;
        isRaceEnded = true;
        Time.timeScale = 0f;

        if (hudPanel != null)
        {
            hudPanel.SetActive(false);
        }

        if (gameOverReasonText != null)
        {
            gameOverReasonText.text = string.IsNullOrEmpty(reason) ? "Гра закінчена!" : reason;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        else
        {
            RestartLevel();
        }
    }

    public void OpenGarage()
    {
        if (garagePanel == null) return;
        Time.timeScale = 0f;
        garagePanel.Open();
    }

    public void CloseGarage()
    {
        if (garagePanel == null) return;
        garagePanel.Close();
        if (!isRaceEnded)
        {
            Time.timeScale = 1f;
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(next);
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }
}
