using UnityEngine;

/// <summary>
/// Static utility for persisting the best XP score per level using PlayerPrefs.
/// </summary>
public static class ScoreManager
{
    private static string BestXPKey(int levelNumber) => $"BestXP_Level_{levelNumber}";

    /// <summary>Returns the saved best XP for a level, or 0 if never completed.</summary>
    public static int GetBestXP(int levelNumber)
    {
        return PlayerPrefs.GetInt(BestXPKey(levelNumber), 0);
    }

    /// <summary>
    /// Saves xp as the new best if it exceeds the current record.
    /// Returns true if a new best was set.
    /// </summary>
    public static bool TrySaveIfBest(int levelNumber, int xp)
    {
        int current = GetBestXP(levelNumber);
        if (xp > current)
        {
            PlayerPrefs.SetInt(BestXPKey(levelNumber), xp);
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }
}
