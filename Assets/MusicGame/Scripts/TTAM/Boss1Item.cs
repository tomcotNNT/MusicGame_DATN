using System;
using UnityEngine;

/// <summary>
/// Item màn 1 (Boss1RhythmSpawner). Bay giống FallingItem.
/// - Bấm trúng: sinh VFX tại chỗ rồi huỷ item.
/// - Miss: spawner Destroy luôn.
/// </summary>
public class Boss1Item : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 targetPos;
    private float spawnTime;
    private Func<float> songTime;

    [Tooltip("Càng lớn item càng sớm trượt về đúng làn (1 = chéo thẳng)")]
    [SerializeField] private float xSnapPower = 2f;

    [Header("Hit VFX")]
    [Tooltip("Prefab VFX sinh ra tại vị trí item khi bấm trúng (particle / sprite anim)")]
    [SerializeField] private GameObject hitVfxPrefab;
    [SerializeField] private Vector3 vfxOffset = Vector3.zero;
    [Tooltip("Huỷ VFX sau bao nhiêu giây (đặt bằng độ dài hiệu ứng)")]
    [SerializeField] private float vfxLifetime = 1f;

    [Header("Âm thanh (tuỳ chọn)")]
    [Tooltip("Tiếng khi người chơi đánh trúng item này")]
    [SerializeField] private AudioClip collectClip;
    [SerializeField, Range(0f, 1f)] private float collectVolume = 1f;

    [Header("Nốt nhạc bay lên khi trúng (âm thanh được giải phóng)")]
    [Tooltip("Ảnh nốt nhạc. Phần tử đầu tiên chỉ dùng cho Perfect (nốt vàng). Để trống = tắt hiệu ứng")]
    [SerializeField] private Sprite[] riseNoteSprites;
    [Tooltip("Số nốt bay lên khi Perfect / khi Great")]
    [SerializeField, Min(0)] private int perfectNoteCount = 3;
    [SerializeField, Min(0)] private int greatNoteCount = 1;
    [Tooltip("Bề rộng mỗi nốt so với bề rộng món đồ")]
    [SerializeField, Range(0.1f, 2f)] private float noteSizeRatio = 0.55f;
    [Tooltip("Bay cao bao nhiêu (so với bề rộng món đồ) và trong bao lâu (giây)")]
    [SerializeField, Min(0f)] private float noteRiseRatio = 1.8f;
    [SerializeField, Min(0.1f)] private float noteRiseTime = 0.8f;

    public bool IsLeft { get; private set; }
    public float HitTime { get; private set; }

    /// <summary>true = đã bị đánh trúng.</summary>
    public bool IsHit { get; private set; }

    private void Update()
    {
        if (songTime == null || IsHit) return;

        float t = Mathf.Clamp01(Mathf.InverseLerp(spawnTime, HitTime, songTime()));

        // Trục Y: rơi nhanh dần cho cảm giác trọng lực
        float ky = t * t * 0.5f + t * 0.5f;

        // Trục X: trượt về làn sớm hơn (ease-out)
        float kx = 1f - Mathf.Pow(1f - t, xSnapPower);

        Vector3 p;
        p.x = Mathf.Lerp(startPos.x, targetPos.x, kx);
        p.y = Mathf.Lerp(startPos.y, targetPos.y, ky);
        p.z = Mathf.Lerp(startPos.z, targetPos.z, ky);

        transform.position = p;
    }

    public void Init(bool isLeft, Vector3 start, Vector3 target,
                     float spawnTime, float hitTime, Func<float> songTime)
    {
        IsLeft = isLeft;
        startPos = start;
        targetPos = target;
        this.spawnTime = spawnTime;
        HitTime = hitTime;
        this.songTime = songTime;
        IsHit = false;

        transform.position = start;
    }

    // Spawner gọi khi bấm trúng: âm thanh + VFX, rồi huỷ item
    public void PlayHit() => PlayHit(false);

    /// <param name="perfect">Perfect: nhiều nốt hơn, có nốt vàng</param>
    public void PlayHit(bool perfect)
    {
        if (IsHit) return;
        IsHit = true;

        SpawnRiseNotes(perfect);

        GameplaySfx.Play(collectClip, collectVolume);

        if (hitVfxPrefab != null)
        {
            GameObject vfx = Instantiate(hitVfxPrefab, transform.position + vfxOffset, Quaternion.identity);
            if (vfxLifetime > 0f)
                Destroy(vfx, vfxLifetime);
        }

        Destroy(gameObject);
    }

    private void SpawnRiseNotes(bool perfect)
    {
        if (riseNoteSprites == null || riseNoteSprites.Length == 0) return;

        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        float itemWidth = body != null ? Mathf.Max(0.2f, body.bounds.size.x) : 1f;

        // Nốt vàng (phần tử 0) dành cho Perfect; Great chỉ dùng các nốt còn lại
        Sprite[] pool = riseNoteSprites;
        if (!perfect && riseNoteSprites.Length > 1)
        {
            pool = new Sprite[riseNoteSprites.Length - 1];
            System.Array.Copy(riseNoteSprites, 1, pool, 0, pool.Length);
        }

        NoteRiseVfx.Spawn(pool, perfect ? perfectNoteCount : greatNoteCount, transform.position,
                          itemWidth * noteSizeRatio, itemWidth * noteRiseRatio, noteRiseTime, body,
                          perfect ? riseNoteSprites[0] : null);
    }

    // Sai lệch (giây) giữa thời điểm hiện tại và thời điểm nốt
    public float TimingError()
    {
        return songTime == null ? float.MaxValue : Mathf.Abs(songTime() - HitTime);
    }

    public float Now()
    {
        return songTime == null ? 0f : songTime();
    }
}
