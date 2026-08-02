using UnityEngine;
using TMPro;

public class GoldManager : MonoBehaviour
{
    private static GoldManager _instance;

    /// <summary>
    /// Nếu _instance bị null (ví dụ bạn Play trực tiếp từ 1 scene chưa từng load qua scene
    /// khởi tạo GoldManager), tự động tìm 1 GoldManager đang có sẵn trong scene hiện tại
    /// thay vì trả về null ngay, để tránh lỗi NullReferenceException ở các script gọi tới.
    /// </summary>
    public static GoldManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<GoldManager>();
                if (_instance == null)
                {
                    Debug.LogWarning("[GoldManager] Không tìm thấy GoldManager nào trong scene hiện tại. " +
                        "Nếu bạn đang Play thẳng từ scene này để test (không qua MainMenu/Loading), " +
                        "hãy thêm 1 object có gắn GoldManager vào scene để test độc lập.");
                }
            }
            return _instance;
        }
        private set { _instance = value; }
    }

    [SerializeField] private TextMeshProUGUI goldText;
    private int currentGold = 0;
    private const string GOLD_SAVED_KEY = "UserGoldAmount";

    /// <summary>
    /// Phát ra mỗi khi số vàng thay đổi (cộng/trừ) hoặc khi vừa load xong lúc Start.
    /// Bất kỳ UI hiển thị vàng nào (GoldDisplayUI) chỉ cần đăng ký lắng nghe sự kiện này
    /// để tự đồng bộ, không cần GoldManager biết có bao nhiêu UI đang hiển thị ở đâu.
    /// </summary>
    public static event System.Action<int> OnGoldChanged;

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
        }
    }

    private void Start()
    {
        currentGold = PlayerPrefs.GetInt(GOLD_SAVED_KEY, 0);
        UpdateGoldUI();
    }

    public int GetCurrentGold()
    {
        return currentGold;
    }

    public void AddGold(int amount)
    {
        currentGold += amount;
        PlayerPrefs.SetInt(GOLD_SAVED_KEY, currentGold);
        PlayerPrefs.Save();
        UpdateGoldUI();
    }

    public bool TrySpendGold(int amount)
    {
        if (currentGold >= amount)
        {
            currentGold -= amount;
            PlayerPrefs.SetInt(GOLD_SAVED_KEY, currentGold);
            PlayerPrefs.Save();
            UpdateGoldUI();
            return true;
        }
        return false;
    }

    private void UpdateGoldUI()
    {
        if (goldText != null)
        {
            goldText.text = currentGold.ToString();
        }

        OnGoldChanged?.Invoke(currentGold);
    }

#if UNITY_EDITOR
    private void Update()
    {
        // PHÍM TẮT TEST (CHỈ CHẠY TRONG EDITOR): Bấm phím 'G' để cộng 50 Gold
        if (Input.GetKeyDown(KeyCode.G))
        {
            AddGold(50);
        }
    }
#endif
}