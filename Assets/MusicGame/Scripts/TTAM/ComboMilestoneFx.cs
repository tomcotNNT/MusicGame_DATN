using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng mốc combo dùng chung Màn 1–4, tự tạo khi vào scene "Man1".."Man4" (không cần kéo thả).
///   - HÌNH hạt theo màn (gắn cốt truyện): 1 nốt nhạc · 2 tàn nến/khói · 3 bong bóng · 4 mảnh pha lê.
///   - MÀU theo nhân vật: Ramona xanh ngọc · Knives Chau hồng tím · Stephen đỏ cam.
/// Bộ đếm "x12 COMBO" riêng (hiện từ combo 2, màu nhân vật) thay chữ combo cũ của scene.
/// Mốc: 5 nhẹ · 10 vừa + viền sáng · từ 15 cứ mỗi 5 combo: mạnh, giống nhau, viền loé theo mỗi nốt trúng ·
///      mất combo khi ≥ 5: "COMBO BREAK" xám, mảnh vỡ rơi, tắt viền.
/// Chỉ vẽ ở mép màn hình, góc combo và nửa trên màn hình – không che nốt / vòng tròn bấm. Không chặn bấm.
/// </summary>
public class ComboMilestoneFx : MonoBehaviour
{
    private const int CanvasOrder = 475;          // trên HUD (470), dưới HUD sao (480), bảng kết quả (490), Pause (500)
    private const int MaxParticles = 70;
    private static readonly Regex GameplayName = new Regex(@"^(?:Man([1-4])|Practice)$");

    private enum Motif { Note = 1, Ember = 2, Bubble = 3, Crystal = 4 }

    private Motif motif;
    private Color tint;
    private TMP_FontAsset font;
    private RectTransform root;
    private ComboSystem combo;

    private readonly Image[] edges = new Image[4];
    private float glowLevel;                     // độ sáng nền của viền (0 = tắt)
    private float flash;                         // loé thêm (giảm dần)
    private Color flashColor;
    private bool pulseOnHit;

    private class Particle
    {
        public RectTransform rt; public Image img;
        public Vector2 pos, vel; public float life, age, spin, size, grow, gravity, wobble;
        public bool alive;
    }
    private readonly List<Particle> pool = new List<Particle>();

    private static Sprite noteSprite, emberSprite, bubbleSprite, crystalSprite, dotSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        noteSprite = emberSprite = bubbleSprite = crystalSprite = dotSprite = puffSprite = null;
        edgeCache.Clear();
        ComboSystem.ExternalCounter = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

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
        if (!m.Success || FindFirstObjectByType<ComboMilestoneFx>() != null) return;

