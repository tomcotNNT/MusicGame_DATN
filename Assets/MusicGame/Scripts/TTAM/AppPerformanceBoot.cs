using UnityEngine;

/// <summary>
/// Cài đặt hiệu năng chạy 1 lần khi mở game (trước scene đầu tiên), không cần gắn vào scene nào.
///   - 60 FPS: Android mặc định chỉ 30 FPS -> nốt giật và thời điểm bấm bị làm tròn tới ±16 ms.
///   - Không tắt màn hình khi đang chơi (người chơi chỉ chạm theo nhịp, có lúc vài giây không chạm).
///   - Bản release: chỉ in Warning / Error (bỏ Debug.Log thường cho nhẹ).
/// </summary>
public static class AppPerformanceBoot
{
    public const int TargetFps = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // vSync = 0 để targetFrameRate có hiệu lực cả trên PC / Editor (Android luôn bỏ qua vSync)
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFps;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // Bản release (không tick Development Build): bỏ Debug.Log thường, vẫn giữ Warning / Error
        // để còn dò lỗi qua logcat. Editor và bản Development vẫn in đủ log như cũ.
        if (!Debug.isDebugBuild)
            Debug.unityLogger.filterLogType = LogType.Warning;
    }
}
