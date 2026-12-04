using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD giữa mép trên màn hình khi chơi, dựng bằng code, cùng phong cách neon pixel với menu Pause / bảng kết quả:
///   Hàng 1: thanh máu boss (đỏ-hồng, có vệt trắng tụt chậm, chớp + rung khi trúng, nhấp nháy khi sắp chết).
///   Hàng 2: thanh thời gian bài hát (xanh neon), chạy tới mốc kết thúc thật (nốt cuối + đuôi), kèm giờ còn lại.
/// Thay cho thanh 3 sao, TimeLineBar và HPBoss cũ trong scene (2 cái cũ tự ẩn khi HUD này bật).
/// EndGameBase tự tạo khi vào màn. Không chặn chạm vào màn hình.
/// </summary>
public class NeonSongHUD : MonoBehaviour
{
    private const int CanvasOrder = 470;          // dưới bảng kết quả (490) và menu Pause (500)
    private const float PanelW = 880f;
    private const float HpW = 700f, HpH = 36f;
    private const float TimeW = 610f, TimeH = 16f;
    private const int HpSegments = 10;

    private static readonly Color Track = new Color32(30, 20, 58, 255);
    private static readonly Color HpHigh = new Color32(255, 72, 140, 255);
    private static readonly Color HpLow = new Color32(255, 60, 60, 255);
    private static readonly Color Trail = new Color32(255, 236, 200, 255);

    private EndGameBase host;
    private ISongEndInfo song;
    private float nextSongSearch;

    private RectTransform panel;
    private CanvasGroup group;
    private Vector2 panelPos;

    // Máu boss
    private RectTransform hpRow, hpFill, hpTrail;
    private Image hpFillImg, hpFlash;
    private TMP_Text hpLabel, hpPercent;
    private float hpShown = 1f, trailShown = 1f, lastHp = 1f, trailWaitUntil, flashT, shakeT;
    private bool defeatedShown;

    // Thời gian
    private RectTransform timeFill, marker;
    private Image markerGlow;
    private TMP_Text timeText;
    private float timeShown;

    public static NeonSongHUD Create(EndGameBase host, Vector2 position)
    {
        var go = new GameObject("NeonSongHUD (auto)");
        var hud = go.AddComponent<NeonSongHUD>();
        hud.host = host;
        hud.Build(position);
        HideOldBars();
        return hud;
    }

    // Thanh thời gian + thanh máu cũ đặt sẵn trong scene: ẩn đi để không bị trùng (không sửa scene).
    // Script boss vẫn ghi vào Image cũ được, chỉ là không hiện ra.
    private static void HideOldBars()
    {
        foreach (string name in new[] { "TimeLineBar", "HPBoss" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) old.SetActive(false);
        }
    }

    // ===============================================================
    // DỰNG GIAO DIỆN
    // ===============================================================
    private void Build(Vector2 position)
    {
        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, CanvasOrder);

        var raycaster = GetComponent<GraphicRaycaster>();
        if (raycaster != null) Destroy(raycaster);

        bool hasBoss = host != null && host.LiveBossHpFraction >= 0f;
        float panelH = hasBoss ? 136f : 72f;

        panel = NeonUI.NewUI("Panel", transform).GetComponent<RectTransform>();
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panelPos = position;
        panel.anchoredPosition = position;
        panel.sizeDelta = new Vector2(PanelW, panelH);

        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        // Khung: bóng đổ + thẻ neon (viền xanh / hồng) giống menu Pause
        NoRaycast(NeonUI.Img("Shadow", panel, null, new Color(0f, 0f, 0f, 0.35f), panel.sizeDelta))
            .rectTransform.anchoredPosition = new Vector2(6f, -7f);
        var frame = NoRaycast(NeonUI.Img("Frame", panel, NeonUI.ThinFrameSprite(), Color.white, panel.sizeDelta));
        frame.color = new Color(1f, 1f, 1f, 0.94f);

        float timeY = hasBoss ? -36f : 0f;

        if (hasBoss)
            BuildHpRow(font, 24f);

