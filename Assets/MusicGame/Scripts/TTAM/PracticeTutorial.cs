using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hướng dẫn chơi lần đầu, chạy trên gameplay thật của Màn 1 (scene "Practice", PracticeMode.IsTutorial):
///   1. Giới thiệu    2–3. Vòng DƯỚI / vòng TRÊN (nhấp nháy)    4. 3 nốt chậm làn dưới    5. 3 nốt làn trên
///   6. 4 nốt xen kẽ  7. Canh nhịp (tốc độ thật, PERFECT / GREAT / bấm sớm = MISS)
///   8. Chơi thử ~35 s với nhạc → bảng "Hoàn thành hướng dẫn" (lưu cờ TutorialDone).
/// Nốt ở bước 4–7 thả lần lượt, chờ người chơi bấm trúng mới thả nốt sau; trượt thì thả lại.
/// Có nút BỎ QUA (vẫn lưu cờ). Tự tạo khi vào scene Practice ở chế độ hướng dẫn – không cần kéo thả.
/// </summary>
public class PracticeTutorial : MonoBehaviour
{
    private const float PlaySeconds = 35f;

    private Boss1RhythmSpawner spawner;
    private RhythmCountdown countdown;

    // Thanh hướng dẫn gọn ở ĐÁY màn hình (dưới mặt đường, giữa 2 nút làn): không che combo, vòng bấm, đồ vật
    private const int TotalSteps = 9;
    private const int MaxPips = 4;
    private const float BarY = 24f;

    private TMP_Text title, body, stepText, tapHint, badgeText;
    private RectTransform bar;
    private CanvasGroup barGroup;
    private Image badge, accent, laneGlow;
    private readonly Image[] pips = new Image[MaxPips];
    private int step;
    private float showT = 1f;
    private RectTransform glowTarget;
    private Color glowColor;

    private static readonly Color LeftColor = NeonUI.Yellow;
    private static readonly Color RightColor = NeonUI.Pink;
    private static readonly Color InfoColor = NeonUI.Cyan;

