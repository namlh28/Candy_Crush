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
        Chocolate          // MỚI: ô Chocolate lan tỏa
    }

    [Header("Grid Position")]
    public int x; // Tọa độ cột
    public int y; // Tọa độ hàng
    public int candyType; // Loại kẹo màu gốc (0, 1, 2...) hoặc 999 cho Bom màu

    [Header("Special Identity")]
    public SpecialType specialType = SpecialType.None;

    private Vector2 firstTouchPosition;
    private Vector2 finalTouchPosition;
    private float swipeAngle = 0;
    private float swipeResist = 0.3f; // Giảm xuống 0.3f để vuốt nhạy hơn

    private BoardManager board;

    void Start()
    {
        board = FindFirstObjectByType<BoardManager>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Camera.main != null)
        {
            firstTouchPosition = Camera.main.ScreenToWorldPoint(eventData.position);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (Camera.main != null)
        {
            finalTouchPosition = Camera.main.ScreenToWorldPoint(eventData.position);
            CalculateAngle();
        }
    }

    private void CalculateAngle()
    {
        // MỚI: Chocolate là chướng ngại vật tĩnh, không cho phép người chơi vuốt/di chuyển nó
        if (specialType == SpecialType.Chocolate) return;

        if (Vector2.Distance(firstTouchPosition, finalTouchPosition) > swipeResist)
        {
            swipeAngle = Mathf.Atan2(finalTouchPosition.y - firstTouchPosition.y, finalTouchPosition.x - firstTouchPosition.x) * Mathf.Rad2Deg;
            MovePieces();
        }
    }

    private void MovePieces()
    {
        if (board == null) return;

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
}