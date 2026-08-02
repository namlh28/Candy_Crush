using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn lên từng dòng Booster trong BoosterSide (FreeSwitch, LolipopHammer, UFO, CoconutWheel, Party).
/// Cấu trúc UI cần có: IconImage, InputQuantity (Text TMP), BuyButton (chứa Text TMP hiển thị giá + Image gold),
/// nút add (+), nút remove (-).
/// Luồng: bấm + / - để chọn số lượng muốn mua (bắt đầu từ 0) -> giá hiển thị trên BuyButton = quantity * unitPrice
/// -> bấm BuyButton để trừ Gold qua GoldManager và cộng thẳng vào đúng key mà BoosterManager dùng khi chơi.
/// </summary>
public class BoosterShopItem : MonoBehaviour
{
    [Header("--- UI Elements ---")]
    [SerializeField] private TextMeshProUGUI quantityText;   // Kéo 'InputQuantity' vào đây
    [SerializeField] private TextMeshProUGUI priceText;      // Kéo 'Text (TMP)' nằm trong BuyButton vào đây
    [SerializeField] private Button buyButton;               // Kéo chính 'BuyButton' vào đây (để bật/tắt interactable)

    [Header("--- Not Enough Gold Notification ---")]
    [Tooltip("Text nhỏ hiển thị 'Không đủ vàng để mua!' khi bấm + hoặc Mua mà không đủ Gold. Để trống vẫn chạy được, chỉ log Console.")]
    [SerializeField] private TextMeshProUGUI notEnoughGoldText;
    [SerializeField] private float notEnoughGoldDisplayDuration = 1.5f;

    [Header("--- Data Settings ---")]
    [Tooltip("Phải khớp CHÍNH XÁC với key dùng trong BoosterManager, ví dụ: Booster_Hammer, Booster_FreeSwitch, Booster_CoconutWheel, Booster_UFO, Booster_Party")]
    [SerializeField] private string boosterKey = "Booster_Hammer";
    [SerializeField] private int unitPrice = 15;     // Giá mặc định cho 1 booster
    [SerializeField] private int maxQuantityPerBuy = 99; // Chặn trên để tránh người chơi tăng số lượng vô hạn/lỗi hiển thị

    private int pendingQuantity = 0; // Số lượng đang chọn để mua, LUÔN bắt đầu từ 0 và reset về 0 sau khi mua thành công
    private Coroutine notEnoughGoldCoroutine;

    private void Start()
    {
        if (quantityText == null || priceText == null || buyButton == null)
        {
            Debug.LogError($"[BoosterShopItem:{boosterKey}] Thiếu tham chiếu UI, vui lòng kiểm tra lại Inspector.");
        }

        if (unitPrice <= 0)
        {
            Debug.LogWarning($"[BoosterShopItem:{boosterKey}] unitPrice <= 0, tự động đặt lại về 15.");
            unitPrice = 15;
        }

        pendingQuantity = 0;

        if (notEnoughGoldText != null)
        {
            notEnoughGoldText.gameObject.SetActive(false);
        }

        RefreshUI();
    }

    // ================= GẮN VÀO NÚT + =================
    public void OnClickAdd()
    {
        if (pendingQuantity >= maxQuantityPerBuy)
        {
            Debug.LogWarning($"[BoosterShopItem:{boosterKey}] Đã đạt giới hạn số lượng mua tối đa ({maxQuantityPerBuy}) trong 1 lần.");
            return;
        }

        pendingQuantity++;
        RefreshUI();
    }

    // ================= GẮN VÀO NÚT - =================
    public void OnClickRemove()
    {
        if (pendingQuantity <= 0) return; // Không cho xuống âm

        pendingQuantity--;
        RefreshUI();
    }

    // ================= GẮN VÀO BuyButton =================
    public void OnClickBuy()
    {
        if (pendingQuantity <= 0)
        {
            Debug.LogWarning($"[BoosterShopItem:{boosterKey}] Chưa chọn số lượng nào để mua.");
            return;
        }

        int totalCost = pendingQuantity * unitPrice;

        if (GoldManager.Instance == null)
        {
            Debug.LogError($"[BoosterShopItem:{boosterKey}] Không tìm thấy GoldManager.Instance trong scene.");
            return;
        }

        if (GoldManager.Instance.TrySpendGold(totalCost))
        {
            if (BoosterManager.Instance != null)
            {
                BoosterManager.Instance.AddBoosterQuantity(boosterKey, pendingQuantity);
            }
            else
            {
                Debug.LogError($"[BoosterShopItem:{boosterKey}] Không tìm thấy BoosterManager.Instance, không thể cộng số lượng booster.");
            }

            // Mua thành công -> reset lại lựa chọn về 0 để mua lượt tiếp theo
            pendingQuantity = 0;
            RefreshUI();
        }
        else
        {
            Debug.LogWarning($"[BoosterShopItem:{boosterKey}] Không đủ Gold để mua {pendingQuantity} (cần {totalCost}).");
            ShowNotEnoughGoldMessage();
        }
    }

    private void ShowNotEnoughGoldMessage()
    {
        Debug.LogWarning($"[BoosterShopItem:{boosterKey}] Không đủ vàng để mua!");

        if (notEnoughGoldText == null) return;

        if (notEnoughGoldCoroutine != null)
        {
            StopCoroutine(notEnoughGoldCoroutine);
        }
        notEnoughGoldCoroutine = StartCoroutine(ShowNotEnoughGoldRoutine());
    }

    private IEnumerator ShowNotEnoughGoldRoutine()
    {
        notEnoughGoldText.text = "Không đủ vàng để mua!";
        notEnoughGoldText.gameObject.SetActive(true);
        yield return new WaitForSeconds(notEnoughGoldDisplayDuration);
        notEnoughGoldText.gameObject.SetActive(false);
        notEnoughGoldCoroutine = null;
    }

    private void RefreshUI()
    {
        if (quantityText != null)
        {
            quantityText.text = pendingQuantity.ToString();
        }

        if (priceText != null)
        {
            int totalCost = pendingQuantity * unitPrice;
            priceText.text = totalCost.ToString();
        }

        // Chỉ cho bấm Mua khi đã chọn ít nhất 1 sản phẩm
        if (buyButton != null)
        {
            buyButton.interactable = pendingQuantity > 0;
        }
    }
}