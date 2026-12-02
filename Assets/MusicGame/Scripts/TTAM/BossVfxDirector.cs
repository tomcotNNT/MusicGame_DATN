using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gắn VFX pixelfx.io (VfxLibrary) vào 4 màn, tự tạo khi vào scene Man1..Man4 – không sửa scene:
///   - Mỗi nốt trúng: vệt chém (sword-slash) tại thân boss. Perfect to, Great nhỏ. Màu theo màn.
///   - Mỗi 10 combo (chiêu kết): chùm tên lửa phép (arcane-missiles) bay vào boss.
///   - Hạ boss: boss loé sáng, tan thành hạt (blink-out) – Màn 1, 2, 4 (Màn 3 đã có tàu ngầm nổ).
///   - Màn 2: vòng phù chú (rune-circle) dưới chân phù thủy, mờ dần theo máu = "nghi thức" yếu đi;
///            máu ≤ 30%: lửa đầu lâu (necro-skulls) quanh boss. Hạ boss: cả hai tắt dần.
///   - Màn 3: đàn cá (fish-school) bơi ngang nửa trên + 2 con sứa (jellyfish) trôi lên, sau nốt, hơi mờ.
/// </summary>
public class BossVfxDirector : MonoBehaviour
{
    private static readonly Regex GameplayName = new Regex(@"^Man([1-4])$");
    private const int MaxSlashes = 6;
    private const float runeSize = 0.85f;     // bề rộng vòng phù chú Màn 2 so với cạnh nhỏ của thân boss

    private int level;
    private VfxLibrary lib;
    private ComboSystem combo;

    private Component boss;                 // Boss1Controller / BossController2 / SubmarineController / Boss4Controller
    private SpriteRenderer bossBody;
    private float findTimer;
    private bool defeated;

    private readonly List<SheetFx> slashes = new List<SheetFx>();
    private SheetFx rune, necro;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => SceneManager.sceneLoaded -= OnSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Match m = GameplayName.Match(scene.name);
        if (!m.Success || FindFirstObjectByType<BossVfxDirector>() != null) return;

