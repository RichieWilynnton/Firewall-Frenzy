using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemyIntroPanel : MonoBehaviour
{
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private Image enemyPortrait;
    [SerializeField] private TextMeshProUGUI enemyNameText;
    [SerializeField] private TextMeshProUGUI enemyDescriptionText;
    [SerializeField] private AdwareOverlay dimOverlay;
    [SerializeField] private TextMeshProUGUI warningText;
    [SerializeField] private Image warningImage;

    [Header("Warning Text")]
    [SerializeField] private string warningMessage = "NEW THREAT APPROACHING";
    [SerializeField] private float warningFadeInDuration = 0.5f;
    [SerializeField] private float warningHoldDuration = 1.2f;
    [SerializeField] private float warningFadeOutDuration = 0.3f;

    [Header("Warning Effects")]
    [SerializeField] private float glitchMaxOffset = 6f;
    [SerializeField] private float glitchInterval = 0.07f;
    [SerializeField] private float blinkFrequency = 3f;
    [SerializeField] private Color[] glitchColors = new Color[]
    {
        new Color(1f, 0.1f, 0.1f),   // red
        new Color(1f, 0.5f, 0f),     // orange
        new Color(1f, 1f, 0.2f),     // yellow
        Color.white
    };
    [SerializeField] private Color imageColorA = new Color(1f, 0.15f, 0.15f); // alarm red
    [SerializeField] private Color imageColorB = new Color(1f, 0.6f, 0f);     // amber

    [Header("Animation")]
    [SerializeField] private float slideInDuration = 0.4f;
    [SerializeField] private float slideOutDuration = 0.3f;

    [Header("Continue Prompt")]
    [SerializeField] private TextMeshProUGUI continuePromptText;
    [SerializeField] private float promptBlinkInterval = 0.5f;

    [Header("Position")]
    [Tooltip("Anchored Y when hidden (below screen). Match this to panel height.")]
    [SerializeField] private float hiddenY = -600f;
    [Tooltip("Anchored Y when fully visible (center of screen).")]
    [SerializeField] private float visibleY = 0f;

    private readonly HashSet<EnemyIntroData> seenEnemies = new();
    private readonly Queue<EnemyIntroData> introQueue = new();
    private bool isDisplaying = false;

    private bool dismissRequested = false;
    private bool warningEffectsActive = false;
    private RectTransform warningTextRect;
    private Color warningTextOriginalColor;
    private Color warningImageOriginalColor;
    private Coroutine promptBlinkCoroutine;

    void OnEnable()
    {
        GameEvents.NewEnemyTypeEncountered += HandleNewEnemyType;
        GameEvents.EnemyIntroDismissed += HandleEnemyIntroDismissed;
    }

    void OnDisable()
    {
        GameEvents.NewEnemyTypeEncountered -= HandleNewEnemyType;
        GameEvents.EnemyIntroDismissed -= HandleEnemyIntroDismissed;
    }

    void Start()
    {
        if (panelRect != null)
        {
            Vector2 pos = panelRect.anchoredPosition;
            pos.y = hiddenY;
            panelRect.anchoredPosition = pos;
        }

        if (warningText != null)
        {
            warningText.text = warningMessage;
            warningTextOriginalColor = warningText.color;
            SetTextAlpha(warningText, 0f);
            warningTextRect = warningText.GetComponent<RectTransform>();
        }

        if (warningImage != null)
        {
            warningImageOriginalColor = warningImage.color;
            SetImageAlpha(warningImage, 0f);
        }
    }

    private void HandleNewEnemyType(EnemyIntroData data)
    {
        if (data == null || seenEnemies.Contains(data)) return;
        seenEnemies.Add(data);
        introQueue.Enqueue(data);

        if (!isDisplaying)
        {
            StartCoroutine(ProcessQueue());
        }
    }

    private void HandleEnemyIntroDismissed()
    {
        dismissRequested = true;
    }

    private IEnumerator ProcessQueue()
    {
        isDisplaying = true;
        while (introQueue.Count > 0)
        {
            yield return StartCoroutine(ShowIntro(introQueue.Dequeue()));
        }
        isDisplaying = false;
    }

    private IEnumerator ShowIntro(EnemyIntroData data)
    {
        if (enemyPortrait != null)
        {
            enemyPortrait.sprite = data.portrait;
            enemyPortrait.enabled = data.portrait != null;
            enemyPortrait.color = data.spriteTint; // Apply tint
        }

        if (enemyNameText != null) enemyNameText.text = data.enemyName;
        if (enemyDescriptionText != null) enemyDescriptionText.text = data.description;

        Time.timeScale = 0f;
        if (dimOverlay != null) dimOverlay.SetIntroActive(true);
        GameEvents.RaiseEnemyIntroWarningShown();
        yield return StartCoroutine(FadeWarning(0f, 1f, warningFadeInDuration));
        warningEffectsActive = true;
        StartCoroutine(GlitchWarningText());
        StartCoroutine(BlinkWarningImage());
        yield return new WaitForSecondsRealtime(warningHoldDuration);
        warningEffectsActive = false;
        yield return null; // let effect coroutines finish their cleanup
        yield return StartCoroutine(FadeWarning(1f, 0f, warningFadeOutDuration));
        yield return StartCoroutine(SlidePanel(hiddenY, visibleY, slideInDuration));
        dismissRequested = false;

        if (continuePromptText != null)
        {
            continuePromptText.gameObject.SetActive(true);
            promptBlinkCoroutine = StartCoroutine(BlinkPrompt());
        }

        while (!dismissRequested) yield return null;

        if (promptBlinkCoroutine != null)
        {
            StopCoroutine(promptBlinkCoroutine);
            promptBlinkCoroutine = null;
        }
        if (continuePromptText != null)
            continuePromptText.gameObject.SetActive(false);

        GameEvents.RaiseEnemyIntroPanelDismissed();
        yield return StartCoroutine(SlidePanel(visibleY, hiddenY, slideOutDuration));
        if (dimOverlay != null) dimOverlay.SetIntroActive(false);
        Time.timeScale = 1f;
    }

    private IEnumerator FadeWarning(float fromAlpha, float toAlpha, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            if (warningText != null) SetTextAlpha(warningText, alpha);
            if (warningImage != null) SetImageAlpha(warningImage, alpha);
            yield return null;
        }
        if (warningText != null) SetTextAlpha(warningText, toAlpha);
        if (warningImage != null) SetImageAlpha(warningImage, toAlpha);
    }

    private IEnumerator GlitchWarningText()
    {
        if (warningTextRect == null) yield break;
        Vector2 basePos = warningTextRect.anchoredPosition;
        while (warningEffectsActive)
        {
            float offset = Random.Range(-glitchMaxOffset, glitchMaxOffset);
            warningTextRect.anchoredPosition = basePos + new Vector2(offset, 0f);

            Color glitchColor = glitchColors.Length > 0
                ? glitchColors[Random.Range(0, glitchColors.Length)]
                : warningTextOriginalColor;
            glitchColor.a = Random.value > 0.2f ? 1f : 0.3f;
            warningText.color = glitchColor;

            yield return new WaitForSecondsRealtime(glitchInterval);
        }
        warningTextRect.anchoredPosition = basePos;
        warningText.color = warningTextOriginalColor;
    }

    private IEnumerator BlinkWarningImage()
    {
        if (warningImage == null) yield break;
        while (warningEffectsActive)
        {
            float t = (Mathf.Sin(Time.unscaledTime * blinkFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
            Color blinkColor = Color.Lerp(imageColorA, imageColorB, t);
            blinkColor.a = t * 0.6f + 0.4f; // alpha between 0.4 and 1.0
            warningImage.color = blinkColor;
            yield return null;
        }
        warningImage.color = warningImageOriginalColor;
    }

    private void SetTextAlpha(TextMeshProUGUI tmp, float alpha)
    {
        Color c = tmp.color;
        c.a = alpha;
        tmp.color = c;
    }

    private IEnumerator BlinkPrompt()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(promptBlinkInterval);
            if (continuePromptText == null) yield break;
            Color c = continuePromptText.color;
            c.a = c.a > 0.5f ? 0.15f : 1f;
            continuePromptText.color = c;
        }
    }

    private void SetImageAlpha(Image img, float alpha)
    {
        Color c = img.color;
        c.a = alpha;
        img.color = c;
    }

    private IEnumerator SlidePanel(float fromY, float toY, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Ease in-out quad
            float easedT = t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
            Vector2 pos = panelRect.anchoredPosition;
            pos.y = Mathf.Lerp(fromY, toY, easedT);
            panelRect.anchoredPosition = pos;
            yield return null;
        }

        Vector2 finalPos = panelRect.anchoredPosition;
        finalPos.y = toY;
        panelRect.anchoredPosition = finalPos;
    }
}
