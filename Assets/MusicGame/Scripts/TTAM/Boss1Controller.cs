using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss màn 1: đứng yên 1 chỗ, phản ứng theo cách người chơi đánh.
///   Đầu bài                       -> Taunt (khiêu khích)
///   Thả 1 nốt / 2 làn cùng lúc     -> Attack / AttackHeavy
///   Người chơi đánh trúng          -> Hit
///   Trúng liên tiếp N nốt          -> Stagger (choáng)
///   Người chơi Miss liên tiếp N nốt-> Taunt (chế giễu)
///   Máu dưới 30%                   -> Enraged (thở dốc + nhuộm đỏ)
///   Hết máu                        -> Die (ngã gục, tan thành khói) -> hồn bay lên, nốt còn lại bay ra từ hồn
/// Animator thiếu trigger / bool nào thì tự bỏ qua (AnimatorSafe), không lỗi.
/// Dựng sẵn animation bằng menu: Tools > BeatRun > Boss Màn 1 > Dựng animation.
/// Kéo vào ô "Boss" của Boss1RhythmSpawner.
/// </summary>
public class Boss1Controller : MonoBehaviour
{
    [Header("Drop")]
    [Tooltip("Vị trí nốt xuất hiện (miệng / tay boss). Trống = vị trí boss")]
    [SerializeField] private Transform dropPoint;

    [Header("Idle Bobbing (0 = đứng im hẳn)")]
    [SerializeField] private float bobAmplitude = 0f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    [Tooltip("Tên trigger trong Animator Controller")]
    [SerializeField] private string attackTrigger = "Attack";
    [SerializeField] private string hitTrigger = "Hit";
    [SerializeField] private string dieTrigger = "Die";
    [SerializeField] private string heavyAttackTrigger = "AttackHeavy";
    [SerializeField] private string tauntTrigger = "Taunt";
    [SerializeField] private string staggerTrigger = "Stagger";
    [Tooltip("Tên tham số bool bật trạng thái nổi giận")]
    [SerializeField] private string enragedBool = "Enraged";
    [Tooltip("Huỷ boss sau khi chạy xong animation Die (giây). 0 = không huỷ")]
    [SerializeField] private float destroyAfterDie = 0f;

    [Header("Phản ứng theo người chơi")]
    [Tooltip("Khiêu khích khi bắt đầu bài")]
    [SerializeField] private bool tauntOnStart = true;
    [Tooltip("Người chơi Miss liên tiếp bao nhiêu nốt thì boss chế giễu (0 = tắt)")]
    [SerializeField, Min(0)] private int tauntAfterMisses = 3;
    [Tooltip("Người chơi trúng liên tiếp bao nhiêu nốt thì boss bị choáng (0 = tắt)")]
    [SerializeField, Min(0)] private int staggerEveryHits = 15;
    [Tooltip("Thời gian chờ tối thiểu giữa 2 lần Taunt / Stagger (giây)")]
    [SerializeField, Min(0f)] private float expressionCooldown = 3f;
    [Tooltip("Trong lúc Taunt / Stagger đang chạy thì Attack / Hit không chen ngang (giây)")]
    [SerializeField, Min(0f)] private float expressionLock = 0.55f;

    [Header("Nổi giận (máu thấp)")]
    [Tooltip("Máu còn dưới tỉ lệ này thì nổi giận. 0 = tắt")]
    [SerializeField, Range(0f, 1f)] private float enrageHpRatio = 0.3f;
    [SerializeField] private Color enrageTint = new Color(1f, 0.45f, 0.45f, 1f);
    [SerializeField, Min(0f)] private float enragePulseSpeed = 6f;

    [Header("Camera Shake")]
    [SerializeField] private CameraShake cameraShake;
    [Tooltip("Rung nhẹ mỗi lần Attack (0 = không rung)")]
    [SerializeField] private float attackShakeDuration = 0.1f;
    [SerializeField] private float attackShakeMagnitude = 0.08f;
    [Tooltip("Rung khi Attack Heavy")]
    [SerializeField] private float heavyShakeMagnitude = 0.18f;
    [Tooltip("Rung mạnh khi boss bị hạ")]
    [SerializeField] private float defeatShakeDuration = 0.6f;
    [SerializeField] private float defeatShakeMagnitude = 0.4f;

    [Header("Boss HP")]
    [Tooltip("Image kiểu Filled (Image Type = Filled, Fill Method = Horizontal)")]
    [SerializeField] private Image hpFill;
    [SerializeField] private float hpSmoothSpeed = 8f;

