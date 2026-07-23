using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class LevelSelectorUI : MonoBehaviour
{
    [Header("--- Map Container Setup ---")]
    public Transform levelContainer;

    [Header("--- Popup UI Setup ---")]
    public GameObject infoPopupPanel;
    public TextMeshProUGUI popupTitleText;
    public Image objectiveIcon;         // MỚI: kéo gán ObjectiveIcon
    public TextMeshProUGUI objectiveText; // MỚI: kéo gán ObjectiveText
    public Button playButton;
    public Button closeButton;

    private void Start()
    {
        if (infoPopupPanel != null) infoPopupPanel.SetActive(false);
        if (playButton != null) playButton.onClick.AddListener(StartGame);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);
        RefreshExistingLevels();
    }

    private void OnEnable()
    {
        RefreshExistingLevels();
    }

    private void RefreshExistingLevels()
    {
        if (levelContainer == null) return;

        int highestUnlocked = LevelManager.GetLevelReached();
        int totalNodes = levelContainer.childCount;

        for (int i = 0; i < totalNodes; i++)
        {
            Transform child = levelContainer.GetChild(i);
            int levelNum = i + 1;
            Button btn = child.GetComponent<Button>();
            TextMeshProUGUI txt = child.GetComponentInChildren<TextMeshProUGUI>();

            if (txt != null) txt.text = levelNum.ToString();

            var stat = LevelStatsManager.GetStat(levelNum);
            int stars = stat != null ? stat.starsEarned : 0;
            UpdateStarIcons(child, stars);

            if (levelNum <= highestUnlocked)
            {
                btn.interactable = true;
                btn.image.color = Color.white;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OpenPopup(levelNum));
            }
            else
            {
                btn.interactable = false;
                btn.image.color = new Color32(100, 100, 100, 255);
            }
        }
    }

    private void UpdateStarIcons(Transform node, int starsEarned)
    {
        for (int s = 1; s <= 3; s++)
        {
            Transform star = node.Find("Star" + s);
            if (star != null) star.gameObject.SetActive(s <= starsEarned);
        }
    }

    public void OpenPopup(int levelId)
    {
        LevelManager.CurrentSelectedLevel = levelId;
        if (infoPopupPanel != null)
        {
            infoPopupPanel.SetActive(true);
            if (popupTitleText != null) popupTitleText.text = "Level " + levelId;

            // MỚI: load LevelData và hiện nhiệm vụ
            LevelData data = Resources.Load<LevelData>("Levels/Level_" + levelId);
            if (data != null)
            {
                if (objectiveText != null) objectiveText.text = data.GetObjectiveDescription();
                if (objectiveIcon != null && data.goalIcon != null) objectiveIcon.sprite = data.goalIcon;
            }
        }
    }

    public void ClosePopup()
    {
        if (infoPopupPanel != null) infoPopupPanel.SetActive(false);
    }

    public void StartGame()
    {
        if (LivesManager.Instance != null && !LivesManager.Instance.HasEnoughLives())
        {
            return;
        }
        SceneManager.LoadScene("Game");
    }
}