
using System;
using UnityEngine;

public class EnemyMan2 : MonoBehaviour
{
    /// <summary>Quái bị lỡ vừa cắn trúng nhân vật.</summary>
    public static event Action<EnemyMan2> AnyEnemyHit;
    /// <summary>Quái vừa bị đánh trúng (hiệu ứng giải thoát linh hồn).</summary>
    public static event Action<EnemyMan2> AnyEnemyKilled;

    private enum FlyStyle { Straight, Wave, ZigZag, Fade, Pulse }

    private FlyStyle style;
    private bool styled;
    private float bpm;
    private float side = 1f;
    private Vector3 baseScale;
    private SpriteRenderer halo;
    private float alpha = 1f;

    /// <summary>Thánh giá: trúng thì dập 1 nến.</summary>
    public enum SpecialKind { None, HolyCross }
    public SpecialKind Special { get; private set; }
    private float hitAt;

    /// <summary>Đổi thành vật phẩm đặc biệt (ảnh tĩnh, chuyển động bằng code). Gọi sau SetStyle.</summary>
    public void SetSpecial(SpecialKind kind, Sprite sprite)
    {
        if (spriteRenderer == null || sprite == null) return;

        Special = kind;
        facePlayer = false;
        spriteRenderer.flipX = false;
        Animator a = GetComponentInChildren<Animator>();
        if (a != null) a.enabled = false;
        spriteRenderer.sprite = sprite;

        // Cao 1.5 đơn vị thế giới dù ảnh gốc lớn nhỏ thế nào
        float h = sprite.bounds.size.y * Mathf.Abs(spriteRenderer.transform.lossyScale.y);
        if (h > 0.001f) transform.localScale *= 1.5f / h;
        baseScale = transform.localScale;

        style = kind == SpecialKind.HolyCross ? FlyStyle.Wave : FlyStyle.Pulse;
        Tint = kind == SpecialKind.HolyCross ? new Color(0.5f, 1f, 1f) : new Color(1f, 0.2f, 0.25f);
        ApplyLook();
    }

    /// <summary>Màu quầng sáng của loại vật phẩm này.</summary>
    public Color Tint { get; private set; } = Color.white;
    public SpriteRenderer Body => spriteRenderer;

    private enum EnemyState
    {
        MovingToHitPoint,
        WaitingAtHitPoint,
        ChasingPlayer,
        Hit
    }

    [Header("Movement")]
    [SerializeField] private float chaseSpeed = 8f;
    [SerializeField] private float hitGraceTime = 0.25f;
    [SerializeField] private float hitDistance = 0.2f;
    [SerializeField] private float maxChaseDuration = 6f;