    private int hits, misses;
    private Transform pulseTarget;
    private Vector3 pulseBase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != PracticeMode.SceneName || !PracticeMode.IsTutorial) return;
        if (FindFirstObjectByType<PracticeTutorial>() != null) return;

        var go = new GameObject("PracticeTutorial (auto)");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<PracticeTutorial>();
    }

    private void OnEnable()
    {
        ComboSystem.ComboHit += OnHit;
        RhythmEvents.NoteMissed += OnMiss;
    }

    private void OnDisable()
    {
        ComboSystem.ComboHit -= OnHit;
        RhythmEvents.NoteMissed -= OnMiss;
    }

    private void OnHit(int c) => hits++;
    private void OnMiss(Vector3 p, bool left) => misses++;

    private IEnumerator Start()
    {
        spawner = FindFirstObjectByType<Boss1RhythmSpawner>();
        countdown = FindFirstObjectByType<RhythmCountdown>();
        BuildUI();

        if (spawner == null || countdown == null)
        {
            Debug.LogWarning("[Tutorial] Thiếu spawner / đếm ngược – bỏ qua hướng dẫn, vào chơi thử luôn.");
            if (countdown != null) countdown.StartCountdown();
            yield break;
        }

        yield return new WaitForSeconds(0.6f);                 // đợi scene sáng lên
        spawner.BeginDrill();

        // Chữ tiếng Anh: font chính của game (HollyBerryPop) không có chữ tiếng Việt -> giữ 1 font thống nhất với HUD
        yield return Say("TRAINING ROOM", "Hit items when they reach the center of a ring.", "i", InfoColor);

        Pulse(spawner.HitPointLeft);
        Glow(true);
        yield return Say("BOTTOM RING", "Tap the LEFT button.", "L", LeftColor);

        Pulse(spawner.HitPointRight);
        Glow(false);
        yield return Say("TOP RING", "Tap the RIGHT button.", "R", RightColor);
        Pulse(null);
        GlowOff();

        yield return Drill("BOTTOM RING", "Tap LEFT when the item is inside the ring.", new[] { true, true, true }, 2.4f);
        yield return Drill("TOP RING", "Tap RIGHT when the item is inside the ring.", new[] { false, false, false }, 2.4f);
        yield return Drill("LEFT - RIGHT", "Watch which ring the item flies to.", new[] { true, false, true, false }, 2.0f);

        yield return Say("TIMING", "Center = <color=#FFD640>PERFECT</color>   Close = <color=#48ECA0>GREAT</color>   Too early = <color=#FF5460>MISS</color>", "!", InfoColor);
        yield return Drill("REAL SPEED", "Wait for the item, then tap.", new[] { true, false, false, true }, 1.5f);

        yield return Say("READY!", "Play along with the music for " + (int)PlaySeconds + " seconds.", "!", InfoColor);

        // Phần chơi thử: dừng đồng hồ hướng dẫn, chạy READY / GO và bài thật, cắt ở ~35 s
        spawner.EndDrill();
        HideBar();
        countdown.StartCountdown();

        while (!spawner.IsPlaying) yield return null;
        spawner.EndSongAt(PlaySeconds);
    }

    // ---------------------------------------------------------------- các bước
    private IEnumerator Say(string head, string text, string mark, Color color)
    {
        ShowBar(head, text, mark, color);
        SetPips(0, 0);
        tapHint.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.6f);                 // tránh bấm lướt qua
        while (!AnyPress()) yield return null;
        tapHint.gameObject.SetActive(false);
        yield return null;
    }

    private IEnumerator Drill(string head, string text, bool[] lanes, float fallTime)
    {
        ShowBar(head, text, lanes[0] ? "L" : "R", lanes[0] ? LeftColor : RightColor);

        for (int i = 0; i < lanes.Length; i++)
        {
            SetPips(lanes.Length, i);
            SetBadge(lanes[i] ? "L" : "R", lanes[i] ? LeftColor : RightColor);

            while (true)
            {
                int h = hits, m = misses;
                spawner.DropDrillNote(lanes[i], fallTime);
                Pulse(lanes[i] ? spawner.HitPointLeft : spawner.HitPointRight);
                Glow(lanes[i]);

                // Chờ trúng (hit) hoặc trượt (miss / bấm sớm)
                while (hits == h && misses == m) yield return null;
                Pulse(null);
                GlowOff();

                if (hits > h)
                {
                    SetPips(lanes.Length, i + 1);
                    body.text = "<color=#48ECA0>NICE!</color>";
                    break;
                }

                body.text = "<color=#FF5460>MISSED - TRY AGAIN!</color>";
                yield return new WaitForSeconds(0.6f);
                body.text = text;
            }

            yield return new WaitForSeconds(0.5f);
            body.text = text;
        }

        yield return new WaitForSeconds(0.3f);
    }

    private static bool AnyPress()
    {
        if (Time.timeScale == 0f) return false;               // đang mở menu Pause
        if (Input.anyKeyDown || Input.GetMouseButtonDown(0)) return true;
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        return false;
    }

    // ---------------------------------------------------------------- vòng nhấp nháy
    private void Pulse(Transform target)
    {
        if (pulseTarget != null) pulseTarget.localScale = pulseBase;
        pulseTarget = target;
        if (target != null) pulseBase = target.localScale;
    }

    private void Update()
    {
        if (pulseTarget != null)
            pulseTarget.localScale = pulseBase * (1f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)));

        if (bar == null) return;

        // Thanh trượt lên + hiện dần mỗi khi sang bước mới
        if (showT < 1f)
        {
            showT = Mathf.Min(1f, showT + Time.unscaledDeltaTime / 0.25f);
            float k = NeonUI.EaseOut(showT);
            barGroup.alpha = k;
            bar.anchoredPosition = new Vector2(0f, BarY - 40f * (1f - k));
        }

        if (tapHint.gameObject.activeSelf)
            tapHint.alpha = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));

        // Quầng sáng quanh nút làn cần bấm
        bool glow = glowTarget != null;
        laneGlow.enabled = glow;
        if (!glow) return;

        Canvas c = glowTarget.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, glowTarget.TransformPoint(glowTarget.rect.center));
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, null, out Vector2 at))
            laneGlow.rectTransform.anchoredPosition = at;

        Color col = glowColor;
        col.a = 0.2f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
        laneGlow.color = col;
    }

    private void OnDestroy() => Pulse(null);

    // ---------------------------------------------------------------- giao diện
    private void BuildUI()
    {
        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, 476);                    // trên HUD, dưới bảng kết quả / Pause

        laneGlow = NeonUI.Img("LaneGlow", transform, NeonUI.GlowSprite(), Color.clear, new Vector2(330, 330), false);
        laneGlow.raycastTarget = false;
        laneGlow.enabled = false;

        bar = NeonUI.Img("TutorialBar", transform, NeonUI.ThinFrameSprite(), new Color(1f, 1f, 1f, 0.92f), new Vector2(1000, 150)).rectTransform;
        bar.GetComponent<Image>().raycastTarget = false;
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0f, BarY);
        barGroup = bar.gameObject.AddComponent<CanvasGroup>();
        barGroup.blocksRaycasts = false;
        barGroup.interactable = false;

        // Trái: ô làn cần bấm, L / R (màu theo làn)
        badge = NeonUI.Img("Badge", bar, NeonUI.ButtonSprite(), InfoColor, new Vector2(96, 96));
        badge.raycastTarget = false;
        badge.rectTransform.anchoredPosition = new Vector2(-418, 0);
        badgeText = NeonUI.Text("Key", badge.transform, "", 56, Color.white, new Vector2(0, 3), new Vector2(90, 80), font, 0.25f);

        accent = NeonUI.Img("Accent", bar, null, InfoColor, new Vector2(5, 92), false);
        accent.raycastTarget = false;
        accent.rectTransform.anchoredPosition = new Vector2(-350, 0);

        // Giữa: tên bước + 1 câu ngắn
        title = NeonUI.Text("Title", bar, "", 38, NeonUI.Yellow, new Vector2(-20, 30), new Vector2(620, 52), font, 0.22f);
        title.alignment = TextAlignmentOptions.Left;
        body = NeonUI.Text("Body", bar, "", 28, Color.white, new Vector2(-20, -24), new Vector2(620, 56), font, 0.18f);
        body.alignment = TextAlignmentOptions.Left;
        body.enableAutoSizing = true;
        body.fontSizeMin = 18f;
        body.fontSizeMax = 28f;

        // Phải: số bước, chấm tiến độ từng nốt hoặc chữ TAP TO CONTINUE
        stepText = NeonUI.Text("Step", bar, "", 22, new Color(1f, 1f, 1f, 0.7f), new Vector2(388, 34), new Vector2(180, 36), font, 0.15f);
        tapHint = NeonUI.Text("TapHint", bar, "TAP TO\nCONTINUE", 24, InfoColor, new Vector2(388, -18), new Vector2(180, 70), font, 0.18f);
        for (int i = 0; i < MaxPips; i++)
        {
            pips[i] = NeonUI.Img("Pip" + i, bar, NeonUI.ButtonSprite(), Color.white, new Vector2(30, 30));
            pips[i].raycastTarget = false;
        }

        bar.gameObject.SetActive(false);

        // SKIP: nút nhỏ góc phải dưới
        RectTransform skip = NeonUI.MakeButton(transform, "SKIP", NeonUI.Slate, Vector2.zero, new Vector2(150, 64), 30, Skip, font);
        skip.anchorMin = skip.anchorMax = new Vector2(1f, 0f);
        skip.pivot = new Vector2(1f, 0f);
        skip.anchoredPosition = new Vector2(-50, 40);
    }

    private void ShowBar(string head, string text, string mark, Color color)
    {
        step++;
        title.text = head;
        body.text = text;
        stepText.text = "STEP " + step + "/" + TotalSteps;
        SetBadge(mark, color);
        tapHint.gameObject.SetActive(false);

        bar.gameObject.SetActive(true);
        barGroup.alpha = 0f;
        showT = 0f;
    }

    private void HideBar()
    {
        Pulse(null);
        GlowOff();
        bar.gameObject.SetActive(false);
    }

    private void SetBadge(string mark, Color color)
    {
        badgeText.text = mark;
        badge.color = color;
        accent.color = color;
        title.color = color;
    }

    // total = 0: ẩn hết chấm
    private void SetPips(int total, int done)
    {
        for (int i = 0; i < MaxPips; i++)
        {
            bool on = i < total;
            pips[i].gameObject.SetActive(on);
            if (!on) continue;

            pips[i].rectTransform.anchoredPosition = new Vector2(388 + (i - (total - 1) * 0.5f) * 40f, -20);
            pips[i].color = i < done ? NeonUI.Mint : NeonUI.Slate;
        }
    }

    // Nút làn đang hiện (Ramona): nút trái / phải phân biệt theo vị trí trên màn hình
    private void Glow(bool left)
    {
        glowColor = left ? LeftColor : RightColor;
        glowTarget = null;

        float best = 0f;
        foreach (LaneButton b in FindObjectsByType<LaneButton>(FindObjectsSortMode.None))
        {
            var rt = b.transform as RectTransform;
            if (rt == null) continue;

            float x = rt.position.x;
            if (glowTarget == null || (left ? x < best : x > best))
            {
                glowTarget = rt;
                best = x;
            }
        }
    }

    private void GlowOff() => glowTarget = null;

    private void Skip()
    {
        PracticeMode.CompleteTutorial();
        PracticeMode.BackToLobby();
    }
}
