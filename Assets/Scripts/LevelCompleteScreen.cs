using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Attach to the Level Complete screen root GameObject.
/// Assign the Next Level and Quit TextMeshPro labels in the Inspector.
/// Up/Down arrow keys navigate; Enter confirms.
/// </summary>
public class LevelCompleteScreen : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nextLevelText;
    [SerializeField] private TextMeshProUGUI quitText;
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color unselectedColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("Stats")]
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private TextMeshProUGUI newBestText;

    [Header("New Best Animation")]
    [SerializeField] private float newBestBlinkSpeed = 4f;
    [SerializeField] private Color[] newBestColors = new Color[]
    {
        new Color(1f, 1f, 0.2f),
        new Color(0.2f, 1f, 0.5f),
        new Color(0.2f, 0.9f, 1f),
        new Color(1f, 0.5f, 1f),
        new Color(1f, 1f, 0.2f)
    };

    [Header("Slide Animation")]
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private float hiddenY = -600f;
    [SerializeField] private float visibleY = 0f;
    [SerializeField] private float slideInDuration = 0.45f;

    [Header("Title Text Shimmer & Float")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private float floatAmplitude = 8f;
    [SerializeField] private float floatSpeed = 1.4f;
    [SerializeField] private float colorCycleSpeed = 0.8f;
    [SerializeField] private Color[] shimmerColors = new Color[]
    {
        new Color(0.2f, 1f, 0.5f),
        new Color(0.2f, 0.9f, 1f),
        new Color(1f, 1f, 0.3f),
        new Color(1f, 0.5f, 1f),
        new Color(0.2f, 1f, 0.5f)   // loops back to start
    };

    [Header("Overlay")]
    [SerializeField] private AdwareOverlay dimOverlay;

    private bool nextSelected = true;
    private bool inputEnabled = false;
    private bool showNewBest = false;
    private Color titleOriginalColor;
    private RectTransform titleRect;
    private Vector2 titleOriginalPos;

    public void Show(float accuracy, int xpEarned, bool isNewBest = false, int bestXP = 0)
    {
        showNewBest = isNewBest;

        if (statsText != null)
        {
            string accuracyLine = accuracy >= 0f ? $"Accuracy: {accuracy:0}%" : "Accuracy: N/A";
            string bestLine = isNewBest ? $"Best: {bestXP} XP" : $"Best: {bestXP} XP";
            statsText.text = $"{accuracyLine}\nXP Earned: {xpEarned}\n{bestLine}";
        }

        if (newBestText != null)
            newBestText.gameObject.SetActive(isNewBest);

        gameObject.SetActive(true);
    }

    void OnEnable()
    {
        nextSelected = true;
        inputEnabled = false;
        StartCoroutine(PlayIntroSequence());
    }

    void Update()
    {
        if (!inputEnabled) return;

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            nextSelected = !nextSelected;
            RefreshHighlight();
            GameEvents.RaiseMenuNavigated();
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Confirm();
        }
    }

    private void RefreshHighlight()
    {
        if (nextLevelText != null) nextLevelText.color = nextSelected ? selectedColor : unselectedColor;
        if (quitText != null)      quitText.color      = nextSelected ? unselectedColor : selectedColor;
    }

    private void Confirm()
    {
        inputEnabled = false;
        GameEvents.RaiseMenuConfirmed();

        if (nextSelected)
        {
            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
                SceneManager.LoadScene(nextIndex);
            else
                SceneManager.LoadScene(0);
        }
        else
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }

    private IEnumerator PlayIntroSequence()
    {
        if (panelRect != null)
            panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, hiddenY);

        if (dimOverlay != null)
            dimOverlay.SetIntroActive(true);

        float elapsed = 0f;
        while (elapsed < slideInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / slideInDuration));
            if (panelRect != null)
                panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, Mathf.Lerp(hiddenY, visibleY, t));
            yield return null;
        }

        if (panelRect != null)
            panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, visibleY);

        if (titleText != null)
        {
            titleOriginalColor = titleText.color;
            titleRect = titleText.GetComponent<RectTransform>();
            titleOriginalPos = titleRect.anchoredPosition;
        }

        RefreshHighlight();
        inputEnabled = true;

        if (titleText != null)
            StartCoroutine(ShimmerAndFloatLoop());

        if (showNewBest && newBestText != null)
            StartCoroutine(NewBestBlinkLoop());
    }

    private IEnumerator NewBestBlinkLoop()
    {
        float time = 0f;
        int segmentCount = newBestColors.Length - 1;

        while (true)
        {
            time += Time.unscaledDeltaTime;

            // Color cycle
            if (newBestColors.Length >= 2)
            {
                float t = Mathf.Repeat(time * newBestBlinkSpeed, segmentCount);
                int idx = Mathf.FloorToInt(t);
                float frac = t - idx;
                newBestText.color = Color.Lerp(newBestColors[idx], newBestColors[idx + 1], frac);
            }

            // Blink: pulse alpha between 0.4 and 1
            float alpha = Mathf.Lerp(0.4f, 1f, (Mathf.Sin(time * newBestBlinkSpeed * Mathf.PI) + 1f) * 0.5f);
            Color c = newBestText.color;
            c.a = alpha;
            newBestText.color = c;

            yield return null;
        }
    }

    private IEnumerator ShimmerAndFloatLoop()
    {
        float time = 0f;
        int segmentCount = shimmerColors.Length - 1;

        while (true)
        {
            time += Time.unscaledDeltaTime;

            // Vertical float
            if (titleRect != null)
                titleRect.anchoredPosition = titleOriginalPos + new Vector2(0f, Mathf.Sin(time * floatSpeed) * floatAmplitude);

            // Color cycle: lerp through shimmerColors array
            if (titleText != null && shimmerColors.Length >= 2)
            {
                float t = Mathf.Repeat(time * colorCycleSpeed, segmentCount);
                int idx = Mathf.FloorToInt(t);
                float frac = t - idx;
                titleText.color = Color.Lerp(shimmerColors[idx], shimmerColors[idx + 1], frac);
            }

            yield return null;
        }
    }
}
