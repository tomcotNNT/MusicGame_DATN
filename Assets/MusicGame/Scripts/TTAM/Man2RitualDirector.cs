using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Cốt truyện Màn 2 – phá nghi lễ của Count Noctis. Tự tạo khi vào scene Man2, không sửa scene:
///   - 5 ngọn nến nghi lễ dưới HUD: combo dập dần, MISS thắp lại 1 ngọn. Tắt hết (đúng mốc combo sao 2) = nghi lễ bị phá,
///     boss mất thêm máu 1 lần, nến không cháy lại.
///   - Trăng máu: nền đỏ dần theo giai đoạn boss, trong lại khi hạ boss.
///   - Quái trúng đòn: linh hồn xanh bay lên. Quái bị lỡ cắn nhân vật: chớp đỏ mép màn hình + rung.
///   - Chữ dẫn truyện lúc vào màn, đổi giai đoạn, phá nghi lễ.
/// Tắt: đặt Enabled = false.
/// </summary>
public class Man2RitualDirector : MonoBehaviour
{
    private const bool Enabled = true;
    private const string SceneName = "Man2";
    private const int CanvasOrder = 472;             // trên HUD (470), dưới hiệu ứng combo (475)
    private const int CandleCount = 5;
    private const float BrokenDamage = 0.05f;        // phá nghi lễ: boss mất 5% máu
    private const float JudgmentScale = 0.8f;        // chữ PERFECT/MISS nhỏ lại, đỡ che nhân vật

    private static readonly Color[] MoonTint =
    {
        Color.white,
        new Color(1f, 0.74f, 0.76f),
        new Color(1f, 0.48f, 0.52f),
    };

    private class Candle
    {
        public Image flame, glow;
        public bool lit = true;
        public float flare;
        public float seed;
    }

    private readonly List<Candle> candles = new List<Candle>();
    private readonly List<(Graphic g, Color c)> backdrop = new List<(Graphic, Color)>();

    private BossSpawner2 spawner;
    private EndGameBase endGame;
    private CameraShake cameraShake;
    private CanvasGroup candleGroup;
    private Image biteFlash;
    private TMP_Text title, banner;
    private RectTransform bannerRt;

