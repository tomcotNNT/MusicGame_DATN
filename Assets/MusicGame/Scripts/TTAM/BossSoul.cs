using UnityEngine;

/// <summary>
/// Hồn boss: bản sao trong suốt của boss, tách khỏi xác bay lên, lơ lửng và "tung chiêu" ra nốt
/// cho tới hết bài. Không cần Animator -> dùng được với mọi bộ sprite.
/// Boss1Controller tự tạo khi boss hết máu (ô "Spawn Soul").
///   Bay lên : mờ dần hiện ra + để lại vệt bóng mờ (afterimage)
///   Lơ lửng : nhấp nhô + nhấp nháy nhẹ
///   Cast()  : phồng to + loé trắng mỗi lần thả nốt
///   Tan biến: khi bảng kết quả hiện ra (hoặc gọi Dissolve)
/// </summary>
public class BossSoul : MonoBehaviour
{
    private enum Phase { Rising, Floating, Dissolving }

    private SpriteRenderer sr;
    private Color tint;
    private float maxAlpha;
    private Vector3 startPos, floatPos, baseScale;
    private Vector3 handOffset;
    private float riseTime;
    private float bobAmplitude, bobSpeed;

    private Phase phase;
    private float t;            // thời gian trong phase hiện tại
    private float castPunch;    // 1 -> 0 sau mỗi lần Cast
    private float trailTimer;

    // Animation khung hình (tuỳ chọn): lơ lửng lặp + tung chiêu chạy 1 lần
    private Sprite[] idleFrames;
    private Sprite[] castFrames;
    private float frameTime = 0.1f;
    private float animClock;
    private float castClock = -1f;   // < 0 = không đang tung chiêu

    private const float TrailInterval = 0.07f;
    private const float TrailLife = 0.35f;
    private const float DissolveTime = 0.7f;

    /// <summary>Vị trí "tay" của hồn: nốt bay ra từ đây.</summary>
    public Vector3 HandPosition => transform.position + handOffset;

    public static BossSoul Create(SpriteRenderer source, Sprite spriteOverride, Vector3 startPos, float rise,
                                  float riseTime, Color tint, float alpha, Vector3 handOffset,
                                  float bobAmplitude, float bobSpeed, int sortingOffset)
    {
        var go = new GameObject("BossSoul (auto)");
        var soul = go.AddComponent<BossSoul>();
        soul.Setup(source, spriteOverride, startPos, rise, riseTime, tint, alpha, handOffset,
                   bobAmplitude, bobSpeed, sortingOffset);
        return soul;
    }

    private void Setup(SpriteRenderer source, Sprite spriteOverride, Vector3 start, float rise,
                       float riseDuration, Color soulTint, float alpha, Vector3 hand,
                       float bobAmp, float bobSpd, int sortingOffset)
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = spriteOverride != null ? spriteOverride : (source != null ? source.sprite : null);

        if (source != null)
        {
            sr.flipX = source.flipX;
            sr.flipY = source.flipY;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder + sortingOffset;
            sr.sharedMaterial = source.sharedMaterial;
            baseScale = source.transform.lossyScale;
        }
        else
        {
            baseScale = Vector3.one;
        }

        tint = soulTint;
        maxAlpha = Mathf.Clamp01(alpha);
        startPos = start;
        floatPos = start + Vector3.up * rise;
        riseTime = Mathf.Max(0.05f, riseDuration);
        handOffset = hand;
        bobAmplitude = bobAmp;
        bobSpeed = bobSpd;

        transform.position = startPos;
        transform.localScale = baseScale * 0.9f;
        SetColor(tint, 0f);

