using UnityEngine;
using static Candy;

public enum GoalType
{
    ReachScore,
    ClearAllJelly,
    ClearAllChocolate,
    CollectIngredient,
    ActivateSpecialCandy   // MỚI: kích hoạt đủ N lần kẹo đặc biệt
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
    public int questCandyType = 0;       // dùng khi goalType = CollectIngredient
    public int questTargetCount = 40;    // dùng khi goalType = CollectIngredient
    public Sprite goalIcon;

    [Header("Goal: Activate Special Candy (MỚI)")]
    public SpecialType targetSpecialType = SpecialType.None; // None = chấp nhận bất kỳ loại đặc biệt nào
    public int targetActivationCount = 5;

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
            case GoalType.ActivateSpecialCandy:
                return targetSpecialType == SpecialType.None
                    ? $"Kích hoạt {targetActivationCount} kẹo đặc biệt bất kỳ!"
                    : $"Kích hoạt {targetActivationCount} kẹo {targetSpecialType}!";
            default:
                return $"Đạt {targetScore} điểm!";
        }
    }
}