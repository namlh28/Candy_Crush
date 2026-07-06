using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BoosterItem : MonoBehaviour
{
    [Header("--- UI Elements ---")]
    [SerializeField] private GameObject TickImage;       // Kéo Object 'TickImage' ngoài Hierarchy vào đây
    [SerializeField] private TextMeshProUGUI Quantity;   // Kéo chữ 'Quantity' ngoài Hierarchy vào đây

    [Header("--- Target Buttons ---")]
    [SerializeField] private Image BoosterItemChocoBlue;  // Kéo nút nền xanh dương vào đây để đổi màu nền
    [SerializeField] private Image BoosterItemChocoGreen; // Kéo nút nền xanh lá vào đây nếu cần điều khiển màu nền của nó

    [Header("--- Background Sprites ---")]
    [SerializeField] private Sprite booster;             // Kéo ảnh nền tròn XANH DƯƠNG vào đây
    [SerializeField] private Sprite booster2;            // Kéo ảnh nền tròn XANH LÁ vào đây

    [Header("--- Data Settings ---")]
    [SerializeField] private string BoosterKey = "Booster_Choco";
    [SerializeField] private int DefaultQuantity = 3;

    private int currentQuantity;
    private bool isSelected = false;

    private void Start()
    {
        // Đọc số lượng kẹo hiện tại
        currentQuantity = PlayerPrefs.GetInt(BoosterKey + "_Qty", DefaultQuantity);
        UpdateQuantityUI();

        // Trạng thái ban đầu: Ẩn tích xanh
        isSelected = false;
        if (TickImage != null) TickImage.SetActive(false);

        // Đặt nền mặc định ban đầu là ảnh xanh dương cho cả 2 nút (nếu muốn)
        if (BoosterItemChocoBlue != null && booster != null) BoosterItemChocoBlue.sprite = booster;
        if (BoosterItemChocoGreen != null && booster != null) BoosterItemChocoGreen.sprite = booster;
    }

    // Hàm xử lý khi người chơi bấm vào nút Blue
    // Thêm logic lưu vào hàm ToggleSelectionBlue có sẵn của bạn
    public void ToggleSelectionBlue()
    {
        if (currentQuantity <= 0) return;

        isSelected = !isSelected;

        if (isSelected)
        {
            if (TickImage != null) TickImage.SetActive(true); // Hiện dấu tích
            if (BoosterItemChocoBlue != null && booster2 != null)
            {
                BoosterItemChocoBlue.sprite = booster2; // Đổi nền Blue sang XANH LÁ
            }

            // --- THÊM DÒNG NÀY: Lưu trạng thái 1 là ĐÃ CHỌN mang vào game ---
            PlayerPrefs.SetInt(BoosterKey + "_Selected", 1);
        }
        else
        {
            if (TickImage != null) TickImage.SetActive(false); // Ẩn dấu tích
            if (BoosterItemChocoBlue != null && booster != null)
            {
                BoosterItemChocoBlue.sprite = booster; // Trả nền Blue về XANH DƯƠNG
            }

            // --- THÊM DÒNG NÀY: Lưu trạng thái 0 là HUỶ CHỌN ---
            PlayerPrefs.SetInt(BoosterKey + "_Selected", 0);
        }
        PlayerPrefs.Save(); // Thực hiện lưu dữ liệu xuống máy
    }

    // Hàm xử lý khi người chơi bấm vào nút Green
    public void ToggleSelectionGreen()
    {
        // Bạn có thể viết logic đổi màu tương tự cho nút Green ở đây nếu muốn
    }

    private void UpdateQuantityUI()
    {
        if (Quantity != null)
        {
            Quantity.text = currentQuantity.ToString();
        }
    }
}