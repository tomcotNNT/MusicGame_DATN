using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Bảng PRACTICE MODE ở sảnh: chọn độ khó + bài nhạc, nghe thử, bắt đầu luyện tập.
/// Vị trí / kích thước chỉnh trực tiếp trên các object trong scene SelectSong.
/// </summary>
public class PracticeSettingsManager : MonoBehaviour
{
    [System.Serializable]
    public class PracticeSong
    {
        public string songName;
        public AudioClip music;
        public string midiFileName;
        public Sprite songCover;
        [Tooltip("Cân âm lượng khi nghe thử (khớp Music Gain trong LevelPractice). 0 = 1")]
        [Range(0f, 1f)] public float gain = 1f;
    }

    [Header("Panel")]
    public GameObject practicePanel;

    [Header("Difficulty Buttons")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;

    [Header("Difficulty Colors")]
    [Tooltip("Nút đang chọn (nhân với màu ảnh; trắng = màu gốc)")]
    public Color selectedColor = Color.white;
    [Tooltip("Nút không chọn (xám = tối lại)")]
    public Color normalColor = new Color(0.45f, 0.45f, 0.55f, 1f);
    [Tooltip("Nút đang chọn phóng to bao nhiêu")]
    [Range(1f, 1.3f)] public float selectedScale = 1.1f;

    [Header("Music Settings")]
    public PracticeSong[] songs;
    public TMP_Text songNameText;
    public AudioSource previewSource;
    [Tooltip("Ảnh bìa của bài đang chọn")]
    public Image songCoverImage;

    [Header("Chữ thông tin (để trống = không hiện)")]
    public TMP_Text difficultyInfoText;
    public TMP_Text bestText;
    public TMP_Text songInfoText;
    public TMP_Text previewHintText;
    [Tooltip("Nút nghe thử: nhấp nháy theo nhịp khi đang phát")]
    public RectTransform previewButton;

    [Header("Scene Settings")]
    public string practiceSceneName = "Practice";

    private int songIndex = 0;
    private bool previewing;

    private PracticeDifficulty difficulty =
        PracticeDifficulty.Normal;

    private bool HasSongs => songs != null && songs.Length > 0;

    private void Start()
    {
        RestoreLastChoice();

        if (practicePanel != null) practicePanel.SetActive(false);
        Refresh();
    }

    // Vừa luyện tập xong quay về sảnh: giữ bài + độ khó đã chọn lần trước
    private void RestoreLastChoice()
    {
        difficulty = PracticeSettings.Difficulty;
        if (!HasSongs || string.IsNullOrEmpty(PracticeSettings.SelectedMidi)) return;

        for (int i = 0; i < songs.Length; i++)
            if (songs[i].midiFileName == PracticeSettings.SelectedMidi) songIndex = i;
    }

    private void Update()
    {
        if (!previewing) return;

        // Nghe thử hết bài -> trả lại nhạc sảnh
        if (previewSource == null || (!previewSource.isPlaying && Application.isFocused))
        {
            StopPreview();
            return;
        }

        if (previewButton != null)
            previewButton.localScale = Vector3.one * (1f + 0.08f * NeonUI.Beat());
    }

    private void OnDisable() => StopPreview();

    public void OpenPanel()
    {
        if (SceneFader.IsLoading || practicePanel == null) return;
        practicePanel.SetActive(true);
        practicePanel.transform.SetAsLastSibling();     // luôn đè lên các nút của sảnh
        Refresh();
    }

    public void ClosePanel()
    {
        StopPreview();
        if (practicePanel != null) practicePanel.SetActive(false);
    }

    public void SelectEasy() => SelectDifficulty(PracticeDifficulty.Easy);
    public void SelectNormal() => SelectDifficulty(PracticeDifficulty.Normal);
    public void SelectHard() => SelectDifficulty(PracticeDifficulty.Hard);

    private void SelectDifficulty(PracticeDifficulty value)
    {
        difficulty = value;
        Refresh();
    }

    private void Refresh()
    {
        UpdateSongUI();
        UpdateDifficultyUI();
        UpdateBest();
        UpdatePreviewUI();
    }

    private void UpdateDifficultyUI()
    {
        SetButtonState(easyButton, difficulty == PracticeDifficulty.Easy);
        SetButtonState(normalButton, difficulty == PracticeDifficulty.Normal);
        SetButtonState(hardButton, difficulty == PracticeDifficulty.Hard);

        if (difficultyInfoText == null) return;
        switch (difficulty)
        {
            case PracticeDifficulty.Easy: difficultyInfoText.text = "SLOW NOTES - RELAXED TIMING"; break;
            case PracticeDifficulty.Hard: difficultyInfoText.text = "MORE NOTES - FASTER - STRICT TIMING"; break;
            default: difficultyInfoText.text = "STANDARD SPEED AND TIMING"; break;
        }
    }

    private void SetButtonState(Button button, bool selected)
    {
        if (button == null) return;
        if (button.image != null) button.image.color = selected ? selectedColor : normalColor;
        button.transform.localScale = Vector3.one * (selected ? selectedScale : 1f);
    }

    private void UpdateBest()
    {
        if (bestText == null) return;
        int best = HasSongs ? PracticeMode.BestAccuracy(PracticeMode.RecordKey(songs[songIndex].songName, difficulty)) : 0;
        bestText.text = best > 0 ? "BEST " + best + "%" : "NO RECORD YET";
    }

    public void NextSong() => ChangeSong(1);
    public void PreviousSong() => ChangeSong(-1);

    private void ChangeSong(int step)
    {
        if (!HasSongs) return;

        bool keepListening = previewing;        // đang nghe thử thì nghe luôn bài mới
        songIndex = (songIndex + step + songs.Length) % songs.Length;
        if (keepListening) PlayPreview();
        Refresh();
    }

    private void UpdateSongUI()
    {
        PracticeSong song = HasSongs ? songs[songIndex] : null;

        if (songNameText != null)
            songNameText.text = song != null ? song.songName.ToUpperInvariant() : "NO SONGS";

        if (songCoverImage != null)
        {
            songCoverImage.sprite = song != null ? song.songCover : null;
            songCoverImage.enabled = songCoverImage.sprite != null;
        }

        if (songInfoText == null) return;
        if (song == null) { songInfoText.text = ""; return; }

        string info = (songIndex + 1) + " / " + songs.Length;
        if (song.music != null)
        {
            int sec = Mathf.RoundToInt(song.music.length);
            info += "   " + sec / 60 + ":" + (sec % 60).ToString("00");
        }
        songInfoText.text = info;
    }

    public void PreviewSong()
    {
        if (!HasSongs || previewSource == null) return;

        if (previewing) StopPreview();
        else PlayPreview();
    }

    private void PlayPreview()
    {
        PracticeSong song = songs[songIndex];
        if (song.music == null) { StopPreview(); return; }

        // Tắt nhạc sảnh, không thì 2 bài chồng lên nhau
        if (BackgroundMusic.Instance != null) BackgroundMusic.Instance.Stop();

        previewSource.Stop();
        previewSource.clip = song.music;
        previewSource.loop = false;
        previewSource.volume = AudioVolume.Music * (song.gain > 0f ? song.gain : 1f);
        previewSource.Play();
        previewing = true;
        UpdatePreviewUI();
    }

    private void StopPreview()
    {
        if (!previewing) return;
        previewing = false;
        if (previewSource != null) previewSource.Stop();
        if (previewButton != null) previewButton.localScale = Vector3.one;
        // Đang chuyển sang phòng luyện tập thì để im cho bài hát vào
        if (BackgroundMusic.Instance != null && !SceneFader.IsLoading) BackgroundMusic.Instance.Play();
        UpdatePreviewUI();
    }

    private void UpdatePreviewUI()
    {
        if (previewHintText != null)
            previewHintText.text = previewing ? "PLAYING - TAP TO STOP" : "TAP TO LISTEN";
    }

    public void StartPractice()
    {
        if (SceneFader.IsLoading) return;

        PracticeSong song = HasSongs ? songs[songIndex] : null;
        if (song == null || song.music == null || string.IsNullOrEmpty(song.midiFileName))
        {
            Debug.LogError("[Practice] Bài chưa gán Music hoặc MIDI!");
            NeonToast.Show("THIS SONG IS NOT AVAILABLE");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(practiceSceneName))
        {
            Debug.LogError("[Practice] Chưa thêm scene " + practiceSceneName + " vào Build!");
            NeonToast.Show("PRACTICE IS NOT AVAILABLE");
            return;
        }

        PracticeSettings.Difficulty = difficulty;
        PracticeSettings.SelectedMusic = song.music;
        PracticeSettings.SelectedMidi = song.midiFileName;
        PracticeSettings.SongName = song.songName;

        PracticeMode.OpenPractice();          // luyện tự do (không phải hướng dẫn) + chuyển cảnh tối dần
        StopPreview();
    }
}
