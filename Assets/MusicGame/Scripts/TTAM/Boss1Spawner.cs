using System;
using System.Collections.Generic;
using UnityEngine;

public class Boss1RhythmSpawner : MonoBehaviour, IRhythmSongClock, ISongPausable, IBossGateSpawner, ISongEndInfo
{
    public event Action SongEnded;

    [Header("References")]
    [SerializeField] private MidiReader midiReader;
    [SerializeField] private Boss1Controller boss;
    [Tooltip("Mỗi lần thả sẽ random 1 prefab trong danh sách. Mỗi prefab phải có Boss1Item")]
    [SerializeField] private List<Boss1Item> itemPrefabs = new List<Boss1Item>();
    [Tooltip("Bật: không để 2 lần liền nhau ra cùng 1 loại item (khi có từ 2 loại trở lên)")]
    [SerializeField] private bool avoidRepeat = true;

    private int lastItemIndex = -1;
    [SerializeField] private ComboSystem comboSystem;

    [Header("Hit Points")]
    [SerializeField] private Transform hitPointLeft;
    [SerializeField] private Transform hitPointRight;

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private float leadIn = 3f;

    [Header("MIDI Settings")]
    [Tooltip("Item được thả trước thời điểm nốt bao nhiêu giây (= thời gian rơi)")]
    [SerializeField] private float fallDuration = 1.5f;
    [SerializeField] private float simultaneousThreshold = 0.03f;
    [SerializeField] private float minSpawnInterval = 0.15f;
    [SerializeField] private bool spawnOnStart = false;

    [Header("Lane Balance")]
    [Tooltip("Bật: chia đều nốt cho 2 lane thay vì theo lane MIDI gốc")]
    [SerializeField] private bool balanceLanes = true;
    [Tooltip("Số nốt 1 lane được hơn lane kia trước khi bị ép đổi. 1 = gần như xen kẽ trái/phải")]
    [Min(1)]
    [SerializeField] private int maxLaneImbalance = 2;

    [Header("Timing")]
    [Tooltip("Chạm trong khoảng +-giây quanh thời điểm nốt thì tính trúng")]
    [SerializeField] private float hitWindow = 0.15f;
    [Tooltip("Quá thời điểm nốt + giây này mà chưa chạm thì tính Miss")]
    [SerializeField] private float missWindow = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool showDebug = true;

    [Header("Boss HP")]
    [Tooltip("Máu boss = số nốt x tỉ lệ này. 1 = phải trúng hết mọi nốt mới hạ được. " +
             "Man1 đặt 0.85 = trúng 85% nốt là hạ boss (sao 3)")]
    [Range(0.1f, 1f)]
    [SerializeField] private float bossHpRatio = 1f;

    [Header("Chống spam")]
    [Tooltip("Bấm sớm hơn cửa sổ trúng trong khoảng này (giây) thì nốt sắp tới cùng làn bị tính Miss. " +
             "Spam liên tục luôn chạm vùng này trước nên không ăn được nốt. 0 = tắt")]
    [SerializeField, Min(0f)] private float earlyMissWindow = 0.15f;

    [Header("Cốt truyện: âm thanh trở lại Melodia")]
    [Tooltip("Nhạc như loa hỏng lúc đầu (thành phố mất âm thanh): rè, mỏng, không rõ. Trúng đủ nốt = nhạc trong hẳn. Tắt = nhạc bình thường")]
    [SerializeField] private bool muffleUntilRestored = true;
    [Tooltip("Trúng bao nhiêu nốt thì nhạc trong hẳn (trượt không bị tụt lại)")]
    [SerializeField, Min(1)] private int notesToRestore = 18;
    [Tooltip("Lúc đầu cắt tiếng cao hơn mức này (Hz). Càng nhỏ càng không rõ")]
    [SerializeField, Range(400f, 5000f)] private float brokenLowPass = 1100f;
    [Tooltip("Lúc đầu cắt tiếng trầm thấp hơn mức này (Hz). Càng lớn càng mỏng, chói như loa hỏng")]
    [SerializeField, Range(10f, 1200f)] private float brokenHighPass = 450f;
    [Tooltip("Độ rè lúc đầu (0 = không rè)")]
    [SerializeField, Range(0f, 0.95f)] private float brokenDistortion = 0.75f;
    [Tooltip("Độ the thé (cộng hưởng) lúc đầu. 1 = bình thường")]
    [SerializeField, Range(1f, 5f)] private float brokenResonance = 2.5f;
    [Tooltip("Độ mượt khi nhạc trong dần (giây)")]
    [SerializeField, Min(0.01f)] private float restoreSmoothTime = 0.35f;

