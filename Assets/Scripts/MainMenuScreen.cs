using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Attach to the main menu root GameObject.
/// Assign Play and Exit TMP labels in the Inspector.
/// Up/Down arrows navigate; Enter confirms.
/// </summary>
public class MainMenuScreen : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI playText;
    [SerializeField] private TextMeshProUGUI levelSelectText;
    [SerializeField] private TextMeshProUGUI exitText;
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color unselectedColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("Level Select")]
    [Tooltip("Root GameObject containing the Play/Level Select/Exit options — hidden when level select opens.")]
    [SerializeField] private GameObject mainMenuOptionsRoot;
    [SerializeField] private LevelSelectScreen levelSelectScreen;

    [Header("Title Text Glitch")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private float glitchMaxOffset = 6f;
    [SerializeField] private float glitchInterval = 0.07f;
    [SerializeField] private float glitchBurstDuration = 0.4f;
    [SerializeField] private float glitchIdleDuration = 2.5f;
    [SerializeField] private Color[] glitchColors = new Color[]
    {
        new Color(0.2f, 0.8f, 1f),
        new Color(0.2f, 1f, 0.5f),
        new Color(1f, 1f, 0.2f),
        Color.white
    };

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip menuNavigateSound;
    [SerializeField] private AudioClip menuConfirmSound;

    [Header("Game Scene")]
    [Tooltip("Build index of the first game scene to load when Play is pressed.")]
    [SerializeField] private int gameSceneIndex = 1;
    [Tooltip("Seconds to wait after confirming before loading the scene.")]
    [SerializeField] private float sceneLoadDelay = 1f;

    private int selectedIndex = 0; // 0 = Play, 1 = Level Select, 2 = Exit
    private bool inputEnabled = false;
    private Color titleOriginalColor;
    private RectTransform titleRect;
    private Vector2 titleOriginalPos;

    void OnEnable()
    {
        selectedIndex = 0;
        inputEnabled = false;

        if (titleText != null)
        {
            titleOriginalColor = titleText.color;
            titleRect = titleText.GetComponent<RectTransform>();
            titleOriginalPos = titleRect.anchoredPosition;
        }

        RefreshHighlight();
        inputEnabled = true;

        if (titleText != null)
            StartCoroutine(GlitchLoop());
    }

    void Update()
    {
        if (!inputEnabled) return;

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            selectedIndex = (selectedIndex + 1) % 3;
            RefreshHighlight();
            PlaySound(menuNavigateSound);
            GameEvents.RaiseMenuNavigated();
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            selectedIndex = (selectedIndex + 2) % 3;
            RefreshHighlight();
            PlaySound(menuNavigateSound);
            GameEvents.RaiseMenuNavigated();
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Confirm();
        }
    }

    private void RefreshHighlight()
    {
        if (playText != null)        playText.color        = selectedIndex == 0 ? selectedColor : unselectedColor;
        if (levelSelectText != null) levelSelectText.color = selectedIndex == 1 ? selectedColor : unselectedColor;
        if (exitText != null)        exitText.color        = selectedIndex == 2 ? selectedColor : unselectedColor;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private void Confirm()
    {
        inputEnabled = false;
        PlaySound(menuConfirmSound);
        GameEvents.RaiseMenuConfirmed();

        switch (selectedIndex)
        {
            case 0: StartCoroutine(LoadSceneAfterDelay(gameSceneIndex)); break;
            case 1: OpenLevelSelect(); break;
            case 2: StartCoroutine(QuitAfterDelay()); break;
        }
    }

    private void OpenLevelSelect()
    {
        if (mainMenuOptionsRoot != null) mainMenuOptionsRoot.SetActive(false);
        if (levelSelectScreen != null)
        {
            levelSelectScreen.OnBack += GoBackFromLevelSelect;
            levelSelectScreen.Show();
        }
        else
        {
            // Level select not assigned — re-enable input as fallback
            inputEnabled = true;
        }
    }

    private void GoBackFromLevelSelect()
    {
        if (levelSelectScreen != null)
            levelSelectScreen.OnBack -= GoBackFromLevelSelect;
        if (mainMenuOptionsRoot != null) mainMenuOptionsRoot.SetActive(true);
        selectedIndex = 1; // re-select Level Select on return
        RefreshHighlight();
        inputEnabled = true;
    }

    private IEnumerator LoadSceneAfterDelay(int sceneIndex)
    {
        yield return new WaitForSecondsRealtime(sceneLoadDelay);
        SceneManager.LoadScene(sceneIndex);
    }

    private IEnumerator QuitAfterDelay()
    {
        yield return new WaitForSecondsRealtime(sceneLoadDelay);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private IEnumerator GlitchLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(glitchIdleDuration);

            float elapsed = 0f;
            while (elapsed < glitchBurstDuration)
            {
                if (titleRect != null)
                    titleRect.anchoredPosition = titleOriginalPos + new Vector2(
                        Random.Range(-glitchMaxOffset, glitchMaxOffset),
                        Random.Range(-glitchMaxOffset, glitchMaxOffset));

                if (titleText != null && glitchColors.Length > 0)
                    titleText.color = glitchColors[Random.Range(0, glitchColors.Length)];

                elapsed += glitchInterval;
                yield return new WaitForSecondsRealtime(glitchInterval);
            }

            if (titleRect != null)
                titleRect.anchoredPosition = titleOriginalPos;
            if (titleText != null)
                titleText.color = titleOriginalColor;
        }
    }
}