    [Header("Hồn boss sau khi chết (bossHpRatio < 1 -> còn nốt)")]
    [Tooltip("Bật = boss hết máu thì hồn tách khỏi xác bay lên (hiệu ứng kết liễu Màn 1). " +
             "Cổng Boss X%: sau khi boss bị hạ không còn nốt, hồn chỉ bay lên rồi tan")]
    [SerializeField] private bool spawnSoul = true;
    [Tooltip("Hồn lơ lửng bao lâu (giây) rồi tan biến - giai điệu bị đánh cắp được giải thoát. " +
             "0 = hồn ở lại tới khi hiện bảng tổng kết")]
    [SerializeField, Min(0f)] private float soulLingerTime = 1.5f;
    [Tooltip("Các khung hồn lơ lửng (lặp). Trống = dùng Soul Sprite / hình boss lúc còn đứng")]
    [SerializeField] private Sprite[] soulIdleFrames;
    [Tooltip("Các khung hồn tung chiêu (chạy 1 lần mỗi khi thả nốt)")]
    [SerializeField] private Sprite[] soulCastFrames;
    [SerializeField, Min(1f)] private float soulFps = 10f;
    [Tooltip("Sprite tĩnh cho hồn khi không có khung animation")]
    [SerializeField] private Sprite soulSprite;
    [Tooltip("Màu nhân thêm cho hồn (trắng = giữ màu gốc của sprite)")]
    [SerializeField] private Color soulTint = new Color(0.62f, 0.78f, 1f, 1f);
    [SerializeField, Range(0.1f, 1f)] private float soulAlpha = 0.5f;
    [Tooltip("Hồn bay cao hơn chỗ boss đứng bao nhiêu (đơn vị world)")]
    [SerializeField, Min(0f)] private float soulRise = 1.5f;
    [Tooltip("Chờ bao lâu sau khi chết mới tách hồn (khớp lúc xác bắt đầu tan trong anim Die)")]
    [SerializeField, Min(0f)] private float soulDelay = 0.35f;
    [SerializeField, Min(0.05f)] private float soulRiseTime = 0.8f;
    [SerializeField, Min(0f)] private float soulBobAmplitude = 0.12f;
    [SerializeField, Min(0f)] private float soulBobSpeed = 2.2f;
    [Tooltip("Thứ tự vẽ so với boss (+1 = đè lên xác)")]
    [SerializeField] private int soulSortingOffset = 1;
    [Tooltip("Xác mờ xuống còn bao nhiêu sau khi hồn tách ra (0 = biến mất hẳn, 1 = giữ nguyên)")]
    [SerializeField, Range(0f, 1f)] private float corpseFadeTo = 0f;
    [Tooltip("Hồn hiện ra bao lâu thì xác bắt đầu mờ")]
    [SerializeField, Min(0f)] private float corpseFadeDelay = 0.25f;
    [SerializeField, Min(0.05f)] private float corpseFadeTime = 0.5f;

    public static event Action AnyBossDefeated;

    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public bool IsDefeated { get; private set; }
    public bool IsEnraged { get; private set; }

    private float displayedFill = 1f;
    private float baseY;

    // Phản ứng
    private int hitStreak;
    private int missStreak;
    private float lastExpressionAt = -99f;
    private float lockedUntil;

    // Hồn boss
    private SpriteRenderer bodyRenderer;
    private Sprite lastAliveSprite;     // khung cuối lúc boss còn đứng (dự phòng khi không có khung hồn)
    private BossSoul soul;
    private Vector3 soulHandTarget;     // chỗ tay hồn sẽ tới (dùng khi hồn chưa kịp hiện)
    private Color bodyBaseColor = Color.white;
    private Coroutine defeatRoutine;

    // Awake (không phải Start): spawner/countdown gọi InitHp ngay ở Start của nó
    private void Awake()
    {
        baseY = transform.position.y;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (cameraShake == null && Camera.main != null)
            cameraShake = Camera.main.GetComponent<CameraShake>();

        // Thân boss: SpriteRenderer cùng object với Animator (sprite anim), không có thì lấy cái đầu tiên
        if (animator != null)
            bodyRenderer = animator.GetComponent<SpriteRenderer>();
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        if (bodyRenderer != null)
            bodyBaseColor = bodyRenderer.color;
    }

    private void OnEnable()
    {
        RhythmEvents.NoteMissed += OnPlayerMissed;
    }

    private void OnDisable()
    {
        RhythmEvents.NoteMissed -= OnPlayerMissed;
    }

    private void Update()
    {
        UpdateHpBar();

        if (IsDefeated || bobAmplitude <= 0f)
            return;

        Vector3 pos = transform.position;
        pos.y = baseY + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = pos;
    }

    // Sau Animator: nhớ hình lúc còn sống + nhuộm đỏ khi nổi giận
    private void LateUpdate()
    {
        if (IsDefeated || bodyRenderer == null)
            return;

        if (bodyRenderer.sprite != null)
            lastAliveSprite = bodyRenderer.sprite;

        if (IsEnraged)
        {
            float k = 0.55f + 0.45f * Mathf.Sin(Time.time * enragePulseSpeed);
            bodyRenderer.color = Color.Lerp(bodyBaseColor, enrageTint * bodyBaseColor.a, k);
        }
    }

