using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class BoosterItem : MonoBehaviour
{
    [Header("--- UI Elements ---")]
    [SerializeField] private GameObject TickImage;       // Kéo Object 'TickImage' con vào đây
    [SerializeField] private TextMeshProUGUI Quantity;    // Kéo chữ 'QuantityText' con vào đây
    [Header("--- Target Background Image ---")]
    [SerializeField] private Image TargetBgImage;         // Kéo trực tiếp Ảnh con khổng lồ chịu trách nhiệm nhận click/đổi màu của ô này vào đây
    [Header("--- Background Sprites ---")]
    [SerializeField] private Sprite normalSprite;         // Kéo ảnh nền tròn XANH DƯƠNG (chưa chọn) vào đây
    [SerializeField] private Sprite selectedSprite;       // Kéo ảnh nền tròn XANH LÁ (đã chọn) vào đây
    [Header("--- Data Settings ---")]
    [SerializeField] private string BoosterKey = "Booster_Choco"; // Đặt key riêng cho từng cái (Booster_Choco, Booster_Striped, Booster_Lucky)
    [SerializeField] private int DefaultQuantity = 99;
    private int currentQuantity;
    private bool isSelected = false;
    private void Start()
    {
        // Áp dụng tính năng xuyên click lên đúng hình ảnh mục tiêu kích thước lớn
        if (TargetBgImage != null)
        {
            // Bắt buộc Image này phải được bật Raycast Target
            TargetBgImage.raycastTarget = true;
            // Ép Unity bỏ qua click ở những vùng có độ trong suốt (Alpha) dưới 50%
            // Giúp tia click xuyên qua khoảng trống của ô này để chạm xuống các ô/nút nằm dưới!
            TargetBgImage.alphaHitTestMinimumThreshold = 0.5f;
        }
        // Đọc số lượng kẹo hiện tại
        currentQuantity = PlayerPrefs.GetInt(BoosterKey + "_Qty", DefaultQuantity);
        UpdateQuantityUI();
        // Trạng thái ban đầu: Ẩn tích xanh
        isSelected = false;
        if (TickImage != null) TickImage.SetActive(false);
        // Đặt nền mặc định ban đầu là ảnh xanh dương
        if (TargetBgImage != null && normalSprite != null)
        {
            TargetBgImage.sprite = normalSprite;
        }
    }
    /// <summary>
    /// Hàm xử lý sự kiện Click chung cho cả 3 loại Booster (Gán hàm này vào On Click của Button)
    /// </summary>
    public void ToggleSelection()
    {
        // Luôn đọc lại số lượng mới nhất, phòng trường hợp người chơi vừa mua thêm ở BoosterSide
        // xong quay lại bấm chọn ngay (tránh dùng số currentQuantity cũ từ lúc Start()).
        currentQuantity = PlayerPrefs.GetInt(BoosterKey + "_Qty", DefaultQuantity);
        UpdateQuantityUI();

        if (currentQuantity <= 0)
        {
            // Hết booster loại này -> mở panel BoosterSide, chỉ hiện đúng dòng shop của booster này
            if (BoosterManager.Instance != null)
            {
                BoosterManager.Instance.ShowBoosterShop(BoosterKey);
            }
            else
            {
                Debug.LogWarning($"[BoosterItem] Hết {BoosterKey} nhưng không tìm thấy BoosterManager.Instance trong scene, không thể mở shop.");
            }
            return;
        }

        isSelected = !isSelected;
        if (isSelected)
        {
            if (TickImage != null) TickImage.SetActive(true); // Hiện dấu tích
            if (TargetBgImage != null && selectedSprite != null)
            {
                TargetBgImage.sprite = selectedSprite; // Đổi sang nền XANH LÁ
            }
            PlayerPrefs.SetInt(BoosterKey + "_Selected", 1); // Lưu trạng thái ĐÃ CHỌN
        }
        else
        {
            if (TickImage != null) TickImage.SetActive(false); // Ẩn dấu tích
            if (TargetBgImage != null && normalSprite != null)
            {
                TargetBgImage.sprite = normalSprite; // Trả nền về XANH DƯƠNG
            }
            PlayerPrefs.SetInt(BoosterKey + "_Selected", 0); // Lưu trạng thái HUỶ CHỌN
        }
        PlayerPrefs.Save();
    }
    private void UpdateQuantityUI()
    {
        if (Quantity != null)
        {
            Quantity.text = currentQuantity.ToString();
        }
    }
}