        var go = new GameObject("BossVfxDirector (auto)");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<BossVfxDirector>().level = int.Parse(m.Groups[1].Value);
    }

    private void Start()
    {
        lib = VfxLibrary.Load();
        if (lib == null)
        {
            Debug.LogWarning("[BossVfx] Không tìm thấy Resources/VfxLibrary – bỏ qua VFX boss.");
            enabled = false;
            return;
        }

        combo = FindFirstObjectByType<ComboSystem>();
        if (level == 3) StartSeaAmbience();
    }

    private void OnEnable()
    {
        ComboSystem.ComboHit += OnHit;
        BossGate.Defeated += OnDefeated;
    }

    private void OnDisable()
    {
        ComboSystem.ComboHit -= OnHit;
        BossGate.Defeated -= OnDefeated;
    }

    // ------------------------------------------------------------------ boss
    private bool FindBoss()
    {
        if (boss != null && MaxHp() > 0) return true;

        findTimer -= Time.deltaTime;
        if (findTimer > 0f) return false;
        findTimer = 0.5f;

        boss = level switch
        {
            1 => FindLive<Boss1Controller>(b => b.MaxHp),
            2 => FindLive<BossController2>(b => b.MaxHp),
            3 => FindLive<SubmarineController>(b => b.MaxHp),
            _ => FindLive<Boss4Controller>(b => b.MaxHp),
        };
        if (boss == null) return false;

        // Ưu tiên SpriteRenderer trên chính object boss (tránh chọn nhầm hào quang / bóng con)
        bossBody = boss.GetComponent<SpriteRenderer>();
        if (bossBody == null)
        {
            float best = -1f;
            foreach (SpriteRenderer r in boss.GetComponentsInChildren<SpriteRenderer>())
            {
                float a = r.bounds.size.x * r.bounds.size.y;
                if (r.enabled && a > best) { best = a; bossBody = r; }
            }
        }
        return bossBody != null && MaxHp() > 0;
    }

    // Boss thật = bản có máu (phân thân Màn 2 không có máu)
    private static T FindLive<T>(System.Func<T, int> maxHp) where T : Component
    {
        foreach (T b in FindObjectsByType<T>(FindObjectsSortMode.None))
            if (maxHp(b) > 0) return b;
        return null;
    }

    private int MaxHp() => boss switch
    {
        Boss1Controller b => b.MaxHp,
        BossController2 b => b.MaxHp,
        SubmarineController b => b.MaxHp,
        Boss4Controller b => b.MaxHp,
        _ => 0,
    };

    private int CurrentHp() => boss switch
    {
        Boss1Controller b => b.CurrentHp,
        BossController2 b => b.CurrentHp,
        SubmarineController b => b.CurrentHp,
        Boss4Controller b => b.CurrentHp,
        _ => 0,
    };

    private float HpRatio() => MaxHp() > 0 ? Mathf.Clamp01(CurrentHp() / (float)MaxHp()) : 1f;

    private Bounds BossBounds() => bossBody.bounds;

    private bool BossVisible() => bossBody != null && bossBody.enabled && bossBody.gameObject.activeInHierarchy && bossBody.color.a > 0.2f;

    private Color LevelTint() => level switch
    {
        2 => new Color(1f, 0.72f, 1f),        // tím ma thuật
        4 => new Color(0.92f, 0.72f, 1f),     // tím pha lê
        _ => Color.white,                     // Màn 1 neon xanh, Màn 3 xanh nước: giữ màu gốc
    };

    // ------------------------------------------------------------------ đòn trúng + chiêu kết
    private void OnHit(int c)
    {
        if (defeated || !FindBoss() || !BossVisible()) return;

        slashes.RemoveAll(s => s == null);
        Bounds b = BossBounds();
        float w = Mathf.Max(b.size.x, b.size.y * 0.8f);

        bool perfect = combo != null && combo.LastGrade == ScoreSystem.ScoreGrade.Perfect;
        bool finisher = c > 0 && c % AttackPicker.FinisherEvery == 0;

        // Màn 3 (dưới biển, boss tàu ngầm): sóng nước thay vệt chém / tên lửa phép
        if (level == 3)
        {
            Vector3 wp = b.center + new Vector3(Random.Range(-0.2f, 0.2f) * b.size.x, Random.Range(-0.15f, 0.15f) * b.size.y, 0f);
            if (finisher)
                WaterSplashFx.Spawn(b.center, w * 0.8f, bossBody.sortingLayerName, bossBody.sortingOrder + 10, true, true);
            else if (WaterSplashFx.Alive < MaxSlashes)
                WaterSplashFx.Spawn(wp, w * 0.55f, bossBody.sortingLayerName, bossBody.sortingOrder + 10, perfect);
            return;
        }

        if (slashes.Count < MaxSlashes)
        {
            Vector3 p = b.center + new Vector3(Random.Range(-0.2f, 0.2f) * b.size.x, Random.Range(-0.2f, 0.25f) * b.size.y, 0f);
            SheetFx fx = SheetFx.Spawn(lib.swordSlash, p, w * (perfect ? 1.0f : 0.7f), false,
                                       bossBody.sortingLayerName, bossBody.sortingOrder + 10, LevelTint());
            if (fx != null)
            {
                fx.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
                if (Random.value < 0.5f) fx.Renderer.flipX = true;
                slashes.Add(fx);
            }
        }

        // Chiêu kết mỗi 10 combo: tên lửa bay từ trái vào, nổ đúng thân boss (điểm neo sheet = chỗ nổ)
        if (finisher)
            SheetFx.Spawn(lib.arcaneMissiles, b.center, w * 2.4f, false,
                          bossBody.sortingLayerName, bossBody.sortingOrder + 12, LevelTint());
    }

    // ------------------------------------------------------------------ hạ boss
    private void OnDefeated()
    {
        if (defeated) return;
        defeated = true;

        if (rune != null) rune.FadeOut(0.6f);
        if (necro != null) necro.FadeOut(0.6f);

        if (level == 3 || !FindBoss()) return;                     // Màn 3: tàu ngầm đã có chuỗi nổ riêng

        Bounds b = BossBounds();
        float h = Mathf.Max(b.size.y, b.size.x) * 1.7f;
        Sprite[] f = SheetFx.Frames(lib.blinkOut);
        float aspect = f != null && f.Length > 0 ? f[0].rect.width / f[0].rect.height : 1.26f;
        SheetFx.Spawn(lib.blinkOut, b.center, h * aspect, false,
                      bossBody.sortingLayerName, bossBody.sortingOrder + 15, LevelTint());
    }

    // ------------------------------------------------------------------ cập nhật Màn 2
    private void Update()
    {
        if (level != 2 || defeated || !FindBoss()) return;

        Bounds b = BossBounds();
        bool visible = BossVisible();
        float hp = HpRatio();

        // Vòng nghi thức dưới chân, đi theo boss (kể cả khi dịch chuyển), mờ dần theo máu
        // Cỡ theo thân boss (lấy cạnh nhỏ: sprite phù thủy có áo choàng rộng nên bề ngang bị phình)
        if (rune == null && lib.runeCircle != null)
            rune = SheetFx.Spawn(lib.runeCircle, Vector3.zero, Mathf.Min(b.size.x, b.size.y) * runeSize, true,
                                 bossBody.sortingLayerName, bossBody.sortingOrder - 1, Color.white);
        if (rune != null)
        {
            rune.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
            rune.SetAlpha(visible ? 0.3f + 0.7f * hp : 0f);
        }

        // Máu ≤ 30%: phù thủy dồn phép cuối – lửa đầu lâu quanh người
        if (hp <= 0.3f && necro == null && lib.necroSkulls != null)
            necro = SheetFx.Spawn(lib.necroSkulls, b.center, Mathf.Min(b.size.x, b.size.y) * 1.2f, true,
                                  bossBody.sortingLayerName, bossBody.sortingOrder - 2, Color.white);
        if (necro != null)
        {
            necro.transform.position = b.center;
            necro.SetAlpha(visible ? 0.85f : 0f);
        }
    }

    // ------------------------------------------------------------------ Màn 3: nền đáy biển
    private void StartSeaAmbience()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;

        // Lớp "Map" thứ tự 10: trên ảnh nền (Canvas nền, thứ tự 0), dưới nốt / boss / nhân vật
        for (int i = 0; i < 2; i++)
        {
            SheetFx fish = SheetFx.Spawn(lib.fishSchool, Vector3.zero, halfW * 0.38f, true, "Map", 10, new Color(1f, 1f, 1f, 0.55f));
            if (fish == null) break;
            var d = fish.gameObject.AddComponent<SeaDrift>();
            d.Setup(c, halfW, halfH, new Vector2(i == 0 ? 0.55f : 0.4f, 0f),
                    new Vector2(i == 0 ? -0.3f : 0.6f, i == 0 ? 0.55f : 0.78f));
        }

        for (int i = 0; i < 2; i++)
        {
            SheetFx jelly = SheetFx.Spawn(lib.jellyfish, Vector3.zero, halfH * 0.24f, true, "Map", 11, new Color(1f, 1f, 1f, 0.5f));
            if (jelly == null) break;
            var d = jelly.gameObject.AddComponent<SeaDrift>();
            d.Setup(c, halfW, halfH, new Vector2(0f, i == 0 ? 0.32f : 0.24f),
                    new Vector2(i == 0 ? -0.38f : 0.42f, i == 0 ? -0.4f : 0.2f));
        }
    }

    /// <summary>Trôi đều theo hướng, ra khỏi khung hình thì quay lại phía đối diện.</summary>
    private class SeaDrift : MonoBehaviour
    {
        private Vector3 center;
        private float halfW, halfH;
        private Vector2 vel;

        // start: vị trí theo tỉ lệ nửa khung (-1..1). vel: đơn vị thế giới / giây
        public void Setup(Vector3 camCenter, float hw, float hh, Vector2 velocity, Vector2 start)
        {
            center = camCenter; halfW = hw; halfH = hh; vel = velocity;
            transform.position = new Vector3(center.x + start.x * halfW, center.y + start.y * halfH, 0f);
        }

        private void Update()
        {
            Vector3 p = transform.position + (Vector3)(vel * Time.deltaTime);
            float marginX = halfW * 0.25f, marginY = halfH * 0.3f;
            if (vel.x > 0f && p.x > center.x + halfW + marginX) p.x = center.x - halfW - marginX;
            if (vel.y > 0f && p.y > center.y + halfH + marginY) p.y = center.y - halfH - marginY;
            p.x += Mathf.Sin(Time.time * 0.7f + GetInstanceID()) * 0.002f;
            transform.position = p;
        }
    }
}