        BuildTimeRow(font, timeY);
    }

    private void BuildHpRow(TMP_FontAsset font, float y)
    {
        hpRow = NeonUI.NewUI("BossHP", panel).GetComponent<RectTransform>();
        hpRow.anchoredPosition = new Vector2(0f, y);

        string bossName = host != null ? host.BossDisplayName : "BOSS";
        hpLabel = NeonUI.Text("Label", hpRow, bossName, 44f, NeonUI.Red, new Vector2(-357f, 2f), new Vector2(98f, 54f), font, 0.3f);
        // Ô chữ nằm gọn giữa viền khung và thanh máu. Tên dài hơn "BOSS" (vd. VARGO) tự thu nhỏ cho vừa ô
        hpLabel.enableAutoSizing = true;
        hpLabel.fontSizeMin = 16f;
        hpLabel.fontSizeMax = 44f;

        const float barX = 50f;
        NoRaycast(NeonUI.Img("Edge", hpRow, null, NeonUI.Ink, new Vector2(HpW + 8f, HpH + 8f)))
            .rectTransform.anchoredPosition = new Vector2(barX, 0f);
        var track = NoRaycast(NeonUI.Img("Track", hpRow, null, Track, new Vector2(HpW, HpH)));
        track.rectTransform.anchoredPosition = new Vector2(barX, 0f);

        // Vệt trắng tụt chậm phía sau phần máu (thấy rõ vừa mất bao nhiêu)
        hpTrail = LeftBar("Trail", track.rectTransform, Trail).rectTransform;

        hpFillImg = LeftBar("Fill", track.rectTransform, HpHigh);
        hpFill = hpFillImg.rectTransform;

        // Vệt sáng nửa trên + bóng nửa dưới cho ra khối pixel
        Strip(hpFill, 0.58f, 0.84f, new Color(1f, 1f, 1f, 0.38f));
        Strip(hpFill, 0f, 0.22f, new Color(0f, 0f, 0f, 0.22f));

        // Vạch chia ô
        for (int k = 1; k < HpSegments; k++)
        {
            NoRaycast(NeonUI.Img("Tick", track.rectTransform, null, new Color(0.05f, 0.02f, 0.12f, 0.75f), new Vector2(3f, HpH)))
                .rectTransform.anchoredPosition = new Vector2(-HpW / 2f + HpW * k / HpSegments, 0f);
        }

        // Chớp trắng khi trúng
        hpFlash = NoRaycast(NeonUI.Img("Flash", track.rectTransform, null, new Color(1f, 1f, 1f, 0f), Vector2.zero));
        NeonUI.Stretch(hpFlash.rectTransform);

        hpPercent = NeonUI.Text("Percent", track.rectTransform, "100%", 30f, Color.white, new Vector2(0f, 1f), new Vector2(HpW, HpH + 14f), font, 0.3f);
    }

    private void BuildTimeRow(TMP_FontAsset font, float y)
    {
        var row = NeonUI.NewUI("Time", panel).GetComponent<RectTransform>();
        row.anchoredPosition = new Vector2(0f, y);

        var icon = NoRaycast(NeonUI.Img("Note", row, NoteSprite(), NeonUI.Cyan, new Vector2(38f, 44f), false));
        icon.rectTransform.anchoredPosition = new Vector2(-372f, 2f);

        const float barX = -15f;
        NoRaycast(NeonUI.Img("Edge", row, null, NeonUI.Ink, new Vector2(TimeW + 8f, TimeH + 8f)))
            .rectTransform.anchoredPosition = new Vector2(barX, 0f);
        var track = NoRaycast(NeonUI.Img("Track", row, null, Track, new Vector2(TimeW, TimeH)));
        track.rectTransform.anchoredPosition = new Vector2(barX, 0f);

        // Mốc 1/4 bài
        for (int k = 1; k < 4; k++)
        {
            NoRaycast(NeonUI.Img("Tick", track.rectTransform, null, new Color(1f, 1f, 1f, 0.18f), new Vector2(3f, TimeH)))
                .rectTransform.anchoredPosition = new Vector2(-TimeW / 2f + TimeW * k / 4f, 0f);
        }

        var fill = LeftBar("Fill", track.rectTransform, NeonUI.Cyan);
        timeFill = fill.rectTransform;
        Strip(timeFill, 0.55f, 0.9f, new Color(1f, 1f, 1f, 0.45f));

        // Viên kim cương chạy ở đầu thanh
        marker = NeonUI.NewUI("Marker", track.rectTransform).GetComponent<RectTransform>();
        marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f);
        markerGlow = NoRaycast(NeonUI.Img("Glow", marker, NeonUI.GlowSprite(), new Color(NeonUI.Cyan.r, NeonUI.Cyan.g, NeonUI.Cyan.b, 0.7f), new Vector2(72f, 72f)));
        NoRaycast(NeonUI.Img("Gem", marker, DiamondSprite(), Color.white, new Vector2(32f, 32f), false));

        timeText = NeonUI.Text("Clock", row, "0:00", 36f, NeonUI.Cyan, new Vector2(362f, 1f), new Vector2(130f, 46f), font, 0.3f);
    }

    // ===============================================================
    // CẬP NHẬT
    // ===============================================================
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Hiện dần khi vào màn, ẩn khi bảng kết quả hiện
        float targetAlpha = EndGameBase.ResultShowing ? 0f : 1f;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, dt * 3f);

        UpdateLayout();

        UpdateTime(dt);
        if (hpRow != null) UpdateHp(dt);
    }

    // ===============================================================
    // BỐ CỤC: xếp avatar / điểm / PAUSE theo góc, rồi co HUD cho vừa khoảng giữa
    // Chạy vài lần đầu màn (chờ nhân vật / chữ hiện xong) và mỗi khi đổi kích thước màn hình.
    // ===============================================================
    private int layoutPasses;
    private float nextLayoutAt;
    private Vector2Int layoutScreen;

    private void UpdateLayout()
    {
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (screen != layoutScreen)
        {
            layoutScreen = screen;
            layoutPasses = 0;
            nextLayoutAt = 0f;
        }

        if (layoutPasses >= 3 || Time.unscaledTime < nextLayoutAt)
            return;

        layoutPasses++;
        nextLayoutAt = Time.unscaledTime + 0.25f;

        Canvas canvas = GetComponent<Canvas>();
        float px = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : Screen.height / 1080f;
        float panelPx = (PanelW + 12f) * px;

        float scale = 1f;
        float centerX = Screen.width / 2f;

        if (GameplayHudLayout.Apply(out float left, out float right) && right > left)
        {
            scale = Mathf.Clamp(( right - left) / panelPx, 0.55f, 1f);
            float half = panelPx * scale / 2f;
            centerX = right - left >= half * 2f ? Mathf.Clamp(centerX, left + half, right - half) : (left + right) / 2f;
        }

        panel.localScale = Vector3.one * scale;
        panelPos.x = (centerX - Screen.width / 2f) / px;
        panel.anchoredPosition = panelPos;
    }

    private void UpdateTime(float dt)
    {
        ISongEndInfo info = FindSong();
        if (info == null || info.SongEndTime <= 0f)
            return;

        float end = info.SongEndTime;
        float now = info.IsPlaying ? Mathf.Clamp(info.SongTime, 0f, end) : (timeShown > 0f ? end : 0f);
        float target = Mathf.Clamp01(now / end);

        timeShown = Mathf.MoveTowards(timeShown, target, dt * 0.5f);
        if (Mathf.Abs(target - timeShown) > 0.02f) timeShown = target;   // pause / skip: nhảy luôn

        timeFill.sizeDelta = new Vector2(TimeW * timeShown, 0f);
        marker.anchoredPosition = new Vector2(TimeW * timeShown, 0f);

        // Quầng sáng đập nhẹ
        float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
        markerGlow.rectTransform.localScale = Vector3.one * pulse;

        timeText.text = Clock(Mathf.Max(0f, end - now));
    }

    private void UpdateHp(float dt)
    {
        float hp = host != null ? host.LiveBossHpFraction : -1f;
        if (hp < 0f)
            return;

        if (hp < lastHp - 0.0001f)
        {
            flashT = 1f;
            shakeT = 1f;
            trailWaitUntil = Time.unscaledTime + 0.35f;
        }
        lastHp = hp;

        hpShown = Mathf.Lerp(hpShown, hp, 1f - Mathf.Exp(-18f * dt));
        if (Time.unscaledTime >= trailWaitUntil)
            trailShown = Mathf.MoveTowards(trailShown, hpShown, dt * 0.8f);
        trailShown = Mathf.Max(trailShown, hpShown);

        hpFill.sizeDelta = new Vector2(HpW * hpShown, 0f);
        hpTrail.sizeDelta = new Vector2(HpW * trailShown, 0f);

        // Màu: hồng khi còn nhiều máu -> đỏ khi ít, dưới 25% thì nhấp nháy
        Color c = Color.Lerp(HpLow, HpHigh, Mathf.InverseLerp(0.15f, 0.8f, hp));
        if (hp > 0f && hp < 0.25f)
            c = Color.Lerp(c, Color.white, 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f)));
        hpFillImg.color = c;

        flashT = Mathf.MoveTowards(flashT, 0f, dt * 5f);
        hpFlash.color = new Color(1f, 1f, 1f, 0.55f * flashT);

        shakeT = Mathf.MoveTowards(shakeT, 0f, dt * 6f);
        Vector2 shake = shakeT > 0f ? Random.insideUnitCircle * 5f * shakeT : Vector2.zero;
        panel.anchoredPosition = panelPos + shake;

        if (hp <= 0f)
        {
            if (!defeatedShown)
            {
                defeatedShown = true;
                hpLabel.color = NeonUI.Mint;
                hpPercent.text = "DEFEATED!";
                hpPercent.color = NeonUI.Mint;
            }
        }
        else
        {
            hpPercent.text = Mathf.Max(1, Mathf.CeilToInt(hp * 100f)) + "%";
        }
    }

    private ISongEndInfo FindSong()
    {
        if (song is Object alive && alive != null)
            return song;

        song = null;
        if (Time.unscaledTime < nextSongSearch)
            return null;
        nextSongSearch = Time.unscaledTime + 0.5f;

        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb is ISongEndInfo info && info.SongEndTime > 0f)
            {
                song = info;
                break;
            }
        }
        return song;
    }

    private static string Clock(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    // ===============================================================
    // TIỆN ÍCH
    // ===============================================================
    private static Image NoRaycast(Image img)
    {
        img.raycastTarget = false;
        return img;
    }

    // Thanh neo mép trái, cao bằng rãnh, kéo dài bằng sizeDelta.x
    private static Image LeftBar(string name, RectTransform parent, Color color)
    {
        var img = NoRaycast(NeonUI.Img(name, parent, null, color, Vector2.zero));
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        return img;
    }

    private static void Strip(RectTransform parent, float yMin, float yMax, Color color)
    {
        var img = NoRaycast(NeonUI.Img("Strip", parent, null, color, Vector2.zero));
        img.rectTransform.anchorMin = new Vector2(0f, yMin);
        img.rectTransform.anchorMax = new Vector2(1f, yMax);
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
    }

    private static Sprite noteSprite, diamondSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { noteSprite = diamondSprite = null; }

    // Nốt nhạc móc đơn pixel 12x14: '#' = thân (tô màu), 'o' = viền đen
    private static Sprite NoteSprite()
    {
        if (noteSprite != null) return noteSprite;
        string[] rows =
        {
            "......oooo..",
            "......o##oo.",
            "......o#o##o",
            "......o#oo#o",
            "......o#o.oo",
            "......o#o...",
            "......o#o...",
            "......o#o...",
            "..oooo##o...",
            ".o######o...",
            "o#######o...",
            "o######o....",
            ".o####o.....",
            "..oooo......",
        };
        return noteSprite = FromRows(rows);
    }

    // Viên kim cương 13x13: viền đen, thân trắng, mặt sáng góc trên trái
    private static Sprite DiamondSprite()
    {
        if (diamondSprite != null) return diamondSprite;
        const int S = 13;
        var rows = new string[S];
        for (int y = 0; y < S; y++)
        {
            var line = new char[S];
            for (int x = 0; x < S; x++)
            {
                int d = Mathf.Abs(x - 6) + Mathf.Abs(y - 6);
                line[x] = d > 6 ? '.' : d == 6 ? 'o' : (x < 6 && y < 6 ? '#' : '+');
            }
            rows[y] = new string(line);
        }
        return diamondSprite = FromRows(rows);
    }

    private static Sprite FromRows(string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[h - 1 - y][x];
                Color c = ch == '#' ? Color.white
                        : ch == '+' ? new Color(0.78f, 0.95f, 1f, 1f)
                        : ch == 'o' ? NeonUI.Ink
                        : Color.clear;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
    }
}
