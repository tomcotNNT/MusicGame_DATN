using System;
using Firebase.Auth;
using UnityEngine;

/// <summary>Nút LOGOUT ở sảnh: bấm lần 1 hỏi lại, bấm lần 2 trong vài giây mới đăng xuất rồi về màn Login.</summary>
public class LogoutManager : MonoBehaviour
{
    [SerializeField] private string loginScene = "Login";
    [Tooltip("Bấm lần 2 trong khoảng này (giây) mới đăng xuất")]
    [SerializeField, Min(0.5f)] private float confirmTime = 3f;

    private float firstTap = -999f;

    public void Logout()
    {
        if (SceneFader.IsLoading) return;

        if (Time.unscaledTime - firstTap > confirmTime)
        {
            firstTap = Time.unscaledTime;
            NeonToast.Show("TAP AGAIN TO LOG OUT");
            return;
        }

        try
        {
            FirebaseAuth auth = FirebaseAuth.DefaultInstance;
            if (auth.CurrentUser != null) auth.SignOut();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Logout] " + e.Message);
            NeonToast.Show("LOG OUT FAILED");
            return;
        }

        Time.timeScale = 1f;
        SceneFader.Load(loginScene);
    }
}
