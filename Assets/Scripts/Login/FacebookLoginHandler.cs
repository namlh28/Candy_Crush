using Facebook.Unity;
using UnityEngine;

public class FacebookLoginHandler : MonoBehaviour
{
    private readonly string[] permissions = { "public_profile", "email" };

    // Gắn hàm này vào OnClick() của LoginButt
    public void OnLoginButtonClicked()
    {
        if (!FB.IsInitialized)
        {
            Debug.LogWarning("Facebook SDK chưa init xong, thử lại sau.");
            return;
        }

        if (FB.IsLoggedIn)
        {
            Debug.Log("Đã đăng nhập rồi, UserID: " + AccessToken.CurrentAccessToken.UserId);
            // TODO: chuyển thẳng sang màn hình sau login
            return;
        }

        FB.LogInWithReadPermissions(permissions, OnLoginResult);
    }

    private void OnLoginResult(ILoginResult result)
    {
        if (FB.IsLoggedIn)
        {
            var aToken = AccessToken.CurrentAccessToken;
            Debug.Log("Đăng nhập thành công! UserID: " + aToken.UserId);

            // TODO: gọi Graph API lấy tên + avatar
            // TODO: chuyển UI sang LoginButtAfterLogin
        }
        else
        {
            string reason = string.IsNullOrEmpty(result.Error) ? "Người dùng đã hủy" : result.Error;
            Debug.Log("Đăng nhập thất bại: " + reason);
        }
    }

    // (Tùy chọn) gọi khi bấm nút Logout nếu có
    public void OnLogoutButtonClicked()
    {
        FB.LogOut();
        Debug.Log("Đã đăng xuất Facebook.");
    }
}