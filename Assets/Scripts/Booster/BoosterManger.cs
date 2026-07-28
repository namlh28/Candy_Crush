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

    private void Update()
    {
        // PHÍM TẮT TEST: Bấm phím 'B' trên bàn phím để đặt lại số lượng tất cả Booster = 5
        if (Input.GetKeyDown(KeyCode.B))
        {
            SetAllBoostersForTesting(5);
        }
    }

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
            Debug.LogWarning($"[BoosterManager] Hết {boosterKey}, cần mua thêm bằng Gold.");
            // TODO: mở popup mua thêm booster bằng Gold tại đây
            return false;
        }

        qty--;
        PlayerPrefs.SetInt(boosterKey + "_Qty", qty);
        PlayerPrefs.Save();
        Debug.Log($"[BoosterManager] Đã dùng 1 {boosterKey}. Còn lại: {qty}");
        return true;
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