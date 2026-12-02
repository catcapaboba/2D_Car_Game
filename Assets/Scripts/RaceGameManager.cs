using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Central race state coordinator for run coins, timer, pause, level select, win/lose panels, and garage access.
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
    [SerializeField] private GameObject pausePanel;

    [Header("Level Complete UI")]
    [SerializeField] private Text levelCompleteSummaryText;
    [SerializeField] private Text levelCompleteTitleText;
    [SerializeField] private Text levelCompleteBadgeText;
    [SerializeField] private Text levelCompleteTimeText;
    [SerializeField] private Text levelCompleteRecordText;
    [SerializeField] private Text levelCompleteCoinsText;
    [SerializeField] private Text levelCompleteNextButtonText;

    [Header("Settings")]
    [SerializeField] private int levelFinishBonusCoins = 25;

    private bool isRaceEnded;
    private bool isPaused;
    private int runCoins;
    private float runTimeSeconds;

    public event Action<int> OnRunCoinsChanged;

    public bool IsRaceEnded => isRaceEnded;
    public bool IsPaused => isPaused;
    public int RunCoins => runCoins;
    public float RunTimeSeconds => runTimeSeconds;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        RaceAudioManager.EnsureExists();
        EnsureBackgroundConfigured();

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
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isRaceEnded && !isPaused && (garagePanel == null || !garagePanel.gameObject.activeSelf))
        {
            runTimeSeconds += Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (garagePanel != null && garagePanel.gameObject.activeSelf)
            {
                CloseGarage();
            }
            else if (isRaceEnded && pausePanel != null && pausePanel.activeSelf)
            {
                pausePanel.SetActive(false);
            }
            else if (!isRaceEnded)
            {
                TogglePause();
            }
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
        isPaused = false;

        CollectCoins(levelFinishBonusCoins);
        int buildIndex = SceneManager.GetActiveScene().buildIndex;
        bool isNewRecord = UpgradeManager.RecordLevelComplete(buildIndex, runTimeSeconds);
        float bestTime = UpgradeManager.GetBestTime(buildIndex);
        bool isFinalLevel = buildIndex >= SceneManager.sceneCountInBuildSettings - 1;

        Time.timeScale = 0f;

        if (hudPanel != null)
        {
            hudPanel.SetActive(false);
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (levelCompletePanel != null)
        {
            UpdateLevelCompleteText(isFinalLevel, isNewRecord, bestTime);
            levelCompletePanel.SetActive(true);
        }
    }

    public void TriggerGameOver(string reason)
    {
        if (isRaceEnded) return;
        isRaceEnded = true;
        isPaused = false;
        Time.timeScale = 0f;

        if (hudPanel != null)
        {
            hudPanel.SetActive(false);
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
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

    public void TogglePause()
    {
        if (isRaceEnded) return;
        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isRaceEnded || isPaused) return;
        isPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        if (!isPaused)
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            return;
        }
        isPaused = false;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        if (!isRaceEnded && (garagePanel == null || !garagePanel.gameObject.activeSelf))
        {
            Time.timeScale = 1f;
        }
    }

    public void OpenLevelSelect()
    {
        if (pausePanel == null) return;
        if (garagePanel != null) garagePanel.Close();
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    public void OpenGarage()
    {
        if (garagePanel == null) return;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        Time.timeScale = 0f;
        garagePanel.Open();
    }

    public void CloseGarage()
    {
        if (garagePanel == null) return;
        garagePanel.Close();
        if (isPaused && pausePanel != null)
        {
            pausePanel.SetActive(true);
            return;
        }
        if (!isRaceEnded)
        {
            Time.timeScale = 1f;
        }
    }

    public void ToggleMute()
    {
        RaceAudioManager.EnsureExists().ToggleMute();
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

    public void LoadLevel(int buildIndex)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    public static string FormatTime(float seconds)
    {
        float clamped = Mathf.Max(0f, seconds);
        int mins = Mathf.FloorToInt(clamped / 60f);
        float secs = clamped % 60f;
        return $"{mins:00}:{secs:00.0}";
    }

    private void EnsureBackgroundConfigured()
    {
        BackGround bg = FindObjectOfType<BackGround>();
        if (bg == null)
        {
            GameObject bgGo = GameObject.Find("BackGround");
            if (bgGo != null)
            {
                bgGo.AddComponent<BackGround>();
            }
        }
    }

    private void UpdateLevelCompleteText(bool isFinalLevel, bool isNewRecord, float bestTime)
    {
        string title = isFinalLevel ? "УСІ ТРАСИ ПІДКОРЕНО!" : "РІВЕНЬ ПРОЙДЕНО!";

        if (levelCompleteTitleText != null)
        {
            levelCompleteTitleText.text = title;
        }
        if (levelCompleteBadgeText != null)
        {
            levelCompleteBadgeText.text = isNewRecord ? "НОВИЙ РЕКОРД!" : (isFinalLevel ? "ЧЕМПІОН" : "ФІНІШ");
        }
        if (levelCompleteTimeText != null)
        {
            levelCompleteTimeText.text = FormatTime(runTimeSeconds);
        }
        if (levelCompleteRecordText != null)
        {
            levelCompleteRecordText.text = FormatTime(bestTime);
        }
        if (levelCompleteCoinsText != null)
        {
            levelCompleteCoinsText.text = $"+{runCoins}";
        }
        if (levelCompleteNextButtonText != null)
        {
            levelCompleteNextButtonText.text = isFinalLevel ? "З ПОЧАТКУ" : "ДАЛІ";
        }

        string recordBadge = isNewRecord ? " (НОВИЙ РЕКОРД!)" : string.Empty;
        string summary = $"Час: {FormatTime(runTimeSeconds)}{recordBadge}  |  Рекорд: {FormatTime(bestTime)}\n"
            + $"Нагорода за фініш: +{levelFinishBonusCoins} монет  •  Всього за заїзд: +{runCoins}";

        if (levelCompleteSummaryText != null)
        {
            levelCompleteSummaryText.text = summary;
        }

        Transform titleTransform = levelCompletePanel.transform.Find("LevelCompleteText");
        if (titleTransform != null)
        {
            TMP_Text tmp = titleTransform.GetComponent<TMP_Text>();
            if (tmp != null) tmp.text = title;
            Text legacy = titleTransform.GetComponent<Text>();
            if (legacy != null) legacy.text = title;
        }
    }
}
