using UnityEngine;
using TMPro;

/// <summary>
/// Gắn lên từng object GoldView (trong mỗi dòng Booster của BoosterSide, hoặc bất kỳ đâu
/// cần hiển thị số vàng hiện có). Tự động đồng bộ với GoldManager qua sự kiện OnGoldChanged,
/// không cần gán tay hay gọi thủ công mỗi khi vàng thay đổi.
/// </summary>
public class GoldDisplayUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI goldText; // Kéo 'Text (TMP)' nằm trong GoldView vào đây

    private void OnEnable()
    {
        GoldManager.OnGoldChanged += HandleGoldChanged;

        // Hiển thị đúng số vàng ngay khi bật lên (không cần đợi lần thay đổi tiếp theo)
        if (GoldManager.Instance != null)
        {
            HandleGoldChanged(GoldManager.Instance.GetCurrentGold());
        }
    }

    private void OnDisable()
    {
        GoldManager.OnGoldChanged -= HandleGoldChanged;
    }

    private void HandleGoldChanged(int newGoldAmount)
    {
        if (goldText != null)
        {
            goldText.text = newGoldAmount.ToString();
        }
    }
}