    private void UpdateHpBar()
    {
        if (hpFill == null || MaxHp <= 0)
            return;

        float target = (float)CurrentHp / MaxHp;
        displayedFill = Mathf.MoveTowards(displayedFill, target, hpSmoothSpeed * Time.deltaTime);
        hpFill.fillAmount = displayedFill;
    }

    public Vector3 GetDropPosition()
    {
        // Boss đã chết: nốt bay ra từ tay hồn (hồn chưa kịp hiện thì dùng chỗ hồn sắp tới), không ra từ xác
        if (IsDefeated && spawnSoul)
            return soul != null ? soul.HandPosition : soulHandTarget;

        return dropPoint != null ? dropPoint.position : transform.position;
    }

    /// <summary>Spawner gọi khi thả nốt. heavy = thả nhiều làn cùng lúc -> đòn mạnh.</summary>
    public void Shake(bool heavy = false)
    {
        if (IsDefeated)
        {
            if (soul != null) soul.Cast(heavy);
        }
        else if (heavy)
        {
            PlayHeavyAttack();
        }
        else
        {
            PlayAttack();
        }

        if (cameraShake != null && attackShakeDuration > 0f)
            cameraShake.Shake(attackShakeDuration, heavy ? heavyShakeMagnitude : attackShakeMagnitude);
    }

    public void InitHp(int maxHp)
    {
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
        IsDefeated = false;
        IsEnraged = false;
        displayedFill = 1f;
        hitStreak = 0;
        missStreak = 0;
        lastExpressionAt = -99f;
        lockedUntil = 0f;

        if (hpFill != null)
            hpFill.fillAmount = 1f;

        // Bài mới: dọn hồn cũ, trả xác về màu gốc
        if (defeatRoutine != null)
        {
            StopCoroutine(defeatRoutine);
            defeatRoutine = null;
        }
        if (soul != null)
        {
            Destroy(soul.gameObject);
            soul = null;
        }
        if (bodyRenderer != null)
            bodyRenderer.color = bodyBaseColor;

        // Bài mới: đưa Animator về Idle
        if (animator != null)
        {
            ResetAllTriggers();
            animator.Rebind();
            animator.Update(0f);
            SetBool(enragedBool, false);
        }

        if (tauntOnStart)
            PlayExpression(tauntTrigger, force: true);
    }

    // Player bấm trúng nốt -> Hit, hết máu -> Die
    public void TakeHit()
    {
        if (IsDefeated) return;

        CurrentHp = Mathf.Max(0, CurrentHp - 1);
        hitStreak++;
        missStreak = 0;

        if (CurrentHp > 0)
        {
            UpdateEnrage();

            // Trúng liên tiếp nhiều nốt -> choáng (ưu tiên hơn Hit)
            if (staggerEveryHits > 0 && hitStreak % staggerEveryHits == 0 &&
                PlayExpression(staggerTrigger, force: false))
                return;

            PlayHit();
            return;
        }

        IsDefeated = true;
        IsEnraged = false;

        if (bodyRenderer != null)
            bodyRenderer.color = bodyBaseColor;

        if (animator != null)
        {
            ResetAllTriggers();   // tránh Attack / Hit chen vào lúc đang chết
            SetBool(enragedBool, false);
            AnimatorSafe.SetTrigger(animator, dieTrigger);
        }

        if (cameraShake != null)
            cameraShake.Shake(defeatShakeDuration, defeatShakeMagnitude);

        AnyBossDefeated?.Invoke();

        if (spawnSoul)
            defeatRoutine = StartCoroutine(SoulSequence());

        if (destroyAfterDie > 0f)
            Destroy(gameObject, destroyAfterDie);
    }

    private void OnPlayerMissed(Vector3 position, bool isLeft)
    {
        if (IsDefeated) return;

        hitStreak = 0;
        missStreak++;

        if (tauntAfterMisses > 0 && missStreak >= tauntAfterMisses && PlayExpression(tauntTrigger, force: false))
            missStreak = 0;
    }

    private void UpdateEnrage()
    {
        bool enraged = enrageHpRatio > 0f && CurrentHp <= MaxHp * enrageHpRatio;
        if (enraged == IsEnraged) return;

        IsEnraged = enraged;
        SetBool(enragedBool, enraged);

        if (!enraged && bodyRenderer != null)
            bodyRenderer.color = bodyBaseColor;
    }

    public void PlayAttack()
    {
        if (animator == null || IsDefeated || Time.time < lockedUntil) return;
        SafeReset(hitTrigger);
        AnimatorSafe.SetTrigger(animator, attackTrigger);
    }

