using UnityEngine;
using UnityEngine.SceneManagement;
using Firebase.Auth;

public class LogoutManager : MonoBehaviour
{
    public void Logout()
    {
        if (FirebaseAuth.DefaultInstance.CurrentUser != null)
        {
            FirebaseAuth.DefaultInstance.SignOut();

            Debug.Log("Logout successfully!");
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene("Login");
    }
}