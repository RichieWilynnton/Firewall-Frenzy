using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Manages the Level Select panel.
///
/// Setup:
///   1. Attach to your Level Select root GameObject (starts inactive).
///   2. Create a LevelSelectEntry prefab and assign it to <see cref="entryPrefab"/>.
///   3. Add a horizontal/grid layout group child as <see cref="entryContainer"/>.
///   4. Populate the <see cref="levels"/> array with your LevelConfig assets.
///   5. Assign this component to MainMenuScreen's "Level Select Screen" slot.
///
/// Navigation: Left/Right (or Up/Down) arrows move between cards.
/// Enter loads the selected level. Escape/Backspace goes back to the main menu.
/// </summary>
public class LevelSelectScreen : MonoBehaviour
{
    [SerializeField] private LevelConfig[] levels;
    [SerializeField] private LevelSelectEntry entryPrefab;
    [SerializeField] private Transform entryContainer;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip navigateSound;
    [SerializeField] private AudioClip confirmSound;
    [SerializeField] private AudioClip backSound;

    [Header("Back Prompt")]
    [SerializeField] private TextMeshProUGUI backPromptText;
    [SerializeField] private float blinkInterval = 0.5f;

    /// <summary>Raised when the player presses Escape/Backspace to return to the main menu.</summary>
    public event Action OnBack;

    private readonly List<LevelSelectEntry> entries = new();
    private int selectedIndex = 0;
    private bool inputEnabled = false;
    private Coroutine blinkCoroutine;

    // ── Public API ────────────────────────────────────────────────────────────

    public void Show()
    {
        gameObject.SetActive(true);
        selectedIndex = 0;
        SpawnEntries();
        inputEnabled = true;

        if (backPromptText != null)
        {
            if (blinkCoroutine != null) StopCoroutine(blinkCoroutine);
            blinkCoroutine = StartCoroutine(BlinkPrompt());
        }
    }

    public void Hide()
    {
        inputEnabled = false;
        if (blinkCoroutine != null) { StopCoroutine(blinkCoroutine); blinkCoroutine = null; }
        if (backPromptText != null) { Color c = backPromptText.color; c.a = 1f; backPromptText.color = c; }
        ClearEntries();
        gameObject.SetActive(false);
    }

    // ── Input ─────────────────────────────────────────────────────────────────

    void Update()
    {
        if (!inputEnabled || entries.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            selectedIndex = (selectedIndex + 1) % entries.Count;
            RefreshSelection();
            PlaySound(navigateSound);
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            selectedIndex = (selectedIndex - 1 + entries.Count) % entries.Count;
            RefreshSelection();
            PlaySound(navigateSound);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (selectedIndex < levels.Length && levels[selectedIndex] != null)
            {
                inputEnabled = false;
                PlaySound(confirmSound);
                SceneManager.LoadScene(levels[selectedIndex].sceneIndex);
            }
        }
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            PlaySound(backSound);
            Hide();
            OnBack?.Invoke();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SpawnEntries()
    {
        ClearEntries();
        if (levels == null || levels.Length == 0) { Debug.LogWarning("[LevelSelectScreen] No levels assigned!", this); return; }
        if (entryPrefab == null) { Debug.LogWarning("[LevelSelectScreen] Entry Prefab not assigned!", this); return; }
        if (entryContainer == null) { Debug.LogWarning("[LevelSelectScreen] Entry Container not assigned!", this); return; }

        foreach (LevelConfig config in levels)
        {
            if (config == null) continue;
            LevelSelectEntry entry = Instantiate(entryPrefab, entryContainer);
            entry.SetData(config);
            entries.Add(entry);
        }

        RefreshSelection();
    }

    private void ClearEntries()
    {
        foreach (LevelSelectEntry e in entries)
            if (e != null) Destroy(e.gameObject);
        entries.Clear();
    }

    private void RefreshSelection()
    {
        for (int i = 0; i < entries.Count; i++)
            entries[i].SetSelected(i == selectedIndex);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator BlinkPrompt()
    {
        while (true)
        {
            yield return new WaitForSeconds(blinkInterval);
            if (backPromptText == null) yield break;
            Color c = backPromptText.color;
            c.a = c.a > 0.5f ? 0.15f : 1f;
            backPromptText.color = c;
        }
    }
}