    [Header("Sprite Flip")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool facePlayer = true;

    private Transform target;
    private Transform hitPoint;

    private Vector3 startPos;

    private Func<float> getSongTime;

    private float spawnTime;
    private float hitTime;
    private float chaseStartTime;

    private EnemyState currentState;

    private bool damageTriggered;
    private float chaseDeadline;

    public void Init(
        Transform player,
        Transform hitPoint,
        float spawnTime,
        float hitTime,
        Func<float> songTimeProvider)
    {
        target = player;
        this.hitPoint = hitPoint;

        this.spawnTime = spawnTime;
        this.hitTime = hitTime;

        getSongTime = songTimeProvider;

        startPos = transform.position;

        currentState = EnemyState.MovingToHitPoint;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (target == null || hitPoint == null || getSongTime == null)
        {
            Debug.LogError("EnemyMan2: Missing Init references!");
            Destroy(gameObject);
        }
    }

    /// <summary>Màn 2: kiểu bay + quầng sáng theo loại vật phẩm. Luôn tới vạch đúng nhịp như cũ.</summary>
    public void SetStyle(string prefabName, float beatsPerMinute)
    {
        if (spriteRenderer == null) return;

        styled = true;
        bpm = beatsPerMinute;
        baseScale = transform.localScale;
        side = UnityEngine.Random.value < 0.5f ? -1f : 1f;

        if (prefabName.StartsWith("Ghost")) { style = FlyStyle.Fade; Tint = new Color(0.55f, 0.95f, 1f); }
        else if (prefabName.StartsWith("CursedSkull")) { style = FlyStyle.ZigZag; Tint = new Color(0.6f, 1f, 0.5f); }
        else if (prefabName.StartsWith("BloodOrb")) { style = FlyStyle.Pulse; Tint = new Color(1f, 0.35f, 0.4f); }
        else
        {
            style = FlyStyle.Wave;
            Tint = prefabName.StartsWith("Batyellow") ? new Color(1f, 0.85f, 0.3f)
                 : prefabName.StartsWith("Batt") ? new Color(1f, 0.45f, 0.8f)
                 : new Color(1f, 0.6f, 0.3f);
        }

        // Vẽ trước nhân vật + quầng sáng phía sau để nổi trên nền tối
        spriteRenderer.sortingOrder = 4;
        Sprite glow = NeonUI.GlowSprite();
        var go = new GameObject("Halo");
        go.transform.SetParent(spriteRenderer.transform, false);
        halo = go.AddComponent<SpriteRenderer>();
        halo.sprite = glow;
        halo.sortingLayerID = spriteRenderer.sortingLayerID;
        halo.sortingOrder = 3;
        ApplyLook();
    }

    private void ApplyLook()
    {
        if (halo != null && spriteRenderer.sprite != null)
        {
            // Theo tâm + cỡ khung hình hiện tại, giới hạn để khung có khoảng trống rộng không phình quầng
            Bounds b = spriteRenderer.sprite.bounds;
            Vector3 ls = spriteRenderer.transform.lossyScale;
            float scale = Mathf.Max(0.0001f, Mathf.Abs(ls.x));
            float width = Mathf.Min(Mathf.Max(b.size.x, b.size.y) * 1.2f, 2.4f / scale);
            float gw = halo.sprite.bounds.size.x;
            halo.transform.localScale = Vector3.one * (width / Mathf.Max(0.0001f, gw));
            Vector3 c = b.center;
            if (spriteRenderer.flipX) c.x = -c.x;
            halo.transform.localPosition = c;
            Color h = Tint;
            h.a = 0.55f * alpha;
            halo.color = h;
        }

        Color body = spriteRenderer.color;
        body.a = alpha;
        spriteRenderer.color = body;
    }

    // Lệch khỏi đường thẳng: bằng 0 lúc xuất phát và từ 85% quãng đường tới vạch -> không ảnh hưởng nhịp
    private Vector3 StyleOffset(float t)
    {
        float k = Mathf.Clamp01(t / 0.85f);
        float env = Mathf.Sin(k * Mathf.PI);

        switch (style)
        {
            case FlyStyle.Wave:
                return Vector3.up * (side * env * 0.55f * Mathf.Sin(k * Mathf.PI * 4f));
            case FlyStyle.ZigZag:
                return Vector3.up * (side * env * 0.75f * (Mathf.PingPong(k * 6f, 2f) - 1f));
            case FlyStyle.Fade:
                alpha = 1f - 0.75f * Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(t / 0.65f) * Mathf.PI) * 1.2f);
                return Vector3.up * (env * 0.4f);
            case FlyStyle.Pulse:
                float beat = bpm > 1f && getSongTime != null ? Mathf.Repeat(getSongTime() * bpm / 60f, 1f) : 1f;
                transform.localScale = baseScale * (1f + 0.22f * (1f - beat) * (1f - beat));
                return Vector3.zero;
        }
        return Vector3.zero;
    }

    // Animator có thể ghi đè màu -> áp sau
    private void LateUpdate()
    {
        if (!styled || spriteRenderer == null) return;

        // Vật phẩm đặc biệt không có clip Burst: phồng to rồi mờ
        if (Special != SpecialKind.None && currentState == EnemyState.Hit)
        {
            float k = Mathf.Clamp01((Time.time - hitAt) / 0.35f);
            transform.localScale = baseScale * (1f + 0.7f * k);
            alpha = 1f - k;
        }
        ApplyLook();
    }

    /// <summary>Bị lỡ: lao vào cắn nhân vật.</summary>
    public void MarkMissed()
    {
        if (currentState == EnemyState.Hit || getSongTime == null) return;
        alpha = 1f;
        currentState = EnemyState.ChasingPlayer;
        chaseStartTime = getSongTime();
        chaseDeadline = Time.time + 2f;      // an toàn: bài kết thúc, đồng hồ bài đứng lại vẫn tự huỷ
    }

    private void Update()
    {
        if (currentState == EnemyState.ChasingPlayer && chaseDeadline > 0f && Time.time > chaseDeadline)
        {
            Destroy(gameObject);
            return;
        }

        if (currentState == EnemyState.Hit)
            return;

        if (target == null || getSongTime == null)
        {
            Destroy(gameObject);
            return;
        }

        UpdateSpriteDirection();

        float songTime = getSongTime();

        switch (currentState)
        {
            case EnemyState.MovingToHitPoint:
                MoveToHitPoint(songTime);
                break;

            case EnemyState.WaitingAtHitPoint:
                WaitAtHitPoint(songTime);
                break;

            case EnemyState.ChasingPlayer:
                ChasePlayer(songTime);
                break;
        }
    }

    // =========================================
    // MOVE TO HIT POINT
    // =========================================

    private void MoveToHitPoint(float songTime)
    {
        if (hitPoint == null)
        {
            Destroy(gameObject);
            return;
        }

        float duration = hitTime - spawnTime;

        float t = duration <= 0f
            ? 1f
            : Mathf.Clamp01((songTime - spawnTime) / duration);

        transform.position = Vector3.Lerp(
            startPos,
            hitPoint.position,
            t
        );

        if (styled) transform.position += StyleOffset(t);

        if (songTime >= hitTime)
        {
            transform.position = hitPoint.position;
            alpha = 1f;

            currentState = EnemyState.WaitingAtHitPoint;
        }
    }

    // =========================================
    // WAIT FOR PLAYER INPUT
    // =========================================

    private void WaitAtHitPoint(float songTime)
    {
        if (hitPoint != null)
            transform.position = hitPoint.position;

        // Cho Player thêm thời gian để đánh đúng nhịp.
        if (songTime >= hitTime + hitGraceTime)
        {
            currentState = EnemyState.ChasingPlayer;
            chaseStartTime = songTime;
        }
    }

    // =========================================
    // CHASE PLAYER WHEN MISSED
    // =========================================

    private void ChasePlayer(float songTime)
    {
        Vector3 targetPosition = target.position;
        targetPosition.z = transform.position.z;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            chaseSpeed * Time.deltaTime
        );

        float distance = Vector2.Distance(
            transform.position,
            targetPosition
        );

        if (distance <= hitDistance)
        {
            TriggerPlayerHit();
            return;
        }

        // Tránh enemy tồn tại mãi nếu không đuổi kịp Player.
        if (songTime - chaseStartTime >= maxChaseDuration)
        {
            Destroy(gameObject);
        }
    }

    // =========================================
    // PLAYER GETS HIT
    // =========================================

    private void TriggerPlayerHit()
    {
        if (damageTriggered)
            return;

        damageTriggered = true;

        AnyEnemyHit?.Invoke(this);

        Destroy(gameObject);
    }

    // =========================================
    // ENEMY GETS HIT BY PLAYER
    // =========================================

    public void MarkHit()
    {
        if (currentState == EnemyState.Hit)
            return;

        currentState = EnemyState.Hit;

        hitAt = Time.time;
        AnyEnemyKilled?.Invoke(this);

        // Cho hiệu ứng đánh có một khoảng thời gian hiển thị (clip Burst 6 khung).
        alpha = 1f;
        Destroy(gameObject, styled ? 0.4f : 0.2f);
    }

    // =========================================
    // SPRITE DIRECTION
    // =========================================

    private void UpdateSpriteDirection()
    {
        if (!facePlayer || target == null || spriteRenderer == null)
            return;

        spriteRenderer.flipX =
            target.position.x < transform.position.x;
    }
}
