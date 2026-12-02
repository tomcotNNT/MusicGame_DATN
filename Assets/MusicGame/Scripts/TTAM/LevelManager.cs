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
            currentLevel = currentLevel.PickRandomSong();
        CurrentSongName = currentLevel.CurrentSongName;
        if (currentLevel != baseLevel)
            currentLevel.hideFlags = HideFlags.DontSave;

        // Load MIDI
        midiReader.LoadMidi(currentLevel);

        // Load nhạc
        if (currentLevel.music != null)
        {
            audioSource.clip = currentLevel.music;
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