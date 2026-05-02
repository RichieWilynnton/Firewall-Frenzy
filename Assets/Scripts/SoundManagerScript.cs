using UnityEngine;
using System.Collections;

public class SoundManager : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;

    [Header("Dialogue Voice")]
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private AudioClip[] voiceClips;
    [SerializeField] private float voicePitchMin = 0.85f;
    [SerializeField] private float voicePitchMax = 1.2f;

    [Header("Clips")]
    [SerializeField] private AudioClip typingSound;
    [SerializeField] private AudioClip incorrectTypingSound;
    [SerializeField] private AudioClip enemyDeathSound;
    [SerializeField] private AudioClip enemyDamagedSound;
    [SerializeField] private AudioClip playerDamagedSound;
    [SerializeField] private AudioClip bellSound;
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip enemyIntroDismissSound;
    [SerializeField] private AudioClip slowMoSound;
    [SerializeField] private AudioClip debuggerReadySound;
    [SerializeField] private AudioClip menuNavigateSound;
    [SerializeField] private AudioClip menuConfirmSound;
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField] private AudioClip levelCompleteSound;

    [Header("Volumes")]
    [SerializeField] private float warningSoundVolume = 0.2f;

    [Header("Streak")]
    [SerializeField] private AudioSource streakBellSource;
    [SerializeField] private AudioClip streakBellSound;
    [SerializeField] private float streakBasePitch = 1f;
    [SerializeField] private float streakPitchStep = 0.08f;
    [SerializeField] private float streakMaxPitch = 2f;
    [SerializeField] private float streakBellDelay = 0.15f;

    private float currentStreakPitch = 1f;

    void OnEnable()
    {
        GameEvents.LetterTyped += HandleTypingSound;
        GameEvents.EnemyDefeated += HandleEnemyDefeated;
        GameEvents.EnemyDamaged += HandleEnemyDamaged;
        GameEvents.PlayerDamageRequested += HandlePlayerDamaged;
        GameEvents.WaveFinished += HandleWaveFinished;
        GameEvents.EnemyIntroWarningShown += HandleEnemyIntroWarningShown;
        GameEvents.EnemyIntroPanelDismissed += HandleEnemyIntroPanelDismissed;
        GameEvents.AbilityUseSuccessful += HandleSlowMoActivated;
        GameEvents.DialogueVoiceRequested += HandleDialogueVoice;
        GameEvents.KillStreakChanged += HandleKillStreakChanged;
        GameEvents.DebuggerMeterFull += HandleDebuggerMeterFull;
        GameEvents.MenuNavigated += HandleMenuNavigated;
        GameEvents.MenuConfirmed += HandleMenuConfirmed;
        GameEvents.GameOver += HandleGameOver;
        GameEvents.LevelComplete += HandleLevelComplete;
    }

    void OnDisable()
    {
        GameEvents.LetterTyped -= HandleTypingSound;
        GameEvents.EnemyDefeated -= HandleEnemyDefeated;
        GameEvents.EnemyDamaged -= HandleEnemyDamaged;
        GameEvents.PlayerDamageRequested -= HandlePlayerDamaged;
        GameEvents.WaveFinished -= HandleWaveFinished;
        GameEvents.EnemyIntroWarningShown -= HandleEnemyIntroWarningShown;
        GameEvents.EnemyIntroPanelDismissed -= HandleEnemyIntroPanelDismissed;
        GameEvents.AbilityUseSuccessful -= HandleSlowMoActivated;
        GameEvents.DialogueVoiceRequested -= HandleDialogueVoice;
        GameEvents.KillStreakChanged -= HandleKillStreakChanged;
        GameEvents.DebuggerMeterFull -= HandleDebuggerMeterFull;
        GameEvents.MenuNavigated -= HandleMenuNavigated;
        GameEvents.MenuConfirmed -= HandleMenuConfirmed;
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.LevelComplete -= HandleLevelComplete;
    }

    private void Play(AudioClip clip, float volume = 1f)
    {
        if (audioSource == null || clip == null) return;
        audioSource.PlayOneShot(clip, volume);
    }

    private void HandleTypingSound(bool isCorrect)
    {
        Play(isCorrect ? typingSound : incorrectTypingSound);
    }

    private void HandleEnemyDefeated(int xpReward, int debuggerMeterReward, Vector2 worldPos, bool reachedPlayerZone)
    {
        Play(enemyDeathSound);
        if (!reachedPlayerZone && streakBellSource != null && streakBellSound != null)
        {
            StartCoroutine(PlayStreakBellDelayed(currentStreakPitch));
        }
    }

    private void HandleEnemyDamaged(Enemy enemy)
    {
        Play(enemyDamagedSound);
    }

    private void HandlePlayerDamaged(int damageAmount)
    {
        Play(playerDamagedSound);
    }

    private void HandleWaveFinished()
    {
        Play(bellSound);
    }

    private void HandleEnemyIntroWarningShown()
    {
        Play(warningSound, warningSoundVolume);
    }

    private void HandleEnemyIntroPanelDismissed()
    {
        Play(enemyIntroDismissSound);
    }

    private IEnumerator PlayStreakBellDelayed(float pitch)
    {
        yield return new WaitForSeconds(streakBellDelay);
        streakBellSource.pitch = pitch;
        streakBellSource.PlayOneShot(streakBellSound);
    }

    private void HandleKillStreakChanged(int streak)
    {
        currentStreakPitch = Mathf.Min(streakBasePitch + streak * streakPitchStep, streakMaxPitch);
    }

    private void HandleSlowMoActivated()
    {
        Play(slowMoSound);
    }

    private void HandleDebuggerMeterFull()
    {
        Play(debuggerReadySound);
    }

    private void HandleMenuNavigated()
    {
        Play(menuNavigateSound);
    }

    private void HandleMenuConfirmed()
    {
        Play(menuConfirmSound);
    }

    private void HandleGameOver()
    {
        Play(gameOverSound);
    }

    private void HandleLevelComplete()
    {
        Play(levelCompleteSound);
    }

    private void HandleDialogueVoice()
    {
        if (voiceSource == null || voiceClips == null || voiceClips.Length == 0) return;
        AudioClip clip = voiceClips[Random.Range(0, voiceClips.Length)];
        if (clip == null) return;
        voiceSource.pitch = Random.Range(voicePitchMin, voicePitchMax);
        voiceSource.PlayOneShot(clip);
    }
}
