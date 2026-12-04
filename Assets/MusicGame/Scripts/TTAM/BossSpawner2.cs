
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSpawner2 : MonoBehaviour, IRhythmSongClock, ISongPausable, IBossGateSpawner, ISongEndInfo
{
    public event Action SongEnded;

    [Header("References")]
    [SerializeField] private MidiReader midiReader;
    [SerializeField] private BossController2 boss;
    [SerializeField] private Transform player;
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();
    [SerializeField] private bool avoidRepeat = true;

    [Header("Vật phẩm theo giai đoạn máu boss")]
    [Tooltip("Bật = giai đoạn 1 chỉ có Enemy Prefabs; giai đoạn 2 (máu <= 60%) thêm Phase 2 Prefabs; " +
             "giai đoạn 3 (<= 30%) thêm Phase 3 Prefabs. Tắt = trộn ngẫu nhiên tất cả ngay từ đầu")]
    [SerializeField] private bool itemsByBossPhase = true;
    [SerializeField] private List<GameObject> phase2Prefabs = new List<GameObject>();
    [SerializeField] private List<GameObject> phase3Prefabs = new List<GameObject>();
    [Tooltip("Vật phẩm chưa tới giai đoạn vẫn xuất hiện thưa (0 = không ra, 3 = thường như loại đã mở)")]
    [SerializeField, Range(0, 3)] private int lockedWeight = 1;
    private const int UnlockedWeight = 3;
    private GameObject lastPrefab;
    [SerializeField] private ComboSystem comboSystem;

    [Header("Hit Points")]
    [SerializeField] private Transform hitPointLeft;
    [SerializeField] private Transform hitPointRight;

    [Header("Hit Point Animations")]
    [SerializeField] private Animator hitPointLeftAnimator;
    [SerializeField] private Animator hitPointRightAnimator;

    [Header("Celtic Animations")]
    [SerializeField] private List<Animator> celticAnimators = new List<Animator>();
    [SerializeField] private string celticHitTrigger = "Hit";

    [SerializeField] private string hitTrigger = "Hit";
    [SerializeField] private string missTrigger = "Miss";

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private float leadIn = 3f;

    [Header("MIDI Settings")]
    [Tooltip("Enemy spawn trước thời điểm nốt bao nhiêu giây")]
    [SerializeField] private float travelDuration = 1.5f;

    [SerializeField] private float simultaneousThreshold = 0.03f;
    [SerializeField] private float minSpawnInterval = 0.15f;
    [SerializeField] private bool spawnOnStart = false;

    [Header("Timing")]
    [SerializeField] private float missWindow = 0.2f;

    [Header("Boss HP")]
    [Range(0.1f, 1f)]
    [SerializeField] private float bossHpRatio = 1f;

    [Header("Điểm xuất phát của dơi")]
    [Tooltip("Bật = dơi bay vào từ mép màn hình phía làn đó (quãng dài -> bay nhanh, rõ hướng, không chồng nhau). " +
             "Tắt = bay ra từ tay boss (quãng ngắn)")]
    [SerializeField] private bool spawnFromScreenEdge = true;
    [Tooltip("Xuất phát ngoài mép màn hình bao xa (đơn vị thế giới)")]
    [SerializeField] private float edgeMargin = 0.8f;
    [Tooltip("Xuất phát cao hơn vạch đánh bao nhiêu (bay chéo xuống)")]
    [SerializeField] private float entryHeight = 4.2f;   // cao hơn nút làn -> đường bay không bị nút che
    [Tooltip("Phân thân boss đứng cách mép màn hình vào trong bao xa (đơn vị thế giới)")]
    [SerializeField] private float cloneInsideEdge = 1.6f;

    [Header("Debug")]
    [SerializeField] private bool showDebug = true;

    private class MidiSpawnEvent
    {
        public float time;
        public List<int> lanes = new List<int>();
    }

    [Header("Chống spam")]
    [Tooltip("Bấm khi quái cùng làn còn chưa vào cửa sổ trúng nhưng đã cách thời điểm đánh dưới mức này (giây) " +
             "-> bấm quá sớm, quái đó tính Miss. Nên = cửa sổ trúng của quái (0.20) + 0.15. 0 = tắt")]
    [SerializeField, Min(0f)] private float earlyMissReach = 0.35f;

    private bool defeatHandled;

    /// <summary>Boss đã bị hạ trong bài này chưa (cổng Boss X%).</summary>
    public bool BossDefeated => boss != null && boss.IsDefeated;

    private class ActiveEnemy
    {
        public EnemyRhythmController rhythm;
        public EnemyMan2 movement;
        public float hitTime;
    }

    private readonly List<MidiSpawnEvent> spawnEvents = new List<MidiSpawnEvent>();
    private readonly List<ActiveEnemy> activeEnemies = new List<ActiveEnemy>();
    private readonly float[] lastSpawnTimeOnLane = { -999f, -999f };

    private int nextEventIndex;

    private readonly SongClock clock = new SongClock();

    private bool isPlaying;
    private bool songEnded;

    private Coroutine spawnEventCoroutine;

    // Đứng yên khi pause (xem SongClock)
    public float SongTime => isPlaying ? clock.SongTime : 0f;

    public bool IsPlaying => isPlaying;

    [Header("Kết thúc bài")]
    [Tooltip("Bài kết thúc tại nốt cuối + đuôi (nhạc nhỏ dần), không chờ hết file nhạc")]
    [SerializeField] private SongEnding songEnding = new SongEnding();

    [Tooltip("Hạ boss xong thì kết thúc bài sau bao nhiêu giây (0 = chạy tới hết bài)")]
    [SerializeField, Min(0f)] private float endAfterDefeat = 4f;

    /// <summary>Mốc kết thúc bài (giây) - thanh thời gian chạy theo mốc này.</summary>
    public float SongEndTime => songEnding.EndTime;

    /// <summary>Tổng số nốt của bài (biết sau khi StartSpawner). 0 = chưa bắt đầu. Thanh sao dùng để tính mốc.</summary>
    public int TotalNotes { get; private set; }
    public BossController2 Boss => boss;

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

        if (spawnOnStart)
            StartSpawner(leadIn);
    }

    // =========================================
    // START
    // =========================================

    public void StartSpawner(float countdown = 3f)
    {
        if (isPlaying)
            return;

        if (midiReader == null ||
            musicSource == null ||
            musicSource.clip == null ||
            boss == null ||
            player == null ||
            GetRandomPrefab() == null ||
            hitPointLeft == null ||
            hitPointRight == null)
        {
            Debug.LogError("BossSpawner: Missing references!");
            return;
        }

        BuildMidiEvents();

        if (spawnEvents.Count == 0)
        {
            Debug.LogError("BossSpawner: No MIDI events found!");
            return;
        }

        TotalNotes = CountDroppableNotes();
        boss.InitHp(Mathf.CeilToInt(TotalNotes * bossHpRatio));

        nextEventIndex = 0;
        songEnded = false;
        spawnedCount = 0;
        defeatHandled = false;

        lastSpawnTimeOnLane[0] = -999f;
        lastSpawnTimeOnLane[1] = -999f;

        activeEnemies.Clear();

        if (spawnEventCoroutine != null)
        {
            StopCoroutine(spawnEventCoroutine);
            spawnEventCoroutine = null;
        }

        clock.Start(musicSource, countdown);
        songEnding.Setup(musicSource, spawnEvents[spawnEvents.Count - 1].time);

        // Boss chuyển động theo phách bài hát (idle, phồng nhịp, hào quang, đổi phía lúc nghỉ)
        boss.SetRhythm(() => SongTime, midiReader.Bpm);
        lastIdleBeat = int.MinValue;

        isPlaying = true;

        Debug.Log($"[Man2] Bắt đầu bài: {spawnEvents.Count} sự kiện, nốt đầu tại {spawnEvents[0].time:F2}s, đếm ngược {countdown:F2}s");
    }

    // =========================================
    // BUILD MIDI EVENTS
    // =========================================

    private void BuildMidiEvents()
    {
        spawnEvents.Clear();

        var notes = new List<MidiReader.RhythmNote>(
            midiReader.GetNotesWithSpeed(1)
        );

        notes.Sort((a, b) => a.time.CompareTo(b.time));

        foreach (var note in notes)
        {
            if (note.lane != 0 && note.lane != 1)
                continue;

            MidiSpawnEvent midiEvent = null;

            if (spawnEvents.Count > 0)
            {
                MidiSpawnEvent previous =
                    spawnEvents[spawnEvents.Count - 1];

                if (Mathf.Abs(previous.time - note.time) <= simultaneousThreshold)
                    midiEvent = previous;
            }

            if (midiEvent == null)
            {
                midiEvent = new MidiSpawnEvent
                {
                    time = note.time
                };

                spawnEvents.Add(midiEvent);
            }

            if (!midiEvent.lanes.Contains(note.lane))
                midiEvent.lanes.Add(note.lane);
        }

        // Nếu có hai lane cùng lúc, ưu tiên lane trái để Boss di chuyển trước
        foreach (MidiSpawnEvent ev in spawnEvents)
            ev.lanes.Sort();
    }

    // =========================================
    // UPDATE
    // =========================================

    private void Update()
    {
        if (!isPlaying)
            return;

        SpawnUpcomingEnemies();
        TryIdleTeleport();

        CheckMissedEnemies();
        CheckSongEnd();
    }

    // =========================================
    // ĐỔI PHÍA LÚC NGHỈ (đúng phách, không bao giờ chen vào lúc chuẩn bị thả dơi)
    // =========================================

    private int lastIdleBeat = int.MinValue;

    private void TryIdleTeleport()
    {
        if (!boss.IdleTeleportEnabled || boss.IsDefeated || boss.IsTeleporting ||
            spawnEventCoroutine != null || SongTime < 0f || midiReader.Bpm <= 1f)
            return;

        // Chỉ khi nốt kế tiếp còn xa: đủ thời gian nhảy đi rồi nhảy về mà không trễ dơi
        if (nextEventIndex < spawnEvents.Count)
        {
            float nextPrepare = PrepareTime(spawnEvents[nextEventIndex]);
            if (nextPrepare - SongTime < boss.TeleportTotalDuration * 2f + 0.3f)
                return;
        }

        if (boss.TimeSinceTeleport < boss.IdleTeleportMinGap)
            return;

        // Đúng đầu phách chẵn
        int beat = Mathf.FloorToInt(SongTime * midiReader.Bpm / 60f);
        if (beat == lastIdleBeat) return;
        lastIdleBeat = beat;
        if (beat % 2 != 0) return;

        boss.TeleportToOtherPoint();
    }

    // Lúc bắt đầu chuẩn bị 1 sự kiện: đủ cho dịch chuyển + vung tay trước khi thả dơi
    private float PrepareTime(MidiSpawnEvent ev)
    {
        float spawnTime = Mathf.Max(0f, ev.time - travelDuration);
        return spawnTime - boss.TeleportTotalDuration - boss.SummonLead;
    }

    // =========================================
    // SPAWN EVENT
    // =========================================

    private void SpawnUpcomingEnemies()
    {
        // Đang xử lý một sự kiện thì không tạo coroutine khác
        if (spawnEventCoroutine != null)
            return;

        if (nextEventIndex >= spawnEvents.Count)
            return;

        // Chưa hết đếm ngược (SongTime < 0) thì chưa cho Boss dịch chuyển / thả quái
        if (SongTime < 0f)
            return;

        MidiSpawnEvent ev = spawnEvents[nextEventIndex];

        // Nốt quá sát đầu bài: spawn ngay khi hết đếm ngược, quái bay nhanh hơn để vẫn kịp nhịp
        float spawnTime = Mathf.Max(0f, ev.time - travelDuration);

        // Bắt đầu chuẩn bị trước khi cần spawn (dịch chuyển + vung tay)
        if (SongTime < PrepareTime(ev))
            return;

        nextEventIndex++;

        spawnEventCoroutine = StartCoroutine(
            PrepareBossAndSpawn(ev, spawnTime)
        );
    }

    private IEnumerator PrepareBossAndSpawn(
        MidiSpawnEvent ev,
        float spawnTime)
    {
        if (ev.lanes.Count == 0)
        {
            spawnEventCoroutine = null;
            yield break;
        }

        // Chọn lane đầu tiên để Boss di chuyển đến
        int targetLane = ev.lanes[0];

        // Đợi nếu Boss đang thực hiện một lần dịch chuyển khác
        while (boss.IsTeleporting)
        {
            if (boss.IsDefeated)
            {
                spawnEventCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (boss.IsDefeated)
        {
            spawnEventCoroutine = null;
            yield break;
        }

        // Lane 0 = Point A (trái)
        // Lane 1 = Point B (phải)
        bool targetPointA = targetLane == 0;

        // Thời điểm boss vung tay: sớm hơn lúc thả dơi đúng khung "tung dơi" của clip summon
        float castTime = spawnTime - boss.SummonLead;

        // Phân thân (nếu có): đứng ở phía kia, dơi của làn đó bay ra từ tay phân thân
        int cloneLane = -1;
        Vector3 cloneDrop = Vector3.zero;

        if (boss.IsAtPointA != targetPointA)
        {
            float available = castTime - SongTime;

            if (available >= boss.MinTeleportTime)
            {
                // Đủ thời gian: dịch chuyển (nhanh hơn bình thường nếu nốt dồn)
                boss.TeleportTo(targetPointA, Mathf.Min(available, boss.TeleportTotalDuration));

                while (boss.IsTeleporting)
                {
                    if (boss.IsDefeated)
                    {
                        spawnEventCoroutine = null;
                        yield break;
                    }

                    yield return null;
                }
            }
            else
            {
                // Không kịp dịch chuyển: phân thân hiện ra ở phía đó tung dơi thay boss
                cloneLane = targetLane;
                cloneDrop = SummonCloneForLane(targetLane, available);
            }
        }

        // Giai đoạn 3: nốt 2 bên cùng lúc -> phân thân ở phía bên kia cùng tung dơi
        if (cloneLane < 0 && boss.Phase >= 3 && ev.lanes.Count > 1)
        {
            int bossLane = boss.IsAtPointA ? 0 : 1;
            foreach (int lane in ev.lanes)
            {
                if (lane == bossLane) continue;
                cloneLane = lane;
                cloneDrop = SummonCloneForLane(lane, castTime - SongTime);
                break;
            }
        }

        if (boss.IsDefeated)
        {
            spawnEventCoroutine = null;
            yield break;
        }

        // Chờ tới lúc vung tay (khung tung dơi rơi đúng lúc dơi bay ra)
        while (SongTime < castTime)
        {
            if (boss.IsDefeated)
            {
                spawnEventCoroutine = null;
                yield break;
            }

            yield return null;
        }

        // Boss tự vung tay nếu còn làn nào boss phải thả (phân thân tự vung tay riêng)
        bool bossCasts = false;
        foreach (int lane in ev.lanes)
            if (lane != cloneLane) bossCasts = true;
        if (bossCasts)
            boss.PlayAttack();

        // Chờ đến đúng thời điểm spawn đã tính từ MIDI
        while (SongTime < spawnTime)
        {
            if (boss.IsDefeated)
            {
                spawnEventCoroutine = null;
                yield break;
            }

            yield return null;
        }

        // Nếu có hợp âm, spawn các lane trong cùng sự kiện
        foreach (int lane in ev.lanes)
        {
            Vector3 start = lane == cloneLane ? cloneDrop : boss.GetDropPosition();
            SpawnEnemy(lane, ev.time, spawnTime, start);
        }

        spawnEventCoroutine = null;
    }

    // =========================================
    // SPAWN ENEMY
    // =========================================

    // Phân thân: vật phẩm bay từ mép màn hình -> đứng ngay trong mép đó (như đang ném vật phẩm vào); còn không -> ở điểm A/B
    private Vector3 SummonCloneForLane(int lane, float castDelay)
    {
        bool isLeft = lane == 0;
        if (!spawnFromScreenEdge)
            return boss.SummonClone(isLeft, castDelay);

        Transform hitPoint = isLeft ? hitPointLeft : hitPointRight;
        Vector3 edge = EdgeStart(isLeft, hitPoint);
        float inward = edgeMargin + cloneInsideEdge;
        // Không đứng xa hơn điểm A/B của boss (tránh bị nút làn / mép màn hình che)
        float standX = edge.x + (isLeft ? inward : -inward);
        float pointX = boss.PointX(isLeft);
        standX = isLeft ? Mathf.Max(standX, pointX) : Mathf.Min(standX, pointX);
        Vector3 stand = new Vector3(standX, boss.transform.position.y, boss.transform.position.z);
        boss.SummonCloneAt(stand, isLeft, castDelay);
        return edge;
    }

    // Mép màn hình phía làn: trái -> ngoài mép trái, phải -> ngoài mép phải
    private Vector3 EdgeStart(bool isLeft, Transform hitPoint)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic || hitPoint == null)
            return boss.GetDropPosition();

        float halfWidth = cam.orthographicSize * cam.aspect;
        float x = cam.transform.position.x + (isLeft ? -1f : 1f) * (halfWidth + edgeMargin);
        return new Vector3(x, hitPoint.position.y + entryHeight, hitPoint.position.z);
    }

    [Header("Vật phẩm đặc biệt (ảnh ở Resources/Man2Art)")]
    [Tooltip("Cứ bao nhiêu nốt thì ra 1 thánh giá (trúng = dập 1 nến). 0 = tắt")]
    [SerializeField, Min(0)] private int crossEvery = 17;
    private int spawnedCount;

    /// <summary>Vừa thả vật phẩm đặc biệt.</summary>
    public event Action<EnemyMan2.SpecialKind> SpecialSpawned;

    private void TrySpecial(EnemyMan2 movement)
    {
        spawnedCount++;
        Man2Art art = Man2Art.Load();
        if (art == null) return;

        if (crossEvery > 0 && art.holyCross != null && spawnedCount % crossEvery == 0)
            movement.SetSpecial(EnemyMan2.SpecialKind.HolyCross, art.holyCross);

        if (movement.Special != EnemyMan2.SpecialKind.None)
            SpecialSpawned?.Invoke(movement.Special);
    }

    private bool SpawnEnemy(int lane, float hitTime, float spawnTime) =>
        SpawnEnemy(lane, hitTime, spawnTime, boss.GetDropPosition());

    private bool SpawnEnemy(int lane, float hitTime, float spawnTime, Vector3 start)
    {
        bool isLeft = lane == 0;

        if (hitTime - lastSpawnTimeOnLane[lane] < minSpawnInterval)
            return false;

        // Bỏ nốt nếu thời điểm đánh đã qua
        if (hitTime - SongTime <= 0f)
        {
            if (showDebug)
                Debug.LogWarning($"Skip late enemy: Lane {lane}");

            return false;
        }

        GameObject prefab = GetRandomPrefab();

        if (prefab == null)
            return false;

        Transform hitPoint = isLeft
            ? hitPointLeft
            : hitPointRight;

        if (spawnFromScreenEdge)
            start = EdgeStart(isLeft, hitPoint);


        GameObject obj = Instantiate(
            prefab,
            start,
            Quaternion.identity
        );

        EnemyMan2 movement = obj.GetComponent<EnemyMan2>();
        EnemyRhythmController rhythm =
            obj.GetComponent<EnemyRhythmController>();

        if (movement == null || rhythm == null)
        {
            Debug.LogError(
                "Enemy prefab requires EnemyMan2 and EnemyRhythmController!"
            );

            Destroy(obj);
            return false;
        }

        lastSpawnTimeOnLane[lane] = hitTime;

        movement.Init(
            player,
            hitPoint,
            spawnTime,
            hitTime,
            () => SongTime
        );

        movement.SetStyle(prefab.name, midiReader.Bpm);
        TrySpecial(movement);

        rhythm.Initialize(
            new float[] { hitTime },
            isLeft,
            () => SongTime
        );

        // Trúng / trượt do spawner báo cho ComboSystem -> enemy không báo nữa (tránh cộng 2 lần)
        rhythm.ReportToCombo = false;
        rhythm.DestroyOnComplete = false;   // EnemyMan2.MarkHit tự huỷ sau khi chạy Burst

        activeEnemies.Add(new ActiveEnemy
        {
            rhythm = rhythm,
            movement = movement,
            hitTime = hitTime
        });

        if (showDebug)
        {
            Debug.Log(
                $"Spawn {(isLeft ? "LEFT" : "RIGHT")} | " +
                $"HitTime: {hitTime:F3} | SongTime: {SongTime:F3}"
            );
        }

        return true;
    }

    // =========================================
    // MISS
    // =========================================

    private void CheckMissedEnemies()
    {
        float now = SongTime;

        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            ActiveEnemy e = activeEnemies[i];

            if (e.rhythm == null)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            if (now > e.hitTime + missWindow && !e.rhythm.IsCompleted)
            {
                PlayHitPointAnimation(e.rhythm.IsLeft, false);

                if (comboSystem != null)
                    comboSystem.MissNote();
                boss.OnPlayerMiss();

                // Cho cơ chế màn (ví dụ quái phát nổ ở Màn 4) biết vị trí bị bỏ lỡ
                RhythmEvents.RaiseNoteMissed(e.rhythm.transform.position, e.rhythm.IsLeft);

                activeEnemies.RemoveAt(i);

                ReleaseMissed(e);
            }
        }
    }

    // =========================================
    // SONG END
    // =========================================

    private void CheckSongEnd()
    {
        if (songEnded ||
            musicSource == null ||
            musicSource.clip == null)
            return;

        bool reachedEnd = songEnding.Tick(SongTime);

        bool finished =
            (nextEventIndex >= spawnEvents.Count || BossDefeated) &&
            spawnEventCoroutine == null &&
            reachedEnd &&
            activeEnemies.Count == 0;

        if (!finished)
            return;

        songEnded = true;
        songEnding.Finish();
        isPlaying = false;

        SongEnded?.Invoke();
    }

    // =========================================
    // RANDOM ENEMY
    // =========================================

    private GameObject GetRandomPrefab()
    {
        // Trộn đủ loại từ đầu: loại đã mở theo giai đoạn máu boss ra thường xuyên, loại chưa mở ra thưa
        var pool = new List<GameObject>();
        void AddAll(List<GameObject> list, bool unlocked)
        {
            int weight = unlocked ? UnlockedWeight : lockedWeight;
            if (list == null) return;
            foreach (GameObject g in list)
                for (int i = 0; g != null && i < weight; i++) pool.Add(g);
        }

        int phase = boss != null ? boss.Phase : 1;
        AddAll(enemyPrefabs, true);
        AddAll(phase2Prefabs, !itemsByBossPhase || phase >= 2);
        AddAll(phase3Prefabs, !itemsByBossPhase || phase >= 3);

        if (pool.Count == 0)
            return null;

        GameObject pick = pool[UnityEngine.Random.Range(0, pool.Count)];

        // Tránh 2 lần liền nhau cùng 1 loại
        if (avoidRepeat && pool.Count > 1)
        {
            int guard = 0;
            while (pick == lastPrefab && guard++ < 10)
                pick = pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        lastPrefab = pick;
        return pick;
    }

    // =========================================
    // PLAYER INPUT
    // =========================================

    public bool TryHit(bool isLeft)
    {
        return TryHit(isLeft, out _);
    }

    public bool TryHit(bool isLeft, out Vector3 hitPosition)
    {
        hitPosition = Vector3.zero;

        // Đang pause / Game Over / chưa chạy bài: không cho đánh (nốt đứng yên ngay vạch)
        if (!isPlaying || clock.IsPaused || Time.timeScale == 0f)
            return false;

        ActiveEnemy target = null;
        float bestError = float.MaxValue;

        foreach (ActiveEnemy e in activeEnemies)
        {
            if (e.rhythm == null || e.rhythm.IsCompleted)
                continue;

            if (e.rhythm.IsLeft != isLeft)
                continue;

            if (!e.rhythm.CanHitNow())
                continue;

            if (e.rhythm.TimingError < bestError)
            {
                bestError = e.rhythm.TimingError;
                target = e;
            }
        }

        if (target == null)
        {
            TryEarlyMiss(isLeft);
            return false;
        }

        hitPosition = target.rhythm.transform.position;

        EnemyRhythmController.HitGrade grade;

        if (!target.rhythm.TryHit(out grade))
            return false;

        PlayHitPointAnimation(target.rhythm.IsLeft, true);
        PlayCelticHit();

        if (target.movement != null)
            target.movement.MarkHit();

        activeEnemies.Remove(target);

        // Perfect -> đủ chuỗi thì boss loạng choạng
        boss.TakeHit(comboSystem != null && bestError <= comboSystem.PerfectWindow);

        // Spawner là nơi DUY NHẤT báo trúng cho ComboSystem (EnemyRhythm không báo nữa)
        if (comboSystem != null)
            comboSystem.HitNoteTimed(bestError);

        CheckBossDefeated();

        return true;
    }

    // =========================================
    // STOP / RESET
    // =========================================

    // =========================================
    // CỔNG BOSS X% + CHỐNG SPAM
    // =========================================

    // Boss vừa hết máu: spawner đã tự ngừng thả quái (PrepareBossAndSpawn thoát khi boss bị hạ).
    // Ở đây xoá quái đang bay (không tính Miss) và báo hạ boss đúng 1 lần.
    private void CheckBossDefeated()
    {
        if (defeatHandled || !BossDefeated)
            return;

        defeatHandled = true;
        ClearActiveEnemies();

        if (showDebug)
            Debug.Log("[Man2] Boss bị hạ tại " + SongTime.ToString("F2") + "s -> ngừng sinh quái, kết thúc sau " + endAfterDefeat + "s");

        if (endAfterDefeat > 0f)
            songEnding.EndEarly(SongTime + endAfterDefeat);

        BossGate.RaiseDefeated(this);
    }

    // Xoá quái đang bay mà không tính Miss
    private void ClearActiveEnemies()
    {
        foreach (ActiveEnemy e in activeEnemies)
        {
            if (e.rhythm != null)
                Destroy(e.rhythm.gameObject);
        }

        activeEnemies.Clear();
    }

    /// <summary>Nút SKIP sau khi hạ boss: vào bảng tổng kết ngay, không chờ hết bài.</summary>
    public void SkipToEnd()
    {
        if (songEnded)
            return;

        songEnded = true;
        isPlaying = false;

        if (spawnEventCoroutine != null)
        {
            StopCoroutine(spawnEventCoroutine);
            spawnEventCoroutine = null;
        }

        ClearActiveEnemies();

        if (musicSource != null)
            musicSource.Stop();

        SongEnded?.Invoke();
    }

    // Chống spam: không có quái nào trong cửa sổ trúng, nhưng quái cùng làn sắp tới
    // chỉ còn cách thời điểm đánh <= earlyMissReach -> bấm quá sớm, quái đó tính Miss.
    private void TryEarlyMiss(bool isLeft)
    {
        if (earlyMissReach <= 0f)
            return;

        float now = SongTime;
        ActiveEnemy early = null;
        float nearest = float.MaxValue;

        foreach (ActiveEnemy e in activeEnemies)
        {
            if (e.rhythm == null || e.rhythm.IsCompleted || e.rhythm.IsLeft != isLeft)
                continue;

            if (e.rhythm.CanHitNow())
                continue;

            float ahead = e.hitTime - now;   // > 0: quái chưa tới

            if (ahead > 0f && ahead <= earlyMissReach && ahead < nearest)
            {
                nearest = ahead;
                early = e;
            }
        }

        if (early == null)
            return;

        activeEnemies.Remove(early);
        PlayHitPointAnimation(early.rhythm.IsLeft, false);

        if (comboSystem != null)
            comboSystem.MissNote();
        boss.OnPlayerMiss();

        RhythmEvents.RaiseNoteMissed(early.rhythm.transform.position, early.rhythm.IsLeft);
        ReleaseMissed(early);
    }

    // Quái bị lỡ lao vào cắn nhân vật rồi biến mất (không còn đánh được nữa)
    private void ReleaseMissed(ActiveEnemy e)
    {
        // Thánh giá không cắn
        if (e.movement == null || e.movement.Special != EnemyMan2.SpecialKind.None)
        {
            Destroy(e.rhythm.gameObject);
            return;
        }

        e.rhythm.enabled = false;
        e.movement.MarkMissed();
    }

    public void StopSpawner()
    {
        isPlaying = false;

        if (spawnEventCoroutine != null)
        {
            StopCoroutine(spawnEventCoroutine);
            spawnEventCoroutine = null;
        }

        if (musicSource != null)
            musicSource.Stop();

        foreach (ActiveEnemy e in activeEnemies)
        {
            if (e.rhythm != null)
                Destroy(e.rhythm.gameObject);
        }

        activeEnemies.Clear();
        spawnEvents.Clear();

        nextEventIndex = 0;

        lastSpawnTimeOnLane[0] = -999f;
        lastSpawnTimeOnLane[1] = -999f;
    }

    // =========================================
    // COUNT HP
    // =========================================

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

    // =========================================
    // HIT POINT ANIMATION
    // =========================================

    private void PlayHitPointAnimation(bool isLeft, bool isHit)
    {
        Animator animator = isLeft
            ? hitPointLeftAnimator
            : hitPointRightAnimator;

        if (animator == null)
            return;

        animator.ResetTrigger(hitTrigger);
        animator.ResetTrigger(missTrigger);

        animator.SetTrigger(isHit ? hitTrigger : missTrigger);
    }

    // =========================================
    // CELTIC ANIMATION
    // =========================================

    private void PlayCelticHit()
    {
        if (celticAnimators == null || celticAnimators.Count == 0)
            return;

        foreach (Animator animator in celticAnimators)
        {
            if (animator == null)
                continue;

            animator.ResetTrigger(celticHitTrigger);
            animator.SetTrigger(celticHitTrigger);
        }
    }
}
