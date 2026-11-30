using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SubmarineController : MonoBehaviour
{
    [Header("Patrol (chạy qua lại liên tục)")]
    [SerializeField] private float leftX = -3f;
    [SerializeField] private float rightX = 3f;
    [Tooltip("Tốc độ chạy qua lại. Càng lớn tàu càng nhanh")]
    [SerializeField] private float patrolSpeed = 1.2f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("Bật nếu sprite tàu gốc đang quay mặt sang phải")]
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Bobbing")]
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Drop")]
    [SerializeField] private Transform dropPoint;   // vị trí thả (dưới bụng tàu)

    [Header("Animator")]
    [SerializeField] private Animator animator;
    [Tooltip("Tên trigger trong Animator Controller")]
    [SerializeField] private string dropTrigger = "Drop";
    [SerializeField] private string dieTrigger = "Die";
    [Tooltip("Huỷ tàu sau khi chạy xong animation Die (giây). 0 = không huỷ")]
    [SerializeField] private float destroyAfterDie = 0f;

    private int dropHash;
    private int dieHash;

    [Header("Shake khi thả")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private float shakeDuration = 0.12f;
    [SerializeField] private float shakeMagnitude = 0.12f;

    [Header("Boss HP")]
    [Tooltip("Image kiểu Filled (Image Type = Filled, Fill Method = Horizontal)")]
    [SerializeField] private Image hpFill;
    [SerializeField] private float hpSmoothSpeed = 8f;
    [Tooltip("Rung mạnh khi boss bị hạ")]
    [SerializeField] private float defeatShakeDuration = 0.6f;
    [SerializeField] private float defeatShakeMagnitude = 0.4f;

    [Serializable]
    public class SeaLayer
    {
        [Tooltip("Lớp nền dạng UI (Image) - Màn 3 dùng loại này")]
        public Graphic graphic;
        [Tooltip("Hoặc lớp nền dạng SpriteRenderer")]
        public SpriteRenderer sprite;
        [Tooltip("Màu nhân thêm lúc biển ô nhiễm (đầu màn). Hết ô nhiễm = trả về màu gốc của lớp")]
        public Color pollutedTint = new Color(0.45f, 0.5f, 0.35f, 1f);
    }

    [Header("Kết liễu Màn 3: tàu nổ, biển hồi sinh")]
    [Tooltip("Bật = tàu hết máu thì nổ liên tiếp, chìm xuống và biển chuyển từ đục sang trong")]
    [SerializeField] private bool explodeOnDefeat = true;
    [Tooltip("Các khung hình vụ nổ theo thứ tự (dùng nguyên ảnh, không cần cắt sprite)")]
    [SerializeField] private Texture2D[] explosionFrames;
    [SerializeField, Min(1f)] private float explosionFps = 14f;
    [Tooltip("Độ to của vụ nổ (1 = đúng kích thước ảnh với 100 pixel / đơn vị)")]
    [SerializeField, Min(0.1f)] private float explosionScale = 4f;
    [SerializeField, Min(1)] private int explosionBursts = 3;
    [SerializeField, Min(0f)] private float burstInterval = 0.22f;
    [Tooltip("Các vụ nổ rải ngẫu nhiên quanh thân tàu trong phạm vi này (đơn vị world)")]
    [SerializeField] private Vector2 burstSpread = new Vector2(1.2f, 0.5f);
    [Tooltip("Tàu chìm xuống bao xa (đơn vị world)")]
    [SerializeField, Min(0f)] private float sinkDistance = 3f;
    [SerializeField, Min(0.05f)] private float sinkTime = 1.6f;

    [Tooltip("Các lớp nền biển: đầu màn bị nhuộm đục, tàu nổ thì trả dần về màu gốc")]
    [SerializeField] private SeaLayer[] seaLayers;
    [Tooltip("Chờ bao lâu sau vụ nổ đầu tiên thì biển bắt đầu trong lại (giây)")]
    [SerializeField, Min(0f)] private float seaRestoreDelay = 0.4f;
    [SerializeField, Min(0.05f)] private float seaRestoreTime = 2.5f;

    private Color[] seaCleanColors;
    private Sprite[] explosionSprites;

    public static event Action AnyBossDefeated;

    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public bool IsDefeated { get; private set; }

    private float displayedFill = 1f;

    private float baseY;
    private float lastX;

    // Awake (không phải Start): spawner/countdown gọi InitHp ngay ở Start của nó, trước Start của tàu
    private void Awake()
    {
        baseY = transform.position.y;
        lastX = transform.position.x;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        dropHash = Animator.StringToHash(dropTrigger);
        dieHash = Animator.StringToHash(dieTrigger);

        if (cameraShake == null && Camera.main != null)
            cameraShake = Camera.main.GetComponent<CameraShake>();

        BuildExplosionSprites();
        PolluteSea();
    }

    private void Update()
    {
        UpdateHpBar();

        // Đã bị hạ: đứng yên cho animation Die tự chìm, không patrol/bobbing nữa
        if (IsDefeated)
            return;

        // 0..1 qua lại mượt (chậm ở hai đầu, nhanh ở giữa)
        float t = (Mathf.Sin(Time.time * patrolSpeed) + 1f) * 0.5f;

        Vector3 pos = transform.position;
        pos.x = Mathf.Lerp(leftX, rightX, t);
        pos.y = baseY + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = pos;

        // Quay mặt theo hướng đang chạy
        float dx = pos.x - lastX;
        if (spriteRenderer != null && Mathf.Abs(dx) > 0.0001f)
        {
            bool movingRight = dx > 0f;
            bool needFlip = spriteFacesRight ? !movingRight : movingRight;
            spriteRenderer.flipX = needFlip;
        }
        lastX = pos.x;
    }

    // =========================================
    // MÀN 3: BIỂN Ô NHIỄM -> TÀU NỔ -> BIỂN HỒI SINH
    // =========================================

    // Đầu màn: nhớ màu gốc (biển trong) rồi nhuộm đục
    private void PolluteSea()
    {
        if (!explodeOnDefeat || seaLayers == null)
            return;

        seaCleanColors = new Color[seaLayers.Length];

        for (int i = 0; i < seaLayers.Length; i++)
        {
            Color clean = GetSeaColor(seaLayers[i]);
            seaCleanColors[i] = clean;

            Color dirty = clean * seaLayers[i].pollutedTint;
            dirty.a = clean.a;
            SetSeaColor(seaLayers[i], dirty);
        }
    }

    private IEnumerator RestoreSea()
    {
        if (seaLayers == null || seaCleanColors == null)
            yield break;

        Color[] from = new Color[seaLayers.Length];
        for (int i = 0; i < seaLayers.Length; i++)
            from[i] = GetSeaColor(seaLayers[i]);

        float time = 0f;
        while (time < seaRestoreTime)
        {
            time += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / seaRestoreTime));

            for (int i = 0; i < seaLayers.Length; i++)
                SetSeaColor(seaLayers[i], Color.Lerp(from[i], seaCleanColors[i], k));

            yield return null;
        }
    }

    private static Color GetSeaColor(SeaLayer layer)
    {
        if (layer == null) return Color.white;
        if (layer.graphic != null) return layer.graphic.color;
        if (layer.sprite != null) return layer.sprite.color;
        return Color.white;
    }

    private static void SetSeaColor(SeaLayer layer, Color c)
    {
        if (layer == null) return;
        if (layer.graphic != null) layer.graphic.color = c;
        if (layer.sprite != null) layer.sprite.color = c;
    }

    // Dùng nguyên ảnh của từng khung nổ (ảnh gốc có thể bị cắt thành nhiều mảnh nhỏ)
    private void BuildExplosionSprites()
    {
        if (explosionFrames == null || explosionFrames.Length == 0)
            return;

        explosionSprites = new Sprite[explosionFrames.Length];

        for (int i = 0; i < explosionFrames.Length; i++)
        {
            Texture2D tex = explosionFrames[i];
            if (tex == null) continue;

            tex.filterMode = FilterMode.Point;   // giữ nét pixel khi phóng to
            explosionSprites[i] = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                                                new Vector2(0.5f, 0.5f), 100f);
        }
    }

    // Nổ liên tiếp quanh thân tàu -> biển trong dần -> tàu chìm và mờ đi
    private IEnumerator DefeatSequence()
    {
        Vector3 center = spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;

        for (int i = 0; i < explosionBursts; i++)
        {
            Vector3 offset = new Vector3(UnityEngine.Random.Range(-burstSpread.x, burstSpread.x),
                                         UnityEngine.Random.Range(-burstSpread.y, burstSpread.y), 0f);
            if (i == 0) offset = Vector3.zero;   // vụ đầu ngay giữa thân tàu

            StartCoroutine(PlayExplosion(center + offset, i == 0 ? 1f : 0.75f));

            if (cameraShake != null)
                cameraShake.Shake(0.25f, i == 0 ? defeatShakeMagnitude : defeatShakeMagnitude * 0.5f);

            if (i == 0)
                StartCoroutine(DelayThen(seaRestoreDelay, RestoreSea()));

            if (burstInterval > 0f)
                yield return new WaitForSeconds(burstInterval);
        }

        // Tàu chìm + mờ dần
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] from = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            from[i] = renderers[i].color;

        Vector3 start = transform.position;
        float time = 0f;
        while (time < sinkTime)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / sinkTime);

            transform.position = start + Vector3.down * (sinkDistance * k * k);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = from[i];
                c.a = from[i].a * (1f - k);
                renderers[i].color = c;
            }

            yield return null;
        }

        foreach (SpriteRenderer r in renderers)
            if (r != null) r.enabled = false;
    }

    private IEnumerator DelayThen(float delay, IEnumerator routine)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        yield return StartCoroutine(routine);
    }

    private IEnumerator PlayExplosion(Vector3 position, float sizeMul)
    {
        if (explosionSprites == null || explosionSprites.Length == 0)
            yield break;

        var go = new GameObject("SubExplosion (auto)");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * explosionScale * sizeMul;

        var sr = go.AddComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            sr.sortingLayerID = spriteRenderer.sortingLayerID;
            sr.sortingOrder = spriteRenderer.sortingOrder + 10;   // đè lên thân tàu
        }

        float frameTime = 1f / explosionFps;
        foreach (Sprite frame in explosionSprites)
        {
            if (frame == null) continue;
            sr.sprite = frame;
            yield return new WaitForSeconds(frameTime);
        }

        Destroy(go);
    }

    private void UpdateHpBar()
    {
        if (hpFill == null || MaxHp <= 0)
            return;

        float target = (float)CurrentHp / MaxHp;
        displayedFill = Mathf.MoveTowards(displayedFill, target, hpSmoothSpeed * Time.deltaTime);
        hpFill.fillAmount = displayedFill;
    }

    // Vị trí thả = vị trí tàu ngay lúc này (tàu đang chạy)
    public Vector3 GetDropPosition()
    {
        return dropPoint != null ? dropPoint.position : transform.position;
    }

    public void Shake()
    {
        PlayDrop();   // thả rác => chạy animation Drop

        if (cameraShake != null)
            cameraShake.Shake(shakeDuration, shakeMagnitude);
    }

    // Spawner gọi khi bắt đầu bài: máu tối đa = số nốt
    public void InitHp(int maxHp)
    {
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
        IsDefeated = false;
        displayedFill = 1f;

        if (hpFill != null)
            hpFill.fillAmount = 1f;

        // Bài mới: đưa Animator về trạng thái bình thường
        if (animator != null)
        {
            animator.ResetTrigger(dieHash);
            animator.ResetTrigger(dropHash);
            animator.Rebind();
            animator.Update(0f);
        }
    }

    public void TakeHit()
    {
        if (IsDefeated) return;

        CurrentHp = Mathf.Max(0, CurrentHp - 1);

        if (CurrentHp <= 0)
        {
            IsDefeated = true;

            if (animator != null)
            {
                animator.ResetTrigger(dropHash);   // tránh Drop chen vào lúc đang chết
                animator.SetTrigger(dieHash);
            }

            Shake();
            AnyBossDefeated?.Invoke();

            if (explodeOnDefeat)
                StartCoroutine(DefeatSequence());

            if (destroyAfterDie > 0f)
                Destroy(gameObject, destroyAfterDie);
        }
    }

    public void PlayDrop()
    {
        if (animator == null || IsDefeated) return;
        animator.SetTrigger(dropHash);
    }

    
}