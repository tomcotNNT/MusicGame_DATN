using System;
using UnityEngine;
using UnityEngine.Events;

public class EnemyRhythmController : MonoBehaviour
{
    public enum HitGrade
    {
        Perfect,
        Great,
        Good,
        Miss
    }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyRhythmTimelineUI timelineUI;
    [SerializeField] private PlayerController2 playerController;

    [Header("Combo")]
    [SerializeField] private ComboSystem comboSystem;

    [Header("Attack")]
    [SerializeField] private string attackTrigger = "Attack";
    [SerializeField] private GameObject hitVFX;
    [SerializeField] private Transform vfxPoint;

    [Header("Timing")]
    [SerializeField] private float perfectWindow = 0.08f;
    [SerializeField] private float greatWindow = 0.14f;
    [SerializeField] private float goodWindow = 0.20f;

    [Header("Events")]
    public UnityEvent<int> onNoteHit;
    public UnityEvent onMiss;
    public UnityEvent onCompleted;

    private float[] noteTimes;
    private Func<float> getSongTime;

    private int currentIndex;
    private bool isLeft;
    private bool initialized;
    private bool completed;

    public bool IsLeft => isLeft;

    /// <summary>
    /// true = tự báo trúng/trượt cho ComboSystem + PlayerController2.
    /// BossSpawner2 đặt false vì spawner đã tự báo (tránh cộng combo/điểm/Miss 2 lần).
    /// </summary>
    public bool ReportToCombo { get; set; } = true;
    public bool IsCompleted => completed;

    /// <summary>Tắt khi nơi khác tự huỷ quái (Màn 2: để kịp chạy hoạt ảnh Burst).</summary>
    public bool DestroyOnComplete { get; set; } = true;
    public int CurrentIndex => currentIndex;
    public int TotalNotes => noteTimes == null ? 0 : noteTimes.Length;

    public float CurrentTargetTime
    {
        get
        {
            if (noteTimes == null || currentIndex >= noteTimes.Length)
                return float.MaxValue;

            return noteTimes[currentIndex];
        }
    }

    public float TimingError =>
        getSongTime == null
            ? float.MaxValue
            : Mathf.Abs(getSongTime() - CurrentTargetTime);

    private void Awake()
    {
        if (comboSystem == null)
            comboSystem = FindFirstObjectByType<ComboSystem>();

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController2>();
    }

    public void Initialize(
        float[] times,
        bool left,
        Func<float> songTimeProvider)
    {
        if (times == null || times.Length == 0)
        {
            Debug.LogError("Enemy has no MIDI notes!", this);
            return;
        }

        if (songTimeProvider == null)
        {
            Debug.LogError("SongTimeProvider is null!", this);
            return;
        }

        noteTimes = times;
        isLeft = left;
        getSongTime = songTimeProvider;

        currentIndex = 0;
        completed = false;
        initialized = true;

        if (timelineUI != null)
            timelineUI.Setup(noteTimes.Length, isLeft);
    }

    private void Update()
    {
        if (!initialized || completed)
            return;

        if (currentIndex >= noteTimes.Length)
            return;

        float now = getSongTime();

        if (now > CurrentTargetTime + goodWindow)
            RegisterMiss();
    }

    public bool CanHitNow()
    {
        if (!initialized || completed)
            return false;

        if (currentIndex >= noteTimes.Length)
            return false;

        return TimingError <= goodWindow;
    }

    public bool TryHit(out HitGrade grade)
    {
        grade = HitGrade.Miss;

        if (!CanHitNow())
            return false;

        float error = TimingError;

        if (error <= perfectWindow)     grade = HitGrade.Perfect;
        else if (error <= greatWindow)  grade = HitGrade.Great;
        else                            grade = HitGrade.Good;

        RegisterHit(grade);

        return true;
    }

    private void RegisterHit(HitGrade grade)
    {
        // Đổi sang ScoreGrade (sg) để dùng chung cho điểm và ảnh judgment
        ScoreSystem.ScoreGrade sg =
            grade == HitGrade.Perfect ? ScoreSystem.ScoreGrade.Perfect :
            grade == HitGrade.Great   ? ScoreSystem.ScoreGrade.Great   :
                                        ScoreSystem.ScoreGrade.Good;

        int score = grade == HitGrade.Perfect ? 200
                  : grade == HitGrade.Great   ? 150
                  : 100;   // chỉ để truyền cho UnityEvent onNoteHit

        if (ReportToCombo)
        {
            // Cộng điểm theo mức
            if (playerController != null)
                playerController.AddScore(grade);

            // Tăng combo + ảnh judgment theo mức
            if (comboSystem != null)
                comboSystem.HitNote(sg);
        }

        // Attack Animation
        if (animator != null)
            animator.SetTrigger(attackTrigger);

        // Hit VFX
        if (hitVFX != null)
        {
            Vector3 position = vfxPoint != null
                ? vfxPoint.position
                : transform.position;

            Instantiate(hitVFX, position, Quaternion.identity);
        }

        // Event
        onNoteHit?.Invoke(score);

        currentIndex++;

        if (timelineUI != null)
            timelineUI.UpdateProgress(currentIndex, noteTimes.Length);

        if (currentIndex >= noteTimes.Length)
            CompleteSequence();
    }

    private void RegisterMiss()
    {
        currentIndex++;

        // Reset Combo (spawner tự báo Miss thì bỏ qua)
        if (ReportToCombo && comboSystem != null)
            comboSystem.MissNote();

        onMiss?.Invoke();

        if (timelineUI != null)
            timelineUI.UpdateProgress(currentIndex, noteTimes.Length);

        if (currentIndex >= noteTimes.Length)
            FailSequence();
    }

    private void CompleteSequence()
    {
        completed = true;

        onCompleted?.Invoke();

        if (DestroyOnComplete)
            Destroy(gameObject);
    }

    private void FailSequence()
    {
        completed = true;

        Debug.Log("Enemy sequence failed: " + gameObject.name);
    }
}