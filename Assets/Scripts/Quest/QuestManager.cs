using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Quest Settings (sẽ bị GHI ĐÈ tự động theo LevelData)")]
    public int targetCandyType = 3;
    public int targetCount = 100;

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

        // MỚI: tự động load đúng nhiệm vụ theo màn đang chơi, khớp với popup LevelSelect
        LevelData currentData = Resources.Load<LevelData>("Levels/Level_" + LevelManager.CurrentSelectedLevel);
        if (currentData != null)
        {
            targetCandyType = currentData.questCandyType;
            targetCount = currentData.questTargetCount;

            if (questIconImage != null)
            {
                if (currentData.goalIcon != null)
                {
                    questIconImage.sprite = currentData.goalIcon;
                }
                else if (targetCandySprite != null)
                {
                    questIconImage.sprite = targetCandySprite;
                }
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

    public void CheckCandyDestroyed(int candyType)
    {
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) return;

        if (candyType == targetCandyType)
        {
            currentCount++;
            if (currentCount > targetCount)
                currentCount = targetCount;

            UpdateQuestUI();

            if (currentCount >= targetCount && !isQuestDone)
            {
                isQuestDone = true;
                OnQuestComplete();
            }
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