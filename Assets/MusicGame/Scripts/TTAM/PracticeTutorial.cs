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

    private TMP_Text title, body, hint, progress;
    private RectTransform box;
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
        yield return Say("WELCOME TO THE TRAINING ROOM!",
            "Items fly toward the <color=#40E8FF>2 RINGS</color> next to you.\nHit when an item reaches the CENTER of a ring.");

        Pulse(spawner.HitPointLeft);
        yield return Say("BOTTOM RING",
            "Tap the <color=#FFD640>LEFT</color> half of the screen\n(left button or key <color=#FFD640>A</color>).");

        Pulse(spawner.HitPointRight);
        yield return Say("TOP RING",
            "Tap the <color=#FF48B2>RIGHT</color> half of the screen\n(right button or key <color=#FF48B2>D</color>).");
        Pulse(null);

        yield return Drill("TRY THE BOTTOM RING", "Tap LEFT when the item reaches the bottom ring.", new[] { true, true, true }, 2.4f);
        yield return Drill("TRY THE TOP RING", "Tap RIGHT when the item reaches the top ring.", new[] { false, false, false }, 2.4f);
        yield return Drill("LEFT - RIGHT", "Watch which ring the item flies to!", new[] { true, false, true, false }, 2.0f);

        yield return Say("TIMING",
            "Center of the ring = <color=#FFD640>PERFECT</color>, a bit off = <color=#48ECA0>GREAT</color>.\n" +
            "<color=#FF5460>Tapping too EARLY = MISS</color> - do not spam!");
        yield return Drill("TIMING", "Real speed. Wait for the item, then tap.", new[] { true, false, false, true }, 1.5f);

        yield return Say("READY!",
            "Now play along with the music for " + (int)PlaySeconds + " seconds.\nKeep your combo going!");

        // Phần chơi thử: dừng đồng hồ hướng dẫn, chạy READY / GO và bài thật, cắt ở ~35 s
        spawner.EndDrill();
        ShowBox(false);
        countdown.StartCountdown();

        while (!spawner.IsPlaying) yield return null;
        spawner.EndSongAt(PlaySeconds);
    }

    // ---------------------------------------------------------------- các bước
    private IEnumerator Say(string head, string text)
    {
        ShowBox(true);
        title.text = head;
        body.text = text;
        progress.text = "";
        hint.text = "TAP TO CONTINUE";

        yield return new WaitForSeconds(0.6f);                 // tránh bấm lướt qua
        while (!AnyPress()) yield return null;
        yield return null;
    }

    private IEnumerator Drill(string head, string text, bool[] lanes, float fallTime)
    {
        ShowBox(true);
        title.text = head;
        body.text = text;
        hint.text = "";

        for (int i = 0; i < lanes.Length; i++)
        {
            progress.text = (i + 1) + " / " + lanes.Length;
            while (true)
            {
                int h = hits, m = misses;
                spawner.DropDrillNote(lanes[i], fallTime);
                Pulse(lanes[i] ? spawner.HitPointLeft : spawner.HitPointRight);

                // Chờ trúng (hit) hoặc trượt (miss / bấm sớm)
                while (hits == h && misses == m) yield return null;
                Pulse(null);

                if (hits > h) { hint.text = "<color=#48ECA0>NICE!</color>"; break; }
                hint.text = "<color=#FF5460>MISSED - TRY AGAIN!</color>";
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(0.45f);
        }
        hint.text = "";
        yield return new WaitForSeconds(0.4f);
    }

    private static bool AnyPress()
    {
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
    }

    private void OnDestroy() => Pulse(null);

    // ---------------------------------------------------------------- giao diện
    private void BuildUI()
    {
        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, 476);                    // trên HUD, dưới bảng kết quả / Pause

        box = NeonUI.Img("Box", transform, NeonUI.FrameSprite(), new Color(1f, 1f, 1f, 0.95f), new Vector2(1180, 300)).rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0, -170);
        box.GetComponent<Image>().raycastTarget = false;

        title = NeonUI.Text("Title", box, "", 54, NeonUI.Yellow, new Vector2(0, -50), new Vector2(1100, 70), font, 0.25f);
        body = NeonUI.Text("Body", box, "", 34, Color.white, new Vector2(0, -140), new Vector2(1100, 110), font, 0.2f);
        body.textWrappingMode = TextWrappingModes.Normal;
        progress = NeonUI.Text("Progress", box, "", 34, NeonUI.Cyan, new Vector2(480, -50), new Vector2(200, 60), font);
        hint = NeonUI.Text("Hint", box, "", 30, new Color(1f, 1f, 1f, 0.8f), new Vector2(0, -245), new Vector2(1100, 50), font);
        foreach (TMP_Text tx in new[] { title, body, progress, hint })
        {
            tx.rectTransform.anchorMin = tx.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        }

        // BỎ QUA: góc dưới giữa (không đè 2 nút làn hai bên)
        RectTransform skip = NeonUI.MakeButton(transform, "SKIP", NeonUI.Slate, Vector2.zero, new Vector2(260, 84), 38, Skip, font);
        skip.anchorMin = skip.anchorMax = new Vector2(0.5f, 0f);
        skip.anchoredPosition = new Vector2(0, 70);
    }

    private void ShowBox(bool on)
    {
        if (box != null) box.gameObject.SetActive(on);
    }

    private void Skip()
    {
        PracticeMode.CompleteTutorial();
        PracticeMode.BackToLobby();
    }
}
