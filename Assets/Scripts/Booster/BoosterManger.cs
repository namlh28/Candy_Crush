using System.Collections.Generic;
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

    [System.Serializable]
    public class BoosterShopEntry
    {
        [Tooltip("Phải khớp CHÍNH XÁC với key dùng ở nơi tiêu thụ booster (TryConsumeBooster / BoosterItem), ví dụ: Booster_Hammer, Booster_Choco...")]
        public string boosterKey;
        [Tooltip("Object dòng shop tương ứng trong BoosterSide (sẽ được SetActive khi cần mở/đóng shop)")]
        public GameObject shopItemObject;
    }

    [Header("--- Booster Shop (BoosterSide) ---")]
    [Tooltip("Kéo object panel cha 'BoosterSide' vào đây")]
    [SerializeField] private GameObject boosterSidePanel;
    [Tooltip("Khai báo từng dòng shop tương ứng với 1 boosterKey. Scene Game khai báo 5 dòng (Hammer, FreeSwitch, CoconutWheel, UFO, Party); scene LevelSelect khai báo 3 dòng (Choco, Striped, Lucky).")]
    [SerializeField] private List<BoosterShopEntry> boosterShopEntries = new List<BoosterShopEntry>();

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
    /// Mở panel BoosterSide và CHỈ hiện đúng dòng shop item của booster đang hết hàng (khớp boosterKey
    /// trong danh sách boosterShopEntries), ẩn tất cả các dòng shop item còn lại. Được gọi tự động khi
    /// TryConsumeBooster thất bại vì qty = 0, nhưng cũng có thể gọi thủ công (ví dụ từ BoosterItem.cs
    /// ở scene LevelSelect) nếu cần.
    /// </summary>
    public void ShowBoosterShop(string boosterKey)
    {
        if (boosterSidePanel == null)
        {
            Debug.LogWarning("[BoosterManager] Chưa gán 'boosterSidePanel' trong Inspector, không thể mở shop.");
            return;
        }

        boosterSidePanel.SetActive(true);

        foreach (BoosterShopEntry entry in boosterShopEntries)
        {
            if (entry.shopItemObject != null)
            {
                entry.shopItemObject.SetActive(entry.boosterKey == boosterKey);
            }
        }
    }

    /// <summary>
    /// Đóng panel BoosterSide và trả lại trạng thái hiện đủ các dòng như ban đầu,
    /// để lần sau người chơi tự mở shop (không phải do hết booster) vẫn thấy đầy đủ.
    /// Gắn hàm này vào nút Đóng/X của panel BoosterSide (nếu có).
    /// </summary>
    public void CloseBoosterShop()
    {
        if (boosterSidePanel != null) boosterSidePanel.SetActive(false);

        foreach (BoosterShopEntry entry in boosterShopEntries)
        {
            if (entry.shopItemObject != null)
            {
                entry.shopItemObject.SetActive(true);
            }
        }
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