    [Header("Kết thúc sau khi hạ boss")]
    [Tooltip("Hạ boss xong bao nhiêu giây thì kết thúc bài (nhạc nhỏ dần) thay vì chạy hết bài không còn nốt. 0 = chạy tới hết bài như cũ")]
    [SerializeField, Min(0f)] private float endAfterDefeat = 4f;

    private const float OpenCutoff = 22000f;
    private AudioLowPassFilter lowPass;
    private AudioHighPassFilter highPass;
    private AudioDistortionFilter distortion;
    private float currentCutoff;
    private int restoredNotes;
    private float restoredSmooth;

    /// <summary>Phần âm thanh đã trả lại cho Melodia (0–1): số nốt trúng / notesToRestore, hạ boss = 1.</summary>
    public float SoundRestored => BossDefeated ? 1f : Mathf.Clamp01((float)restoredNotes / Mathf.Max(1, notesToRestore));

    private bool defeatHandled;

    // ===== Phòng luyện tập / hướng dẫn (scene "Practice"): không boss, không nhạc đục, thả nốt thủ công =====
    private bool Practice => PracticeMode.InScene;
    private bool drill;            // đang ở phần hướng dẫn: đồng hồ chạy không nhạc, nốt do PracticeTutorial thả
    private bool cutShort;         // hướng dẫn: bài kết thúc sớm (chơi thử ~35 s)
    private float cutAt;

    public Transform HitPointLeft => hitPointLeft;
    public Transform HitPointRight => hitPointRight;
    public int ActiveNoteCount => activeItems.Count;

    /// <summary>Hướng dẫn: chạy đồng hồ không nhạc để thả nốt thủ công (bấm / chấm điểm như thật).</summary>
    public void BeginDrill()
    {
        if (isPlaying) return;
        activeItems.Clear();
        lastSpawnTimeOnLane[0] = lastSpawnTimeOnLane[1] = -999f;
        clock.Start(null, 0f);
        drill = true;
        isPlaying = true;
        HideBossForPractice();
    }

    /// <summary>Hướng dẫn: thả 1 nốt, chạm vòng sau <paramref name="fallTime"/> giây.</summary>
    public bool DropDrillNote(bool left, float fallTime)
    {
        if (!drill) return false;
        float now = SongTime;
        return DropItem(left ? 0 : 1, now + Mathf.Max(0.3f, fallTime), now);
    }

    /// <summary>Hướng dẫn xong phần thả tay: dọn nốt, dừng đồng hồ để đếm ngược READY/GO chạy bài thật.</summary>
    public void EndDrill()
    {
        ClearActiveItems();
        drill = false;
        isPlaying = false;
    }

    /// <summary>Hướng dẫn: bài kết thúc tại giây <paramref name="songTime"/> (nhạc nhỏ dần).</summary>
    public void EndSongAt(float songTime)
    {
        cutShort = true;
        cutAt = songTime;
        songEnding.EndEarly(songTime);
    }

