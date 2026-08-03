using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gắn lên object 'StartButt' (hoặc 1 object quản lý MainMenu chung) trong scene MainMenu.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Tooltip("Tên scene sẽ load khi bấm Start (phải khớp đúng tên trong Build Settings)")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    // ================= GẮN VÀO onClick CỦA NÚT START =================
    public void OnClickStart()
    {
        if (string.IsNullOrEmpty(levelSelectSceneName))
        {
            Debug.LogError("[MainMenuController] Chưa đặt tên scene LevelSelect trong Inspector.");
            return;
        }

        SceneManager.LoadScene(levelSelectSceneName);
    }
}