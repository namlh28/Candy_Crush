using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class LevelSelectorUI : MonoBehaviour
{
    [Header("--- Map Container Setup ---")]
    [Tooltip("Kéo TẤT CẢ các LvButt theo đúng thứ tự map (LvButt của map1 trước, map2 sau...)")]
    public List<Transform> levelContainers; // MỚI: thay cho 1 Transform đơn lẻ

    [Header("--- Scroll Setup (MỚI) ---")]
    public ScrollRect mapScrollRect;
    public float scrollAnimDuration = 0.6f;

    [Header("--- Popup UI Setup ---")]
    public GameObject infoPopupPanel;
    public TextMeshProUGUI popupTitleText;
    public Image objectiveIcon;
    public TextMeshProUGUI objectiveText;
    public Button playButton;
    public Button closeButton;

    // MỚI: danh sách phẳng tất cả nút level theo đúng thứ tự 1..N, gom từ mọi container
    private List<Transform> allLevelNodes = new List<Transform>();

    private void Start()
    {
        if (infoPopupPanel != null) infoPopupPanel.SetActive(false);
        if (playButton != null) playButton.onClick.AddListener(StartGame);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);

        RefreshExistingLevels();

        int highestUnlocked = LevelManager.GetLevelReached();
        StartCoroutine(ScrollToLevelDelayed(highestUnlocked));
    }

    private void OnEnable()
    {
        RefreshExistingLevels();
    }

    private void RefreshExistingLevels()
    {
        if (levelContainers == null || levelContainers.Count == 0) return;

        // MỚI: gom toàn bộ node từ mọi container theo đúng thứ tự Hierarchy trong list
        allLevelNodes.Clear();
        foreach (Transform container in levelContainers)
        {
            if (container == null) continue;
            for (int i = 0; i < container.childCount; i++)
            {
                allLevelNodes.Add(container.GetChild(i));
            }
        }

        int highestUnlocked = LevelManager.GetLevelReached();
        int totalNodes = allLevelNodes.Count;

        for (int i = 0; i < totalNodes; i++)
        {
            Transform child = allLevelNodes[i];
            int levelNum = i + 1;

            Button btn = child.GetComponent<Button>();
            TextMeshProUGUI txt = child.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = levelNum.ToString();

            var stat = LevelStatsManager.GetStat(levelNum);
            int stars = stat != null ? stat.starsEarned : 0;
            UpdateStarIcons(child, stars);

            if (btn == null) continue; // an toàn, tránh crash nếu prefab thiếu Button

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

    private System.Collections.IEnumerator ScrollToLevelDelayed(int levelNum)
    {
        yield return null;
        ScrollToLevel(levelNum);
    }

    public void ScrollToLevel(int levelNum)
    {
        if (mapScrollRect == null) return;
        if (levelNum < 1 || levelNum > allLevelNodes.Count) return; // MỚI: dùng allLevelNodes thay vì levelContainer

        RectTransform content = mapScrollRect.content;
        RectTransform viewport = mapScrollRect.viewport;
        RectTransform target = allLevelNodes[levelNum - 1].GetComponent<RectTransform>(); // MỚI

        if (content == null || viewport == null || target == null) return;

        // Chuyển tọa độ target về đúng không gian local của Content
        // (vì target giờ có thể nằm sâu trong nhiều cấp cha khác nhau: MapSegment > LvButt > LevelButton)
        Vector3 targetWorldPos = target.position;
        Vector3 targetLocalInContent = content.InverseTransformPoint(targetWorldPos);
        float targetY = -targetLocalInContent.y;

        float scrollToY = targetY - (viewport.rect.height / 2f);
        float maxScroll = Mathf.Max(0, content.rect.height - viewport.rect.height);
        scrollToY = Mathf.Clamp(scrollToY, 0, maxScroll);

        StartCoroutine(AnimateScrollTo(scrollToY));
    }

    private System.Collections.IEnumerator AnimateScrollTo(float targetY)
    {
        RectTransform content = mapScrollRect.content;
        Vector2 startPos = content.anchoredPosition;
        Vector2 endPos = new Vector2(startPos.x, targetY);

        float elapsed = 0f;
        while (elapsed < scrollAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / scrollAnimDuration);
            content.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            yield return null;
        }
        content.anchoredPosition = endPos;
    }

    public void OpenPopup(int levelId)
    {
        LevelManager.CurrentSelectedLevel = levelId;
        if (infoPopupPanel != null)
        {
            infoPopupPanel.SetActive(true);
            if (popupTitleText != null) popupTitleText.text = "Level " + levelId;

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