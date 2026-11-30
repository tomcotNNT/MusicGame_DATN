using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sắp xếp lại UI có sẵn trong scene chơi (Man1-4) lúc chạy, theo tỉ lệ chiều cao màn hình + vùng an toàn,
/// để mọi màn và mọi tỉ lệ máy (16:9 .. 21:9) nhìn giống nhau mà không phải sửa từng scene:
///   góc trái trên  : avatar + tên nhân vật (UIChar)
///   góc phải trên  : nút PAUSE
///   cạnh PAUSE     : chữ SCORE + số điểm (căn phải, số dài ra thì lấn sang trái)
///   giữa           : NeonSongHUD tự co cho vừa khoảng trống còn lại
/// Đo theo hình đang hiện thật (Image / chữ), không theo khung RectTransform, nên không phụ thuộc cách đặt neo cũ.
/// </summary>
public static class GameplayHudLayout
{
    // Tỉ lệ theo chiều cao màn hình
    private const float Margin = 0.03f;
    private const float PauseH = 0.13f;
    private const float ScoreLabelH = 0.05f;
    private const float ScoreNumberH = 0.075f;
    private const float ScoreGap = 0.01f;
    private const float ScoreReserveW = 0.36f;   // chừa chỗ cho điểm 7 chữ số

    /// <summary>Trả về khoảng trống (pixel màn hình) giữa avatar và điểm để đặt HUD. false = không tìm thấy UI cũ.</summary>
    public static bool Apply(out float freeLeft, out float freeRight)
    {
        float H = Screen.height;
        Rect safe = Screen.safeArea;
        float m = Margin * H;
        float top = safe.yMax - m;

        freeLeft = safe.xMin + m;
        freeRight = safe.xMax - m;

        GameObject uiPlayer = GameObject.Find("UIPlayer");
        if (uiPlayer == null)
            return false;

        Transform root = uiPlayer.transform.parent;
        RectTransform uiChar = Child(root, "UIChar");
        RectTransform pause = Child(root, "Pause");
        RectTransform scoreLabel = Child(uiPlayer.transform, "Score");
        RectTransform scoreNumber = Child(uiPlayer.transform, "Score Number");

        // Avatar: GIỮ NGUYÊN vị trí / kích thước trong scene (UIChar chứa luôn 2 nút làn, không được co giãn).
        // Chỉ đo phần nằm ở 1/3 trên màn hình (avatar + tên) để HUD giữa né ra.
        if (uiChar != null && VisibleRect(uiChar, out Rect a, H * 0.66f))
            freeLeft = Mathf.Max(freeLeft, a.xMax + m);

        // PAUSE: góc phải trên
        float scoreRight = safe.xMax - m;
        if (pause != null && FitHeight(pause, PauseH * H) && VisibleRect(pause, out Rect p))
        {
            MoveBy(pause, new Vector2(safe.xMax - m - p.xMax, top - p.yMax));
            if (VisibleRect(pause, out p)) scoreRight = p.xMin - m * 0.6f;
        }

        // SCORE + số điểm: căn phải sát nút PAUSE, chữ SCORE ở trên, số ở dưới
        float scoreBottom = top;
        if (scoreLabel != null)
        {
            AlignRight(scoreLabel);
            if (FitHeight(scoreLabel, ScoreLabelH * H) && VisibleRect(scoreLabel, out Rect s))
            {
                MoveBy(scoreLabel, new Vector2(scoreRight - s.xMax, top - s.yMax));
                if (VisibleRect(scoreLabel, out s)) scoreBottom = s.yMin - ScoreGap * H;
            }
        }
        if (scoreNumber != null)
        {
            AlignRight(scoreNumber);
            if (FitHeight(scoreNumber, ScoreNumberH * H) && VisibleRect(scoreNumber, out Rect n))
                MoveBy(scoreNumber, new Vector2(scoreRight - n.xMax, scoreBottom - n.yMax));
        }

        freeRight = scoreRight - ScoreReserveW * H - m;
        return true;
    }

