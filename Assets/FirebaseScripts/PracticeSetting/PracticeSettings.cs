using UnityEngine;

public enum PracticeDifficulty
{
    Easy,
    Normal,
    Hard
}

public static class PracticeSettings
{
    public static PracticeDifficulty Difficulty =
        PracticeDifficulty.Normal;

    public static AudioClip SelectedMusic;

    public static string SelectedMidi;

    public static string SongName;

    /// <summary>Đang luyện tập với bài / độ khó người chơi chọn ở bảng PRACTICE (hướng dẫn thì không áp dụng).</summary>
    public static bool Active =>
        PracticeMode.InScene && !PracticeMode.IsTutorial &&
        SelectedMusic != null && !string.IsNullOrEmpty(SelectedMidi);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Difficulty = PracticeDifficulty.Normal;
        SelectedMusic = null;
        SelectedMidi = null;
        SongName = null;
    }

    public static float FallDuration
    {
        get
        {
            switch (Difficulty)
            {
                case PracticeDifficulty.Easy:
                    return 1.875f;

                case PracticeDifficulty.Hard:
                    return 1.0714f;

                default:
                    return 1.5f;
            }
        }
    }

    public static float MinSpawnInterval
    {
        get
        {
            switch (Difficulty)
            {
                case PracticeDifficulty.Easy:
                    return 0.35f;

                case PracticeDifficulty.Hard:
                    return 0.15f;

                default:
                    return 0.22f;
            }
        }
    }

    public static float HitWindow
    {
        get
        {
            switch (Difficulty)
            {
                case PracticeDifficulty.Easy:
                    return 0.22f;

                case PracticeDifficulty.Hard:
                    return 0.10f;

                default:
                    return 0.15f;
            }
        }
    }
}