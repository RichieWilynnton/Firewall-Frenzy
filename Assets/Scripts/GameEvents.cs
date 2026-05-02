using System;
using UnityEngine;

public static class GameEvents
{
	public static event Action<int, int, bool> HealthChanged;
	public static event Action<int, bool> XPChanged;
	public static event Action<int, bool> DebuggerMeterChanged;
	public static event Action DebuggerMeterFull;
	public static event Action<int> PlayerDamageRequested;

	public static event Action AbilityUseRequested;
    public static event Action AbilityUseSuccessful;
    public static event Action AbilityUseFailed;
    public static event Action SlowMoEnded;
    public static event Action BossVulnerabilityOpened;
    public static event Action BossVulnerabilityClosed;

	public static event Action<int, int, Vector2, bool> EnemyDefeated;
	public static event Action<Enemy> EnemyDamaged;
	public static event Action<EnemyIntroData> NewEnemyTypeEncountered;
	public static event Action<int> KillStreakChanged;
	public static event Action EnemyIntroDismissed;
	public static event Action EnemyIntroWarningShown;
	public static event Action EnemyIntroPanelDismissed;
	public static event Action<bool> LetterTyped;
	public static event Action<int, WaveEvent, float> WaveStarted;
	public static event Action<int, WaveEvent> WaveSpawnTriggered;
    public static event Action WaveFinished;
	public static event Action GameStateSyncRequested;
	public static event Action GameOver;
	public static event Action LevelComplete;
	public static event Action MenuNavigated;
	public static event Action MenuConfirmed;

	public static void RaiseHealthChanged(int currentHealth, int maxHealth, bool isInitialSync = false)
	{
		HealthChanged?.Invoke(currentHealth, maxHealth, isInitialSync);
	}

	public static void RaiseXPChanged(int xp, bool isInitialSync = false)
	{
		XPChanged?.Invoke(xp, isInitialSync);
	}

	public static void RaiseDebuggerMeterChanged(int debuggerMeter, bool isInitialSync = false)
	{
		DebuggerMeterChanged?.Invoke(debuggerMeter, isInitialSync);
	}

	public static void RaiseDebuggerMeterFull()
	{
		DebuggerMeterFull?.Invoke();
	}

	public static void RaisePlayerDamageRequested(int amount)
	{
		PlayerDamageRequested?.Invoke(amount);
	}

	public static void RaiseEnemyDefeated(int xpReward, int debuggerMeterReward, Vector2 worldPos, bool reachedPlayerZone = false)
	{
		EnemyDefeated?.Invoke(xpReward, debuggerMeterReward, worldPos, reachedPlayerZone);
	}

	public static void RaiseKillStreakChanged(int streak)
	{
		KillStreakChanged?.Invoke(streak);
	}

	public static void RaiseLetterTyped(bool isCorrect)
	{
		LetterTyped?.Invoke(isCorrect);
	}

	public static void RaiseWaveStarted(int waveNumber, WaveEvent waveEvent, float preSpawnDelay)
	{
		WaveStarted?.Invoke(waveNumber, waveEvent, preSpawnDelay);
	}

	public static void RaiseWaveSpawnTriggered(int waveNumber, WaveEvent waveEvent)
	{
		WaveSpawnTriggered?.Invoke(waveNumber, waveEvent);
	}


    public static void RaiseWaveFinished()
    {
        WaveFinished?.Invoke();
    }

	public static void RaiseGameStateSyncRequested()
	{
		GameStateSyncRequested?.Invoke();
	}

	public static void RaiseGameOver()
	{
		GameOver?.Invoke();
	}

	public static void RaiseLevelComplete()
	{
		LevelComplete?.Invoke();
	}

	public static void RaiseMenuNavigated()
	{
		MenuNavigated?.Invoke();
	}

	public static void RaiseMenuConfirmed()
	{
		MenuConfirmed?.Invoke();
	}

    public static void RaiseAbilityUseRequested()
    {
        AbilityUseRequested?.Invoke();
    }

    public static void RaiseAbilityUseSuccessful()
    {
        AbilityUseSuccessful?.Invoke();
    }

    public static void RaiseAbilityUseFailed()
    {
        AbilityUseFailed?.Invoke();
    }

    public static void RaiseBossVulnerabilityOpened()
    {
        BossVulnerabilityOpened?.Invoke();
    }

    public static void RaiseBossVulnerabilityClosed()
    {
        BossVulnerabilityClosed?.Invoke();
    }

	public static void RaiseEnemyDamaged(Enemy enemy)
	{
		EnemyDamaged?.Invoke(enemy);
	}

	public static void RaiseNewEnemyTypeEncountered(EnemyIntroData data)
	{
		NewEnemyTypeEncountered?.Invoke(data);
	}

	public static void RaiseEnemyIntroDismissed()
	{
		EnemyIntroDismissed?.Invoke();
	}

	public static void RaiseEnemyIntroWarningShown()
	{
		EnemyIntroWarningShown?.Invoke();
	}

	public static void RaiseEnemyIntroPanelDismissed()
	{
		EnemyIntroPanelDismissed?.Invoke();
	}

	public static void RaiseSlowMoEnded()
	{
		SlowMoEnded?.Invoke();
	}

	public static event Action GameIntroStarted;
	public static event Action GameIntroFinished;
	public static event Action DialogueVoiceRequested;

	public static void RaiseGameIntroStarted()
	{
		GameIntroStarted?.Invoke();
	}

	public static void RaiseGameIntroFinished()
	{
		GameIntroFinished?.Invoke();
	}

	public static void RaiseDialogueVoiceRequested()
	{
		DialogueVoiceRequested?.Invoke();
	}
}
