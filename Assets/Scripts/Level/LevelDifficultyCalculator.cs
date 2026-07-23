using UnityEngine;

public static class LevelDifficultyCalculator
{
    public static void ApplyDifficultyCurve(LevelData data, int levelIndex)
    {
        data.levelIndex = levelIndex;
        data.moveLimit = Mathf.Max(15, 30 - levelIndex / 2);
        data.candyColorCount = Mathf.Min(6, 4 + levelIndex / 10);
        data.jellyTileCount = Mathf.Min(20, levelIndex / 3);
    }
}