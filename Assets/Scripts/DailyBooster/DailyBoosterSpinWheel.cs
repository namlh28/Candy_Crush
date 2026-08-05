using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn lên object 'DailyBooster' (hoặc 1 object quản lý riêng cho vòng quay).
/// Xoay 'WheelDisc' (chứa 8 icon phần thưởng) nhiều vòng rồi dừng lại đúng ngẫu nhiên
/// 1 ô nằm dưới Pointer (đứng yên, cố định trên đỉnh vòng quay).
/// </summary>
public class DailyBoosterSpinWheel : MonoBehaviour
{
    [System.Serializable]
    public class WheelSegment
    {
        [Tooltip("Phải khớp CHÍNH XÁC với key dùng trong BoosterManager, ví dụ: Booster_Hammer, Booster_UFO...")]
        public string boosterKey;
        [Tooltip("Tên hiển thị cho người chơi, ví dụ: 'Lolipop Hammer', 'UFO', 'Lucky Candy'... Để trống sẽ hiện tạm boosterKey.")]
        public string displayName;
        [Tooltip("Số lượng booster nhận được khi trúng ô này")]
        public int rewardQuantity = 1;
        [Tooltip("Bật lên nếu KHÔNG muốn vòng quay bao giờ dừng ở ô này (ô vẫn hiện trên đĩa, chỉ là không bao giờ được chọn ngẫu nhiên)")]
        public bool excludeFromRandom = false;
    }

    [Header("--- References ---")]
    [Tooltip("Kéo object 'WheelDisc' (chứa 8 icon, sẽ bị xoay) vào đây")]
    [SerializeField] private RectTransform wheelDisc;
    [Tooltip("Kéo nút 'Spin' vào đây")]
    [SerializeField] private Button spinButton;
    [Header("--- Thông báo kết quả (NoticeBoard) ---")]
    [Tooltip("Kéo object 'NoticeBoard' (bảng thông báo) vào đây")]
    [SerializeField] private GameObject noticeBoardPanel;
    [Tooltip("Kéo 'Text (TMP)' nằm trong NoticeBoard vào đây")]
    [SerializeField] private TextMeshProUGUI resultText;
    [SerializeField] private float noticeDisplayDuration = 2.5f;

    [Header("--- Cấu hình 8 ô thưởng ---")]
    [Tooltip("Danh sách 8 ô, tính THEO CHIỀU KIM ĐỒNG HỒ bắt đầu từ ô đang nằm ngay dưới Pointer (đỉnh vòng quay) lúc rotation = 0. Thứ tự này PHẢI khớp đúng thứ tự icon thật trên vòng quay.")]
    [SerializeField] private List<WheelSegment> segments = new List<WheelSegment>();

    [Header("--- Cấu hình quay ---")]
    [SerializeField] private float spinDuration = 4f;
    [SerializeField] private int extraFullSpins = 5; // Số vòng quay thêm cho đẹp mắt trước khi dừng lại
    [Tooltip("Bù độ lệch góc nếu Pointer đang dừng giữa khe 2 ô thay vì đúng tâm ô. Thường là ±(360/số ô/2), ví dụ 8 ô thì thử 22.5 hoặc -22.5. Tăng/giảm dần cho tới khi Pointer dừng đúng tâm ô.")]
    [SerializeField] private float angleOffset = 0f;

    private bool isSpinning = false;
    private float currentAngleZ = 0f;

    [Header("--- Debug / Hiệu chỉnh (chỉ dùng lúc test) ---")]
    [Tooltip("Nhập số từ 0 tới (số ô - 1), rồi bấm chuột phải vào tiêu đề component này > 'Debug Snap To Test Index' lúc đang Play, để đĩa nhảy thẳng tới đúng ô đó (không quay ngẫu nhiên). Dùng để kiểm tra từng ô 1 xem Segments đã đúng thứ tự chưa.")]
    [SerializeField] private int debugTestIndex = 0;

    [ContextMenu("Debug Snap To Test Index")]
    private void DebugSnapToTestIndex()
    {
        if (wheelDisc == null || segments.Count == 0)
        {
            Debug.LogWarning("[DailyBoosterSpinWheel] Chưa đủ wheelDisc/segments để debug.");
            return;
        }

        int index = Mathf.Clamp(debugTestIndex, 0, segments.Count - 1);
        float anglePerSegment = 360f / segments.Count;
        float angle = -((index * anglePerSegment) + angleOffset);

        wheelDisc.localEulerAngles = new Vector3(0f, 0f, angle);
        currentAngleZ = angle;

        Debug.Log($"[DailyBoosterSpinWheel] DEBUG: Đã nhảy tới Segments[{index}] = '{segments[index].boosterKey}' ({segments[index].displayName}). " +
            $"Kiểm tra xem icon đang nằm ĐÚNG dưới Pointer có phải là icon của '{segments[index].boosterKey}' không. " +
            $"Nếu KHÔNG khớp, đổi vị trí phần tử này trong Segments cho tới khi khớp.");
    }

