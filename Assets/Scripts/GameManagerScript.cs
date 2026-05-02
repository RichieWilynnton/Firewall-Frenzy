using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField]
    static public int START_HEALTH = 3;

    [SerializeField] private float slowMoDuration = 5f;
    [SerializeField] private float slowMoTimeScale = 0.3f;

    private int health;
    private int xp;
    private int debuggerMeter;
    private Coroutine slowMoCoroutine;

    void Awake()
    {
        health = START_HEALTH;
        xp = 0;
        debuggerMeter = 0;
    }

    void OnEnable()
    {
        GameEvents.PlayerDamageRequested += TakeDamage;
        GameEvents.EnemyDefeated += HandleEnemyDefeated;
        GameEvents.GameStateSyncRequested += PublishGameState;
        GameEvents.AbilityUseRequested += HandleAbilityUseRequested;
        GameEvents.WaveFinished += HandleWaveFinished;
    }

    void OnDisable()
    {
        GameEvents.PlayerDamageRequested -= TakeDamage;
        GameEvents.EnemyDefeated -= HandleEnemyDefeated;
        GameEvents.GameStateSyncRequested -= PublishGameState;
        GameEvents.AbilityUseRequested -= HandleAbilityUseRequested;
        GameEvents.WaveFinished -= HandleWaveFinished;
    }

    void Start()
    {
        PublishGameState();
    }

    void Update()
    {

    }


    public void TakeDamage(int amount)
    {
        health = Mathf.Max(health - amount, 0);
        GameEvents.RaiseHealthChanged(health, START_HEALTH, false);

        if (health <= 0)
        {
            GameEvents.RaiseGameOver();
        }
    }

    public int GetHealth()
    {
        return health;
    }

    public void AddXP(int amount)
    {
        xp += amount;
        GameEvents.RaiseXPChanged(xp, false);
    }

    public void AddDebuggerMeter(int amount)
    {
        bool wasFull = debuggerMeter >= 100;
        debuggerMeter += amount;
        debuggerMeter = Mathf.Min(debuggerMeter, 100);
        GameEvents.RaiseDebuggerMeterChanged(debuggerMeter, false);
        if (!wasFull && debuggerMeter >= 100)
        {
            GameEvents.RaiseDebuggerMeterFull();
        }
    }

    public int GetDebuggerMeter()
    {
        return debuggerMeter;
    }

    private void HandleEnemyDefeated(int xpReward, int debuggerMeterReward, Vector2 worldPos, bool reachedPlayerZone)
    {
        if (reachedPlayerZone) return;
        AddXP(xpReward);
        AddDebuggerMeter(debuggerMeterReward);
    }

    private void PublishGameState()
    {
        GameEvents.RaiseHealthChanged(health, START_HEALTH, true);
        GameEvents.RaiseXPChanged(xp, true);
        GameEvents.RaiseDebuggerMeterChanged(debuggerMeter, true);
    }

    private void HandleAbilityUseRequested()
    {
        if (debuggerMeter == 100)
        {
            GameEvents.RaiseAbilityUseSuccessful();
            GameEvents.RaiseBossVulnerabilityOpened();
            if (slowMoCoroutine != null)
                StopCoroutine(slowMoCoroutine);
            slowMoCoroutine = StartCoroutine(SlowMoCoroutine());
        }
        else
        {
            GameEvents.RaiseAbilityUseFailed();
        }
    }

    private IEnumerator SlowMoCoroutine()
    {
        Time.timeScale = slowMoTimeScale;
        float elapsed = 0f;
        while (elapsed < slowMoDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            debuggerMeter = Mathf.RoundToInt(Mathf.Lerp(100f, 0f, elapsed / slowMoDuration));
            GameEvents.RaiseDebuggerMeterChanged(debuggerMeter);
            yield return null;
        }
        debuggerMeter = 0;
        GameEvents.RaiseDebuggerMeterChanged(debuggerMeter);
        EndSlowMo();
    }

    private void EndSlowMo()
    {
        if (slowMoCoroutine != null)
        {
            StopCoroutine(slowMoCoroutine);
            slowMoCoroutine = null;
        }
        Time.timeScale = 1f;
        debuggerMeter = 0;
        GameEvents.RaiseDebuggerMeterChanged(debuggerMeter);
        GameEvents.RaiseSlowMoEnded();
        GameEvents.RaiseBossVulnerabilityClosed();
    }

    private void HandleWaveFinished()
    {
        if (slowMoCoroutine != null)
            EndSlowMo();
    }
}
