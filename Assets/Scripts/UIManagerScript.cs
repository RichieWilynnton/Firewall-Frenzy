using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManagerScript : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image heart1;
    [SerializeField] private Image heart2;
    [SerializeField] private Image heart3;
    [SerializeField] private Color heartActiveColor = Color.white;
    [SerializeField] private Color heartLostColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private Image debuggerMeterFill;
    [SerializeField] private Color debuggerMeterFillNormalColor = Color.cyan;
    [SerializeField] private Color debuggerMeterFillFullColor = Color.white;
    [SerializeField] private TextMeshProUGUI debuggerMeterText;

    [SerializeField] private GameObject waveStatisticsPanel;
    [SerializeField] private TextMeshProUGUI waveAccuracyText;
    [SerializeField] private TextMeshProUGUI wavePointsText;
    [SerializeField] private GameObject goldTrophy;
    [SerializeField] private GameObject silverTrophy;
    [SerializeField] private GameObject bronzeTrophy;

    [SerializeField] private GameObject gameOverScreen;
    [SerializeField] private GameObject levelCompleteScreen;

    [Header("Intro")]
    [Tooltip("Assign the root GameObject that contains all HUD elements. It will be hidden during the intro and revealed when the intro finishes.")]
    [SerializeField] private GameObject hudContainer;

    [Header("Debugger Particles")]
    [Tooltip("Plays when the debugger meter becomes full and ready.")]
    [SerializeField] private ParticleSystem debuggerReadyParticles;
    [Tooltip("Plays while the debugger ability is active/depleting.")]
    [SerializeField] private ParticleSystem debuggerActiveParticles;

    [Header("Floating Feedback")]
    [Tooltip("Prefab with a FloatingFeedbackText component and a TextMeshProUGUI.")]
    [SerializeField] private FloatingFeedbackText floatingTextPrefab;
    [Tooltip("The Screen Space canvas used to parent the floating text.")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private Color xpFeedbackColor = new Color(0.2f, 1f, 0.2f);

    private int waveTypedLetters;
    private int waveCorrectLetters;
    private int xpAtWaveStart;
    private int currentXP;
    private int totalTypedLetters;
    private int totalCorrectLetters;
    private int xpAtLevelStart;

    private bool debuggerMeterFull;
    private bool gameOver = false;
    [SerializeField] private float pulseSpeed = 3f;
    [SerializeField] private float pulseAmount = 0.15f;

    void OnEnable()
    {
        GameEvents.HealthChanged += HandleHealthChanged;
        GameEvents.DebuggerMeterChanged += HandleDebuggerMeterChanged;
        GameEvents.WaveStarted += HandleWaveStarted;
        GameEvents.WaveFinished += HandleWaveFinished;
        GameEvents.LetterTyped += HandleLetterTyped;
        GameEvents.GameIntroStarted += HandleGameIntroStarted;
        GameEvents.GameIntroFinished += HandleGameIntroFinished;
        GameEvents.EnemyDefeated += HandleEnemyDefeated;
        GameEvents.XPChanged += HandleXPChanged;
        GameEvents.DebuggerMeterFull += HandleDebuggerMeterFull;
        GameEvents.AbilityUseSuccessful += HandleAbilityUseSuccessful;
        GameEvents.SlowMoEnded += HandleSlowMoEnded;
        GameEvents.LevelComplete += HandleLevelComplete;
    }

    void OnDisable()
    {
        GameEvents.HealthChanged -= HandleHealthChanged;
        GameEvents.DebuggerMeterChanged -= HandleDebuggerMeterChanged;
        GameEvents.WaveStarted -= HandleWaveStarted;
        GameEvents.WaveFinished -= HandleWaveFinished;
        GameEvents.LetterTyped -= HandleLetterTyped;
        GameEvents.GameIntroStarted -= HandleGameIntroStarted;
        GameEvents.GameIntroFinished -= HandleGameIntroFinished;
        GameEvents.EnemyDefeated -= HandleEnemyDefeated;
        GameEvents.DebuggerMeterFull -= HandleDebuggerMeterFull;
        GameEvents.AbilityUseSuccessful -= HandleAbilityUseSuccessful;
        GameEvents.SlowMoEnded -= HandleSlowMoEnded;
        GameEvents.LevelComplete -= HandleLevelComplete;
    }

    void Start()
    {
        waveTypedLetters = 0;
        waveCorrectLetters = 0;
        totalTypedLetters = 0;
        totalCorrectLetters = 0;
        xpAtLevelStart = 0;

        if (waveStatisticsPanel != null)
        {
            waveStatisticsPanel.SetActive(false);
        }

        GameEvents.RaiseGameStateSyncRequested();
    }

    void Update()
    {
        if (debuggerMeterFull && debuggerMeterText != null)
        {
            float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            debuggerMeterText.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth, bool isInitialSync)
    {
        if (heart1 != null) heart1.color = currentHealth >= 1 ? heartActiveColor : heartLostColor;
        if (heart2 != null) heart2.color = currentHealth >= 2 ? heartActiveColor : heartLostColor;
        if (heart3 != null) heart3.color = currentHealth >= 3 ? heartActiveColor : heartLostColor;

        if (currentHealth <= 0 && gameOverScreen != null)
        {
            gameOverScreen.SetActive(true);
            gameOver = true;
        }
    }

    private void HandleXPChanged(int xp, bool isInitialSync)
    {
        currentXP = xp;
        if (scoreText != null)
            scoreText.text = xp.ToString();
    }

    private void HandleDebuggerMeterChanged(int meter, bool isInitialSync)
    {
        debuggerMeterFill.fillAmount = meter / 100f;
        if (meter >= 100)
        {
            debuggerMeterFill.color = debuggerMeterFillFullColor;
            debuggerMeterText.text = "Press Space to Activate!";
            debuggerMeterFull = true;
        }
        else
        {
            debuggerMeterFill.color = debuggerMeterFillNormalColor;
            debuggerMeterText.text = "Debugger Charging...";
            debuggerMeterFull = false;
            debuggerMeterText.transform.localScale = Vector3.one;
        }
    }

    private void HandleWaveStarted(int waveNumber, WaveEvent waveEvent, float preSpawnDelay)
    {
        waveText.text = "Wave: " + waveNumber;
        waveTypedLetters = 0;
        waveCorrectLetters = 0;
        xpAtWaveStart = currentXP;

        if (waveStatisticsPanel != null)
        {
            waveStatisticsPanel.SetActive(false);
        }

    }

    private void SetTrophyVisible(GameObject trophy)
    {
        if (goldTrophy != null) goldTrophy.SetActive(goldTrophy == trophy);
        if (silverTrophy != null) silverTrophy.SetActive(silverTrophy == trophy);
        if (bronzeTrophy != null) bronzeTrophy.SetActive(bronzeTrophy == trophy);
    }

    private void HandleWaveFinished()
    {
        if (gameOver) return;

        if (waveStatisticsPanel != null)
        {
            waveStatisticsPanel.SetActive(true);
        }

        if (waveTypedLetters == 0)
        {
            if (waveAccuracyText != null)
                waveAccuracyText.text = "Accuracy: N/A";
            SetTrophyVisible(null);
        }
        else
        {
            float accuracy = (waveCorrectLetters * 100f) / waveTypedLetters;
            if (waveAccuracyText != null)
                waveAccuracyText.text = $"Accuracy: {accuracy:0}%";

            if (accuracy >= 90f)
                SetTrophyVisible(goldTrophy);
            else if (accuracy >= 70f)
                SetTrophyVisible(silverTrophy);
            else
                SetTrophyVisible(bronzeTrophy);
        }

        if (wavePointsText != null)
            wavePointsText.text = $"Points: +{currentXP - xpAtWaveStart}";
    }

    private void HandleLetterTyped(bool isCorrect)
    {
        waveTypedLetters++;
        totalTypedLetters++;
        if (isCorrect)
        {
            waveCorrectLetters++;
            totalCorrectLetters++;
        }

    }

    private void HandleGameIntroStarted()
    {
        if (hudContainer != null)
            hudContainer.SetActive(false);
    }

    private void HandleGameIntroFinished()
    {
        if (hudContainer != null)
            hudContainer.SetActive(true);
    }

    private void HandleEnemyDefeated(int xpReward, int debuggerMeterReward, Vector2 worldPos, bool reachedPlayerZone)
    {
        if (reachedPlayerZone)
            SpawnFloatingText("-\u2665", new Color(1f, 0.2f, 0.2f), worldPos);
        else
            SpawnFloatingText($"+{xpReward} XP", xpFeedbackColor, worldPos);
    }

    private void HandleDebuggerMeterFull()
    {
        if (debuggerReadyParticles != null)
            debuggerReadyParticles.Play();
    }

    private void HandleAbilityUseSuccessful()
    {
        if (debuggerReadyParticles != null)
            debuggerReadyParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (debuggerActiveParticles != null)
            debuggerActiveParticles.Play();

        if (debuggerMeterText != null)
        {
            debuggerMeterText.text = "Debugger Active!";
            debuggerMeterText.transform.localScale = Vector3.one;
        }
        debuggerMeterFull = false;
    }

    private void HandleSlowMoEnded()
    {
        if (debuggerActiveParticles != null)
            debuggerActiveParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (debuggerMeterText != null)
            debuggerMeterText.text = "Debugger Charging...";
    }

    private void HandleLevelComplete()
    {
        if (gameOver) return;

        if (waveStatisticsPanel != null)
            waveStatisticsPanel.SetActive(false);

        if (levelCompleteScreen != null)
        {
            float accuracy = totalTypedLetters > 0
                ? (totalCorrectLetters * 100f) / totalTypedLetters
                : -1f;
            int xpEarned = currentXP - xpAtLevelStart;

            int levelNumber = LevelManager.instance != null
                ? LevelManager.instance.GetLevelConfig().levelNumber
                : 0;
            bool isNewBest = ScoreManager.TrySaveIfBest(levelNumber, xpEarned);
            int bestXP = ScoreManager.GetBestXP(levelNumber);

            LevelCompleteScreen screen = levelCompleteScreen.GetComponent<LevelCompleteScreen>();
            if (screen != null)
                screen.Show(accuracy, xpEarned, isNewBest, bestXP);
            else
                levelCompleteScreen.SetActive(true);
        }
    }

    private void SpawnFloatingText(string message, Color color, Vector2 worldPos)
    {
        if (floatingTextPrefab == null || canvas == null)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector2 screenPos = cam.WorldToScreenPoint(worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.GetComponent<RectTransform>(),
            screenPos,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam,
            out Vector2 canvasPos);

        FloatingFeedbackText instance = Instantiate(floatingTextPrefab, canvas.transform);
        instance.GetComponent<RectTransform>().anchoredPosition = canvasPos;
        instance.Init(message, color);
    }

}