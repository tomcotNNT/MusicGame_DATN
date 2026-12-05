using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Một bài nhạc thay thế cho màn (nhạc + MIDI + chỉnh riêng).
/// </summary>
[System.Serializable]
public class SongVariant
{
    public string songName;
    public AudioClip music;
    [Tooltip("Tên file trong StreamingAssets/MIDI")]
    public string midiFileName;
    [Tooltip("-1 = tự chọn track")]
    public int forcedTrackIndex = -1;
    [Tooltip("Dịch toàn bộ nốt (giây)")]
    public float timeOffset = 0f;
    [Tooltip("0 = dùng của màn. >0 = khoảng cách tối thiểu giữa 2 nốt (giây)")]
    public float minNoteDistanceOverride = 0f;
    [Tooltip("Cân âm lượng giữa các bài (nhân với âm lượng trong scene). 0 = 1 = giữ nguyên")]
    [Range(0f, 1f)] public float musicGain = 1f;
}

[CreateAssetMenu(fileName = "LevelData", menuName = "Rhythm/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Level")]
    public string levelName;

    [Header("Music")]
    public AudioClip music;

    [Header("MIDI")]
    public string midiFileName;

    [Tooltip("Cân âm lượng giữa các bài (nhân với âm lượng trong scene). 0 = 1 = giữ nguyên")]
    [Range(0f, 1f)] public float musicGain = 1f;

    [Tooltip("-1 = tự chọn track giai điệu. Số >= 0 = ép dùng track đó (xem Console)")]
    public int forcedTrackIndex = -1;

    [Tooltip("Dịch toàn bộ nốt (giây). Dương = key đến muộn hơn, âm = sớm hơn")]
    public float timeOffset = 0f;

    [Header("Bài thay thế (chọn ngẫu nhiên)")]
    [Tooltip("Thêm bài vào đây: mỗi lần vào màn sẽ bốc ngẫu nhiên 1 bài trong (bài chính ở trên + các bài này), không trùng bài vừa chơi")]
    public List<SongVariant> extraSongs = new List<SongVariant>();

    [Header("Gameplay")]
    [Tooltip("Tốc độ key (unit/giây)")]
    public float noteSpeed = 8f;

    [Tooltip("1 = Dễ ... 4 = Khó. Quyết định độ dày của key")]
    [Range(1, 4)]
    public int difficulty = 2;

    [Tooltip("0 = tự theo độ khó. >0 = ép khoảng cách tối thiểu giữa 2 nốt (giây)")]
    public float minNoteDistanceOverride = 0f;

    // Khoảng cách tối thiểu giữa 2 nốt theo độ khó
    public float GetMinNoteDistance()
    {
        if (minNoteDistanceOverride > 0f)
            return minNoteDistanceOverride;

        switch (difficulty)
        {
            case 1:  return 0.30f;
            case 2:  return 0.22f;
            case 3:  return 0.15f;
            default: return 0.10f;
        }
    }

    // Bài vừa chơi của từng màn, để lần sau tránh trùng
    private static readonly Dictionary<string, int> lastPicked = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => lastPicked.Clear();

    /// <summary>Tên bài đang dùng (bài chính lấy levelName hoặc tên AudioClip).</summary>
    public string CurrentSongName =>
        !string.IsNullOrEmpty(levelName) ? levelName : (music != null ? music.name : name);

    /// <summary>Bài đúng tên file MIDI (phòng luyện tập). Không có -> null.</summary>
    public LevelData PickSong(string midi)
    {
        if (midi == midiFileName) return this;
        foreach (var v in extraSongs)
            if (v != null && v.music != null && v.midiFileName == midi)
                return MakeCopy(v);
        return null;
    }

    /// <summary>
    /// Bản sao dùng chart dày nốt cho Practice Hard: "xxx_auto.mid" -> "xxx_auto_hard.mid".
    /// Bài không theo tên này -> giữ chart gốc.
    /// </summary>
    public LevelData HardCopy()
    {
        const string suffix = "_auto.mid";
        if (string.IsNullOrEmpty(midiFileName) || !midiFileName.EndsWith(suffix)) return this;

        LevelData copy = Instantiate(this);
        copy.name = name;
        copy.levelName = CurrentSongName;
        copy.midiFileName = midiFileName.Substring(0, midiFileName.Length - suffix.Length) + "_auto_hard.mid";
        copy.minNoteDistanceOverride = 0.2f;      // không lọc bớt nốt móc đơn (0.26-0.30 s)
        return copy;
    }

    /// <summary>
    /// Bốc ngẫu nhiên 1 bài. Không có bài thay thế -> trả về chính asset này.
    /// Có -> trả về bản sao tạm (không sửa asset gốc) đã thay nhạc + MIDI.
    /// </summary>
    public LevelData PickRandomSong()
    {
        var valid = new List<SongVariant>();
        foreach (var v in extraSongs)
            if (v != null && v.music != null && !string.IsNullOrWhiteSpace(v.midiFileName))
                valid.Add(v);

        if (valid.Count == 0)
            return this;

        int total = valid.Count + 1;            // 0 = bài chính
        int last = lastPicked.TryGetValue(name, out int prev) ? prev : -1;

        int pick = Random.Range(0, total);
        if (pick == last)
            pick = (pick + 1 + Random.Range(0, total - 1)) % total;
        lastPicked[name] = pick;

        if (pick == 0)
            return this;

        return MakeCopy(valid[pick - 1]);
    }

    private LevelData MakeCopy(SongVariant song)
    {
        LevelData copy = Instantiate(this);
        copy.name = name;
        copy.levelName = song.songName;
        copy.music = song.music;
        copy.midiFileName = song.midiFileName;
        copy.musicGain = song.musicGain;
        copy.forcedTrackIndex = song.forcedTrackIndex;
        copy.timeOffset = song.timeOffset;
        if (song.minNoteDistanceOverride > 0f)
            copy.minNoteDistanceOverride = song.minNoteDistanceOverride;
        copy.extraSongs = new List<SongVariant>();
        return copy;
    }
}
