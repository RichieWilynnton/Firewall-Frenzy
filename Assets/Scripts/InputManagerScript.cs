using UnityEngine;
using System.Collections.Generic;
using System;

public class InputManager : MonoBehaviour
{
    private Enemy lockedEnemy;
    private int typedIndex = -1;
    private bool waveActive = false;
    private bool introDisplaying = false;

    private int killStreak = 0;
    [SerializeField] private int maxStreakCount = 8;
    [SerializeField] private float streakBonusPerKill = 0.25f;

    private bool gameOver = false;

    void OnEnable()
    {
        GameEvents.WaveSpawnTriggered += HandleWaveSpawnTriggered;
        GameEvents.WaveFinished += HandleWaveFinished;
        GameEvents.NewEnemyTypeEncountered += HandleNewEnemyTypeEncountered;
        GameEvents.EnemyIntroPanelDismissed += HandleEnemyIntroPanelDismissed;
        GameEvents.GameOver += HandleGameOver;
        GameEvents.BossVulnerabilityClosed += ResetLock;
    }

    void OnDisable()
    {
        GameEvents.WaveSpawnTriggered -= HandleWaveSpawnTriggered;
        GameEvents.WaveFinished -= HandleWaveFinished;
        GameEvents.NewEnemyTypeEncountered -= HandleNewEnemyTypeEncountered;
        GameEvents.EnemyIntroPanelDismissed -= HandleEnemyIntroPanelDismissed;
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.BossVulnerabilityClosed -= ResetLock;
    }

    void Start()
    {
        GameEvents.RaiseGameStateSyncRequested();
    }

    void Update()
    {
        if (gameOver) return;

        if (introDisplaying)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                GameEvents.RaiseEnemyIntroDismissed();
            }
            return;
        }
        List<Enemy> enemies = new List<Enemy>(FindObjectsByType<Enemy>(FindObjectsSortMode.None));

        List<Enemy> staticEnemies = enemies.FindAll(e => e.movementDirection == Enemy.MovementDirection.STATIC);
        bool adwareActive = staticEnemies.Count > 0;
        List<Enemy> targetableEnemies = adwareActive ? staticEnemies : enemies;

        // check if locked enemy is killed or damaged user
        if (lockedEnemy == null)
        {
            ResetLock();
        }
        // If locked onto a non-adware enemy but adware just spawned, release the lock
        else if (adwareActive && lockedEnemy.movementDirection != Enemy.MovementDirection.STATIC)
        {
            ResetLock();
        }

        foreach (char c in Input.inputString)
        {
            char input = char.ToUpperInvariant(c);
            if (!waveActive)
            {
                continue;
            }
            else if (c == ' ')
            {
                GameEvents.RaiseAbilityUseRequested();
            }
            else if (lockedEnemy == null)
            {
                bool matchedEnemy = false;
                foreach (Enemy enemy in targetableEnemies)
                {
                    string enemyWord = enemy.GetWord();
                    if (enemyWord.Length > 0 && enemyWord[0] == input)
                    {
                        matchedEnemy = true;
                        lockedEnemy = enemy;
                        GameEvents.RaiseLetterTyped(true);
                        AdvanceTypingProgress();

                        if (typedIndex == lockedEnemy.GetWordLength() - 1)
                        {
                            float multiplier = 1f + Mathf.Min(killStreak, maxStreakCount) * streakBonusPerKill;
                            lockedEnemy.DealDamage(1, true, multiplier);
                            killStreak++;
                            GameEvents.RaiseKillStreakChanged(killStreak);
                            ResetLock();
                        }
                        break;
                    }
                }

                if (!matchedEnemy)
                {
                    killStreak = 0;
                    GameEvents.RaiseKillStreakChanged(killStreak);
                    GameEvents.RaiseLetterTyped(false);
                }
            }
            else
            {
                if (lockedEnemy.GetWord()[typedIndex + 1] == input)
                {
                    GameEvents.RaiseLetterTyped(true);
                    AdvanceTypingProgress();

                    if (typedIndex == lockedEnemy.GetWordLength() - 1)
                    {
                        float multiplier = 1f + Mathf.Min(killStreak, maxStreakCount) * streakBonusPerKill;
                        lockedEnemy.DealDamage(1, true, multiplier);
                        killStreak++;
                        GameEvents.RaiseKillStreakChanged(killStreak);
                        ResetLock();
                    }
                }
                else
                {
                    killStreak = 0;
                    GameEvents.RaiseKillStreakChanged(killStreak);
                    GameEvents.RaiseLetterTyped(false);
                }

            }
        }
    }

    private void AdvanceTypingProgress()
    {
        typedIndex++;
        lockedEnemy.TypeWordUpToIndex(typedIndex);
    }

    private void ResetLock()
    {
        lockedEnemy = null;
        typedIndex = -1;
    }

    private void HandleWaveSpawnTriggered(int waveNumber, WaveEvent waveEvent)
    {
        waveActive = true;
    }

    private void HandleWaveFinished()
    {
        waveActive = false;
        killStreak = 0;
        GameEvents.RaiseKillStreakChanged(killStreak);
        ResetLock();
    }

    private void HandleNewEnemyTypeEncountered(EnemyIntroData data)
    {
        introDisplaying = true;
    }

    private void HandleEnemyIntroPanelDismissed()
    {
        introDisplaying = false;
    }

    private void HandleGameOver()
    {
        gameOver = true;
        waveActive = false;
        ResetLock();
    }
}
