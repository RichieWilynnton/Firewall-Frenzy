using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One card in the Level Select screen.
///
/// Prefab structure (suggested):
///   LevelSelectEntry (this script)
///   ├── PreviewImage   — Image component showing the level artwork
///   ├── LevelNameText  — TextMeshProUGUI for the level name
///   ├── BestXPText     — TextMeshProUGUI for best XP
///   └── BorderImage    — (optional) Image used as a highlight frame
/// </summary>
public class LevelSelectEntry : MonoBehaviour
{
    [SerializeField] private Image previewImage;
    [SerializeField] private TextMeshProUGUI levelNameText;
    [SerializeField] private TextMeshProUGUI bestXPText;

    [Header("Selection Highlight")]
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color unselectedColor = new Color(0.4f, 0.4f, 0.4f, 1f);
    [Tooltip("Optional border/frame image whose colour changes when the entry is selected.")]
    [SerializeField] private Image borderImage;

    private LevelConfig config;

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetData(LevelConfig levelConfig)
    {
        config = levelConfig;

        if (levelNameText != null)
            levelNameText.text = levelConfig.levelName;

        if (previewImage != null && levelConfig.previewImage != null)
            previewImage.sprite = levelConfig.previewImage;

        RefreshBestXP();
        SetSelected(false);
    }

    /// <summary>Re-reads PlayerPrefs and updates the best XP label.</summary>
    public void RefreshBestXP()
    {
        if (config == null || bestXPText == null) return;

        int bestXP = ScoreManager.GetBestXP(config.levelNumber);
        bestXPText.text = bestXP > 0 ? $"Best: {bestXP} XP" : "Not completed";
    }

    public void SetSelected(bool selected)
    {
        Color c = selected ? selectedColor : unselectedColor;
        if (levelNameText != null) levelNameText.color = c;
        if (borderImage != null)   borderImage.color   = c;
    }
}
