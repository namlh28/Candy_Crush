using UnityEngine;

public class BoosterManager : MonoBehaviour
{
    public static BoosterManager Instance { get; private set; }

    public enum BoosterMode
    {
        None,
        Hammer,
        FreeSwitch,
        CoconutWheel
    }

    public BoosterMode CurrentMode { get; private set; } = BoosterMode.None;

    [Header("--- Booster Shop (BoosterSide) ---")]
    [Tooltip("Kéo object panel cha 'BoosterSide' vào đây")]
    [SerializeField] private GameObject boosterSidePanel;
    [Tooltip("Kéo object 'LolipopHammer' (dòng shop Hammer) vào đây")]
    [SerializeField] private GameObject hammerShopItem;
    [Tooltip("Kéo object 'FreeSwitch' (dòng shop Free Switch) vào đây")]
    [SerializeField] private GameObject freeSwitchShopItem;
    [Tooltip("Kéo object 'CoconutWheel' (dòng shop Coconut Wheel) vào đây")]
    [SerializeField] private GameObject coconutWheelShopItem;
    [Tooltip("Kéo object 'UFO' (dòng shop UFO) vào đây")]
    [SerializeField] private GameObject ufoShopItem;
    [Tooltip("Kéo object 'Party' (dòng shop Party) vào đây")]
    [SerializeField] private GameObject partyShopItem;

    private BoardManager board;
    private Candy firstSelectedForFreeSwitch;

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        board = FindFirstObjectByType<BoardManager>();
    }

#if UNITY_EDITOR
    private void Update()
    {
        // PHÍM TẮT TEST (CHỈ CHẠY TRONG EDITOR): Bấm phím 'B' để đặt lại số lượng tất cả Booster = 5
        if (Input.GetKeyDown(KeyCode.B))
        {
            SetAllBoostersForTesting(5);
        }
    }