    public void PlayHeavyAttack()
    {
        if (animator == null || IsDefeated || Time.time < lockedUntil) return;

        // Animator chưa có đòn mạnh -> dùng đòn thường
        if (!AnimatorSafe.Has(animator, heavyAttackTrigger))
        {
            PlayAttack();
            return;
        }

        SafeReset(hitTrigger);
        SafeReset(attackTrigger);
        AnimatorSafe.SetTrigger(animator, heavyAttackTrigger);
    }

    public void PlayHit()
    {
        if (animator == null || IsDefeated || Time.time < lockedUntil) return;
        SafeReset(attackTrigger);
        AnimatorSafe.SetTrigger(animator, hitTrigger);
    }

    // Taunt / Stagger: có thời gian chờ, chạy thì khoá Attack / Hit một lúc để không bị cắt ngang
    private bool PlayExpression(string trigger, bool force)
    {
        if (animator == null || IsDefeated || !AnimatorSafe.Has(animator, trigger))
            return false;

        if (!force && Time.time - lastExpressionAt < expressionCooldown)
            return false;

        lastExpressionAt = Time.time;
        lockedUntil = Time.time + expressionLock;

        SafeReset(attackTrigger);
        SafeReset(hitTrigger);
        SafeReset(heavyAttackTrigger);
        AnimatorSafe.SetTrigger(animator, trigger);
        return true;
    }

    // Xác ngã gục, tan thành khói (anim Die) -> hồn tách ra bay lên -> xác mờ dần / biến mất
    private IEnumerator SoulSequence()
    {
        Vector3 bodyPos = bodyRenderer != null ? bodyRenderer.transform.position : transform.position;
        Vector3 dropPos = dropPoint != null ? dropPoint.position : bodyPos;
        Vector3 handOffset = dropPos - bodyPos;   // giữ nguyên vị trí "tay" so với thân

        Vector3 soulFloatPos = bodyPos + Vector3.up * soulRise;
        soulHandTarget = soulFloatPos + handOffset;

        if (soulDelay > 0f)
            yield return new WaitForSeconds(soulDelay);

        bool hasFrames = soulIdleFrames != null && soulIdleFrames.Length > 0;
        Sprite stillSprite = soulSprite != null ? soulSprite : lastAliveSprite;

        if (hasFrames || stillSprite != null || bodyRenderer != null)
        {
            soul = BossSoul.Create(bodyRenderer, hasFrames ? soulIdleFrames[0] : stillSprite, bodyPos, soulRise,
                                   soulRiseTime, soulTint, soulAlpha, handOffset, soulBobAmplitude, soulBobSpeed,
                                   soulSortingOffset);

            if (hasFrames)
                soul.SetFrames(soulIdleFrames, soulCastFrames, soulFps);

            // Cổng Boss X%: không còn nốt để tung -> hồn lơ lửng một lúc rồi tan
            if (soulLingerTime > 0f)
                StartCoroutine(DissolveSoulAfter(soulRiseTime + soulLingerTime));
        }

        // Xác mờ dần (không làm gì nếu boss đã bị huỷ)
        if (bodyRenderer == null || corpseFadeTo >= 1f)
        {
            defeatRoutine = null;
            yield break;
        }

        if (corpseFadeDelay > 0f)
            yield return new WaitForSeconds(corpseFadeDelay);

        Color from = bodyRenderer.color;
        Color to = bodyBaseColor;
        to.a = bodyBaseColor.a * corpseFadeTo;

        float time = 0f;
        while (time < corpseFadeTime && bodyRenderer != null)
        {
            time += Time.deltaTime;
            bodyRenderer.color = Color.Lerp(from, to, Mathf.Clamp01(time / corpseFadeTime));
            yield return null;
        }

        defeatRoutine = null;
    }

    private IEnumerator DissolveSoulAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (soul != null)
            soul.Dissolve();
    }

    private void OnDestroy()
    {
        // Boss bị huỷ (destroyAfterDie / đổi scene) thì hồn đi theo
        if (soul != null)
            Destroy(soul.gameObject);
    }

    private void ResetAllTriggers()
    {
        SafeReset(attackTrigger);
        SafeReset(hitTrigger);
        SafeReset(dieTrigger);
        SafeReset(heavyAttackTrigger);
        SafeReset(tauntTrigger);
        SafeReset(staggerTrigger);
    }

    // Animator thiếu trigger nào thì bỏ qua, không in cảnh báo
    private void SafeReset(string trigger)
    {
        if (AnimatorSafe.Has(animator, trigger))
            animator.ResetTrigger(trigger);
    }

    private void SetBool(string param, bool value)
    {
        if (animator != null && AnimatorSafe.Has(animator, param))
            animator.SetBool(param, value);
    }
}
