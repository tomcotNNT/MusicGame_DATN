using Firebase.Auth;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Phòng luyện tập + Hướng dẫn chơi lần đầu – dùng chung scene "Practice" (bản sao gameplay Màn 1):
///   - Không boss, chỉ có nốt rơi, luôn Ramona, không chọn nhân vật, không trừ lượt.
///   - Không cộng vàng / sao / nhiệm vụ / thành tựu (bảng kết quả riêng: độ chính xác + kỷ lục luyện tập).
///   - Luyện tập: nhạc ngẫu nhiên 1/4 bài Màn 1 + Màn 2 (Data/LevelPractice.asset).
///   - Hướng dẫn (IsTutorial): 5 bước hướng dẫn rồi chơi thử ~35 s với nhạc, xong lưu cờ TutorialDone.
/// Người chơi mới (chưa có cờ TutorialDone) vào sảnh lần đầu -> tự chuyển sang hướng dẫn.
/// </summary>
public static class PracticeMode
{
    public const string SceneName = "Practice";
    public const string TutorialKey = "TutorialDone";
    private static string AccountTutorialKey
{
    get
    {
        var user = FirebaseAuth.DefaultInstance.CurrentUser;

        if (user == null)
            return null;

        return TutorialKey + "_" + user.UserId;
    }
}          // trùng tên cờ cũ của TutorialFlow / SelectLevel
    private const string LobbyScene = "SelectSong";

    /// <summary>Đang ở scene luyện tập (cả 2 chế độ).</summary>
    public static bool InScene => SceneManager.GetActiveScene().name == SceneName;

    /// <summary>Lần vào scene luyện tập này là hướng dẫn (không phải luyện tự do).</summary>
    public static bool IsTutorial { get; private set; }

    /// <summary>true = đếm ngược READY/GO chờ, để hướng dẫn chạy trước (RhythmCountdown kiểm tra).</summary>
    public static bool HoldCountdown => InScene && IsTutorial;

    public static bool TutorialDone
{
    get
    {
        string key = AccountTutorialKey;

        if (string.IsNullOrEmpty(key))
            return true;

        return PlayerPrefs.GetInt(key, 0) == 1;
    }
}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsTutorial = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Người chơi mới vào sảnh lần đầu -> chuyển sang hướng dẫn
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == LobbyScene && !TutorialDone && Application.CanStreamedLevelBeLoaded(SceneName))
            OpenTutorial();
    }

    /// <summary>Nút "LUYỆN TẬP" ở sảnh.</summary>
    public static void OpenPractice()
    {
        if (SceneFader.IsLoading) return;
        IsTutorial = false;
        SceneFader.Load(SceneName);
    }

    /// <summary>Mở hướng dẫn (tự động lần đầu, hoặc gọi lại từ nút nếu muốn xem lại).</summary>
    public static void OpenTutorial()
    {
        if (SceneFader.IsLoading) return;
        IsTutorial = true;
        SceneFader.Load(SceneName);
    }

    /// <summary>Chơi lại trong phòng luyện tập (giữ chế độ hiện tại, bốc bài khác).</summary>
    public static void Replay()
    {
        if (SceneFader.IsLoading) return;
        SceneFader.Load(SceneName);
    }

    public static void BackToLobby()
    {
        if (SceneFader.IsLoading) return;
        // Rời hướng dẫn giữa chừng (nút HOME) = bỏ qua, để không bị ép vào lại liên tục
        if (IsTutorial && InScene) CompleteTutorial();
        IsTutorial = false;
        SceneFader.Load(LobbyScene);
    }

    public static void CompleteTutorial()
{
    string key = AccountTutorialKey;

    if (!string.IsNullOrEmpty(key))
    {
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }

    IsTutorial = false;
}

    #if UNITY_EDITOR
[UnityEditor.MenuItem("Tools/Tutorial/Reset Tutorial")]
#endif
public static void ResetTutorial()
{
    string key = AccountTutorialKey;

    if (string.IsNullOrEmpty(key))
    {
        Debug.LogWarning("Chua dang nhap tai khoan!");
        return;
    }

    PlayerPrefs.DeleteKey(key);
    PlayerPrefs.Save();

    Debug.Log("Reset Tutorial thanh cong!");
}

    // ---------------------------------------------------------------- kỷ lục luyện tập (theo từng bài)
    public static int BestAccuracy(string song) => PlayerPrefs.GetInt("PracticeBest_" + song, 0);

    /// <summary>Lưu kỷ lục độ chính xác (%) của bài. Trả về true nếu là kỷ lục mới.</summary>
    public static bool SaveBest(string song, int accuracy)
    {
        if (accuracy <= BestAccuracy(song)) return false;
        PlayerPrefs.SetInt("PracticeBest_" + song, accuracy);
        PlayerPrefs.Save();
        return true;
    }
}
