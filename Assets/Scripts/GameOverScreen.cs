using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Attach to the Game Over screen root GameObject.
/// Assign the Yes and No TextMeshPro labels in the Inspector.
/// Left/Right arrow keys navigate; Enter confirms.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI yesText;
    [SerializeField] private TextMeshProUGUI noText;
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color unselectedColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("Slide Animation")]
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private float hiddenY = -600f;
    [SerializeField] private float visibleY = 0f;
    [SerializeField] private float slideInDuration = 0.45f;

    [Header("Game Over Text Glitch")]
    [SerializeField] private TextMeshProUGUI gameOverText;
    [SerializeField] private float glitchMaxOffset = 6f;
    [SerializeField] private float glitchInterval = 0.07f;
    [SerializeField] private float glitchBurstDuration = 0.4f;
    [SerializeField] private float glitchIdleDuration = 2.5f;
    [SerializeField] private Color[] glitchColors = new Color[]
    {
        new Color(1f, 0.1f, 0.1f),
        new Color(1f, 0.5f, 0f),
        new Color(1f, 1f, 0.2f),
        Color.white
    };

    [Header("Overlay")]
    [SerializeField] private AdwareOverlay dimOverlay;

    private bool yesSelected = true;
    private bool inputEnabled = false;
    private Color gameOverTextOriginalColor;
    private RectTransform gameOverTextRect;
    private Vector2 gameOverTextOriginalPos;

    void OnEnable()
    {
        yesSelected = true;
        inputEnabled = false;
        StartCoroutine(PlayIntroSequence());
    }

    void Update()
    {
        if (!inputEnabled) return;

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            yesSelected = !yesSelected;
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
        if (yesText != null) yesText.color = yesSelected ? selectedColor : unselectedColor;
        if (noText != null)  noText.color  = yesSelected ? unselectedColor : selectedColor;
    }

    private void Confirm()
    {
        GameEvents.RaiseMenuConfirmed();
        if (yesSelected)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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

        if (gameOverText != null)
        {
            gameOverTextOriginalColor = gameOverText.color;
            gameOverTextRect = gameOverText.GetComponent<RectTransform>();
            gameOverTextOriginalPos = gameOverTextRect.anchoredPosition;
        }

        RefreshHighlight();
        inputEnabled = true;

        if (gameOverText != null)
            StartCoroutine(GlitchLoop());
    }

    private IEnumerator GlitchLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(glitchIdleDuration);

            float elapsed = 0f;
            while (elapsed < glitchBurstDuration)
            {
                if (gameOverTextRect != null)
                    gameOverTextRect.anchoredPosition = gameOverTextOriginalPos + new Vector2(
                        Random.Range(-glitchMaxOffset, glitchMaxOffset),
                        Random.Range(-glitchMaxOffset, glitchMaxOffset));

                if (gameOverText != null && glitchColors.Length > 0)
                    gameOverText.color = glitchColors[Random.Range(0, glitchColors.Length)];

                elapsed += glitchInterval;
                yield return new WaitForSecondsRealtime(glitchInterval);
            }

            if (gameOverTextRect != null)
                gameOverTextRect.anchoredPosition = gameOverTextOriginalPos;
            if (gameOverText != null)
                gameOverText.color = gameOverTextOriginalColor;
        }
    }
}
