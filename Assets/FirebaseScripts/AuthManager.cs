
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;

public class AuthManager : MonoBehaviour
{
    [Header("Input")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;

    [Header("Buttons")]
    public Button loginButton;
    public Button registerButton;
    public Button forgotPasswordButton;

    [Header("Message")]
    public TMP_Text messageText;

    [Header("Scene")]
    public string nextScene = "SelectSong";

    private FirebaseAuth auth;
    private bool isBusy;

    private void Start()
    {
        SetButtons(false);

        passwordInput.contentType =
            TMP_InputField.ContentType.Password;

        passwordInput.ForceLabelUpdate();

        FirebaseApp.CheckAndFixDependenciesAsync()
            .ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                ShowMessage("Firebase initialization failed!");
                return;
            }

            if (task.Result == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;

                SetButtons(true);
                ShowMessage("Ready!");
            }
            else
            {
                ShowMessage("Firebase is unavailable!");
            }
        });
    }

    public void Register()
    {
        if (auth == null || isBusy) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(email) ||
            password.Length < 6)
        {
            ShowMessage("Enter email and at least 6 password characters!");
            return;
        }

        SetBusy(true);
        ShowMessage("Creating account...");

        auth.CreateUserWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
        {
            SetBusy(false);

            if (task.IsCanceled || task.IsFaulted)
            {
                ShowMessage("Registration failed!");
                Debug.LogWarning(task.Exception);
                return;
            }

            auth.SignOut();
            ShowMessage("Account created! Please login.");
            passwordInput.text = "";
        });
    }

    public void Login()
    {
        if (auth == null || isBusy) return;

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password))
        {
            ShowMessage("Please enter email and password!");
            return;
        }

        SetBusy(true);
        ShowMessage("Logging in...");

        auth.SignInWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
        {
            SetBusy(false);

            if (task.IsCanceled || task.IsFaulted)
            {
                ShowMessage("Login failed!");
                Debug.LogWarning(task.Exception);
                return;
            }

            ShowMessage("Login successful!");
            Debug.Log("User ID: " + task.Result.User.UserId);

            SceneManager.LoadScene(nextScene);
        });
    }

    public void ForgotPassword()
    {
        if (auth == null || isBusy) return;

        string email = emailInput.text.Trim();

        if (string.IsNullOrEmpty(email))
        {
            ShowMessage("Please enter your email!");
            return;
        }

        SetBusy(true);

        auth.SendPasswordResetEmailAsync(email)
            .ContinueWithOnMainThread(task =>
        {
            SetBusy(false);

            if (task.IsCanceled || task.IsFaulted)
            {
                ShowMessage("Unable to request password reset.");
                return;
            }

            ShowMessage("Check your email!");
        });
    }

    private void ShowMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;
        SetButtons(!busy);
    }

    private void SetButtons(bool enabled)
    {
        if (loginButton != null)
            loginButton.interactable = enabled;

        if (registerButton != null)
            registerButton.interactable = enabled;

        if (forgotPasswordButton != null)
            forgotPasswordButton.interactable = enabled;
    }
}
