using Facebook.Unity;
using UnityEngine;

public class FacebookInitializer : MonoBehaviour
{
    void Awake()
    {
        // Đảm bảo object này sống xuyên suốt các scene, không bị hủy khi chuyển scene
        DontDestroyOnLoad(gameObject);

        if (!FB.IsInitialized)
        {
            FB.Init(OnInitComplete, OnHideUnity);
        }
        else
        {
            FB.ActivateApp();
        }
    }

    private void OnInitComplete()
    {
        if (FB.IsInitialized)
        {
            FB.ActivateApp();
            Debug.Log("Facebook SDK đã init xong.");
        }
        else
        {
            Debug.LogError("Facebook SDK init thất bại.");
        }
    }

    private void OnHideUnity(bool isGameShown)
    {
        // Khi popup Facebook (ví dụ login dialog) hiện lên, Unity bị che
        // nên tạm dừng game để tránh input/animation chạy ngầm
        Time.timeScale = isGameShown ? 1 : 0;
    }
}