    private void Start()
    {
        if (wheelDisc == null || spinButton == null)
        {
            Debug.LogError("[DailyBoosterSpinWheel] Thiếu tham chiếu 'wheelDisc' hoặc 'spinButton' trong Inspector.");
        }

        if (segments.Count == 0)
        {
            Debug.LogWarning("[DailyBoosterSpinWheel] Chưa cấu hình 'segments' (danh sách ô thưởng), vòng quay sẽ không có gì để trao.");
        }

        currentAngleZ = wheelDisc != null ? wheelDisc.localEulerAngles.z : 0f;

        if (resultText != null) resultText.text = string.Empty;
        if (noticeBoardPanel != null) noticeBoardPanel.SetActive(false);
    }

    // ================= GẮN VÀO onClick CỦA NÚT SPIN =================
    public void OnClickSpin()
    {
        if (isSpinning) return;

        if (wheelDisc == null || segments.Count == 0)
        {
            Debug.LogError("[DailyBoosterSpinWheel] Chưa đủ cấu hình để quay (wheelDisc hoặc segments trống).");
            return;
        }

        // Chỉ chọn ngẫu nhiên trong các ô KHÔNG bị đánh dấu loại trừ (ví dụ JellyFish),
        // nhưng vẫn giữ nguyên index gốc để tính đúng góc quay tới đúng vị trí vật lý của ô đó trên đĩa.
        List<int> eligibleIndices = new List<int>();
        for (int i = 0; i < segments.Count; i++)
        {
            if (!segments[i].excludeFromRandom)
            {
                eligibleIndices.Add(i);
            }
        }

        if (eligibleIndices.Count == 0)
        {
            Debug.LogError("[DailyBoosterSpinWheel] Tất cả các ô đều bị excludeFromRandom, không còn ô nào để quay trúng.");
            return;
        }

        int targetIndex = eligibleIndices[Random.Range(0, eligibleIndices.Count)];
        Debug.Log($"[DailyBoosterSpinWheel] Đã chọn ngẫu nhiên Segments[{targetIndex}] = '{segments[targetIndex].boosterKey}' để quay tới.");
        StartCoroutine(SpinRoutine(targetIndex));
    }

    private IEnumerator SpinRoutine(int targetIndex)
    {
        isSpinning = true;
        if (spinButton != null) spinButton.interactable = false;
        if (resultText != null) resultText.text = string.Empty;
        if (noticeBoardPanel != null) noticeBoardPanel.SetActive(false);

        float anglePerSegment = 360f / segments.Count;

        // Xoay đĩa THEO CHIỀU KIM ĐỒNG HỒ (Z giảm dần) để ô targetIndex dừng đúng dưới Pointer (đỉnh, Z = 0)
        float startAngle = currentAngleZ;
        float targetOffset = (targetIndex * anglePerSegment) + angleOffset;
        float totalSpin = (extraFullSpins * 360f) + targetOffset;
        float endAngle = startAngle - totalSpin;

        float elapsed = 0f;
        while (elapsed < spinDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / spinDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f); // Ease-out cubic: quay nhanh lúc đầu, chậm dần lúc dừng

            float angle = Mathf.Lerp(startAngle, endAngle, easedT);
            wheelDisc.localEulerAngles = new Vector3(0f, 0f, angle);

            yield return null;
        }

        // Chốt đúng góc cuối cùng, tránh sai số cộng dồn của Lerp theo frame
        wheelDisc.localEulerAngles = new Vector3(0f, 0f, endAngle);
        currentAngleZ = endAngle % 360f;

        GrantReward(segments[targetIndex]);

        if (spinButton != null) spinButton.interactable = true;
        isSpinning = false;
    }

    private void GrantReward(WheelSegment segment)
    {
        if (string.IsNullOrEmpty(segment.boosterKey))
        {
            Debug.LogWarning("[DailyBoosterSpinWheel] Ô trúng thưởng không có boosterKey, bỏ qua trao thưởng.");
            return;
        }

        if (BoosterManager.Instance != null)
        {
            BoosterManager.Instance.AddBoosterQuantity(segment.boosterKey, segment.rewardQuantity);
        }
        else
        {
            Debug.LogError("[DailyBoosterSpinWheel] Không tìm thấy BoosterManager.Instance, không thể trao thưởng.");
        }

        string nameToShow = string.IsNullOrEmpty(segment.displayName) ? segment.boosterKey : segment.displayName;
        Debug.Log($"[DailyBoosterSpinWheel] Trúng thưởng: {segment.boosterKey} x{segment.rewardQuantity}");

        if (resultText != null)
        {
            resultText.text = $"Bạn nhận được: {nameToShow} x{segment.rewardQuantity}!";
        }

        if (noticeBoardPanel != null)
        {
            noticeBoardPanel.SetActive(true);
            StartCoroutine(HideNoticeBoardAfterDelay());
        }
    }

    private IEnumerator HideNoticeBoardAfterDelay()
    {
        yield return new WaitForSeconds(noticeDisplayDuration);
        if (noticeBoardPanel != null)
        {
            noticeBoardPanel.SetActive(false);
        }
    }
}