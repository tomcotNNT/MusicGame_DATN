
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PracticeSettingsManager : MonoBehaviour
{
    [System.Serializable]
    public class PracticeSong
    {
        public string songName;
        public AudioClip music;
        public string midiFileName;
        public Sprite songCover;
    }
    [Header("Panel")]
    public GameObject practicePanel;

    [Header("Difficulty Buttons")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;

    [Header("Difficulty Colors")]
    public Color selectedColor = Color.green;
    public Color normalColor = Color.white;

    [Header("Music Settings")]
    public PracticeSong[] songs;
    public TMP_Text songNameText;
    public AudioSource previewSource;
    public Image songCoverImage;

    [Header("Scene Settings")]
    public string practiceSceneName = "Practice";

    private int songIndex = 0;

    private PracticeDifficulty difficulty =
    PracticeDifficulty.Easy;

    private void Start()
    {
        practicePanel.SetActive(false);
        UpdateSongUI();
        UpdateDifficultyUI();
    }

    public void OpenPanel()
    {
        practicePanel.SetActive(true);
        UpdateSongUI();
        UpdateDifficultyUI();
    }

    public void ClosePanel()
    {
        StopPreview();
        practicePanel.SetActive(false);
    }

    public void SelectEasy()
    {
        difficulty = PracticeDifficulty.Easy;
        UpdateDifficultyUI();
    }

    public void SelectNormal()
    {
        difficulty = PracticeDifficulty.Normal;
        UpdateDifficultyUI();
    }

    public void SelectHard()
    {
        difficulty = PracticeDifficulty.Hard;
        UpdateDifficultyUI();
    }

    private void UpdateDifficultyUI()
    {
        SetButtonColor(easyButton,
            difficulty == PracticeDifficulty.Easy);

        SetButtonColor(normalButton,
            difficulty == PracticeDifficulty.Normal);

        SetButtonColor(hardButton,
            difficulty == PracticeDifficulty.Hard);
    }

    private void SetButtonColor(Button button, bool selected)
    {
        if (button == null) return;

        ColorBlock colors = button.colors;

        colors.normalColor =
            selected ? selectedColor : normalColor;

        colors.selectedColor = colors.normalColor;

        button.colors = colors;
    }

    public void NextSong()
    {
        if (songs == null || songs.Length == 0)
            return;

        StopPreview();

        songIndex = (songIndex + 1) % songs.Length;

        UpdateSongUI();
    }

    public void PreviousSong()
    {
        if (songs == null || songs.Length == 0)
            return;

        StopPreview();

        songIndex =
            (songIndex - 1 + songs.Length) % songs.Length;

        UpdateSongUI();
    }

    private void UpdateSongUI()
{
    if (songs == null || songs.Length == 0)
    {
        if (songNameText != null)
            songNameText.text = "No songs available";

        if (songCoverImage != null)
            songCoverImage.enabled = false;

        return;
    }

    PracticeSong currentSong = songs[songIndex];

    // Cập nhật tên bài nhạc
    if (songNameText != null)
    {
        songNameText.text = currentSong.songName;
    }

    // Cập nhật ảnh bài nhạc
    if (songCoverImage != null)
    {
        songCoverImage.sprite = currentSong.songCover;
        songCoverImage.enabled = currentSong.songCover != null;
    }
}

    public void PreviewSong()
{
    if (songs == null || songs.Length == 0)
        return;

    if (previewSource == null)
        return;

    // Bấm lần nữa để dừng Preview
    if (previewSource.isPlaying)
    {
        StopPreview();
        return;
    }

    if (songs[songIndex].music == null)
        return;

    // Tắt nhạc nền
    if (BackgroundMusic.Instance != null)
    {
        BackgroundMusic.Instance.StopImmediately();
    }

    // Phát nhạc đang chọn
    previewSource.clip = songs[songIndex].music;
    previewSource.Play();
}

    private void StopPreview(bool resumeBackground = true)
{
    if (previewSource != null)
    {
        previewSource.Stop();
    }

    // Phát lại nhạc nền
    if (resumeBackground &&
        BackgroundMusic.Instance != null)
    {
        BackgroundMusic.Instance.Play();
    }
}

    public void StartPractice()
    {
        if (songs == null || songs.Length == 0)
        {
            Debug.LogError("Chua them bai nhac!");
            return;
        }

        PracticeSong selectedSong = songs[songIndex];

        if (selectedSong.music == null ||
    string.IsNullOrEmpty(selectedSong.midiFileName))
        {
            Debug.LogError("Thieu Music hoac MIDI!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            practiceSceneName))
        {
            Debug.LogError("Chua them scene Practice!");
            return;
        }

        PracticeSettings.Difficulty = difficulty;
        PracticeSettings.SelectedMusic = selectedSong.music;
        PracticeSettings.SelectedMidi = selectedSong.midiFileName;
        PracticeSettings.SongName = selectedSong.songName;

        StopPreview(false);

if (BackgroundMusic.Instance != null)
{
    BackgroundMusic.Instance.StopImmediately();
}

SceneManager.LoadScene(practiceSceneName);
    }
}
