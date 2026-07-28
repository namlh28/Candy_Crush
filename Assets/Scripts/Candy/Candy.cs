using UnityEngine;
using UnityEngine.EventSystems; // Bắt buộc phải có để sử dụng hệ thống Pointer của Unity

public class Candy : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum SpecialType
    {
        None,
        HorizontalStriped,
        VerticalStriped,
        Wrapped,
        ColorBomb,

        // --- CÁC LOẠI KẸO CÁ ---
        JellyFish,         // Cá thường
        JellyFishStriped,  // Cá sọc
        JellyFishWrapped,  // Cá bọc

        // --- CHƯỚNG NGẠI VẬT ---
        Chocolate          // Ô Chocolate lan tỏa
    }

    [Header("Grid Position")]
    public int x; // Tọa độ cột
    public int y; // Tọa độ hàng
    public int candyType; // Loại kẹo màu gốc (0, 1, 2...) hoặc 999 cho Bom màu

    [Header("Special Identity")]
    public SpecialType specialType = SpecialType.None;

    [Header("Sprite Component")]
    public SpriteRenderer spriteRenderer; // Gắn SpriteRenderer của Kẹo vào đây (nếu không gắn tự động lấy bằng GetComponent)

    private Vector2 firstTouchPosition;
    private Vector2 finalTouchPosition;
    private float swipeAngle = 0;
    private float swipeResist = 0.3f; // Giảm xuống 0.3f để vuốt nhạy hơn

    private BoardManager board;
    private bool isHandledByBooster = false; // Cờ chặn không cho chạy vuốt thường khi đang dùng Booster

    void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    void Start()
    {
        board = FindFirstObjectByType<BoardManager>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isHandledByBooster = false; // Reset cờ mỗi lần chạm vào kẹo

        if (Camera.main != null)
        {
            firstTouchPosition = Camera.main.ScreenToWorldPoint(eventData.position);
        }

        // Nếu đang trong chế độ chọn Booster (Hammer / Free Switch), xử lý tap kẹo
        if (BoosterManager.Instance != null && BoosterManager.Instance.HandleCandyTap(this))
        {
            isHandledByBooster = true; // Đánh dấu kẹo này đã xử lý qua Booster -> ngắt luồng vuốt thường
            return;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Nếu kẹo vừa chạm đã được dùng cho Booster (Hammer/Free Switch), bỏ qua hành động vuốt
        if (isHandledByBooster) return;

        if (Camera.main != null)
        {
            finalTouchPosition = Camera.main.ScreenToWorldPoint(eventData.position);
            CalculateAngle();
        }
    }

    private void CalculateAngle()
    {
        // Chocolate là chướng ngại vật tĩnh, không cho phép di chuyển
        if (specialType == SpecialType.Chocolate) return;

        if (Vector2.Distance(firstTouchPosition, finalTouchPosition) > swipeResist)
        {
            swipeAngle = Mathf.Atan2(finalTouchPosition.y - firstTouchPosition.y, finalTouchPosition.x - firstTouchPosition.x) * Mathf.Rad2Deg;

            // Xử lý riêng cho Booster Coconut Wheel
            if (BoosterManager.Instance != null && BoosterManager.Instance.CurrentMode == BoosterManager.BoosterMode.CoconutWheel)
            {
                bool isVertical = false;
                int stepDirection = 1;

                // Xác định hướng vuốt thực tế (Phải / Trái / Lên / Xuống)
                if (swipeAngle > -45 && swipeAngle <= 45) // Sang phải
                {
                    isVertical = false;
                    stepDirection = 1;
                }
                else if (swipeAngle > 45 && swipeAngle <= 135) // Lên trên
                {
                    isVertical = true;
                    stepDirection = 1;
                }
                else if (swipeAngle > 135 || swipeAngle <= -135) // Sang trái
                {
                    isVertical = false;
                    stepDirection = -1;
                }
                else if (swipeAngle > -135 && swipeAngle <= -45) // Xuống dưới
                {
                    isVertical = true;
                    stepDirection = -1;
                }

                board.ExecuteCoconutWheel(x, y, isVertical, stepDirection);
                BoosterManager.Instance.CancelCurrentBoosterMode();
                return;
            }

            MovePieces();
        }
    }

    // Tách riêng logic xác định hướng vuốt dọc/ngang để dùng chung
    private bool IsSwipeVertical(float angle)
    {
        return (angle > 45 && angle <= 135) || (angle > -135 && angle <= -45);
    }

    private void MovePieces()
    {
        if (board == null) return;

        // Chặn tuyệt đối nếu đang trong chế độ Free Switch mà người dùng lỡ vuốt
        if (BoosterManager.Instance != null && BoosterManager.Instance.CurrentMode == BoosterManager.BoosterMode.FreeSwitch)
        {
            return;
        }

        bool isVertical = false;
        int targetX = x;
        int targetY = y;

        if (swipeAngle > -45 && swipeAngle <= 45 && x < board.width - 1)
        {
            targetX = x + 1;
            isVertical = false;
        }
        else if (swipeAngle > 45 && swipeAngle <= 135 && y < board.height - 1)
        {
            targetY = y + 1;
            isVertical = true;
        }
        else if ((swipeAngle > 135 || swipeAngle <= -135) && x > 0)
        {
            targetX = x - 1;
            isVertical = false;
        }
        else if (swipeAngle > -135 && swipeAngle <= -45 && y > 0)
        {
            targetY = y - 1;
            isVertical = true;
        }
        else
        {
            return;
        }

        board.SetSwipeHistory(this, isVertical);
        StartCoroutine(board.SwapCandiesRoutine(x, y, targetX, targetY));
    }

    // --- CẬP NHẬT SPRITE KẸO KHI BIẾN THÀNH KẸO SỌC ---
    public void UpdateCandySprite()
    {
        if (board == null) board = FindFirstObjectByType<BoardManager>();
        if (board != null && spriteRenderer != null)
        {
            Sprite newSprite = board.GetCandySprite(candyType, specialType);
            if (newSprite != null)
            {
                spriteRenderer.sprite = newSprite;
            }
        }
    }
}