    // Luyện tập không có boss: ẩn hình boss (vẫn giữ object để lấy điểm thả nốt)
    private void HideBossForPractice()
    {
        if (!Practice || boss == null) return;
        foreach (Renderer r in boss.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        foreach (Animator a in boss.GetComponentsInChildren<Animator>(true)) a.enabled = false;
    }

    /// <summary>Boss đã bị hạ trong bài này chưa (cổng Boss X%).</summary>
    public bool BossDefeated => boss != null && boss.IsDefeated;

    private class MidiSpawnEvent
    {
        public float time;
        public List<int> lanes = new List<int>();
    }

    private readonly List<MidiSpawnEvent> spawnEvents = new List<MidiSpawnEvent>();
    private readonly List<Boss1Item> activeItems = new List<Boss1Item>();
    private readonly float[] lastSpawnTimeOnLane = { -999f, -999f };

    private int nextEventIndex;
    private readonly SongClock clock = new SongClock();
    private bool isPlaying;
    private bool songEnded;

    // Đứng yên khi pause (xem SongClock)
    public float SongTime => isPlaying ? clock.SongTime : 0f;
    public bool IsPlaying => isPlaying;

    [Header("Kết thúc bài")]
    [Tooltip("Bài kết thúc tại nốt cuối + đuôi (nhạc nhỏ dần), không chờ hết file nhạc")]
    [SerializeField] private SongEnding songEnding = new SongEnding();

    /// <summary>Mốc kết thúc bài (giây) - thanh thời gian chạy theo mốc này.</summary>
    public float SongEndTime => songEnding.EndTime;

    /// <summary>Tổng số nốt của bài (biết sau khi StartSpawner). 0 = chưa bắt đầu. Thanh sao dùng để tính mốc.</summary>
    public int TotalNotes { get; private set; }
    public Boss1Controller Boss => boss;

    public void PauseSong()
    {
        if (isPlaying) clock.Pause(musicSource);
    }

    public void ResumeSong()
    {
        if (isPlaying) clock.Resume(musicSource);
    }

    private void Start()
    {
        if (comboSystem == null)
            comboSystem = FindFirstObjectByType<ComboSystem>();

        ApplyPracticeDifficulty();

        if (spawnOnStart)
            StartSpawner(leadIn);
    }

    // Luyện tập: độ khó chọn ở bảng PRACTICE (tốc độ rơi, độ dày nốt, cửa sổ bấm)
    private void ApplyPracticeDifficulty()
    {
        if (!PracticeSettings.Active) return;
        fallDuration = PracticeSettings.FallDuration;
        minSpawnInterval = PracticeSettings.MinSpawnInterval;
        hitWindow = PracticeSettings.HitWindow;
        missWindow = Mathf.Max(missWindow, hitWindow + 0.03f);     // cửa sổ trúng không được dài hơn mốc tính trượt
    }

    public void StartSpawner(float countdown = 3f)
    {
        if (isPlaying) return;

        if (midiReader == null || musicSource == null || musicSource.clip == null ||
            boss == null || GetRandomItemPrefab() == null ||
            hitPointLeft == null || hitPointRight == null)
        {
            Debug.LogError("Boss1RhythmSpawner: Missing references!");
            return;
        }

        BuildMidiEvents();

        if (spawnEvents.Count == 0)
        {
            Debug.LogError("Boss1RhythmSpawner: No MIDI events found!");
            return;
        }

        int noteCount = CountDroppableNotes();
        TotalNotes = noteCount;
        // Luyện tập: boss không bao giờ chết (máu rất lớn, cũng không bị trừ)
        boss.InitHp(Practice ? int.MaxValue / 4 : Mathf.CeilToInt(noteCount * bossHpRatio));
        HideBossForPractice();
        cutShort = false;

        nextEventIndex = 0;
        songEnded = false;
        defeatHandled = false;
        lastSpawnTimeOnLane[0] = -999f;
        lastSpawnTimeOnLane[1] = -999f;
        activeItems.Clear();

        // Gắn bộ lọc TRƯỚC khi lên lịch phát (thêm bộ lọc sau khi PlayScheduled có thể làm mất tiếng)
        SetupMuffle();
        clock.Start(musicSource, countdown);
        songEnding.Setup(musicSource, spawnEvents[spawnEvents.Count - 1].time);
        musicRetries = 0;
        musicLogged = false;
        stuckSince = -1f;
        lastSamples = -1;

        isPlaying = true;
        diagStartedAt = Time.unscaledTime;
        diagLogged = false;

        Debug.Log($"[Man1] Bắt đầu bài: {spawnEvents.Count} sự kiện, nốt đầu tại {spawnEvents[0].time:F2}s, đếm ngược {countdown:F2}s");
    }

    // =========================================
    // BUILD MIDI EVENTS (giống SubmarineRhythmSpawner)
    // =========================================

    private void BuildMidiEvents()
    {
        spawnEvents.Clear();

        var notes = new List<MidiReader.RhythmNote>(midiReader.GetNotesWithSpeed(1));
        notes.Sort((a, b) => a.time.CompareTo(b.time));

        foreach (var note in notes)
        {
            if (note.lane != 0 && note.lane != 1)
                continue;

            MidiSpawnEvent midiEvent = null;

            if (spawnEvents.Count > 0)
            {
                MidiSpawnEvent previous = spawnEvents[spawnEvents.Count - 1];
                if (Mathf.Abs(previous.time - note.time) <= simultaneousThreshold)
                    midiEvent = previous;
            }

            if (midiEvent == null)
            {
                midiEvent = new MidiSpawnEvent { time = note.time };
                spawnEvents.Add(midiEvent);
            }

            if (!midiEvent.lanes.Contains(note.lane))
                midiEvent.lanes.Add(note.lane);
        }

        if (balanceLanes)
            BalanceLanes();
    }

    // Chia đều nốt đơn cho 2 lane (hợp âm 2 lane giữ nguyên).
    // Giữ lane gốc của MIDI khi 2 bên còn chênh ít, lệch quá maxLaneImbalance thì ép sang lane ít hơn.
    // Ưu tiên lane còn trống (không bị minSpawnInterval chặn) để không mất nốt.
    private void BalanceLanes()
    {
        int[] count = { 0, 0 };
        float[] last = { -999f, -999f };

        foreach (MidiSpawnEvent ev in spawnEvents)
        {
            if (ev.lanes.Count == 1)
            {
                int lane = ev.lanes[0];
                int other = 1 - lane;

                if (count[lane] - count[other] >= maxLaneImbalance)
                    lane = other;

                bool laneFree = ev.time - last[lane] >= minSpawnInterval;
                bool otherFree = ev.time - last[1 - lane] >= minSpawnInterval;
                if (!laneFree && otherFree)
                    lane = 1 - lane;

                ev.lanes[0] = lane;
            }

            foreach (int lane in ev.lanes)
            {
                if (ev.time - last[lane] < minSpawnInterval)
                    continue;

                last[lane] = ev.time;
                count[lane]++;
            }
        }

        if (showDebug)
            Debug.Log($"[Man1] Chia lane: TRÁI {count[0]}, PHẢI {count[1]}");
    }

    // =========================================
    // UPDATEd
    // =========================================

    private float diagStartedAt;
    private bool diagLogged;

    private void Update()
    {
        if (!isPlaying) return;

        DropUpcomingItems();

        // Chẩn đoán: chạy đã lâu mà chưa thả được item nào -> ghi lý do 1 lần
        if (!diagLogged && nextEventIndex == 0 && spawnEvents.Count > 0 &&
            Time.unscaledTime - diagStartedAt > 5f + fallDuration + spawnEvents[0].time)
        {
            diagLogged = true;
            Debug.LogWarning($"[Man1] Chưa thả item nào: SongTime={SongTime:F2}, nốt đầu={spawnEvents[0].time:F2}, " +
                             $"paused={clock.IsPaused}, fallback={clock.UsingFallback}, dsp={AudioSettings.dspTime:F2}, timeScale={Time.timeScale}");
        }
        CheckMissedItems();
        UpdateMuffle();
        GuardMusic();
        CheckSongEnd();
    }

    // =========================================
    // GIỮ NHẠC LUÔN PHÁT
    // =========================================

    private const int MaxMusicRetries = 3;
    private int musicRetries;
    private bool musicLogged;
    private int lastSamples = -1;
    private float stuckSince = -1f;

    // Nhạc phải chạy từ SongTime = 0. Nguồn nhạc không phát / đứng yên quá 0.5 s -> phát lại đúng vị trí, ghi lý do
    private void GuardMusic()
    {
        if (drill || songEnded || musicSource == null || musicSource.clip == null) return;
        if (clock.IsPaused || clock.UsingFallback || AudioListener.pause || Time.timeScale == 0f) { stuckSince = -1f; return; }

        float now = SongTime;
        if (now < 0.3f || now >= Mathf.Min(songEnding.EndTime, musicSource.clip.length) - 0.5f) return;

        if (!musicLogged)
        {
            musicLogged = true;
            Debug.Log("[Man1] Nhạc: " + MusicState());
        }

        int samples = musicSource.timeSamples;
        bool running = musicSource.isPlaying && samples != lastSamples;
        lastSamples = samples;

        if (running) { stuckSince = -1f; return; }
        if (stuckSince < 0f) { stuckSince = Time.unscaledTime; return; }
        if (Time.unscaledTime - stuckSince < 0.5f || musicRetries >= MaxMusicRetries) return;

        musicRetries++;
        stuckSince = -1f;
        Debug.LogWarning("[Man1] Mất nhạc, phát lại lần " + musicRetries + ": " + MusicState());

        SetFilters(false);       // loại bỏ khả năng bộ lọc chặn tiếng
        musicSource.Stop();
        musicSource.time = Mathf.Clamp(now, 0f, musicSource.clip.length - 0.1f);
        musicSource.Play();
    }

    private string MusicState() =>
        $"bài={musicSource.clip.name}, SongTime={SongTime:F2}, time={musicSource.time:F2}, isPlaying={musicSource.isPlaying}, " +
        $"volume={musicSource.volume:F2}, mute={musicSource.mute}, listener={AudioListener.volume:F2}, " +
        $"tải={musicSource.clip.loadState}, lọc={(lowPass != null && lowPass.enabled ? currentCutoff.ToString("F0") + "Hz" : "tắt")}";

    // =========================================
    // ÂM THANH TRỞ LẠI (bộ lọc trên nguồn nhạc)
    // =========================================

    private void SetupMuffle()
    {
        restoredNotes = 0;
        restoredSmooth = 0f;

        if (musicSource == null)
            return;

        if (!muffleUntilRestored || Practice)
        {
            SetFilters(false);
            return;
        }

        GameObject go = musicSource.gameObject;
        highPass = GetOrAdd<AudioHighPassFilter>(go);
        lowPass = GetOrAdd<AudioLowPassFilter>(go);
        distortion = GetOrAdd<AudioDistortionFilter>(go);
        ApplyMuffle(0f);
        SetFilters(true);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private void SetFilters(bool on)
    {
        if (highPass != null) highPass.enabled = on;
        if (lowPass != null) lowPass.enabled = on;
        if (distortion != null) distortion.enabled = on;
    }

    private void UpdateMuffle()
    {
        if (lowPass == null || !lowPass.enabled)
            return;

        float restored = SoundRestored;
        restoredSmooth = Mathf.Lerp(restoredSmooth, restored, 1f - Mathf.Exp(-Time.unscaledDeltaTime / restoreSmoothTime));
        ApplyMuffle(restoredSmooth);

        // Trong hẳn -> tắt bộ lọc, trả nhạc về nguyên bản
        if (restored >= 1f && restoredSmooth >= 0.98f)
            SetFilters(false);
    }

    // k = 0: loa hỏng (rè, mỏng, không rõ) -> 1: nhạc nguyên bản. Tai nghe theo thang log tần số
    private void ApplyMuffle(float k)
    {
        currentCutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(brokenLowPass), Mathf.Log(OpenCutoff), k));
        lowPass.cutoffFrequency = currentCutoff;
        lowPass.lowpassResonanceQ = Mathf.Lerp(brokenResonance, 1f, k);
        highPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(brokenHighPass), Mathf.Log(10f), k));
        highPass.highpassResonanceQ = 1f;
        distortion.distortionLevel = Mathf.Lerp(brokenDistortion, 0f, k);
    }

    private void DropUpcomingItems()
    {
        float now = SongTime;

        while (nextEventIndex < spawnEvents.Count)
        {
            MidiSpawnEvent ev = spawnEvents[nextEventIndex];
            float dropTime = ev.time - fallDuration;

            if (now < dropTime)
                break;

            nextEventIndex++;

            // Boss đã bị hạ: không sinh nốt nữa (vẫn tăng chỉ số để bài kết thúc đúng lúc)
            if (BossDefeated)
                continue;

            // Hướng dẫn: hết thời gian chơi thử thì không thả thêm
            if (cutShort && ev.time > cutAt - 0.4f)
                continue;

            int droppedCount = 0;
            foreach (int lane in ev.lanes)
            {
                if (DropItem(lane, ev.time, dropTime))
                    droppedCount++;
            }

            // Mỗi lần thả thì rung màn (hợp âm chỉ rung một lần). Thả 2 làn cùng lúc -> boss ra đòn mạnh
            if (droppedCount > 0 && !Practice)
                boss.Shake(droppedCount > 1);
        }
    }

    private bool DropItem(int lane, float hitTime, float dropTime)
    {
        bool isLeft = lane == 0;

        if (hitTime - lastSpawnTimeOnLane[lane] < minSpawnInterval)
            return false;

        Transform hitPoint = isLeft ? hitPointLeft : hitPointRight;

        // Bỏ nốt nếu đã trễ quá (không còn thời gian rơi)
        if (hitTime - SongTime <= 0f)
            return false;

        lastSpawnTimeOnLane[lane] = hitTime;

       Vector3 start = boss.GetDropPosition();

        Boss1Item prefab = GetRandomItemPrefab();
        if (prefab == null)
            return false;

        Boss1Item item = Instantiate(prefab, start, Quaternion.identity);

        item.Init(isLeft, start, hitPoint.position, dropTime, hitTime, () => SongTime);

        activeItems.Add(item);

        if (showDebug)
            Debug.Log($"Drop {(isLeft ? "LEFT" : "RIGHT")} | HitTime: {hitTime:F3}");

        return true;
    }

    // Item quá hạn mà chưa chạm -> Miss, combo về 0
    private void CheckMissedItems()
    {
        float now = SongTime;

        for (int i = activeItems.Count - 1; i >= 0; i--)
        {
            Boss1Item item = activeItems[i];

            if (item == null)
            {
                activeItems.RemoveAt(i);
                continue;
            }

            if (now > item.HitTime + missWindow)
            {
                if (comboSystem != null)
                    comboSystem.MissNote();

                RhythmEvents.RaiseNoteMissed(item.transform.position, item.IsLeft);

                activeItems.RemoveAt(i);
                Destroy(item.gameObject);
            }
        }
    }

    private void CheckSongEnd()
    {
        if (songEnded || musicSource == null || musicSource.clip == null)
            return;

        bool reachedEnd = songEnding.Tick(SongTime);

        // Đã hạ boss: không cần chờ hết danh sách nốt (nốt không còn được thả nữa)
        bool finished =
            (nextEventIndex >= spawnEvents.Count || defeatHandled || cutShort) &&
            reachedEnd &&
            activeItems.Count == 0;

        if (!finished) return;

        songEnded = true;
        songEnding.Finish();
        isPlaying = false;
        SongEnded?.Invoke();
    }
    private Boss1Item GetRandomItemPrefab()
    {
        if (itemPrefabs == null || itemPrefabs.Count == 0)
            return null;

        // Gom các prefab hợp lệ (bỏ ô trống trong Inspector)
        List<int> valid = new List<int>();
        for (int i = 0; i < itemPrefabs.Count; i++)
        {
            if (itemPrefabs[i] != null)
                valid.Add(i);
        }

        if (valid.Count == 0)
            return null;

        int pick = valid[UnityEngine.Random.Range(0, valid.Count)];

        // Tránh trùng loại với lần trước
        if (avoidRepeat && valid.Count > 1)
        {
            int guard = 0;
            while (pick == lastItemIndex && guard++ < 10)
                pick = valid[UnityEngine.Random.Range(0, valid.Count)];
        }

        lastItemIndex = pick;
        return itemPrefabs[pick];
    }

    // =========================================
    // PLAYER INPUT (PlayerController gọi hàm này)
    // =========================================

    // Giữ bản cũ để code khác gọi TryHit(isLeft) không lỗi
    public bool TryHit(bool isLeft)
    {
        return TryHit(isLeft, out _);
    }

    public bool TryHit(bool isLeft, out Vector3 hitPosition)
    {
        hitPosition = Vector3.zero;

        // Đang pause / Game Over / chưa chạy bài: không cho đánh
        if (!isPlaying || clock.IsPaused || Time.timeScale == 0f)
            return false;

        Boss1Item target = null;
        float bestError = float.MaxValue;

        foreach (Boss1Item item in activeItems)
        {
            if (item == null || item.IsLeft != isLeft)
                continue;

            float error = item.TimingError();

            if (error > hitWindow)
                continue;

            if (error < bestError)
            {
                bestError = error;
                target = item;
            }
        }

        if (target == null)
        {
            TryEarlyMiss(isLeft);
            return false;
        }

        hitPosition = target.transform.position;

        activeItems.Remove(target);
        // chạy VFX rồi huỷ (miss thì CheckMissedItems Destroy luôn). Perfect -> nhiều nốt nhạc bay lên hơn
        float perfectWindow = comboSystem != null ? comboSystem.PerfectWindow : 0.08f;
        target.PlayHit(bestError <= perfectWindow);

        restoredNotes++;
        if (!Practice) boss.TakeHit();

        // Cộng combo + điểm (mức theo combo hoặc theo độ lệch, tuỳ chế độ của ComboSystem)
        if (comboSystem != null)
            comboSystem.HitNoteTimed(bestError);

        CheckBossDefeated();

        return true;
    }

    // =========================================
    // CỔNG BOSS X% + CHỐNG SPAM
    // =========================================

    // Boss vừa hết máu: xoá nốt đang bay (không tính Miss) và báo hạ boss đúng 1 lần
    private void CheckBossDefeated()
    {
        if (defeatHandled || !BossDefeated)
            return;

        defeatHandled = true;
        ClearActiveItems();

        if (showDebug)
            Debug.Log("[Man1] Boss bị hạ tại " + SongTime.ToString("F2") + "s -> ngừng sinh nốt, kết thúc sau " + endAfterDefeat + "s");

        // Không để 20-30 s cuối bài trống nốt: kết thúc sau khi hồn boss bay lên, nhạc nhỏ dần
        if (endAfterDefeat > 0f)
            songEnding.EndEarly(SongTime + endAfterDefeat);

        BossGate.RaiseDefeated(this);
    }

    // Xoá nốt đang bay mà không tính Miss
    private void ClearActiveItems()
    {
        foreach (Boss1Item item in activeItems)
        {
            if (item != null)
                Destroy(item.gameObject);
        }

        activeItems.Clear();
    }

    /// <summary>Nút SKIP sau khi hạ boss: vào bảng tổng kết ngay, không chờ hết bài.</summary>
    public void SkipToEnd()
    {
        if (songEnded)
            return;

        songEnded = true;
        isPlaying = false;
        ClearActiveItems();

        if (musicSource != null)
            musicSource.Stop();

        SongEnded?.Invoke();
    }

    // Chống spam: không có nốt trong cửa sổ trúng nhưng nốt cùng làn sắp tới đang cách
    // (hitWindow, hitWindow + earlyMissWindow] -> bấm quá sớm, nốt đó bị tính Miss.
    private void TryEarlyMiss(bool isLeft)
    {
        if (earlyMissWindow <= 0f)
            return;

        float now = SongTime;
        Boss1Item early = null;
        float nearest = float.MaxValue;

        foreach (Boss1Item item in activeItems)
        {
            if (item == null || item.IsLeft != isLeft)
                continue;

            float ahead = item.HitTime - now;   // > 0: nốt chưa tới

            if (ahead > hitWindow && ahead <= hitWindow + earlyMissWindow && ahead < nearest)
            {
                nearest = ahead;
                early = item;
            }
        }

        if (early == null)
            return;

        activeItems.Remove(early);

        if (comboSystem != null)
            comboSystem.MissNote();

        RhythmEvents.RaiseNoteMissed(early.transform.position, early.IsLeft);
        Destroy(early.gameObject);
    }

    public void StopSpawner()
    {
        isPlaying = false;

        if (musicSource != null)
            musicSource.Stop();

        foreach (Boss1Item item in activeItems)
        {
            if (item != null)
                Destroy(item.gameObject);
        }

        activeItems.Clear();
        spawnEvents.Clear();
        nextEventIndex = 0;
    }

    private int CountDroppableNotes()
    {
        float[] last = { -999f, -999f };
        int count = 0;

        foreach (MidiSpawnEvent ev in spawnEvents)
        {
            foreach (int lane in ev.lanes)
            {
                if (ev.time - last[lane] < minSpawnInterval)
                    continue;

                last[lane] = ev.time;
                count++;
            }
        }

        return count;
    }
}