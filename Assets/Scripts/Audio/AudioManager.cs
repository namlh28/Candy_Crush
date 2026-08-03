using UnityEngine;

/// <summary>
/// Singleton quản lý âm lượng Nhạc nền (Music) và Hiệu ứng âm thanh (SoundEffect).
/// Đặt object này ở scene khởi động đầu tiên (MainMenu/LoadingScene) và kéo AudioSource nhạc nền
/// (nếu có) vào musicSource. Tự lưu/tải qua PlayerPrefs nên chọn 1 lần là nhớ mãi qua các scene.
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;

    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<AudioManager>();
                if (_instance == null)
                {
                    Debug.LogWarning("[AudioManager] Không tìm thấy AudioManager nào trong scene hiện tại. " +
                        "Nếu bạn đang Play thẳng từ scene này, hãy thêm 1 object có gắn AudioManager để test độc lập.");
                }
            }
            return _instance;
        }
        private set { _instance = value; }
    }

    [Header("--- Audio Source phát nhạc nền (không bắt buộc) ---")]
    [Tooltip("Kéo AudioSource đang phát nhạc nền của game vào đây, để volume tự áp dụng ngay khi kéo thanh trượt Music. Có thể để trống nếu chưa có nhạc nền.")]
    [SerializeField] private AudioSource musicSource;

    private float musicVolume = 1f;
    private float sfxVolume = 1f;

    private const string MUSIC_VOLUME_KEY = "MusicVolume";
    private const string SFX_VOLUME_KEY = "SfxVolume";

    /// <summary>Phát ra mỗi khi âm lượng Nhạc thay đổi, để UI (thanh trượt) tự đồng bộ.</summary>
    public static event System.Action<float> OnMusicVolumeChanged;
    /// <summary>Phát ra mỗi khi âm lượng Hiệu ứng thay đổi, để UI (thanh trượt) tự đồng bộ.</summary>
    public static event System.Action<float> OnSfxVolumeChanged;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        LoadVolumeData();
    }

    private void LoadVolumeData()
    {
        musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);

        ApplyMusicVolume();
    }

    public float GetMusicVolume() => musicVolume;
    public float GetSfxVolume() => sfxVolume;

    /// <summary>Gọi khi kéo thanh trượt Music.</summary>
    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVolume);
        PlayerPrefs.Save();

        ApplyMusicVolume();
        OnMusicVolumeChanged?.Invoke(musicVolume);
    }

    /// <summary>Gọi khi kéo thanh trượt SoundEffect.</summary>
    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolume);
        PlayerPrefs.Save();

        OnSfxVolumeChanged?.Invoke(sfxVolume);
    }

    private void ApplyMusicVolume()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }
    }

    /// <summary>
    /// Gọi hàm này ở bất kỳ đâu cần phát 1 âm thanh hiệu ứng (ví dụ khi nổ kẹo, khi mua booster...)
    /// để áp dụng đúng âm lượng SoundEffect người chơi đã chọn.
    /// </summary>
    public void PlaySfx(AudioSource sfxSource, AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }
}