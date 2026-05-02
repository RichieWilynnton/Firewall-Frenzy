using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the pre-game intro dialogue sequence.
///
/// Setup (in the Unity scene):
///   1. Create a full-screen Canvas (Screen Space – Overlay, sort order above HUD).
///   2. Add a child Panel and attach this script to it.
///   3. Inside the panel add: portrait Image, name TMP text, dialogue TMP text, continue-prompt TMP text.
///   4. Add a CanvasGroup component to the panel and assign it to "Panel Canvas Group".
///   5. (Optional) Add a separate full-screen black Image with a CanvasGroup and assign it to
///      "Scene Overlay" for a fade-from-black opening.
///   6. Set dialogue lines, character name, and portrait on the LevelConfig asset.
/// </summary>
public class GameIntroPanel : MonoBehaviour
{
    [Header("Character")]
    [SerializeField] private Sprite characterPortraitSprite;
    [SerializeField] private string characterName = "Firewall";

    [Header("UI References")]
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [SerializeField] private Image characterPortraitImage;
    [SerializeField] private TextMeshProUGUI characterNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI continuePromptText;

    [Header("Typewriter")]
    [SerializeField] private float typewriterSpeed = 40f;   // characters per second

    [Header("Dialogue Voice")]
    [Tooltip("Play a sound every N characters (1 = every character, 2 = every other, etc.)")]
    [SerializeField] private int voiceCharInterval = 1;

    [Header("Prompt Blink")]
    [SerializeField] private float promptBlinkInterval = 0.5f;

    [Header("Transitions")]
    [SerializeField] private float initialDelay = 0.8f;     // pause before panel fades in
    [SerializeField] private float panelFadeInDuration = 0.6f;
    [SerializeField] private float panelFadeOutDuration = 0.4f;

    [Header("Scene Overlay (optional fade-from-black)")]
    [SerializeField] private CanvasGroup sceneOverlay;
    [SerializeField] private float overlayFadeOutDuration = 1.2f;

    // ── runtime state ─────────────────────────────────────────────────────────
    private int currentLineIndex;
    private bool isTyping;
    private bool isActive;
    private Coroutine typewriterCoroutine;
    private Coroutine promptBlinkCoroutine;
    private string[] dialogueLines;

    // ─────────────────────────────────────────────────────────────────────────

    void Start()
    {
        // Load dialogue lines from the level config if available
        LevelConfig levelConfig = LevelManager.instance != null ? LevelManager.instance.GetLevelConfig() : null;
        if (levelConfig != null && levelConfig.introDialogueLines != null && levelConfig.introDialogueLines.Length > 0)
            dialogueLines = levelConfig.introDialogueLines;

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.interactable = false;
            panelCanvasGroup.blocksRaycasts = false;
        }

        if (characterPortraitImage != null && characterPortraitSprite != null)
            characterPortraitImage.sprite = characterPortraitSprite;

        if (characterNameText != null)
            characterNameText.text = characterName;

        if (dialogueText != null)
            dialogueText.text = "";

        if (continuePromptText != null)
            continuePromptText.gameObject.SetActive(false);

        GameEvents.RaiseGameIntroStarted();

        StartCoroutine(IntroSequence());
    }

    void Update()
    {
        if (!isActive) return;

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (isTyping)
                SkipTypewriter();
            else
                AdvanceLine();
        }
    }

    // ── Sequence ──────────────────────────────────────────────────────────────

    private IEnumerator IntroSequence()
    {
        // Fade out the black overlay if one is supplied
        if (sceneOverlay != null)
        {
            sceneOverlay.alpha = 1f;
            yield return StartCoroutine(FadeCanvasGroup(sceneOverlay, 1f, 0f, overlayFadeOutDuration));
            sceneOverlay.gameObject.SetActive(false);
        }

        yield return new WaitForSeconds(initialDelay);

        // Fade in the dialogue panel
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.interactable = true;
            panelCanvasGroup.blocksRaycasts = true;
        }
        yield return StartCoroutine(FadeCanvasGroup(panelCanvasGroup, 0f, 1f, panelFadeInDuration));

        isActive = true;

        if (dialogueLines != null && dialogueLines.Length > 0)
            DisplayLine(0);
        else
            StartCoroutine(EndIntroSequence());
    }

    // ── Dialogue logic ────────────────────────────────────────────────────────

    private void DisplayLine(int index)
    {
        currentLineIndex = index;

        if (continuePromptText != null)
            continuePromptText.gameObject.SetActive(false);

        if (promptBlinkCoroutine != null)
            StopCoroutine(promptBlinkCoroutine);

        if (typewriterCoroutine != null)
            StopCoroutine(typewriterCoroutine);

        typewriterCoroutine = StartCoroutine(TypewriterEffect(dialogueLines[index]));
    }

    private IEnumerator TypewriterEffect(string line)
    {
        isTyping = true;
        dialogueText.text = "";

        float delay = 1f / Mathf.Max(typewriterSpeed, 1f);
        int charCount = 0;
        foreach (char c in line)
        {
            dialogueText.text += c;

            if (c != ' ' && c != '\n')
            {
                charCount++;
                if (charCount % voiceCharInterval == 0)
                    PlayVoiceSound();
            }

            yield return new WaitForSeconds(delay);
        }

        isTyping = false;
        ShowContinuePrompt();
    }

    private void PlayVoiceSound()
    {
        GameEvents.RaiseDialogueVoiceRequested();
    }

    private void SkipTypewriter()
    {
        if (typewriterCoroutine != null)
            StopCoroutine(typewriterCoroutine);

        isTyping = false;
        dialogueText.text = dialogueLines[currentLineIndex];
        ShowContinuePrompt();
    }

    private void ShowContinuePrompt()
    {
        if (continuePromptText == null) return;

        bool isLastLine = (dialogueLines == null) || (currentLineIndex >= dialogueLines.Length - 1);
        continuePromptText.text = isLastLine ? "[ Press Enter to start ]" : "[ Press Enter to continue ]";

        Color c = continuePromptText.color;
        c.a = 1f;
        continuePromptText.color = c;
        continuePromptText.gameObject.SetActive(true);

        if (promptBlinkCoroutine != null)
            StopCoroutine(promptBlinkCoroutine);
        promptBlinkCoroutine = StartCoroutine(BlinkPrompt());
    }

    private IEnumerator BlinkPrompt()
    {
        while (true)
        {
            yield return new WaitForSeconds(promptBlinkInterval);
            if (continuePromptText == null) yield break;

            Color c = continuePromptText.color;
            c.a = c.a > 0.5f ? 0.15f : 1f;
            continuePromptText.color = c;
        }
    }

    private void AdvanceLine()
    {
        int next = currentLineIndex + 1;

        if (dialogueLines == null || next >= dialogueLines.Length)
            StartCoroutine(EndIntroSequence());
        else
            DisplayLine(next);
    }

    private IEnumerator EndIntroSequence()
    {
        isActive = false;

        if (promptBlinkCoroutine != null)
            StopCoroutine(promptBlinkCoroutine);

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.interactable = false;
            panelCanvasGroup.blocksRaycasts = false;
        }

        yield return StartCoroutine(FadeCanvasGroup(panelCanvasGroup, 1f, 0f, panelFadeOutDuration));

        gameObject.SetActive(false);

        // Signal the rest of the game: intro done, start the waves & show HUD
        GameEvents.RaiseGameIntroFinished();
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null) yield break;

        cg.alpha = from;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        cg.alpha = to;
    }
}
