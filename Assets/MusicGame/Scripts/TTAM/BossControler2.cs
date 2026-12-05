
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossController2 : MonoBehaviour
{
    [Header("Dịch chuyển giữa 2 điểm")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [Tooltip("Đổi phía lúc rảnh: 2 lần cách nhau ít nhất bao nhiêu giây")]
    [SerializeField] private float teleportInterval = 3f;
    [Tooltip("Bật = ở đoạn nghỉ của nhạc (sắp tới không có nốt) boss tự đổi phía, ĐÚNG PHÁCH. " +
             "Lúc có nốt thì boss chỉ dịch chuyển theo nốt (spawner điều khiển)")]
    [SerializeField] private bool autoTeleport = true;
    [SerializeField] private bool startAtA = true;
    public float TeleportTotalDuration => vanishDuration + appearDuration;

    public bool IdleTeleportEnabled => autoTeleport;
    public float IdleTeleportMinGap => teleportInterval;
    public float TimeSinceTeleport => isTeleporting ? 0f : Time.time - lastTeleportEnd;

    [Tooltip("Dịch chuyển nhanh nhất có thể (giây). Không đủ thời gian này thì dùng phân thân")]
    [SerializeField, Min(0.1f)] private float minTeleportTime = 0.3f;
    public float MinTeleportTime => minTeleportTime;

    [Header("Khớp nhạc")]
    [Tooltip("Thời điểm 'tung dơi' trong clip Attack1 (summon frame 3 / 12 fps = 0.25s). " +
             "Boss vung tay sớm hơn lúc thả dơi đúng khoảng này")]
    [SerializeField, Min(0f)] private float summonReleaseTime = 0.25f;
    [Tooltip("Boss phồng nhẹ theo từng phách (0 = tắt)")]
    [SerializeField, Range(0f, 0.1f)] private float beatPulse = 0.035f;
    [Tooltip("Tên state Idle trong Animator (để chỉnh tốc độ idle theo BPM)")]
    [SerializeField] private string idleStateName = "Idle";
    [Tooltip("Độ dài 1 vòng clip Idle ở tốc độ gốc (10 frame / 12 fps)")]
    [SerializeField, Min(0.1f)] private float idleLoopLength = 0.8333f;

    [Header("3 giai đoạn theo máu")]
    [SerializeField, Range(0f, 1f)] private float phase2Hp = 0.6f;
    [SerializeField, Range(0f, 1f)] private float phase3Hp = 0.3f;
    [SerializeField] private Color phase2Tint = new Color(1f, 0.78f, 0.78f, 1f);
    [SerializeField] private Color phase3Tint = new Color(1f, 0.55f, 0.55f, 1f);
    [SerializeField, Min(0.1f)] private float phase2AnimSpeed = 1.15f;
    [SerializeField, Min(0.1f)] private float phase3AnimSpeed = 1.3f;
    [Tooltip("Hào quang đập theo phách ở giai đoạn 3")]
    [SerializeField] private Color auraColor = new Color(1f, 0.15f, 0.3f, 0.55f);
    [SerializeField, Min(1f)] private float auraScale = 1.08f;

    [Header("Phân thân (giai đoạn 3 / khi không kịp dịch chuyển)")]
    [SerializeField] private Color cloneTint = new Color(0.75f, 0.55f, 1f, 0.8f);
    [SerializeField, Min(0.1f)] private float cloneStayAfterCast = 0.55f;

    [Header("Phản ứng khi trúng")]
    [SerializeField] private Color hitFlashTint = new Color(1f, 0.4f, 0.4f, 1f);
    [SerializeField, Min(0f)] private float hitRecoil = 0.12f;
    [Tooltip("Bao nhiêu Perfect liên tiếp thì boss loạng choạng")]
    [SerializeField, Min(2)] private int staggerStreak = 5;
    [SerializeField, Min(0f)] private float staggerRecoil = 0.35f;
    [SerializeField, Min(0f)] private float staggerTilt = 10f;

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private Transform faceTarget;
    [SerializeField] private bool invertFacing = false;

    [Header("Teleport VFX")]
    [SerializeField] private GameObject teleportVFXPrefab;
    [SerializeField] private bool vfxAtOldPosition = true;
    [SerializeField] private bool vfxAtNewPosition = true;
    [SerializeField] private Vector3 vfxOffset = Vector3.zero;
    [SerializeField] private float vfxDestroyTime = 1.5f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTrigger = "Attack1";
    [SerializeField] private string vanishTrigger = "Vanish";
    [SerializeField] private string appearTrigger = "Appear";
    [SerializeField] private string dieTrigger = "Die";

    [Header("Animation Timing")]
    [Tooltip("Thời gian chạy animation Vanish trước khi đổi vị trí")]
    [SerializeField] private float vanishDuration = 0.4f;

    [Tooltip("Thời gian chạy animation Appear")]
    [SerializeField] private float appearDuration = 0.4f;

    [Header("Bobbing")]
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Drop")]
    [SerializeField] private Transform dropPoint;

    [Header("Shake khi tấn công")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private float shakeDuration = 0.12f;
    [SerializeField] private float shakeMagnitude = 0.12f;

    [Header("Boss HP")]
    [SerializeField] private Image hpFill;
    [SerializeField] private float hpSmoothSpeed = 8f;
    [SerializeField] private float defeatShakeDuration = 0.6f;
    [SerializeField] private float defeatShakeMagnitude = 0.4f;

    [Header("Kết liễu (Màn 2): ma cà rồng tan biến")]
    [Tooltip("Bật = boss hết máu thì chạy Die, sau đó Vanish và mờ dần, không xuất hiện lại")]
    [SerializeField] private bool vanishOnDefeat = true;
    [Tooltip("Chờ bao lâu (giây) sau khi Die rồi mới tan biến")]
    [SerializeField, Min(0f)] private float defeatVanishDelay = 0.6f;
    [Tooltip("Thời gian mờ dần tới khi biến mất hẳn (giây)")]
    [SerializeField, Min(0.05f)] private float defeatFadeTime = 0.8f;

    public static event Action AnyBossDefeated;

    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public bool IsDefeated { get; private set; }

    // Spawner sử dụng để kiểm tra trạng thái dịch chuyển
    public bool IsTeleporting => isTeleporting;

    public bool IsAtPointA => atA;

    /// <summary>Hoành độ điểm đứng của boss ở mỗi phía.</summary>
    public float PointX(bool left)
    {
        Transform p = left ? pointA : pointB;
        return p != null ? p.position.x : transform.position.x;
    }

    /// <summary>Boss hồi máu. Giai đoạn đã qua không quay lại.</summary>
    public void Heal(int amount)
    {
        if (!IsDefeated && MaxHp > 0) CurrentHp = Mathf.Min(MaxHp, CurrentHp + Mathf.Max(0, amount));
    }

    /// <summary>Nghi lễ bị phá: boss mất thêm máu và loạng choạng (không bao giờ chết vì đòn này).</summary>
    public void RitualBroken(float hpFraction)
    {
        if (IsDefeated || MaxHp <= 0) return;

        CurrentHp = Mathf.Max(1, CurrentHp - Mathf.CeilToInt(MaxHp * hpFraction));
        flashT = 1f;
        recoil = staggerRecoil;
        tilt = staggerTilt;
        tiltT = 0.45f;
        Shake(0.3f, 0.2f);
        UpdatePhase();
    }

    private int attackHash;
    private int vanishHash;
    private int appearHash;
    private int dieHash;

    private float displayedFill = 1f;
    private bool atA;
    private Vector3 basePosition;

    private bool isTeleporting;
    private Coroutine teleportCoroutine;
    private float lastTeleportEnd;
    private float teleportAnimScale = 1f;   // > 1 khi dịch chuyển nhanh

    // Nhịp bài hát (spawner cấp)
    private Func<float> songTime;
    private float bpm;
    private int idleHash;

    // Giai đoạn + hiệu ứng
    public int Phase { get; private set; } = 1;
    private Transform visual;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRot;
    private Color baseTint = Color.white;
    private SpriteRenderer aura;
    private float flashT, recoil, tilt, tiltT;
    private int perfectStreak;

    /// <summary>Boss vung tay sớm hơn lúc thả dơi bao nhiêu giây (đã tính tốc độ giai đoạn).</summary>
    public float SummonLead => summonReleaseTime / PhaseSpeed;
    private float PhaseSpeed => Phase >= 3 ? phase3AnimSpeed : Phase == 2 ? phase2AnimSpeed : 1f;

    // Awake (không phải Start): spawner có thể gọi InitHp ngay ở Start của nó, trước Start của boss
    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (cameraShake == null && Camera.main != null)
            cameraShake = Camera.main.GetComponent<CameraShake>();

        attackHash = Animator.StringToHash(attackTrigger);
        vanishHash = Animator.StringToHash(vanishTrigger);
        appearHash = Animator.StringToHash(appearTrigger);
        dieHash = Animator.StringToHash(dieTrigger);
        idleHash = Animator.StringToHash(idleStateName);

        if (spriteRenderer != null)
        {
            visual = spriteRenderer.transform;
            visualBaseScale = visual.localScale;
            visualBaseRot = visual.localRotation;
            baseTint = spriteRenderer.color;
        }

        atA = startAtA;

        SnapToCurrentPoint();
    }

    /// <summary>Spawner gọi khi bắt đầu bài: đồng hồ bài hát + BPM để boss chuyển động theo phách.</summary>
    public void SetRhythm(Func<float> songTimeSource, float beatsPerMinute)
    {
        songTime = songTimeSource;
        bpm = beatsPerMinute > 1f ? beatsPerMinute : 0f;
    }

    // 0..1: đập mạnh đầu mỗi phách rồi tắt dần. Chưa có nhịp thì 0
    private float BeatPulse()
    {
        if (songTime == null || bpm <= 0f) return 0f;
        float t = songTime();
        if (t < 0f) return 0f;
        float k = Mathf.Repeat(t * bpm / 60f, 1f);
        return (1f - k) * (1f - k) * (1f - k);
    }

    private void Update()
    {
        if (!IsDefeated)
        {
            // Giật lùi khi trúng (ra phía ngoài màn hình) + bobbing cũ
            Vector3 pos = basePosition;
            pos.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            pos.x += OutwardSign() * recoil;
            transform.position = pos;

            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 1.5f);
            UpdateVisuals();
        }

        // Cập nhật thanh HP
        if (hpFill != null && MaxHp > 0)
        {
            float target = (float)CurrentHp / MaxHp;

            displayedFill = Mathf.MoveTowards(
                displayedFill,
                target,
                hpSmoothSpeed * Time.deltaTime
            );

            hpFill.fillAmount = displayedFill;
        }
    }

    // =========================================
    // HIỆU ỨNG: phách, giai đoạn, phản ứng khi trúng
    // =========================================

    // Phía A (trái) đẩy sang trái, phía B đẩy sang phải
    private float OutwardSign()
    {
        if (pointA != null && pointB != null)
            return Mathf.Sign(basePosition.x - (pointA.position.x + pointB.position.x) * 0.5f);
        return atA ? -1f : 1f;
    }

    private void UpdateVisuals()
    {
        float pulse = BeatPulse();

        // Phồng theo phách + nghiêng khi loạng choạng
        if (visual != null)
        {
            visual.localScale = visualBaseScale * (1f + beatPulse * pulse);

            tiltT = Mathf.Max(0f, tiltT - Time.deltaTime);
            float wobble = tiltT > 0f ? tilt * Mathf.Sin(tiltT * 40f) * (tiltT / 0.45f) : 0f;
            visual.localRotation = visualBaseRot * Quaternion.Euler(0f, 0f, wobble * OutwardSign());
        }

        // Màu theo giai đoạn + chớp đỏ khi trúng
        if (spriteRenderer != null)
        {
            Color phaseTint = Phase >= 3 ? phase3Tint : Phase == 2 ? phase2Tint : Color.white;
            Color c = baseTint * phaseTint;
            flashT = Mathf.MoveTowards(flashT, 0f, Time.deltaTime * 8f);
            c = Color.Lerp(c, baseTint * hitFlashTint, flashT);
            c.a = baseTint.a;
            spriteRenderer.color = c;
        }

        // Hào quang giai đoạn 3: bóng đỏ to hơn phía sau, đập theo phách
        if (aura != null && spriteRenderer != null)
        {
            aura.sprite = spriteRenderer.sprite;
            aura.flipX = spriteRenderer.flipX;
            Color a = auraColor;
            a.a *= 0.45f + 0.55f * pulse;
            aura.color = a;
            aura.transform.localScale = Vector3.one * (auraScale + 0.05f * pulse);
        }

        // Tốc độ animation: giai đoạn x (idle khớp BPM | dịch chuyển nhanh)
        if (animator != null)
        {
            float speed = PhaseSpeed;
            if (isTeleporting)
                speed *= teleportAnimScale;
            else if (bpm > 0f && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == idleHash)
                speed *= IdleBeatSpeed();
            animator.speed = speed;
        }
    }

    // 1 vòng Idle = 1 hoặc 2 phách (chọn số gần độ dài gốc nhất) -> boss "thở" theo nhịp bài
    private float IdleBeatSpeed()
    {
        float beat = 60f / bpm;
        float beats = Mathf.Max(1f, Mathf.Round(idleLoopLength / beat));
        return Mathf.Clamp(idleLoopLength / (beats * beat), 0.6f, 1.6f) / PhaseSpeed;
    }

    private void UpdatePhase()
    {
        if (MaxHp <= 0 || IsDefeated) return;

        float hp = (float)CurrentHp / MaxHp;
        int phase = hp <= phase3Hp ? 3 : hp <= phase2Hp ? 2 : 1;
        if (phase <= Phase) return;

        Phase = phase;

        // Vào giai đoạn mới: gầm (vung tay) + rung mạnh
        Shake(0.3f, Phase >= 3 ? 0.3f : 0.2f);
        flashT = 1f;
        if (!isTeleporting) PlayAttack();

        if (Phase >= 3)
            CreateAura();
    }

    private void CreateAura()
    {
        if (aura != null || spriteRenderer == null) return;

        var go = new GameObject("Aura");
        go.transform.SetParent(spriteRenderer.transform, false);
        aura = go.AddComponent<SpriteRenderer>();
        aura.sharedMaterial = spriteRenderer.sharedMaterial;
        aura.sortingLayerID = spriteRenderer.sortingLayerID;
        aura.sortingOrder = spriteRenderer.sortingOrder - 1;
    }

    /// <summary>Người chơi đánh trượt: mất chuỗi Perfect.</summary>
    public void OnPlayerMiss() => perfectStreak = 0;

    // =========================================
    // PHÂN THÂN: bóng boss hiện ra ở phía kia, tung dơi rồi tan
    // =========================================

    /// <summary>
    /// Tạo phân thân ở điểm A/B, vung tay đúng lúc sau <paramref name="castDelay"/> giây.
    /// Trả về chỗ dơi bay ra (tay phân thân).
    /// </summary>
    public Vector3 SummonClone(bool atPointA, float castDelay)
    {
        Transform target = atPointA ? pointA : pointB;
        if (target == null || spriteRenderer == null)
            return GetDropPosition();

        bool mirror = atPointA != atA;
        Vector3 delta = spriteRenderer.transform.position - transform.position;
        if (mirror) delta.x = -delta.x;
        CreateClone(target.position + delta, FlipFor(atPointA), castDelay);

        Vector3 drop = GetDropPosition() - transform.position;
        if (mirror) drop.x = -drop.x;
        return target.position + drop;
    }

    /// <summary>
    /// Phân thân đứng ở vị trí cho trước (vd. sát mép màn hình, chỗ vật phẩm bay vào), quay mặt vào giữa sân.
    /// </summary>
    public void SummonCloneAt(Vector3 standPosition, bool onLeftSide, float castDelay)
    {
        if (spriteRenderer == null) return;
        Vector3 delta = spriteRenderer.transform.position - transform.position;
        if (onLeftSide != atA) delta.x = -delta.x;
        CreateClone(standPosition + delta, FlipFor(onLeftSide), castDelay);
    }

    private void CreateClone(Vector3 position, bool flipX, float castDelay)
    {
        GameObject src = spriteRenderer.gameObject;
        GameObject clone = Instantiate(src, src.transform.parent);
        clone.name = "BossClone";
        clone.transform.SetParent(null, true);

        // Bỏ script, hào quang của bản gốc: phân thân chỉ là hình
        foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>())
            Destroy(mb);
        Transform cloneAura = clone.transform.Find("Aura");
        if (cloneAura != null) Destroy(cloneAura.gameObject);

        clone.transform.position = position;
        clone.transform.localScale = Vector3.Scale(visualBaseScale, src.transform.parent != null ? src.transform.parent.lossyScale : Vector3.one);
        clone.transform.rotation = src.transform.parent != null ? src.transform.parent.rotation * visualBaseRot : visualBaseRot;

        SpriteRenderer sr = clone.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipX = flipX;
            sr.color = cloneTint;
        }

        StartCoroutine(CloneRoutine(clone, clone.GetComponent<Animator>(), sr, Mathf.Max(0.05f, castDelay)));
    }

    private IEnumerator CloneRoutine(GameObject clone, Animator anim, SpriteRenderer sr, float castDelay)
    {
        // Hiện ra kịp trước lúc vung tay
        if (anim != null)
        {
            anim.speed = Mathf.Clamp(0.45f / castDelay, 1f, 4f) * PhaseSpeed;
            anim.ResetTrigger(appearHash);
            anim.SetTrigger(appearHash);
        }
        SpawnTeleportVFX(clone.transform.position);

        yield return new WaitForSeconds(castDelay);
        if (clone == null) yield break;

        if (anim != null)
        {
            anim.speed = PhaseSpeed;
            anim.ResetTrigger(attackHash);
            anim.SetTrigger(attackHash);
        }

        yield return new WaitForSeconds(cloneStayAfterCast);
        if (clone == null) yield break;

        if (anim != null)
        {
            anim.ResetTrigger(vanishHash);
            anim.SetTrigger(vanishHash);
        }

        // Mờ dần rồi huỷ
        Color from = sr != null ? sr.color : Color.white;
        for (float t = 0f; t < 0.35f && clone != null; t += Time.deltaTime)
        {
            if (sr != null) { Color c = from; c.a = from.a * (1f - t / 0.35f); sr.color = c; }
            yield return null;
        }
        if (clone != null) Destroy(clone);
    }

    private bool FlipFor(bool sideA)
    {
        bool lookRight = faceTarget != null
            ? faceTarget.position.x > (sideA ? pointA : pointB).position.x
            : sideA;
        if (invertFacing) lookRight = !lookRight;
        return spriteFacesRight ? !lookRight : lookRight;
    }

    // =========================================
    // FACING
    // =========================================

    private void UpdateFacing()
    {
        if (spriteRenderer == null)
            return;

        bool lookRight;

        if (faceTarget != null)
            lookRight = faceTarget.position.x > basePosition.x;
        else
            lookRight = atA;

        if (invertFacing)
            lookRight = !lookRight;

        spriteRenderer.flipX = spriteFacesRight
            ? !lookRight
            : lookRight;
    }

    // =========================================
    // DROP / SHAKE
    // =========================================

    public Vector3 GetDropPosition()
    {
        return dropPoint != null
            ? dropPoint.position
            : transform.position;
    }

    public void Shake()
    {
        if (cameraShake != null)
            cameraShake.Shake(shakeDuration, shakeMagnitude);
    }

    public void Shake(float duration, float magnitude)
    {
        if (cameraShake != null)
            cameraShake.Shake(duration, magnitude);
    }

    // =========================================
    // ATTACK
    // =========================================

    // Spawner gọi sau khi Boss dịch chuyển xong
    public void PlayAttack()
    {
        if (IsDefeated || animator == null)
            return;

        animator.ResetTrigger(attackHash);
        animator.SetTrigger(attackHash);
    }

    // =========================================
    // HP
    // =========================================

    public void InitHp(int maxHp)
    {
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
        IsDefeated = false;
        displayedFill = 1f;

        if (hpFill != null)
            hpFill.fillAmount = 1f;
    }

    public void TakeHit() => TakeHit(false);

    /// <param name="perfect">Cú đánh Perfect: đủ chuỗi thì boss loạng choạng.</param>
    public void TakeHit(bool perfect)
    {
        if (IsDefeated)
            return;

        CurrentHp = Mathf.Max(0, CurrentHp - 1);

        // Phản ứng: chớp đỏ + giật lùi; chuỗi Perfect -> loạng choạng
        flashT = 1f;
        recoil = Mathf.Max(recoil, hitRecoil);
        perfectStreak = perfect ? perfectStreak + 1 : 0;
        if (perfectStreak >= staggerStreak)
        {
            perfectStreak = 0;
            recoil = staggerRecoil;
            tilt = staggerTilt;
            tiltT = 0.45f;
            Shake(0.15f, 0.12f);
        }

        UpdatePhase();

        if (CurrentHp <= 0)
        {
            IsDefeated = true;
            if (animator != null) animator.speed = 1f;
            if (visual != null)
            {
                visual.localScale = visualBaseScale;
                visual.localRotation = visualBaseRot;
            }

            // Dừng dịch chuyển nếu Boss bị hạ
            if (teleportCoroutine != null)
            {
                StopCoroutine(teleportCoroutine);
                teleportCoroutine = null;
            }

            isTeleporting = false;

            // Chạy animation Die
            if (animator != null)
            {
                animator.ResetTrigger(dieHash);
                animator.SetTrigger(dieHash);
            }

            Shake(defeatShakeDuration, defeatShakeMagnitude);

            AnyBossDefeated?.Invoke();

            if (vanishOnDefeat)
                StartCoroutine(VanishForever());
        }
    }

    // =========================================
    // TELEPORT
    // =========================================

    public void TeleportToOtherPoint()
    {
        if (IsDefeated || isTeleporting)
            return;

        atA = !atA;

        BeginTeleport();
    }

    public void TeleportTo(bool toPointA) => TeleportTo(toPointA, -1f);

    /// <summary>Dịch chuyển trong <paramref name="duration"/> giây (nhanh hơn bình thường khi nốt dồn). &lt;= 0 = tốc độ gốc.</summary>
    public void TeleportTo(bool toPointA, float duration)
    {
        if (IsDefeated || isTeleporting || atA == toPointA)
            return;

        atA = toPointA;

        float scale = duration > 0f
            ? Mathf.Clamp(duration / TeleportTotalDuration, minTeleportTime / TeleportTotalDuration, 1f)
            : 1f;
        BeginTeleport(scale);
    }

    // Spawner gọi:
    // Lane 0 = Point A (trái)
    // Lane 1 = Point B (phải)
    public void MoveToLane(int lane)
    {
        if (IsDefeated || isTeleporting)
            return;

        bool targetPointA = lane == 0;

        TeleportTo(targetPointA);
    }

    private void BeginTeleport(float timeScale = 1f)
    {
        if (teleportCoroutine != null)
            StopCoroutine(teleportCoroutine);

        teleportCoroutine = StartCoroutine(TeleportRoutine(timeScale));
    }

    private IEnumerator TeleportRoutine(float timeScale)
    {
        isTeleporting = true;
        teleportAnimScale = 1f / Mathf.Max(0.05f, timeScale);

        Vector3 oldPosition = transform.position;

        // 1. Vanish
        if (animator != null)
        {
            animator.ResetTrigger(vanishHash);
            animator.SetTrigger(vanishHash);
        }

        yield return new WaitForSeconds(vanishDuration * timeScale);

        if (IsDefeated)
            yield break;

        // 2. VFX vị trí cũ
        if (vfxAtOldPosition)
            SpawnTeleportVFX(oldPosition);

        // 3. Di chuyển đến điểm mới
        Transform target = atA ? pointA : pointB;

        if (target != null)
            basePosition = target.position;

        transform.position = basePosition;

        UpdateFacing();

        // 4. VFX vị trí mới
        if (vfxAtNewPosition)
            SpawnTeleportVFX(basePosition);

        // 5. Appear
        if (animator != null)
        {
            animator.ResetTrigger(appearHash);
            animator.SetTrigger(appearHash);
        }

        yield return new WaitForSeconds(appearDuration * timeScale);

        isTeleporting = false;
        teleportAnimScale = 1f;
        lastTeleportEnd = Time.time;
        teleportCoroutine = null;
    }

    // Boss bị hạ: Die -> Vanish + VFX -> mờ dần rồi ẩn hẳn (không quay lại)
    private IEnumerator VanishForever()
    {
        if (defeatVanishDelay > 0f)
            yield return new WaitForSeconds(defeatVanishDelay);

        if (animator != null)
        {
            animator.ResetTrigger(vanishHash);
            animator.SetTrigger(vanishHash);
        }

        SpawnTeleportVFX(transform.position);

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] from = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            from[i] = renderers[i].color;

        float time = 0f;
        while (time < defeatFadeTime)
        {
            time += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(time / defeatFadeTime);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = from[i];
                c.a = from[i].a * k;
                renderers[i].color = c;
            }

            yield return null;
        }

        foreach (SpriteRenderer r in renderers)
            if (r != null) r.enabled = false;
    }

    private void SnapToCurrentPoint()
    {

        Transform target = atA ? pointA : pointB;

        basePosition = target != null
            ? target.position
            : transform.position;

        transform.position = basePosition;

        UpdateFacing();
    }

    private void SpawnTeleportVFX(Vector3 position)
    {
        if (teleportVFXPrefab == null)
            return;

        GameObject vfx = Instantiate(
            teleportVFXPrefab,
            position + vfxOffset,
            Quaternion.identity
        );

        Destroy(vfx, vfxDestroyTime);
    }
}
