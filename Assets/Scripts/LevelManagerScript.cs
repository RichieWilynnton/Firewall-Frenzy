using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager instance;
    private int currentWaveIndex;
    private bool waveDispatchInProgress;

    [SerializeField]
    private LevelConfig currentLevel;
    
    private List<WaveEvent> waveEvents = new();

    [SerializeField]
    [Min(0f)]
    private float preWaveAnnouncementDelay = 1.5f;

    [SerializeField]
    [Min(0f)]
    private float waveStatisticsDisplayDelay = 2f;

    void Awake()
    {
        instance = this;
    }

    public LevelConfig GetLevelConfig() => currentLevel;

    void Start()
    {
        if (currentLevel != null)
        {
            waveEvents = new List<WaveEvent>(currentLevel.waves);
        }
        else
        {
            Debug.LogWarning("LevelManager: No LevelConfig assigned!");
        }
        
        currentWaveIndex = 0;
        waveDispatchInProgress = false;

        // Wave sequence begins after the intro dialogue finishes.
        // If there is no GameIntroPanel in the scene, fall back to starting immediately.
    }

    void OnEnable()
    {
        GameEvents.WaveFinished += HandleWaveFinished;
        GameEvents.GameIntroFinished += HandleGameIntroFinished;
        GameEvents.GameOver += HandleGameOver;
    }

    void OnDisable()
    {
        GameEvents.WaveFinished -= HandleWaveFinished;
        GameEvents.GameIntroFinished -= HandleGameIntroFinished;
        GameEvents.GameOver -= HandleGameOver;
    }

    private void HandleGameIntroFinished()
    {
        if (!waveDispatchInProgress)
        {
            StartCoroutine(BeginNextWaveSequence(false));
        }
    }

    private void HandleGameOver()
    {
        waveDispatchInProgress = true; // prevents any pending coroutine from continuing
        StopAllCoroutines();
    }

    private void HandleWaveFinished()
    {
        if (!waveDispatchInProgress)
        {
            StartCoroutine(BeginNextWaveSequence(true));
        }
    }

    private System.Collections.IEnumerator BeginNextWaveSequence(bool waitForWaveStats)
    {
        waveDispatchInProgress = true;

        if (waitForWaveStats && waveStatisticsDisplayDelay > 0f)
        {
            yield return new WaitForSeconds(waveStatisticsDisplayDelay);
        }

        if (waveEvents == null || currentWaveIndex >= waveEvents.Count)
        {
            // All waves finished — trigger level complete
            waveDispatchInProgress = false;
            GameEvents.RaiseLevelComplete();
            yield break;
        }

        WaveEvent newWave = waveEvents[currentWaveIndex];
        currentWaveIndex++;

        yield return AnnounceAndTriggerWave(currentWaveIndex, newWave);
        waveDispatchInProgress = false;
    }

    private System.Collections.IEnumerator AnnounceAndTriggerWave(int waveNumber, WaveEvent waveEvent)
    {
        GameEvents.RaiseWaveStarted(waveNumber, waveEvent, preWaveAnnouncementDelay);

        if (preWaveAnnouncementDelay > 0f)
        {
            yield return new WaitForSeconds(preWaveAnnouncementDelay);
        }

        GameEvents.RaiseWaveSpawnTriggered(waveNumber, waveEvent);
    }

    void OnValidate()
    {
        if (waveEvents != null)
        {
            foreach (var wave in waveEvents)
            {
                wave.ValidateLanes();
            }
        }
    }



}