        phase = Phase.Rising;
        t = 0f;
    }

    /// <summary>Gán khung hình: idle lặp khi lơ lửng, cast chạy 1 lần mỗi khi tung chiêu.</summary>
    public void SetFrames(Sprite[] idle, Sprite[] cast, float fps)
    {
        idleFrames = idle != null && idle.Length > 0 ? idle : null;
        castFrames = cast != null && cast.Length > 0 ? cast : null;
        frameTime = 1f / Mathf.Max(1f, fps);
        animClock = 0f;
        castClock = -1f;

        if (idleFrames != null)
            sr.sprite = idleFrames[0];
    }

    /// <summary>Spawner thả nốt -> hồn "tung chiêu". heavy = phồng to hơn.</summary>
    public void Cast(bool heavy = false)
    {
        if (phase == Phase.Dissolving) return;
        castPunch = heavy ? 1.6f : 1f;

        if (castFrames != null)
            castClock = 0f;
    }

    private void UpdateFrames(float dt)
    {
        if (idleFrames == null) return;

        animClock += dt;

        if (castClock >= 0f)
        {
            castClock += dt;
            int ci = Mathf.FloorToInt(castClock / frameTime);
            if (ci < castFrames.Length)
            {
                sr.sprite = castFrames[ci];
                return;
            }
            castClock = -1f;
        }

        sr.sprite = idleFrames[Mathf.FloorToInt(animClock / frameTime) % idleFrames.Length];
    }

    /// <summary>Tan thành bóng mờ rồi tự huỷ.</summary>
    public void Dissolve()
    {
        if (phase == Phase.Dissolving) return;
        phase = Phase.Dissolving;
        t = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;   // dừng theo timeScale -> đứng yên khi Pause
        t += dt;

        // Bảng kết quả hiện ra -> tan biến cho màn hình sạch
        if (EndGameBase.ResultShowing && phase != Phase.Dissolving)
            Dissolve();

        UpdateFrames(dt);

        castPunch = Mathf.MoveTowards(castPunch, 0f, dt * 4f);
        float punchScale = 1f + 0.15f * castPunch;
        Color flashTint = Color.Lerp(tint, Color.white, 0.7f * Mathf.Clamp01(castPunch));

        switch (phase)
        {
            case Phase.Rising:
            {
                float k = Mathf.Clamp01(t / riseTime);
                float e = 1f - (1f - k) * (1f - k) * (1f - k);   // ease-out mạnh: bứt ra rồi chậm lại

                transform.position = Vector3.LerpUnclamped(startPos, floatPos, e);
                transform.localScale = baseScale * Mathf.Lerp(0.9f, 1f, e) * punchScale;
                SetColor(flashTint, maxAlpha * Mathf.SmoothStep(0f, 1f, k * 1.6f));

                // Vệt bóng mờ khi đang bay lên
                trailTimer -= dt;
                if (trailTimer <= 0f)
                {
                    trailTimer = TrailInterval;
                    SpawnAfterimage(maxAlpha * 0.45f);
                }

                if (k >= 1f)
                {
                    phase = Phase.Floating;
                    t = 0f;
                }
                break;
            }

            case Phase.Floating:
            {
                float bob = Mathf.Sin(t * bobSpeed) * bobAmplitude;
                transform.position = floatPos + Vector3.up * bob;
                transform.localScale = baseScale * punchScale;

                // Nhấp nháy nhẹ như ma
                float flicker = 0.82f + 0.18f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.1f + 1f);
                SetColor(flashTint, maxAlpha * flicker);
                break;
            }

            case Phase.Dissolving:
            {
                float k = Mathf.Clamp01(t / DissolveTime);
                transform.position += Vector3.up * dt * 1.2f;
                transform.localScale = baseScale * Mathf.Lerp(1f, 1.35f, k);
                SetColor(Color.Lerp(tint, Color.white, k * 0.5f), maxAlpha * (1f - k));

                trailTimer -= dt;
                if (trailTimer <= 0f && k < 0.7f)
                {
                    trailTimer = TrailInterval;
                    SpawnAfterimage(maxAlpha * 0.3f * (1f - k));
                }

                if (k >= 1f)
                    Destroy(gameObject);
                break;
            }
        }
    }

    private void SetColor(Color c, float a)
    {
        c.a = a;
        sr.color = c;
    }

    // Bóng mờ đứng yên tại chỗ rồi mờ dần
    private void SpawnAfterimage(float alpha)
    {
        if (sr.sprite == null || alpha <= 0.01f) return;

        var go = new GameObject("SoulTrail");
        go.transform.SetPositionAndRotation(transform.position, transform.rotation);
        go.transform.localScale = transform.localScale;

        var trail = go.AddComponent<SpriteRenderer>();
        trail.sprite = sr.sprite;
        trail.flipX = sr.flipX;
        trail.flipY = sr.flipY;
        trail.sortingLayerID = sr.sortingLayerID;
        trail.sortingOrder = sr.sortingOrder - 1;
        trail.sharedMaterial = sr.sharedMaterial;

        go.AddComponent<SoulAfterimage>().Init(tint, alpha, TrailLife);
    }
}

/// <summary>Bóng mờ của hồn boss: mờ dần rồi tự huỷ.</summary>
public class SoulAfterimage : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color color;
    private float startAlpha, life, t;

    public void Init(Color c, float alpha, float lifetime)
    {
        sr = GetComponent<SpriteRenderer>();
        color = c;
        startAlpha = alpha;
        life = Mathf.Max(0.05f, lifetime);
        Apply(startAlpha);
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / life);
        Apply(startAlpha * (1f - k));

        if (k >= 1f)
            Destroy(gameObject);
    }

    private void Apply(float a)
    {
        if (sr == null) return;
        Color c = color;
        c.a = a;
        sr.color = c;
    }
}
