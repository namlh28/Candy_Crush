using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn vào object có component Slider (Music hoặc SoundEffect trong SettingSide).
/// Tự đọc giá trị hiện tại từ AudioManager lúc bật lên, và tự gọi lại AudioManager mỗi khi kéo.
/// </summary>
public class AudioSettingSliderUI : MonoBehaviour
{
    private enum SliderType { Music, SoundEffect }

    [SerializeField] private Slider slider; // Kéo Slider component (thường nằm ngay trên object này) vào đây
    [SerializeField] private SliderType type = SliderType.Music;

    private void Awake()
    {
        if (slider == null)
        {
            slider = GetComponent<Slider>();
        }

        if (slider == null)
        {
            Debug.LogError($"[AudioSettingSliderUI:{type}] Không tìm thấy component Slider, vui lòng gán trong Inspector.");
            return;
        }

        slider.minValue = 0f;
        slider.maxValue = 1f;
    }

    private void OnEnable()
    {
        if (slider == null) return;

        if (type == SliderType.Music)
        {
            AudioManager.OnMusicVolumeChanged += HandleVolumeChanged;
        }
        else
        {
            AudioManager.OnSfxVolumeChanged += HandleVolumeChanged;
        }

        // Đặt đúng giá trị hiện tại khi panel Setting vừa mở lên, không phát lại sự kiện thay đổi
        if (AudioManager.Instance != null)
        {
            float currentValue = type == SliderType.Music
                ? AudioManager.Instance.GetMusicVolume()
                : AudioManager.Instance.GetSfxVolume();
            slider.SetValueWithoutNotify(currentValue);
        }

        slider.onValueChanged.AddListener(HandleSliderDragged);
    }

    private void OnDisable()
    {
        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(HandleSliderDragged);
        }

        if (type == SliderType.Music)
        {
            AudioManager.OnMusicVolumeChanged -= HandleVolumeChanged;
        }
        else
        {
            AudioManager.OnSfxVolumeChanged -= HandleVolumeChanged;
        }
    }

    // Người chơi kéo thanh trượt -> báo cho AudioManager
    private void HandleSliderDragged(float value)
    {
        if (AudioManager.Instance == null)
        {
            Debug.LogWarning($"[AudioSettingSliderUI:{type}] Không tìm thấy AudioManager.Instance, không thể lưu âm lượng.");
            return;
        }

        if (type == SliderType.Music)
        {
            AudioManager.Instance.SetMusicVolume(value);
        }
        else
        {
            AudioManager.Instance.SetSfxVolume(value);
        }
    }

    // AudioManager báo âm lượng đổi (từ nơi khác) -> cập nhật lại vị trí thanh trượt, không gọi lại sự kiện kéo
    private void HandleVolumeChanged(float newValue)
    {
        if (slider != null)
        {
            slider.SetValueWithoutNotify(newValue);
        }
    }
}