#endif

    // ================= GẮN VÀO onClick CỦA TỪNG NÚT BOOSTER TRONG GAME =================

    public void OnClickHammer()
    {
        if (!TryConsumeBooster("Booster_Hammer")) return;
        CurrentMode = BoosterMode.Hammer;
        firstSelectedForFreeSwitch = null;
    }

    public void OnClickFreeSwitch()
    {
        if (!TryConsumeBooster("Booster_FreeSwitch")) return;
        CurrentMode = BoosterMode.FreeSwitch;
        firstSelectedForFreeSwitch = null;
    }

    public void OnClickCoconutWheel()
    {
        if (!TryConsumeBooster("Booster_CoconutWheel")) return;
        CurrentMode = BoosterMode.CoconutWheel;
        firstSelectedForFreeSwitch = null;
    }

    public void OnClickUFO()
    {
        if (!TryConsumeBooster("Booster_UFO")) return;
        if (board != null) board.ExecuteUFOBooster();
    }

    public void OnClickPartyBooster()
    {
        if (!TryConsumeBooster("Booster_Party")) return;
        if (board != null) board.ExecutePartyBooster();
    }

    // ================= XỬ LÝ TAP TỪ Candy.cs =================

    /// <summary>
    /// Gọi từ Candy.OnPointerDown. Trả về true nếu tap này đã được booster xử lý
    /// (Hammer hoặc Free Switch) — Candy.cs sẽ không chạy tiếp logic vuốt thường.
    /// Coconut Wheel KHÔNG xử lý ở đây vì nó cần hướng vuốt, xử lý ở CalculateAngle() của Candy.cs.
    /// </summary>
    public bool HandleCandyTap(Candy candy)
    {
        if (CurrentMode == BoosterMode.Hammer)
        {
            if (board != null) board.ExecuteHammerOnCell(candy.x, candy.y);
            CurrentMode = BoosterMode.None;
            return true;
        }

        if (CurrentMode == BoosterMode.FreeSwitch)
        {
            if (firstSelectedForFreeSwitch == null)
            {
                firstSelectedForFreeSwitch = candy;
                // TODO: có thể thêm hiệu ứng highlight ô đã chọn đầu tiên tại đây
                return true;
            }
            else
            {
                bool isAdjacent = Mathf.Abs(firstSelectedForFreeSwitch.x - candy.x) + Mathf.Abs(firstSelectedForFreeSwitch.y - candy.y) == 1;
                if (isAdjacent && board != null)
                {
                    board.ExecuteFreeSwitch(firstSelectedForFreeSwitch.x, firstSelectedForFreeSwitch.y, candy.x, candy.y);
                }
                else
                {
                    Debug.LogWarning("[BoosterManager] Free Switch yêu cầu chọn 2 ô kề nhau. Huỷ thao tác, bạn chọn lại từ đầu.");
                }
                firstSelectedForFreeSwitch = null;
                CurrentMode = BoosterMode.None;
                return true;
            }
        }

        return false;
    }

    public void CancelCurrentBoosterMode()
    {
        CurrentMode = BoosterMode.None;
        firstSelectedForFreeSwitch = null;
    }

    // ================= QUẢN LÝ SỐ LƯỢNG (PLAYERPREFS) =================

    public int GetBoosterQuantity(string boosterKey)
    {
        // Giá trị mặc định đặt tạm là 5 để phục vụ việc test
        return PlayerPrefs.GetInt(boosterKey + "_Qty", 5);
    }

    private bool TryConsumeBooster(string boosterKey)
    {
        int qty = GetBoosterQuantity(boosterKey);
        if (qty <= 0)
        {
            Debug.LogWarning($"[BoosterManager] Hết {boosterKey}, mở màn hình mua thêm bằng Gold.");
            ShowBoosterShop(boosterKey);
            return false;
        }

        qty--;
        PlayerPrefs.SetInt(boosterKey + "_Qty", qty);
        PlayerPrefs.Save();
        Debug.Log($"[BoosterManager] Đã dùng 1 {boosterKey}. Còn lại: {qty}");
        return true;
    }

    // ================= MỞ SHOP MUA BOOSTER (KHI HẾT SỐ LƯỢNG) =================

    /// <summary>
    /// Mở panel BoosterSide và CHỈ hiện đúng dòng shop item của booster đang hết hàng,
    /// ẩn tất cả các dòng shop item còn lại. Được gọi tự động khi TryConsumeBooster thất bại vì qty = 0,
    /// nhưng cũng có thể gọi thủ công (ví dụ gắn vào 1 nút "Mua thêm" khác) nếu cần.
    /// </summary>
    public void ShowBoosterShop(string boosterKey)
    {
        if (boosterSidePanel == null)
        {
            Debug.LogWarning("[BoosterManager] Chưa gán 'boosterSidePanel' trong Inspector, không thể mở shop.");
            return;
        }

        boosterSidePanel.SetActive(true);

        if (hammerShopItem != null) hammerShopItem.SetActive(boosterKey == "Booster_Hammer");
        if (freeSwitchShopItem != null) freeSwitchShopItem.SetActive(boosterKey == "Booster_FreeSwitch");
        if (coconutWheelShopItem != null) coconutWheelShopItem.SetActive(boosterKey == "Booster_CoconutWheel");
        if (ufoShopItem != null) ufoShopItem.SetActive(boosterKey == "Booster_UFO");
        if (partyShopItem != null) partyShopItem.SetActive(boosterKey == "Booster_Party");
    }

    /// <summary>
    /// Đóng panel BoosterSide và trả lại trạng thái hiện đủ 5 dòng như ban đầu,
    /// để lần sau người chơi tự mở shop (không phải do hết booster) vẫn thấy đầy đủ.
    /// Gắn hàm này vào nút Đóng/X của panel BoosterSide (nếu có).
    /// </summary>
    public void CloseBoosterShop()
    {
        if (boosterSidePanel != null) boosterSidePanel.SetActive(false);

        if (hammerShopItem != null) hammerShopItem.SetActive(true);
        if (freeSwitchShopItem != null) freeSwitchShopItem.SetActive(true);
        if (coconutWheelShopItem != null) coconutWheelShopItem.SetActive(true);
        if (ufoShopItem != null) ufoShopItem.SetActive(true);
        if (partyShopItem != null) partyShopItem.SetActive(true);
    }

    /// <summary>
    /// Cộng thêm số lượng Booster sau khi mua bằng Gold (gọi từ BoosterShopItem).
    /// Đây là nơi DUY NHẤT được phép cộng số lượng, để tránh lệch dữ liệu với TryConsumeBooster.
    /// </summary>
    public void AddBoosterQuantity(string boosterKey, int amount)
    {
        if (string.IsNullOrEmpty(boosterKey))
        {
            Debug.LogWarning("[BoosterManager] AddBoosterQuantity: boosterKey rỗng, bỏ qua.");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning($"[BoosterManager] AddBoosterQuantity: amount không hợp lệ ({amount}), bỏ qua.");
            return;
        }

        int currentQty = GetBoosterQuantity(boosterKey);
        int newQty = currentQty + amount;
        PlayerPrefs.SetInt(boosterKey + "_Qty", newQty);
        PlayerPrefs.Save();
        Debug.Log($"[BoosterManager] Đã mua thêm {amount} {boosterKey}. Tổng hiện có: {newQty}");
    }

    /// <summary>
    /// Hàm hỗ trợ test: Đặt số lượng tất cả Booster về một con số mong muốn
    /// </summary>
    public void SetAllBoostersForTesting(int amount = 5)
    {
        string[] boosterKeys = new string[]
        {
            "Booster_Choco",
            "Booster_Striped",
            "Booster_Lucky",
            "Booster_Hammer",
            "Booster_FreeSwitch",
            "Booster_CoconutWheel",
            "Booster_UFO",
            "Booster_Party"
        };

        foreach (string key in boosterKeys)
        {
            PlayerPrefs.SetInt(key + "_Qty", amount);
        }
        PlayerPrefs.Save();
        Debug.Log($"<color=green>[CHEAT TEST] Đã reset tất cả các loại Booster về số lượng: {amount}!</color>");
    }
}