using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn hình phủ khi boss bị hạ (tự tạo, không cần đặt trong scene):
///   - Chữ "BOSS DEFEATED!" bật to rồi mờ dần.
///   - Nút "SKIP >>" ở giữa màn hình, dưới chữ: bấm để vào bảng tổng kết ngay, không phải nghe hết bài.
/// Tự biến mất khi bảng tổng kết hiện ra.
/// </summary>
public class BossDefeatOverlay : MonoBehaviour
{
    private const int CanvasOrder = 485;          // trên HUD sao (480), dưới bảng kết quả (490) và Pause (500)
    private const float TitleHold = 1.6f;          // giữ chữ bao lâu trước khi mờ
    private const float TitleFade = 0.6f;
    private const float SkipDelay = 1.0f;          // nút SKIP hiện sau bao lâu (tránh bấm nhầm khi đang đánh)

    private static BossDefeatOverlay current;

    private IBossGateSpawner spawner;
    private TMP_Text title;
    private RectTransform skipButton;
    private Button skipButtonComp;
    private CanvasGroup skipGroup;
    private float t;

    public static void Show(IBossGateSpawner spawner)
    {
        if (current != null)
            Destroy(current.gameObject);

        var go = new GameObject("BossDefeatOverlay (auto)");
        current = go.AddComponent<BossDefeatOverlay>();
        current.spawner = spawner;
        current.Build();
    }

    private void Build()
    {
        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, CanvasOrder);

        title = NeonUI.Text("BossDefeated", transform, "BOSS DEFEATED!", 96f, NeonUI.Yellow,
                            new Vector2(0f, 120f), new Vector2(1400f, 160f), font, 0.3f);

        skipButton = NeonUI.MakeButton(transform, "SKIP >>", NeonUI.Violet, Vector2.zero,
                                       new Vector2(260f, 90f), 40f, OnSkip, font);
        // Giữa màn hình, ngay dưới chữ BOSS DEFEATED! (tránh xa 2 nút bấm làn ở 2 góc dưới)
        skipButton.anchorMin = skipButton.anchorMax = new Vector2(0.5f, 0.5f);
        skipButton.pivot = new Vector2(0.5f, 0.5f);
        skipButton.anchoredPosition = new Vector2(0f, -40f);

        skipButtonComp = skipButton.GetComponent<Button>();
        skipGroup = skipButton.gameObject.AddComponent<CanvasGroup>();
        skipGroup.alpha = 0f;
        skipGroup.interactable = false;
        skipGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        // Bảng tổng kết đã hiện -> không cần nữa
        if (EndGameBase.ResultShowing)
        {
            Destroy(gameObject);
            return;
        }

        bool paused = Time.timeScale == 0f;
        t += Time.unscaledDeltaTime;

        // Chữ: bật to trong 0.25s đầu, giữ, rồi mờ dần
        if (title != null)
        {
            float pop = Mathf.Clamp01(t / 0.25f);
            title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, 1f - (1f - pop) * (1f - pop));

            float fade = t <= TitleHold ? 1f : 1f - Mathf.Clamp01((t - TitleHold) / TitleFade);
            Color c = title.color;
            c.a = fade;
            title.color = c;
        }

        // Nút SKIP: hiện sau SkipDelay, ẩn khi đang Pause
        bool showSkip = t >= SkipDelay && !paused;
        skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, showSkip ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        skipGroup.interactable = showSkip;
        skipGroup.blocksRaycasts = showSkip;
        if (skipButtonComp != null) skipButtonComp.interactable = showSkip;
    }

    private void OnSkip()
    {
        if (spawner != null)
            spawner.SkipToEnd();

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (current == this)
            current = null;
    }
}
