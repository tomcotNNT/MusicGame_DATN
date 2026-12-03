using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Đăng nhập / đăng ký bằng email (Firebase Auth).
///   - Báo lỗi riêng theo nguyên nhân (sai định dạng email, email đã dùng, sai mật khẩu, mất mạng...).
///   - Khóa nút trong lúc xử lý; Firebase chưa sẵn sàng thì báo chứ không im lặng.
///   - Còn phiên đăng nhập cũ: hỏi CONTINUE / SWITCH ACCOUNT (thay cho đăng xuất).
/// Lỗi của người dùng chỉ ghi Warning, để Error Pause trong Editor không dừng game.
/// </summary>
public class AuthManager : MonoBehaviour
{
    private const int MinPassword = 6;

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject registerPanel;

    [Header("Login UI")]
    public TMP_InputField loginEmail;
    public TMP_InputField loginPassword;
    public TMP_Text loginMessage;

    [Header("Register UI")]
    public TMP_InputField registerEmail;
    public TMP_InputField registerPassword;
    public TMP_InputField confirmPassword;
    public TMP_Text registerMessage;

    [Header("Scene")]
    public string lobbyScene = "SelectSong";

    private FirebaseAuth auth;
    private bool isBusy;
    private bool initFailed;
    private GameObject sessionPanel;
    private readonly List<Selectable> controls = new List<Selectable>();

    private async void Start()
    {
        controls.AddRange(loginPanel.GetComponentsInChildren<Selectable>(true));
        controls.AddRange(registerPanel.GetComponentsInChildren<Selectable>(true));

        // Bàn phím kiểu email trên điện thoại
        loginEmail.contentType = TMP_InputField.ContentType.EmailAddress;
        registerEmail.contentType = TMP_InputField.ContentType.EmailAddress;

        // Câu báo lỗi dài tự thu nhỏ cho vừa ô
        foreach (TMP_Text m in new[] { loginMessage, registerMessage })
        {
            m.enableAutoSizing = true;
            m.fontSizeMax = m.fontSize;
            m.fontSizeMin = 16f;
            m.raycastTarget = false;
        }

        // Canvas trong scene để Constant Pixel Size -> điện thoại khác 1080p bị to / nhỏ; co theo chiều cao như các scene khác
        Canvas canvas = loginPanel.GetComponentInParent<Canvas>(true);
        CanvasScaler scaler = canvas != null ? canvas.rootCanvas.GetComponent<CanvasScaler>() : null;
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
        }

        ShowLogin();

