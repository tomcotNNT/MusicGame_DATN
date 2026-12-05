using System;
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
    public const string TutorialKey = "TutorialDone";          // trùng tên cờ cũ của TutorialFlow / SelectLevel
    private const string LobbyScene = "SelectSong";

    /// <summary>Đang ở scene luyện tập (cả 2 chế độ).</summary>
    public static bool InScene => SceneManager.GetActiveScene().name == SceneName;

    /// <summary>Lần vào scene luyện tập này là hướng dẫn (không phải luyện tự do).</summary>
    public static bool IsTutorial { get; private set; }

    /// <summary>true = đếm ngược READY/GO chờ, để hướng dẫn chạy trước (RhythmCountdown kiểm tra).</summary>
    public static bool HoldCountdown => InScene && IsTutorial;

    public static bool TutorialDone => PlayerPrefs.GetInt(AccountKey, 0) == 1;

    // Cờ hướng dẫn riêng từng tài khoản; chưa đăng nhập (chạy thẳng sảnh trong Editor) thì dùng cờ chung của máy
    private static string AccountKey
    {
        get
        {
            try
            {
                FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
                if (user != null && !string.IsNullOrEmpty(user.UserId))
                    return TutorialKey + "_" + user.UserId;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Practice] Firebase chưa sẵn sàng: " + e.Message);
            }
            return TutorialKey;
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
        PlayerPrefs.SetInt(AccountKey, 1);
        PlayerPrefs.Save();
        IsTutorial = false;
    }

    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(AccountKey);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- kỷ lục luyện tập (theo từng bài)
    /// <summary>Khoá kỷ lục: riêng theo độ khó (Normal giữ khoá cũ).</summary>
    public static string RecordKey(string song, PracticeDifficulty difficulty) =>
        difficulty == PracticeDifficulty.Normal ? song : song + "_" + difficulty;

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
