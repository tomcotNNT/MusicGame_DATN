using UnityEngine;

/// <summary>Spawner cho biết mốc kết thúc bài (thanh thời gian chạy theo mốc này thay vì độ dài file nhạc).</summary>
public interface ISongEndInfo
{
    bool IsPlaying { get; }

    /// <summary>Giây tính từ lúc nhạc bắt đầu.</summary>
    float SongTime { get; }

    /// <summary>Mốc kết thúc bài (giây): nốt cuối + đuôi, không quá độ dài file nhạc. 0 = chưa biết.</summary>
    float SongEndTime { get; }
}

/// <summary>
/// Kết thúc bài tại nốt cuối + vài giây, nhạc nhỏ dần rồi tắt, thay vì chờ hết file nhạc.
/// Dùng chung cho các spawner Man1-4.
/// </summary>
[System.Serializable]
public class SongEnding
{
    [Tooltip("Kết thúc bài sau nốt cuối bao nhiêu giây")]
    [Min(0f)] public float tailAfterLastNote = 2f;

    [Tooltip("Nhạc nhỏ dần trong bao nhiêu giây cuối trước khi kết thúc")]
    [Min(0f)] public float fadeOutDuration = 1.5f;

    private AudioSource source;
    private float fadeStartVolume = -1f;

    public float EndTime { get; private set; }

    /// <summary>Gọi khi bắt đầu bài, sau khi đã có danh sách nốt.</summary>
    public void Setup(AudioSource music, float lastNoteTime)
    {
        RestoreVolume();
        source = music;

        float clipLength = music != null && music.clip != null ? music.clip.length : 0f;
        EndTime = lastNoteTime > 0f ? lastNoteTime + tailAfterLastNote : clipLength;

        if (clipLength > 0f)
            EndTime = Mathf.Min(EndTime, clipLength);
    }

    /// <summary>Kết thúc sớm hơn mốc hiện tại (vd. đã hạ boss). Mốc mới muộn hơn mốc cũ thì bỏ qua.</summary>
    public void EndEarly(float endTime)
    {
        if (endTime > 0f && (EndTime <= 0f || endTime < EndTime))
            EndTime = endTime;
    }

    /// <summary>Gọi mỗi frame: nhỏ dần nhạc ở đoạn cuối. Trả về true khi đã tới mốc kết thúc.</summary>
    public bool Tick(float songTime)
    {
        if (EndTime <= 0f)
            return false;

        float remaining = EndTime - songTime;

        if (source != null && fadeOutDuration > 0f && remaining < fadeOutDuration)
        {
            if (fadeStartVolume < 0f)
                fadeStartVolume = source.volume;

            source.volume = fadeStartVolume * Mathf.Clamp01(remaining / fadeOutDuration);
        }

        return songTime >= EndTime;
    }

    /// <summary>Dừng nhạc và trả lại âm lượng gốc (để chơi lại / chỉnh âm lượng sau đó vẫn đúng).</summary>
    public void Finish()
    {
        if (source != null)
            source.Stop();

        RestoreVolume();
    }

    private void RestoreVolume()
    {
        if (source != null && fadeStartVolume >= 0f)
            source.volume = fadeStartVolume;

        fadeStartVolume = -1f;
    }
}