    // ===============================================================
    private static RectTransform Child(Transform parent, string name)
    {
        if (parent == null) return null;
        Transform t = parent.Find(name);
        return t != null && t.gameObject.activeInHierarchy ? t as RectTransform : null;
    }

    // Chữ căn phải để số điểm dài ra thì lấn sang trái, không đè nút PAUSE
    private static void AlignRight(RectTransform rt)
    {
        foreach (TMP_Text t in rt.GetComponentsInChildren<TMP_Text>(false))
        {
            t.horizontalAlignment = HorizontalAlignmentOptions.Right;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
        }
    }

    private static Camera CamOf(RectTransform rt)
    {
        Canvas c = rt.GetComponentInParent<Canvas>();
        if (c == null) return null;
        c = c.rootCanvas;
        return c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
    }

    // Phóng / thu để phần đang hiện cao đúng targetPx
    private static bool FitHeight(RectTransform rt, float targetPx)
    {
        if (!VisibleRect(rt, out Rect r) || r.height < 1f)
            return false;

        float k = targetPx / r.height;
        Vector3 s = rt.localScale;
        rt.localScale = new Vector3(s.x * k, s.y * k, s.z);
        return true;
    }

    private static void MoveBy(RectTransform rt, Vector2 deltaPx)
    {
        Camera cam = CamOf(rt);
        RectTransform parent = rt.parent as RectTransform;
        Vector2 cur = RectTransformUtility.WorldToScreenPoint(cam, rt.position);

        if (parent != null &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, cur + deltaPx, cam, out Vector3 w))
            rt.position = w;
    }

    private static readonly Vector3[] corners = new Vector3[4];

    /// <summary>Khung bao (pixel màn hình) của mọi Image / chữ đang hiện bên trong.</summary>
    public static bool VisibleRect(RectTransform rt, out Rect rect, float onlyAboveY = float.MinValue)
    {
        Canvas.ForceUpdateCanvases();
        Camera cam = CamOf(rt);
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        bool any = false;

        var graphics = new List<Graphic>();
        rt.GetComponentsInChildren(false, graphics);

        foreach (Graphic g in graphics)
        {
            if (!g.enabled || g.color.a < 0.05f)
                continue;

            if (g is TMP_Text t)
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                t.ForceMeshUpdate();
                Bounds b = t.textBounds;
                if (b.size.x <= 0f || b.size.y <= 0f) continue;
                corners[0] = t.transform.TransformPoint(new Vector3(b.min.x, b.min.y));
                corners[1] = t.transform.TransformPoint(new Vector3(b.min.x, b.max.y));
                corners[2] = t.transform.TransformPoint(new Vector3(b.max.x, b.max.y));
                corners[3] = t.transform.TransformPoint(new Vector3(b.max.x, b.min.y));
            }
            else
            {
                if (g is Image img && img.sprite == null && g.GetComponent<Button>() == null && graphics.Count > 1)
                    continue;   // ô trắng trơn dùng làm vùng bấm / nền tạm -> bỏ qua
                g.rectTransform.GetWorldCorners(corners);
            }

            float gx0 = float.MaxValue, gy0 = float.MaxValue, gx1 = float.MinValue, gy1 = float.MinValue;
            foreach (Vector3 c in corners)
            {
                Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, c);
                gx0 = Mathf.Min(gx0, s.x); gx1 = Mathf.Max(gx1, s.x);
                gy0 = Mathf.Min(gy0, s.y); gy1 = Mathf.Max(gy1, s.y);
            }

            if (gy0 < onlyAboveY)
                continue;   // phần nằm thấp (ví dụ 2 nút làn trong UIChar) -> không tính

            xMin = Mathf.Min(xMin, gx0); xMax = Mathf.Max(xMax, gx1);
            yMin = Mathf.Min(yMin, gy0); yMax = Mathf.Max(yMax, gy1);
            any = true;
        }

        rect = any ? Rect.MinMaxRect(xMin, yMin, xMax, yMax) : default;
        return any;
    }
}
