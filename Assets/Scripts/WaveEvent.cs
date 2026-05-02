using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public enum WaveType
{
    HORIZONTAL,
    VERTICAL
}

public enum WaveDifficulty
{
    EASY,
    MEDIUM,
    HARD
}

public static class LaneSettings
{
    public const int MAX_LANES = 7;
    public const int VERTICAL_LANES = 7;
    public const int HORIZONTAL_LANES = 7;
    public const int UI_LANES = 4;
}

[System.Serializable]
public class WaveEvent
{
    public List<SpawnEvent> enemySpawns;

    public float spawnInterval = 4.0f;

    public WaveType waveType = WaveType.VERTICAL;
    public WaveDifficulty difficulty = WaveDifficulty.EASY;

    [Header("Optional: UI enemies spawned alongside this wave")]
    public List<SpawnEvent> uiSpawns;

    public int LaneCount =>
        waveType == WaveType.VERTICAL
        ? LaneSettings.VERTICAL_LANES
        : LaneSettings.HORIZONTAL_LANES;

    public void ValidateLanes()
    {
        if (enemySpawns != null)
        {
            foreach (var spawn in enemySpawns)
            {
                spawn.ValidateLanes(LaneCount);
            }
        }
        if (uiSpawns != null)
        {
            foreach (var spawn in uiSpawns)
            {
                spawn.ValidateLanes(LaneSettings.UI_LANES);
            }
        }
    }
}

[System.Serializable]
public class SpawnEvent
{
    [Header("Vertical lanes = 5, Horizontal lanes = 7")]
    public List<GameObject> enemies = new() { null, null, null, null, null, null, null };
    public bool randomizeLanes = false;
    public void ValidateLanes(int count)
    {
        if (enemies.Count != count)
        {
            while (enemies.Count < count) enemies.Add(null);
            while (enemies.Count > count) enemies.RemoveAt(enemies.Count - 1);
        }
    }
}