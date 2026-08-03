using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gắn lên object 'Setting' (icon góc màn hình) trong scene Game.
/// Bấm icon -> mở panel 'SettingSide'. Bấm nút Quit trong panel -> trừ 1 tim rồi thoát về LevelSelect.
/// </summary>
public class SettingMenuController : MonoBehaviour
{
    [Header("--- UI References ---")]
    [Tooltip("Kéo object 'SettingSide' (panel chứa nút Quit) vào đây")]
    [SerializeField] private GameObject settingSidePanel;

    [Header("--- Scene chuyển tới khi bấm Quit ---")]
    [Tooltip("Tên scene sẽ load khi người chơi bấm Quit (phải khớp đúng tên trong Build Settings)")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    private void Start()
    {
        // Đảm bảo panel luôn tắt sẵn khi vào màn chơi, chỉ hiện khi bấm icon Setting
        if (settingSidePanel != null)
        {
            settingSidePanel.SetActive(false);
        }
    }

    // ================= GẮN VÀO onClick CỦA ICON SETTING =================
    public void OnClickSettingIcon()
    {
        if (settingSidePanel == null)
        {
            Debug.LogWarning("[SettingMenuController] Chưa gán 'settingSidePanel' trong Inspector, không thể mở panel Setting.");
            return;
        }

        settingSidePanel.SetActive(true);
    }

    // ================= GẮN VÀO onClick CỦA NÚT ĐÓNG (nếu SettingSide có nút X) =================
    public void OnClickCloseSetting()
    {
        if (settingSidePanel != null)
        {
            settingSidePanel.SetActive(false);
        }
    }

    // ================= GẮN VÀO onClick CỦA NÚT QUIT BÊN TRONG SettingSide =================
    public void OnClickQuit()
    {
        if (LivesManager.Instance != null)
        {
            LivesManager.Instance.ReduceLive();
        }
        else
        {
            Debug.LogWarning("[SettingMenuController] Không tìm thấy LivesManager.Instance, không thể trừ tim khi Quit.");
        }

        if (string.IsNullOrEmpty(levelSelectSceneName))
        {
            Debug.LogError("[SettingMenuController] Chưa đặt tên scene LevelSelect trong Inspector, không thể thoát màn chơi.");
            return;
        }

        SceneManager.LoadScene(levelSelectSceneName);
    }
}