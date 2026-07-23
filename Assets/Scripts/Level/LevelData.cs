using UnityEngine;

public enum GoalType
{
    ReachScore,
    ClearAllJelly,
    ClearAllChocolate,
    CollectIngredient   // Thu thập N viên kẹo màu cụ thể (giống QuestManager hiện tại)
}

[CreateAssetMenu(fileName = "Level_", menuName = "CandyCrush/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Thông tin cơ bản")]
    public int levelIndex;
    public int boardWidth = 8;
    public int boardHeight = 8;

    [Header("Độ khó")]
    public int moveLimit = 20;
    public int candyColorCount = 5;
    public int jellyTileCount = 0;
    public int chocolateTileCount = 0;

    [Header("Nhiệm vụ (Objective)")]
    public GoalType goalType = GoalType.CollectIngredient;
    public int targetScore = 1000;       // dùng khi goalType = ReachScore
    public int questCandyType = 0;       // dùng khi goalType = CollectIngredient — trùng candyTypeId trong candyDatabase
    public int questTargetCount = 40;    // dùng khi goalType = CollectIngredient
    public Sprite goalIcon;              // icon hiện trong popup LevelSelect VÀ trong Game

    public string GetObjectiveDescription()
    {
        switch (goalType)
        {
            case GoalType.ClearAllJelly:
                return "Dọn sạch hết Jelly!";
            case GoalType.ClearAllChocolate:
                return "Dọn sạch hết Chocolate!";
            case GoalType.CollectIngredient:
                return $"Thu thập {questTargetCount} viên kẹo!";
            default:
                return $"Đạt {targetScore} điểm!";
        }
    }
}