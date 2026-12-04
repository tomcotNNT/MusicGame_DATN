
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance;

    public FirebaseAuth Auth { get; private set; }
    public bool IsReady { get; private set; }
    public string InitializationError { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeFirebase();
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync()
            .ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                InitializationError = "Firebase initialization failed. Check Android log.";
                Debug.LogError("Firebase initialization failed: "
                    + task.Exception);
                return;
            }

            if (task.Result == DependencyStatus.Available)
            {
                try
                {
                    Auth = FirebaseAuth.DefaultInstance;
                    IsReady = true;
                }
                catch (System.Exception e)
                {
                    InitializationError = "Firebase Auth initialization failed.";
                    Debug.LogException(e);
                    return;
                }

                Debug.Log("Firebase connected successfully!");
            }
            else
            {
                InitializationError = "Firebase Error: " + task.Result;
                Debug.LogError(InitializationError);
            }
        });
    }
}
