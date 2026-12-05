using UnityEngine;

/// <summary>Spawner nhịp điệu có thể tạm dừng / tiếp tục bài hát mà không lệch nhịp.</summary>
public interface ISongPausable
{
    void PauseSong();
    void ResumeSong();
}

/// <summary>
/// Đồng hồ bài hát theo dspTime dùng chung cho các spawner.
/// dspTime vẫn chạy khi Time.timeScale = 0 hoặc AudioListener.pause = true,
/// nên khi pause phải "đóng băng" SongTime và dời mốc bắt đầu bài khi tiếp tục.
///
/// Tự cứu: nếu dspTime đứng yên quá lâu (thiết bị âm thanh lỗi / Editor mất audio)
/// thì chuyển sang đếm theo thời gian thật để nốt vẫn chạy, và ghi cảnh báo 1 lần.
/// </summary>
public class SongClock
{
    private const float StallSeconds = 0.5f;

    private double songStartDsp;
    private double pauseStartDsp;
    private bool pausedBeforeAudioStart;

    // Phát hiện dspTime đứng yên
    private double lastDsp = -1;
    private float lastDspChangeAt;
    private bool fallback;
    private double fallbackBase;
    private float fallbackBaseUnscaled;

    public bool IsPaused { get; private set; }

    /// <summary>true = dspTime không chạy, đang đếm theo thời gian thật.</summary>
    public bool UsingFallback => fallback;

    /// <summary>Giây tính từ lúc nhạc bắt đầu (âm khi đang đếm ngược). Đứng yên khi pause.</summary>
    public float SongTime => (float)((IsPaused ? pauseStartDsp : Now()) - songStartDsp);

    // Làm mượt: dspTime chỉ nhảy theo từng khối âm thanh (~10–20 ms, không đều với khung hình)
    // -> nốt bay giật và độ lệch chấm điểm dao động. Mỗi khung hình: tiến theo thời gian thật,
    // rồi kéo dần về dspTime (lệch lớn thì nhảy thẳng). Tính 1 lần / khung hình để mọi lời gọi cùng giá trị.
    private const double SnapError = 0.05;     // lệch > 50 ms (hitch, tua) -> bám thẳng dspTime
    private const double Pull = 0.15;          // mỗi khung hình kéo 15% phần lệch còn lại
    private double smooth;
    private float smoothAtUnscaled;
    private int smoothFrame = -1;

    // Thời điểm hiện tại của đồng hồ bài hát (dspTime đã làm mượt, hoặc thời gian thật nếu dspTime bị kẹt)
    private double Now()
    {
        int frame = Time.frameCount;
        if (frame == smoothFrame) return smooth;

        float u = Time.unscaledTime;
        double raw = RawNow(u);

        if (smoothFrame < 0)
        {
            smooth = raw;
        }
        else
        {
            double predicted = smooth + (u - smoothAtUnscaled);
            double err = raw - predicted;
            smooth = (err > SnapError || err < -SnapError) ? raw : predicted + err * Pull;
        }

        smoothFrame = frame;
        smoothAtUnscaled = u;
        return smooth;
    }

    private double RawNow(float u)
    {
        double dsp = AudioSettings.dspTime;

        if (dsp != lastDsp)
        {
            lastDsp = dsp;
            lastDspChangeAt = u;

            if (fallback)
            {
                // Âm thanh chạy lại -> quay về bám nhạc (trước đây kẹt ở thời gian thật cả bài -> nốt lệch nhạc)
                fallback = false;
                Debug.LogWarning("[SongClock] dspTime chạy lại -> bám theo nhạc như bình thường.");
            }
            return dsp;
        }

        if (fallback)
            return fallbackBase + (u - fallbackBaseUnscaled);

        if (u - lastDspChangeAt > StallSeconds)
        {
            fallback = true;
            fallbackBase = dsp;
            fallbackBaseUnscaled = lastDspChangeAt;
            Debug.LogWarning("[SongClock] AudioSettings.dspTime không chạy (thiết bị âm thanh?) -> tạm đếm theo thời gian thật. " +
                             "Kiểm tra loa/tai nghe hoặc Project Settings > Audio.");
            return fallbackBase + (u - fallbackBaseUnscaled);
        }

        return dsp;
    }

    /// <summary>Lên lịch phát nhạc sau <paramref name="leadIn"/> giây.</summary>
    public void Start(AudioSource source, float leadIn)
    {
        IsPaused = false;
        fallback = false;
        lastDsp = AudioSettings.dspTime;
        lastDspChangeAt = Time.unscaledTime;
        smoothFrame = -1;          // bắt đầu bài: bám thẳng dspTime, không mang độ mượt của bài trước

        songStartDsp = AudioSettings.dspTime + leadIn;

        if (source != null)
        {
            source.Stop();
            source.PlayScheduled(songStartDsp);
        }
    }

    public void Pause(AudioSource source)
    {
        if (IsPaused) return;

        pauseStartDsp = Now();
        IsPaused = true;
        pausedBeforeAudioStart = pauseStartDsp < songStartDsp;

        if (source == null) return;

        if (pausedBeforeAudioStart)
            source.Stop();   // nhạc chưa phát: huỷ lịch phát, lúc tiếp tục sẽ lên lịch lại
        else
            source.Pause();
    }

    public void Resume(AudioSource source)
    {
        if (!IsPaused) return;

        IsPaused = false;

        // Lấy thẳng dspTime: lúc pause dspTime có thể đứng yên. Trước đây bị hiểu nhầm là "âm thanh kẹt"
        // -> cộng cả thời gian pause vào mốc bài -> nốt lệch nhạc sau khi tiếp tục.
        fallback = false;
        lastDsp = AudioSettings.dspTime;
        lastDspChangeAt = Time.unscaledTime;
        smoothFrame = -1;
        songStartDsp += lastDsp - pauseStartDsp;

        if (source == null) return;

        if (pausedBeforeAudioStart)
            source.PlayScheduled(fallback ? AudioSettings.dspTime + (songStartDsp - Now()) : songStartDsp);
        else
            source.UnPause();
    }
}


/// <summary>Dừng / tiếp tục tất cả spawner trong scene (dùng cho menu pause, Game Over).</summary>
public static class SongPause
{
    public static void PauseAll()
    {
        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb is ISongPausable p)
                p.PauseSong();
        }
    }

    public static void ResumeAll()
    {
        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb is ISongPausable p)
                p.ResumeSong();
        }
    }
}
