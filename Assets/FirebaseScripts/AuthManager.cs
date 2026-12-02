using UnityEngine;
using UnityEngine.SceneManagement;
using Firebase;
using Firebase.Auth;
using TMPro;

public class AuthManager : MonoBehaviour
{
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

    private async void Start()
    {
        ShowLogin();

        var status = await FirebaseApp.CheckAndFixDependenciesAsync();

        if (status == DependencyStatus.Available)
        {
            auth = FirebaseAuth.DefaultInstance;
            Debug.Log("Firebase Auth Ready!");
        }
        else
        {
            loginMessage.text = "Firebase connection failed!";
        }
    }

    public void ShowRegister()
    {
        if (isBusy) return;

        loginPanel.SetActive(false);
        registerPanel.SetActive(true);
        registerMessage.text = "";
    }

    public void ShowLogin()
    {
        if (isBusy) return;

        registerPanel.SetActive(false);
        loginPanel.SetActive(true);
        loginMessage.text = "";
    }

    public async void Register()
    {
        if (isBusy || auth == null) return;

        string email = registerEmail.text.Trim();
        string password = registerPassword.text;
        string confirm = confirmPassword.text;

        if (string.IsNullOrEmpty(email))
        {
            registerMessage.text = "Enter your email!";
            return;
        }

        if (password.Length < 6)
        {
            registerMessage.text = "Password must have at least 6 characters!";
            return;
        }

        if (password != confirm)
        {
            registerMessage.text = "Passwords do not match!";
            return;
        }

        isBusy = true;
        registerMessage.text = "Creating account...";

        try
        {
            await auth.CreateUserWithEmailAndPasswordAsync(
                email, password
            );

            auth.SignOut();

            registerEmail.text = "";
            registerPassword.text = "";
            confirmPassword.text = "";

            isBusy = false;
            ShowLogin();

            loginEmail.text = email;
            loginPassword.text = "";
            loginMessage.text = "Account created successfully!";
        }
        catch (System.Exception e)
        {
            registerMessage.text = "Registration failed!";
            Debug.LogError(e.Message);
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void Login()
    {
        if (isBusy || auth == null) return;

        string email = loginEmail.text.Trim();
        string password = loginPassword.text;

        if (string.IsNullOrEmpty(email) || password.Length < 6)
        {
            loginMessage.text = "Enter email and password!";
            return;
        }

        isBusy = true;
        loginMessage.text = "Logging in...";

        try
        {
            await auth.SignInWithEmailAndPasswordAsync(
                email, password
            );

            loginMessage.text = "Login successful!";
            SceneManager.LoadScene(lobbyScene);
        }
        catch (System.Exception e)
        {
            loginMessage.text = "Login failed!";
            Debug.LogError(e.Message);
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void ForgotPassword()
    {
        if (isBusy || auth == null) return;

        string email = loginEmail.text.Trim();

        if (string.IsNullOrEmpty(email))
        {
            loginMessage.text = "Enter your email first!";
            return;
        }

        isBusy = true;

        try
        {
            await auth.SendPasswordResetEmailAsync(email);
            loginMessage.text = "Check your email!";
        }
        catch (System.Exception e)
        {
            loginMessage.text = "Unable to send reset email!";
            Debug.LogError(e.Message);
        }
        finally
        {
            isBusy = false;
        }
    }
}