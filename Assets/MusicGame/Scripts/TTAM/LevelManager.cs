using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Current Level")]
    [SerializeField] private LevelData currentLevel;

    [Header("References")]
    [SerializeField] private MidiReader midiReader;
    [SerializeField] private AudioSource audioSource;

    /// <summary>Tên bài đang chơi (bảng kết quả luyện tập dùng để lưu kỷ lục theo bài).</summary>
    public static string CurrentSongName { get; private set; } = "";

    private void Awake()
    {
        LoadLevel();
    }

    private void LoadLevel()
    {
        if (currentLevel == null)
        {
            Debug.LogError("Chưa chọn LevelData!");
            return;
        }

        if (midiReader == null)
        {
            Debug.LogError("Chưa gán MidiReader!");
            return;
        }

        if (audioSource == null)
        {
            Debug.LogError("Chưa gán AudioSource!");
            return;
        }

        // Màn có nhiều bài -> bốc ngẫu nhiên 1 bài (không trùng bài vừa chơi)
        // Hướng dẫn lần đầu: luôn bài chính (không bốc ngẫu nhiên)
        LevelData baseLevel = currentLevel;
        if (!(PracticeMode.InScene && PracticeMode.IsTutorial))
        {
            // Luyện tập: đúng bài đã chọn ở bảng PRACTICE
            LevelData chosen = PracticeSettings.Active ? currentLevel.PickSong(PracticeSettings.SelectedMidi) : null;
            if (chosen != null && PracticeSettings.Difficulty == PracticeDifficulty.Hard)
                chosen = chosen.HardCopy();
            currentLevel = chosen != null ? chosen : currentLevel.PickRandomSong();
        }
        CurrentSongName = currentLevel.CurrentSongName;
        if (currentLevel != baseLevel)
            currentLevel.hideFlags = HideFlags.DontSave;

        // Load MIDI
        midiReader.LoadMidi(currentLevel);

        // Load nhạc
        if (currentLevel.music != null)
        {
            audioSource.clip = currentLevel.music;
            // Bài thu to hơn thì giảm lại (chạy trước AudioVolume nên vẫn theo thanh trượt âm lượng)
            if (currentLevel.musicGain > 0f) audioSource.volume *= currentLevel.musicGain;
            // audioSource.Play();
        }
        else
        {
            Debug.LogWarning("Level chưa có AudioClip!");
        }

        Debug.Log("Loaded Level: " + currentLevel.name + " | Bài: " + currentLevel.CurrentSongName +
                  " | MIDI: " + currentLevel.midiFileName);
    }
}