        var go = new GameObject("ComboMilestoneFx (auto)");
        SceneManager.MoveGameObjectToScene(go, scene);
        var fx = go.AddComponent<ComboMilestoneFx>();
        fx.motif = m.Groups[1].Success ? (Motif)int.Parse(m.Groups[1].Value) : Motif.Note;   // Practice: nốt nhạc
    }

    // ------------------------------------------------------------------ dựng
    private void Start()
    {
        combo = FindFirstObjectByType<ComboSystem>();
        tint = ResolveCharacterColor();
        font = NeonUI.FindGameFont();

        NeonUI.MakeCanvas(gameObject, CanvasOrder);
        GetComponent<GraphicRaycaster>().enabled = false;          // không chặn bấm
        root = (RectTransform)transform;

        BuildEdges();
        for (int i = 0; i < MaxParticles; i++) pool.Add(NewParticle());
        BuildCounter();
        ComboSystem.ExternalCounter = true;                          // ẩn chữ combo cũ của scene

        // Lớp pháo hoa thắng màn: vẽ TRÊN bảng kết quả (490), dưới menu Pause (500)
        var layer = new GameObject("Celebration", typeof(RectTransform));
        layer.transform.SetParent(root, false);
        NeonUI.Stretch((RectTransform)layer.transform);
        Canvas lc = layer.AddComponent<Canvas>();
        lc.overrideSorting = true;
        lc.sortingOrder = 495;
        celebLayer = (RectTransform)layer.transform;
        for (int i = 0; i < 90; i++) celebPool.Add(NewParticle(celebLayer));
    }

    private void OnDestroy()
    {
        ComboSystem.ExternalCounter = false;
    }

    private void OnEnable()
    {
        ComboSystem.ComboHit += OnHit;
        ComboSystem.ComboBroken += OnBroken;
        RhythmEvents.NoteMissed += OnNoteMissed;
        EndGameBase.ResultStarsShown += OnResult;
    }

    private void OnDisable()
    {
        ComboSystem.ComboHit -= OnHit;
        ComboSystem.ComboBroken -= OnBroken;
        RhythmEvents.NoteMissed -= OnNoteMissed;
        EndGameBase.ResultStarsShown -= OnResult;
    }

    // ------------------------------------------------------------------ trượt nốt: làn khói nhỏ tại chỗ nốt biến mất
    private void OnNoteMissed(Vector3 world, bool isLeft)
    {
        if (root == null || motif == Motif.Crystal) return;          // Màn 4 đã có Medusa phát nổ khi trượt
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 screen = cam.WorldToScreenPoint(world);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 at)) return;

        Color smoke = new Color(0.78f, 0.78f, 0.84f, 0.85f);
        for (int i = 0; i < 7; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            Emit(PuffSprite(), smoke, at + dir * 14f, dir * Random.Range(40f, 90f) + Vector2.up * Random.Range(30f, 70f),
                 Random.Range(22f, 34f), Random.Range(0.4f, 0.55f), -20f, 0f, 0.9f, 0f);
        }
    }

    // ------------------------------------------------------------------ thắng màn: pháo hoa theo số sao, màu nhân vật
    private RectTransform celebLayer;
    private readonly List<Particle> celebPool = new List<Particle>();
    private static readonly Color Gold = new Color32(255, 214, 64, 255);

    private void OnResult(int stars)
    {
        if (root == null || stars <= 0) return;
        glowLevel = 0f; pulseOnHit = false; HideCounter();
        StartCoroutine(Celebrate(stars));
    }

    private System.Collections.IEnumerator Celebrate(int stars)
    {
        yield return new WaitForSeconds(0.9f);                        // đợi bảng kết quả bật ra

        float w = root.rect.width, h = root.rect.height;
        int bursts = stars >= 3 ? 8 : stars == 2 ? 5 : 3;
        Color[] colors = { tint, Gold, Color.white };

        for (int b = 0; b < bursts; b++)
        {
            // Nổ ở hai bên và phía trên bảng kết quả (bảng nằm giữa)
            float side = b % 2 == 0 ? -1f : 1f;
            Vector2 at = new Vector2(side * Random.Range(0.28f, 0.44f) * w, Random.Range(0.0f, 0.38f) * h);
            if (b % 3 == 2) at = new Vector2(Random.Range(-0.2f, 0.2f) * w, Random.Range(0.36f, 0.44f) * h);
            Firework(at, colors[b % colors.Length]);
            yield return new WaitForSeconds(stars >= 3 ? 0.28f : 0.4f);
        }

        if (stars >= 3) ConfettiRain(36);
    }

    private void Firework(Vector2 at, Color c)
    {
        const int n = 22;
        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)n) * Mathf.PI * 2f + Random.Range(-0.08f, 0.08f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Sprite s = i % 3 == 0 ? MotifSprite() : DotSprite();
            float size = i % 3 == 0 ? Random.Range(22f, 30f) : Random.Range(9f, 14f);
            Emit(s, c, at, dir * Random.Range(380f, 520f), size, Random.Range(0.9f, 1.2f), 420f, Random.Range(-120f, 120f), 0f, 0f, celebPool);
        }
        Flash(c, 0.35f);
    }

    private void ConfettiRain(int count)
    {
        float w = root.rect.width, h = root.rect.height;
        Color[] colors = { tint, Gold, Color.white };
        for (int i = 0; i < count; i++)
        {
            Vector2 at = new Vector2(Random.Range(-0.48f, 0.48f) * w, h * 0.5f + Random.Range(10f, 220f));
            Emit(i % 2 == 0 ? MotifSprite() : DotSprite(), colors[i % colors.Length], at,
                 new Vector2(Random.Range(-60f, 60f), -Random.Range(180f, 320f)), Random.Range(14f, 26f),
                 Random.Range(2.2f, 3.0f), 0f, Random.Range(-200f, 200f), 0f, 22f, celebPool);
        }
    }

    // Màu theo nhân vật đang chơi (tên GameObject nhân vật hoặc tên đã chọn ở Select Char; không khớp thì theo thứ tự)
    private static Color ResolveCharacterColor()
    {
        string key = SelectedLevelData.CharacterName ?? "";
        var sel = FindFirstObjectByType<GameplayCharacterSelector>();
        if (sel != null && sel.ActiveCharacter != null) key += " " + sel.ActiveCharacter.name;
        key = key.ToLowerInvariant();

        if (key.Contains("ramona")) return Ramona;
        if (key.Contains("chau") || key.Contains("knive")) return Knives;
        if (key.Contains("stephen")) return Stephen;

        int idx = sel != null && sel.ActiveIndex >= 0 ? sel.ActiveIndex : SelectedLevelData.CharacterIndex;
        return idx == 1 ? Knives : idx == 2 ? Stephen : Ramona;
    }

    private static readonly Color Ramona = new Color32(64, 232, 220, 255);   // xanh ngọc
    private static readonly Color Knives = new Color32(255, 92, 200, 255);   // hồng tím
    private static readonly Color Stephen = new Color32(255, 128, 48, 255);  // đỏ cam
    private static readonly Color BreakGrey = new Color32(170, 170, 185, 255);

    private void BuildEdges()
    {
        // 0 trái, 1 phải, 2 trên, 3 dưới. Ảnh gradient: sáng sát mép, trong suốt dần vào trong
        Vector2[] min = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, 0) };
        Vector2[] max = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0) };
        Vector2[] pivot = { new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 1), new Vector2(0.5f, 0) };
        Vector2[] size = { new Vector2(110, 0), new Vector2(110, 0), new Vector2(0, 90), new Vector2(0, 90) };

        for (int i = 0; i < 4; i++)
        {
            Image img = NeonUI.Img("Edge" + i, root, EdgeSprite(i >= 2, i == 1 || i == 3), Color.clear, Vector2.zero, false);
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = min[i];
            rt.anchorMax = max[i];
            rt.pivot = pivot[i];
            rt.sizeDelta = size[i];
            rt.anchoredPosition = Vector2.zero;
            edges[i] = img;
        }
    }

    // ------------------------------------------------------------------ sự kiện combo
    // Mốc: 5 nhẹ · 10 vừa (bật viền) · từ 15, cứ mỗi 5 combo: mạnh, giống nhau (viền loé theo mỗi nốt trúng)
    private const int FirstMilestone = 5;
    private const int ShowCounterFrom = 2;

    private void OnHit(int c)
    {
        if (root == null) return;

        ShowCounter(c);

        if (pulseOnHit) Flash(tint, 0.3f);

        if (c == 5) Milestone("COMBO 5!", 10, 0.85f, 0.25f);
        else if (c == 10) { Milestone("COMBO 10!", 16, 1f, 0.35f); glowLevel = Mathf.Max(glowLevel, 0.18f); }
        else if (c >= 15 && c % 5 == 0) { Milestone("COMBO " + c + "!", 20, 1.1f, 0.4f); glowLevel = 0.26f; pulseOnHit = true; }
    }

    private void OnBroken(int lost)
    {
        if (root == null) return;

        HideCounter();
        if (lost < FirstMilestone) return;

        glowLevel = 0f;
        pulseOnHit = false;
        Flash(BreakGrey, 0.5f);

        Vector2 at = AnchorPos();
        PopText("COMBO BREAK", at + new Vector2(0, 70), BreakGrey, 0.9f);
        for (int i = 0; i < 12; i++)
            Emit(DotSprite(), BreakGrey, at, Random.insideUnitCircle * 260f + Vector2.up * 120f,
                 Random.Range(10f, 18f), 0.7f, 900f, Random.Range(-360f, 360f), 0f, 0f);
    }

    private void Milestone(string text, int count, float scale, float flashAmount)
    {
        Vector2 at = AnchorPos();
        PopText(text, at + new Vector2(0, 120), tint, scale);
        Burst(at, count);
        Flash(tint, flashAmount);
    }

    // Vị trí bộ đếm combo: chỗ chữ combo cũ của scene nếu nằm gọn trong màn hình,
    // không thì giữa, ngay dưới thanh HUD trên cùng. Tính 1 lần cho cả màn.
    private Vector2? anchorCache;

    private Vector2 AnchorPos()
    {
        if (anchorCache.HasValue) return anchorCache.Value;

        float h = root.rect.height, w = root.rect.width;
        Vector2 pos = new Vector2(0f, h * 0.5f - 300f);

        RectTransform a = combo != null ? combo.ComboAnchor : null;
        if (a != null)
        {
            Canvas c = a.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, a.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local) &&
                Mathf.Abs(local.x) < w * 0.5f - 220f && local.y < h * 0.5f - 230f && local.y > 0f)
                pos = local;
        }

        anchorCache = pos;
        return pos;
    }

    // ------------------------------------------------------------------ bộ đếm combo (thay chữ combo cũ của scene)
    private TMP_Text counterNumber, counterLabel;
    private float counterAge = 99f;
    private const float CounterHideAfter = 2.5f;

    private void BuildCounter()
    {
        Vector2 at = AnchorPos();
        counterNumber = NeonUI.Text("ComboNumber", root, "", 96f, tint, at, new Vector2(500, 120), font, 0.3f);
        counterLabel = NeonUI.Text("ComboLabel", root, "COMBO", 40f, Color.white, at + new Vector2(0, -78), new Vector2(400, 60), font, 0.3f);
        counterNumber.gameObject.SetActive(false);
        counterLabel.gameObject.SetActive(false);
    }

    private void ShowCounter(int c)
    {
        if (counterNumber == null || c < ShowCounterFrom) return;

        counterNumber.text = "x" + c;
        counterNumber.color = tint;
        counterNumber.gameObject.SetActive(true);
        counterLabel.gameObject.SetActive(true);
        counterAge = 0f;
    }

    private void HideCounter()
    {
        counterAge = 99f;
        if (counterNumber != null) counterNumber.gameObject.SetActive(false);
        if (counterLabel != null) counterLabel.gameObject.SetActive(false);
    }

    private void UpdateCounter(float dt)
    {
        if (counterNumber == null || !counterNumber.gameObject.activeSelf) return;

        counterAge += dt;
        if (counterAge > CounterHideAfter) { HideCounter(); return; }

        // Bật to khi vừa trúng rồi về cỡ thường
        float k = Mathf.Clamp01(counterAge / 0.18f);
        counterNumber.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, 1f - (1f - k) * (1f - k));
    }

    // ------------------------------------------------------------------ hiệu ứng
    private void Flash(Color c, float amount)
    {
        flashColor = c;
        flash = Mathf.Max(flash, amount);
    }

    private void PopText(string s, Vector2 pos, Color c, float scale)
    {
        TMP_Text t = NeonUI.Text("Pop", root, s, 64f * scale, c, pos, new Vector2(900, 120), font, 0.25f);
        StartCoroutine(PopRoutine(t, pos));
    }

    private System.Collections.IEnumerator PopRoutine(TMP_Text t, Vector2 pos)
    {
        const float dur = 0.9f;
        float age = 0f;
        Color c = t.color;
        while (age < dur && t != null)
        {
            age += Time.deltaTime;
            float k = age / dur;
            float s = k < 0.15f ? Mathf.Lerp(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
            t.rectTransform.localScale = Vector3.one * s;
            t.rectTransform.anchoredPosition = pos + Vector2.up * 40f * k;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            t.color = c;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    private void Burst(Vector2 at, int count)
    {
        Sprite s = MotifSprite();
        for (int i = 0; i < count; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            switch (motif)
            {
                case Motif.Note:      // nốt nhạc toả ra rồi bay lên
                    Emit(s, tint, at, dir * Random.Range(160f, 320f) + Vector2.up * 140f, Random.Range(26f, 40f), Random.Range(0.8f, 1.1f), -60f, Random.Range(-60f, 60f), 0f, 18f);
                    break;
                case Motif.Ember:     // tàn nến bốc lên, to dần như khói
                    Emit(s, tint, at + dir * 20f, dir * Random.Range(60f, 140f) + Vector2.up * Random.Range(120f, 220f), Random.Range(16f, 28f), Random.Range(0.9f, 1.3f), -40f, Random.Range(-30f, 30f), 0.8f, 30f);
                    break;
                case Motif.Bubble:    // bong bóng nổi lên, lắc lư
                    Emit(s, tint, at + dir * 30f, dir * Random.Range(40f, 120f) + Vector2.up * Random.Range(160f, 260f), Random.Range(18f, 34f), Random.Range(1.0f, 1.4f), -30f, 0f, 0.15f, 45f);
                    break;
                default:              // mảnh pha lê bắn ra rồi rơi
                    Emit(s, tint, at, dir * Random.Range(220f, 420f) + Vector2.up * 160f, Random.Range(18f, 30f), Random.Range(0.7f, 1.0f), 800f, Random.Range(-540f, 540f), 0f, 0f);
                    break;
            }
        }
    }

    private void Emit(Sprite s, Color c, Vector2 pos, Vector2 vel, float size, float life, float gravity, float spin, float grow, float wobble,
                      List<Particle> from = null)
    {
        Particle p = null;
        foreach (Particle q in from ?? pool) if (!q.alive) { p = q; break; }
        if (p == null) return;                       // đủ hạt rồi: bỏ qua, không tạo thêm

        p.alive = true; p.age = 0f; p.life = life; p.pos = pos; p.vel = vel; p.size = size;
        p.gravity = gravity; p.spin = spin; p.grow = grow; p.wobble = wobble;
        p.img.sprite = s;
        p.img.color = c;
        p.rt.sizeDelta = new Vector2(size, size);
        p.rt.anchoredPosition = pos;
        p.rt.localRotation = Quaternion.identity;
        p.rt.gameObject.SetActive(true);
    }

    private Particle NewParticle(Transform parent = null)
    {
        Image img = NeonUI.Img("P", parent != null ? parent : root, null, Color.white, Vector2.one * 20f, false);
        img.raycastTarget = false;
        img.gameObject.SetActive(false);
        return new Particle { rt = img.rectTransform, img = img };
    }

    private void Update()
    {
        if (root == null) return;
        float dt = Time.deltaTime;
        UpdateCounter(dt);

        // Viền: sáng nền (thở nhẹ) + loé
        flash = Mathf.Max(0f, flash - dt * 1.8f);
        float breathe = glowLevel > 0f ? glowLevel * (0.8f + 0.2f * Mathf.Sin(Time.time * 4f)) : 0f;
        Color baseC = tint; baseC.a = breathe;
        Color fl = flashColor; fl.a = flash;
        Color edge = baseC.a >= fl.a ? baseC : fl;
        edge.a = Mathf.Clamp01(Mathf.Max(baseC.a, fl.a));
        foreach (Image e in edges) if (e != null) e.color = edge;

        // Hạt
        StepParticles(pool, dt);
        StepParticles(celebPool, dt);
    }

    private static void StepParticles(List<Particle> list, float dt)
    {
        foreach (Particle p in list)
        {
            if (!p.alive) continue;
            p.age += dt;
            if (p.age >= p.life) { p.alive = false; p.rt.gameObject.SetActive(false); continue; }

            float k = p.age / p.life;
            p.vel.y -= p.gravity * dt;
            p.vel *= 1f - 0.9f * dt;                    // cản không khí
            p.pos += p.vel * dt;
            Vector2 shown = p.pos + new Vector2(Mathf.Sin(p.age * 6f) * p.wobble, 0f);
            p.rt.anchoredPosition = shown;
            p.rt.localRotation = Quaternion.Euler(0, 0, p.spin * p.age);
            float s = p.size * (1f + p.grow * k) * (k < 0.1f ? k / 0.1f : 1f);
            p.rt.sizeDelta = new Vector2(s, s);
            Color c = p.img.color; c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f; p.img.color = c;
        }
    }

    // ------------------------------------------------------------------ sprite vẽ bằng code (trắng -> nhuộm màu)
    private Sprite MotifSprite()
    {
        switch (motif)
        {
            case Motif.Note: return noteSprite != null ? noteSprite : noteSprite = FromRows(new[]
            {
                "....######",
                "....######",
                "....#....#",
                "....#....#",
                "....#....#",
                "....#....#",
                "..###..###",
                ".####.####",
                ".####.####",
                "..##...##.",
            });
            case Motif.Ember: return emberSprite != null ? emberSprite : emberSprite = FromRows(new[]
            {
                "....#....",
                "...###...",
                "..#####..",
                ".#######.",
                "#########",
                ".#######.",
                "..#####..",
                "...###...",
                "....#....",
            });
            case Motif.Bubble: return bubbleSprite != null ? bubbleSprite : bubbleSprite = FromRows(new[]
            {
                "...####...",
                "..#....#..",
                ".#..##..#.",
                "#..#.....#",
                "#........#",
                "#........#",
                "#........#",
                ".#......#.",
                "..#....#..",
                "...####...",
            });
            default: return crystalSprite != null ? crystalSprite : crystalSprite = FromRows(new[]
            {
                "...#...",
                "..###..",
                "..###..",
                ".#####.",
                ".#####.",
                "#######",
                ".#####.",
                "..###..",
                "...#...",
            });
        }
    }

    private static Sprite puffSprite;

    private static Sprite PuffSprite()
    {
        return puffSprite != null ? puffSprite : puffSprite = FromRows(new[]
        {
            "..###..",
            ".#####.",
            "#######",
            "#######",
            "#######",
            ".#####.",
            "..###..",
        });
    }

    private static Sprite DotSprite()
    {
        return dotSprite != null ? dotSprite : dotSprite = FromRows(new[] { "###", "###", "###" });
    }

    private static Sprite FromRows(string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 10f);
    }

    // Gradient mép: sáng ở mép (alpha 1) mờ dần vào trong. horizontal = mép trên/dưới; flip = mép phải/dưới
    private static readonly Dictionary<int, Sprite> edgeCache = new Dictionary<int, Sprite>();

    private static Sprite EdgeSprite(bool horizontal = false, bool flip = false)
    {
        int key = (horizontal ? 1 : 0) + (flip ? 2 : 0);
        if (edgeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        const int n = 32;
        int w = horizontal ? 1 : n, h = horizontal ? n : 1;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        // Dọc (trái/phải): sáng ở x = 0 (trái) hoặc x = n-1 (phải, flip).
        // Ngang (trên/dưới): sáng ở y = n-1 (trên) hoặc y = 0 (dưới, flip).
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Pow(1f - i / (float)(n - 1), 2.2f);   // i = khoảng cách tới mép
            int p = horizontal ? (flip ? i : n - 1 - i) : (flip ? n - 1 - i : i);
            if (horizontal) tex.SetPixel(0, p, new Color(1, 1, 1, a));
            else tex.SetPixel(p, 0, new Color(1, 1, 1, a));
        }
        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        edgeCache[key] = s;
        return s;
    }
}