    private int comboGoal, sinceCandle;
    private bool broken, defeated;
    private int shownPhase = 1;
    private Color moon = Color.white;
    private float bite;
    private float bannerT = -1f, bannerTime = 2f;
    private Sprite[] soulSprites;
    private Texture2D candleTex, flameTex, soulTex;
    private Man2Art art;
    private Image bloodMoon;
    private bool crossTaught;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Enabled || scene.name != SceneName || FindFirstObjectByType<Man2RitualDirector>() != null) return;

        var go = new GameObject("Man2RitualDirector (auto)");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Man2RitualDirector>();
    }

    private void Start()
    {
        spawner = FindFirstObjectByType<BossSpawner2>();
        if (spawner == null) { enabled = false; return; }

        endGame = FindFirstObjectByType<EndGameBase>();
        if (Camera.main != null) cameraShake = Camera.main.GetComponent<CameraShake>();

        foreach (string path in new[] { "Canvas (1)/Ground/Background", "Canvas (1)/Ground/Midground" })
        {
            GameObject go = GameObject.Find(path);
            Graphic g = go != null ? go.GetComponent<Graphic>() : null;
            if (g != null) backdrop.Add((g, g.color));
        }

        art = Man2Art.Load();
        BuildSprites();
        BuildUi();
        BuildMoon();

        spawner.SpecialSpawned += OnSpecialSpawned;

        // Cùng khung với ComboSystem.Start -> chờ 1 khung cho chắc
        Invoke(nameof(ShrinkJudgment), 0.05f);

        Say("THE MAGE IS NOCTIS, THE VAMPIRE LORD!\nCHAIN COMBOS TO PUT OUT HIS RITUAL CANDLES", 4f, NeonUI.Cyan);
    }

    private void ShrinkJudgment()
    {
        ComboSystem c = FindFirstObjectByType<ComboSystem>();
        if (c != null) c.ScaleJudgment(JudgmentScale);
    }

    private void OnEnable()
    {
        ComboSystem.ComboHit += OnComboHit;
        RhythmEvents.NoteMissed += OnNoteMissed;
        EnemyMan2.AnyEnemyKilled += OnKilled;
        EnemyMan2.AnyEnemyHit += OnBite;
        BossGate.Defeated += OnDefeated;
    }

    private void OnDisable()
    {
        ComboSystem.ComboHit -= OnComboHit;
        RhythmEvents.NoteMissed -= OnNoteMissed;
        EnemyMan2.AnyEnemyKilled -= OnKilled;
        EnemyMan2.AnyEnemyHit -= OnBite;
        BossGate.Defeated -= OnDefeated;
    }

    private void OnDestroy()
    {
        if (spawner != null)
        {
            spawner.SpecialSpawned -= OnSpecialSpawned;
        }
        foreach (Texture2D t in new[] { candleTex, flameTex, soulTex })
            if (t != null) Destroy(t);
    }

    // ------------------------------------------------------------------ nghi lễ
    private void OnComboHit(int combo)
    {
        if (broken || defeated || endGame == null) return;
        if (comboGoal <= 0) comboGoal = endGame.LiveComboGoal;
        if (comboGoal <= 0) return;

        // Đủ mốc combo sao 2: tắt hết. Ngọn cuối chỉ tắt ở đúng mốc này -> nến khớp với sao BREAK RITUAL
        if (combo >= comboGoal)
        {
            foreach (Candle c in candles) SetLit(c, false);
            broken = true;
            title.text = "RITUAL BROKEN!";
            title.color = NeonUI.Mint;
            Say("THE RITUAL IS BROKEN! NOCTIS IS WEAKENED!", 2.2f, NeonUI.Mint);
            if (spawner.Boss != null) spawner.Boss.RitualBroken(BrokenDamage);
            return;
        }

        if (++sinceCandle < Mathf.Max(1, Mathf.CeilToInt(comboGoal / (float)CandleCount))) return;
        sinceCandle = 0;
        if (LitCount() > 1) SetLit(candles.FindLast(c => c.lit), false);
    }

    private void OnNoteMissed(Vector3 pos, bool isLeft)
    {
        sinceCandle = 0;
        if (broken || defeated) return;
        Candle c = candles.Find(x => !x.lit);
        if (c != null) SetLit(c, true);
    }

    private int LitCount()
    {
        int n = 0;
        foreach (Candle c in candles) if (c.lit) n++;
        return n;
    }

    private static void SetLit(Candle c, bool lit)
    {
        if (c == null || c.lit == lit) return;
        c.lit = lit;
        c.flare = 1f;
    }

    private void OnDefeated()
    {
        defeated = true;
        foreach (Candle c in candles) SetLit(c, false);
    }

    // ------------------------------------------------------------------ vật phẩm
    private void OnKilled(EnemyMan2 e)
    {
        if (e == null || e.Body == null) return;
        if (e.Special == EnemyMan2.SpecialKind.HolyCross && !broken && !defeated && LitCount() > 1)
            SetLit(candles.FindLast(c => c.lit), false);

        NoteRiseVfx.Spawn(soulSprites, e.Special == EnemyMan2.SpecialKind.None ? 1 : 3, e.transform.position, 0.7f, 2.2f, 0.8f, e.Body);
    }

    private void OnSpecialSpawned(EnemyMan2.SpecialKind kind)
    {
        if (kind == EnemyMan2.SpecialKind.HolyCross && !crossTaught)
        {
            crossTaught = true;
            Say("HOLY CROSS! HIT IT TO PUT OUT A CANDLE", 2.2f, NeonUI.Cyan);
        }
    }

    private void OnBite(EnemyMan2 e)
    {
        bite = 1f;
        if (cameraShake != null) cameraShake.Shake(0.2f, 0.15f);
    }

    // ------------------------------------------------------------------ mỗi khung
    private void Update()
    {
        float dt = Time.deltaTime;

        BossController2 boss = spawner.Boss;
        int phase = boss != null ? boss.Phase : 1;
        if (!defeated && phase > shownPhase)
        {
            shownPhase = phase;
            if (phase >= 3) Say("THE BLOOD MOON RISES!", 2f, NeonUI.Red);
            else Say("NOCTIS CALLS THE RESTLESS DEAD!", 2f, NeonUI.Pink);
        }

        // Trăng máu
        Color target = defeated ? Color.white : MoonTint[Mathf.Clamp(phase, 1, 3) - 1];
        moon = Color.Lerp(moon, target, 1f - Mathf.Exp(-dt / 0.6f));
        foreach ((Graphic g, Color c) in backdrop)
        {
            if (g == null) continue;
            Color m = c * moon;
            m.a = c.a;
            g.color = m;
        }

        if (bloodMoon != null)
        {
            float want = defeated ? 0f : phase >= 3 ? 1f : phase == 2 ? 0.55f : 0f;
            Color mc = bloodMoon.color;
            mc.a = Mathf.MoveTowards(mc.a, want, dt * 0.8f);
            bloodMoon.color = mc;
            bloodMoon.enabled = mc.a > 0f;
            bloodMoon.rectTransform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.time * 2.2f));
        }

        // Nến
        candleGroup.alpha = Mathf.MoveTowards(candleGroup.alpha,
            spawner.IsPlaying && !EndGameBase.ResultShowing && !PracticeMode.InScene ? 1f : 0f, dt * 3f);
        foreach (Candle c in candles)
        {
            c.flare = Mathf.MoveTowards(c.flare, 0f, dt * 2.5f);
            float flicker = 1f + 0.1f * Mathf.Sin(Time.time * 11f + c.seed) + 0.6f * c.flare;
            c.flame.enabled = c.lit;
            c.flame.rectTransform.localScale = Vector3.one * flicker;
            Color g = c.lit ? new Color(1f, 0.6f, 0.2f, 0.55f + 0.4f * c.flare) : new Color(0.5f, 0.95f, 1f, 0.9f * c.flare);
            c.glow.color = g;
        }

        // Chớp đỏ khi bị cắn
        bite = Mathf.MoveTowards(bite, 0f, dt * 2.5f);
        biteFlash.enabled = bite > 0f;
        biteFlash.color = new Color(0.9f, 0.05f, 0.1f, 0.32f * bite);

        // Chữ dẫn truyện
        if (bannerT >= 0f)
        {
            bannerT += dt;
            float fade = Mathf.Min(Mathf.Clamp01(bannerT / 0.25f), Mathf.Clamp01((bannerTime - bannerT) / 0.4f));
            banner.alpha = EndGameBase.ResultShowing ? 0f : fade;
            bannerRt.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, Mathf.Clamp01(bannerT / 0.25f));
            if (bannerT >= bannerTime) bannerT = -1f;
        }
        else banner.alpha = 0f;
    }

    private void Say(string text, float time, Color color)
    {
        if (PracticeMode.InScene) return;
        banner.text = text;
        banner.color = color;
        banner.alpha = 0f;
        bannerTime = time;
        bannerT = 0f;
    }

    // ------------------------------------------------------------------ dựng giao diện
    private void BuildUi()
    {
        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, CanvasOrder);
        GetComponent<GraphicRaycaster>().enabled = false;      // không chặn bấm

        biteFlash = NeonUI.Img("BiteFlash", transform, null, Color.clear, Vector2.zero);
        NeonUI.Stretch(biteFlash.rectTransform);
        biteFlash.raycastTarget = false;
        biteFlash.enabled = false;

        RectTransform row = NeonUI.NewUI("RitualCandles", transform).GetComponent<RectTransform>();
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -196f);
        candleGroup = row.gameObject.AddComponent<CanvasGroup>();
        candleGroup.alpha = 0f;
        candleGroup.blocksRaycasts = false;

        title = NeonUI.Text("Title", row, "RITUAL", 30f, NeonUI.Pink, new Vector2(-270f, 0f), new Vector2(260f, 44f), font, 0.3f);
        title.alignment = TextAlignmentOptions.Right;

        for (int i = 0; i < CandleCount; i++)
        {
            float x = -90f + i * 56f;
            var c = new Candle { seed = i * 1.7f };
            c.glow = NeonUI.Img("Glow", row, NeonUI.GlowSprite(), Color.clear, new Vector2(84f, 84f), false);
            c.glow.rectTransform.anchoredPosition = new Vector2(x, 16f);
            c.glow.raycastTarget = false;
            Image body = NeonUI.Img("Candle", row, art != null && art.candle != null ? art.candle : MakeSprite(candleTex), Color.white, art != null && art.candle != null ? new Vector2(40f, 56f) : new Vector2(24f, 40f), false);
            body.rectTransform.anchoredPosition = new Vector2(x, -14f);
            body.preserveAspect = true;
            body.raycastTarget = false;
            c.flame = NeonUI.Img("Flame", row, art != null && art.flame != null ? art.flame : MakeSprite(flameTex), Color.white, new Vector2(20f, 28f), false);
            c.flame.rectTransform.pivot = new Vector2(0.5f, 0.15f);
            c.flame.rectTransform.anchoredPosition = new Vector2(x, 12f);
            c.flame.raycastTarget = false;
            c.flame.preserveAspect = true;
            candles.Add(c);
        }

        banner = NeonUI.Text("Banner", transform, "", 44f, Color.white, Vector2.zero, new Vector2(1300f, 120f), font, 0.3f);
        bannerRt = banner.rectTransform;
        bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 0f);
        bannerRt.anchoredPosition = new Vector2(0f, 110f);
        banner.alpha = 0f;
    }

    // Trăng máu đè đúng chỗ mặt trăng trong ảnh nền (tâm 0.262, 0.755; cỡ theo tỉ lệ ảnh nền)
    private void BuildMoon()
    {
        if (art == null || art.bloodMoon == null || backdrop.Count == 0) return;

        bloodMoon = NeonUI.Img("BloodMoon (auto)", backdrop[0].g.transform, art.bloodMoon, new Color(1f, 1f, 1f, 0f), Vector2.zero, false);
        bloodMoon.raycastTarget = false;
        RectTransform rt = bloodMoon.rectTransform;
        Vector2 c = new Vector2(0.262f, 0.755f), half = new Vector2(0.072f, 0.13f);
        rt.anchorMin = c - half;
        rt.anchorMax = c + half;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        bloodMoon.gameObject.layer = backdrop[0].g.gameObject.layer;
        bloodMoon.enabled = false;
    }

    private static Sprite MakeSprite(Texture2D t) =>
        Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 16f);

    private void BuildSprites()
    {
        candleTex = Pixel(6, 10, (x, y) =>
            x == 0 || x == 5 || y == 0 ? (Color)NeonUI.Ink
            : y == 9 ? new Color(0.25f, 0.18f, 0.2f)
            : x == 1 ? new Color(1f, 0.96f, 0.86f) : new Color(0.86f, 0.76f, 0.68f));

        flameTex = Drop(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.15f), 10, 14);
        soulTex = Drop(new Color(0.95f, 1f, 1f), new Color(0.35f, 0.9f, 1f), 14, 20);
        soulSprites = new[] { art != null && art.soul != null ? art.soul : MakeSprite(soulTex) };
    }

    // Hình giọt lửa pixel: đáy tròn, ngọn nhọn
    private static Texture2D Drop(Color inner, Color outer, int w, int h) => Pixel(w, h, (x, y) =>
    {
        float v = (y + 0.5f) / h;
        float half = v < 0.35f ? Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.35f - v) / 0.35f, 2f))) : 1f - (v - 0.35f) / 0.65f;
        float d = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
        if (d > half) return Color.clear;
        return d < half * 0.5f && v < 0.6f ? inner : outer;
    });

    private static Texture2D Pixel(int w, int h, System.Func<int, int, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, y, f(x, y));
        t.Apply();
        return t;
    }
}
