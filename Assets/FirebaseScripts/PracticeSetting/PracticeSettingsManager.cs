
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

    [Header("Scene Settings")]
    public string practiceSceneName = "Practice";

    private int songIndex = 0;

    private PracticeDifficulty difficulty =
        PracticeDifficulty.Normal;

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
        if (songNameText == null) return;

        if (songs == null || songs.Length == 0)
        {
            songNameText.text = "No songs available";
            return;
        }

        songNameText.text = songs[songIndex].songName;
    }

    public void PreviewSong()
    {
        if (songs == null || songs.Length == 0)
            return;

        if (previewSource == null) return;

        if (previewSource.isPlaying)
        {
            StopPreview();
            return;
        }

        previewSource.clip = songs[songIndex].music;
        previewSource.Play();
    }

    private void StopPreview()
    {
        if (previewSource != null)
            previewSource.Stop();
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

        StopPreview();

        PracticeMode.OpenPractice();          // luyện tự do (không phải hướng dẫn) + chuyển cảnh tối dần
    }
}
