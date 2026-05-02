using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Level_", menuName = "Game/Level Config")]
public class LevelConfig : ScriptableObject
{
    [Header("Level Info")]
    public string levelName = "Level 1";
    public int levelNumber = 1;
    [Tooltip("Build index of the scene to load for this level.")]
    public int sceneIndex = 1;
    [Tooltip("Preview image shown on the level card in the Level Select screen.")]
    public Sprite previewImage;

    [TextArea(3, 5)]
    public string description = "A new level";

    [Header("Intro Dialogue")]
    [Tooltip("Dialogue lines shown before the level starts. Leave empty to skip the intro.")]
    [TextArea(2, 6)]
    public string[] introDialogueLines;

    [Header("Waves")]
    [SerializeField]
    public List<WaveEvent> waves = new();
    
    void OnValidate()
    {
        if (waves != null)
        {
            foreach (var wave in waves)
            {
                wave.ValidateLanes();
            }
        }
    }
}