        try
        {
            DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (this == null) return;                       // đã rời scene

            if (status == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                Debug.Log("Firebase Auth Ready!");

                if (auth.CurrentUser != null && !isBusy)
                    ShowSession(auth.CurrentUser.Email);
                return;
            }

            Debug.LogWarning("[Auth] Firebase: " + status);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Auth] Firebase: " + e.Message);
            if (this == null) return;
        }

        initFailed = true;
        loginMessage.text = "Firebase connection failed!";
    }

    // ------------------------------------------------------------------ chuyển bảng
    public void ShowRegister()
    {
        if (isBusy) return;

        loginPanel.SetActive(false);
        registerPanel.SetActive(true);
        registerMessage.text = "";
        loginPassword.text = "";
    }

    public void ShowLogin()
    {
        if (isBusy) return;

        registerPanel.SetActive(false);
        loginPanel.SetActive(true);
        loginMessage.text = "";
        registerPassword.text = "";
        confirmPassword.text = "";
    }

    // ------------------------------------------------------------------ đăng ký
    public async void Register()
    {
        if (isBusy || !IsReady(registerMessage)) return;

        string email = registerEmail.text.Trim();
        string password = registerPassword.text;

        if (!CheckEmail(email, registerMessage)) return;

        if (password.Length < MinPassword)
        {
            registerMessage.text = "Password must have at least " + MinPassword + " characters!";
            return;
        }

        if (password != confirmPassword.text)
        {
            registerMessage.text = "Passwords do not match!";
            return;
        }

        SetBusy(true);
        registerMessage.text = "Creating account...";

        try
        {
            await auth.CreateUserWithEmailAndPasswordAsync(email, password);
            auth.SignOut();
            if (this == null) return;

            SetBusy(false);
            registerEmail.text = "";
            ShowLogin();
            loginEmail.text = email;
            loginPassword.text = "";
            loginMessage.text = "Account created successfully!";
        }
        catch (Exception e)
        {
            Fail(registerMessage, e);
        }
    }

    // ------------------------------------------------------------------ đăng nhập
    public async void Login()
    {
        if (isBusy || !IsReady(loginMessage)) return;

        string email = loginEmail.text.Trim();
        string password = loginPassword.text;

        if (!CheckEmail(email, loginMessage)) return;

        if (password.Length == 0)
        {
            loginMessage.text = "Enter your password!";
            return;
        }

        SetBusy(true);
        loginMessage.text = "Logging in...";

        try
        {
            await auth.SignInWithEmailAndPasswordAsync(email, password);
            if (this == null) return;

            loginMessage.text = "Login successful!";
            EnterGame();                                    // giữ khóa nút tới khi rời scene
        }
        catch (Exception e)
        {
            Fail(loginMessage, e);
        }
    }

    public async void ForgotPassword()
    {
        if (isBusy || !IsReady(loginMessage)) return;

        string email = loginEmail.text.Trim();
        if (!CheckEmail(email, loginMessage)) return;

        SetBusy(true);
        loginMessage.text = "Sending email...";

        try
        {
            await auth.SendPasswordResetEmailAsync(email);
            if (this == null) return;

            SetBusy(false);
            loginMessage.text = "Check your email!";
        }
        catch (Exception e)
        {
            Fail(loginMessage, e);
        }
    }

    // ------------------------------------------------------------------ còn phiên đăng nhập cũ
    private void ShowSession(string email)
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);

        TMP_FontAsset font = NeonUI.FindGameFont();
        sessionPanel = new GameObject("SessionPanel (auto)");
        NeonUI.MakeCanvas(sessionPanel, 100);

        Image card = NeonUI.Img("Card", sessionPanel.transform, NeonUI.FrameSprite(), Color.white, new Vector2(900, 520));
        NeonUI.Text("Title", card.transform, "WELCOME BACK!", 68, NeonUI.Yellow, new Vector2(0, 160), new Vector2(820, 90), font);

        TMP_Text who = NeonUI.Text("Email", card.transform, email, 38, Color.white, new Vector2(0, 70), new Vector2(800, 60), font);
        who.enableAutoSizing = true;
        who.fontSizeMin = 18f;
        who.fontSizeMax = 38f;

        NeonUI.MakeButton(card.transform, "CONTINUE", NeonUI.Mint, new Vector2(0, -40), new Vector2(520, 100), 46, EnterGame, font);
        NeonUI.MakeButton(card.transform, "SWITCH ACCOUNT", NeonUI.Slate, new Vector2(0, -160), new Vector2(520, 84), 36, SwitchAccount, font);
    }

    private void SwitchAccount()
    {
        if (SceneFader.IsLoading) return;

        auth.SignOut();
        Destroy(sessionPanel);
        ShowLogin();
    }

    private void EnterGame() => SceneFader.Load(lobbyScene);

    // ------------------------------------------------------------------ tiện ích
    private void SetBusy(bool busy)
    {
        isBusy = busy;
        foreach (Selectable s in controls)
            if (s != null) s.interactable = !busy;
    }

    private bool IsReady(TMP_Text message)
    {
        if (auth != null) return true;

        message.text = initFailed ? "Firebase connection failed!" : "Connecting, please wait...";
        return false;
    }

    private static bool CheckEmail(string email, TMP_Text message)
    {
        if (email.Length == 0)
        {
            message.text = "Enter your email!";
            return false;
        }

        int at = email.IndexOf('@');
        bool ok = at > 0 && at == email.LastIndexOf('@') && email.IndexOf(' ') < 0 &&
                  email.LastIndexOf('.') > at + 1 && email[email.Length - 1] != '.';

        if (!ok) message.text = "Invalid email! Example: name@gmail.com";
        return ok;
    }

    private void Fail(TMP_Text message, Exception e)
    {
        Debug.LogWarning("[Auth] " + e.GetBaseException().Message);
        if (this == null) return;

        SetBusy(false);
        message.text = Describe(e);
    }

    private static string Describe(Exception e)
    {
        if (e.GetBaseException() is FirebaseException fe)
        {
            switch ((AuthError)fe.ErrorCode)
            {
                case AuthError.InvalidEmail: return "Invalid email! Example: name@gmail.com";
                case AuthError.EmailAlreadyInUse: return "This email is already registered!";
                case AuthError.WeakPassword: return "Password is too weak!";
                case AuthError.WrongPassword:
                case AuthError.UserNotFound:
                case AuthError.InvalidCredential: return "Wrong email or password!";
                case AuthError.UserDisabled: return "This account is disabled!";
                case AuthError.TooManyRequests: return "Too many attempts, try again later!";
                case AuthError.NetworkRequestFailed: return "No internet connection!";
                case AuthError.OperationNotAllowed: return "Email sign-in is not enabled!";
            }
        }

        return Application.internetReachability == NetworkReachability.NotReachable
            ? "No internet connection!"
            : "Failed! Check your details and try again.";
    }
}
