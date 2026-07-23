using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class LevelStat
{
    public int levelIndex;
    public int starsEarned;
    public int highScore;
}

[Serializable]
public class LevelStatsData
{
    public List<LevelStat> stats = new List<LevelStat>();
}

public static class LevelStatsManager
{
    private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "level_stats.json");
    private static LevelStatsData cached;

    public static LevelStatsData Load()
    {
        if (cached != null) return cached;

        if (File.Exists(SavePath))
        {
            cached = JsonUtility.FromJson<LevelStatsData>(File.ReadAllText(SavePath));
        }
        else
        {
            cached = new LevelStatsData();
        }
        return cached;
    }

    private static void Save()
    {
        File.WriteAllText(SavePath, JsonUtility.ToJson(cached, true));
    }

    public static LevelStat GetStat(int levelIndex)
    {
        var data = Load();
        return data.stats.Find(s => s.levelIndex == levelIndex);
    }

    public static void RecordResult(int levelIndex, int score, int stars)
    {
        var data = Load();
        var stat = data.stats.Find(s => s.levelIndex == levelIndex);

        if (stat == null)
        {
            stat = new LevelStat { levelIndex = levelIndex };
            data.stats.Add(stat);
        }

        stat.starsEarned = Mathf.Max(stat.starsEarned, stars);
        stat.highScore = Mathf.Max(stat.highScore, score);
        Save();
    }
}