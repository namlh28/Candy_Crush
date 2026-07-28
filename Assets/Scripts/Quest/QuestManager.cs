using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Candy;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Quest Settings (sẽ bị GHI ĐÈ tự động theo LevelData)")]
    public GoalType currentGoalType = GoalType.CollectIngredient;
    public int targetCandyType = 3;
    public int targetCount = 100;
    public SpecialType targetSpecialType = SpecialType.None;

    private int currentCount = 0;
    private bool isQuestDone = false;

    [Header("UI References (Hình ảnh & Con số)")]
    public Image questIconImage;
    public TextMeshProUGUI questCountText;

    [Header("Quest Icon Data (fallback nếu LevelData không có goalIcon)")]
    public Sprite targetCandySprite;

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); }
    }

    private void Start()
    {
        currentCount = 0;
        isQuestDone = false;

        LevelData currentData = Resources.Load<LevelData>("Levels/Level_" + LevelManager.CurrentSelectedLevel);
        if (currentData != null)
        {
            currentGoalType = currentData.goalType;

            switch (currentGoalType)
            {
                case GoalType.CollectIngredient:
                    targetCandyType = currentData.questCandyType;
                    targetCount = currentData.questTargetCount;
                    break;

                case GoalType.ReachScore:
                    targetCount = currentData.targetScore;
                    break;

                case GoalType.ClearAllJelly:
                    targetCount = currentData.jellyTileCount;
                    break;

                case GoalType.ClearAllChocolate:
                    targetCount = currentData.chocolateTileCount;
                    break;

                case GoalType.ActivateSpecialCandy:
                    targetSpecialType = currentData.targetSpecialType;
                    targetCount = currentData.targetActivationCount;
                    break;
            }

            if (questIconImage != null)
            {
                questIconImage.sprite = currentData.goalIcon != null ? currentData.goalIcon : targetCandySprite;
            }
        }
        else
        {
            Debug.LogWarning($"[QuestManager] Không tìm thấy LevelData cho Level_{LevelManager.CurrentSelectedLevel}, dùng giá trị mặc định trong Inspector.");
            if (questIconImage != null && targetCandySprite != null)
            {
                questIconImage.sprite = targetCandySprite;
            }
        }

        UpdateQuestUI();
    }

    private void Update()
    {
        // ReachScore cần theo dõi liên tục vì điểm có thể tăng bất cứ lúc nào
        if (currentGoalType == GoalType.ReachScore && !isQuestDone && ScoreManager.Instance != null)
        {
            currentCount = ScoreManager.Instance.currentScore;
            if (currentCount >= targetCount)
            {
                currentCount = targetCount;
                UpdateQuestUI();
                isQuestDone = true;
                OnQuestComplete();
            }
            else
            {
                UpdateQuestUI();
            }
        }
    }

    // Dùng cho GoalType.CollectIngredient — gọi từ BoardManager khi 1 viên kẹo bị phá
    public void CheckCandyDestroyed(int candyType)
    {
        if (currentGoalType != GoalType.CollectIngredient) return;
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) return;

        if (candyType == targetCandyType)
        {
            IncrementProgress();
        }
    }

    // Dùng cho GoalType.ClearAllJelly — gọi từ BoardManager mỗi khi 1 ô Jelly bị phá
    public void OnJellyCleared()
    {
        if (currentGoalType != GoalType.ClearAllJelly) return;
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) return;
        IncrementProgress();
    }

    // Dùng cho GoalType.ClearAllChocolate — gọi từ BoardManager mỗi khi 1 ô Chocolate bị phá
    public void OnChocolateCleared()
    {
        if (currentGoalType != GoalType.ClearAllChocolate) return;
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) return;
        IncrementProgress();
    }

    // Dùng cho GoalType.ActivateSpecialCandy — gọi từ BoardManager mỗi khi 1 combo kẹo đặc biệt được kích hoạt
    public void OnSpecialCandyActivated(SpecialType activatedType)
    {
        if (currentGoalType != GoalType.ActivateSpecialCandy) return;
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) return;

        if (targetSpecialType == SpecialType.None || activatedType == targetSpecialType)
        {
            IncrementProgress();
        }
    }

    private void IncrementProgress()
    {
        if (isQuestDone) return;

        currentCount++;
        if (currentCount > targetCount) currentCount = targetCount;

        UpdateQuestUI();

        if (currentCount >= targetCount)
        {
            isQuestDone = true;
            OnQuestComplete();
        }
    }

    private void UpdateQuestUI()
    {
        if (questCountText != null)
        {
            questCountText.text = $"{currentCount} / {targetCount}";
        }
    }

    private void OnQuestComplete()
    {
        if (StarManager.Instance != null)
        {
            StarManager.Instance.CompleteQuestAndEarnThirdStar();
        }

        int finalScore = 0;
        if (ScoreManager.Instance != null)
        {
            finalScore = ScoreManager.Instance.currentScore;
        }

        if (WinGame.Instance != null)
        {
            WinGame.Instance.ShowWinWindow(finalScore, true);
        }
    }

    public bool IsQuestCompleted()
    {
        return isQuestDone;
    }
}  