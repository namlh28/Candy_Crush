using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("--- UI Popups ---")]
    [SerializeField] private GameObject losePopupPanel;

    public void OnLevelWin()
    {
        int playingLevel = LevelManager.CurrentSelectedLevel;

        int finalScore = ScoreManager.Instance != null ? ScoreManager.Instance.GetCurrentScore() : 0;
        int starsEarned = StarManager.Instance != null ? StarManager.Instance.GetStarsEarned() : 0;

        LevelManager.UnlockNextLevel(playingLevel, finalScore, starsEarned);
        ReturnToMap();
    }

    public void OnLevelLose()
    {
        if (losePopupPanel != null)
        {
            losePopupPanel.SetActive(true);
        }
        if (LivesManager.Instance != null)
        {
            LivesManager.Instance.ReduceLive();
        }
    }

    public void OnRetryButtonClick()
    {
        if (LivesManager.Instance != null && LivesManager.Instance.HasEnoughLives())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void OnCloseLosePopupClick()
    {
        ReturnToMap();
    }

    private void ReturnToMap()
    {
        SceneManager.LoadScene("MapSelect");
    }
}