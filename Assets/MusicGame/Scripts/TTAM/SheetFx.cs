using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phát 1 sprite sheet dạng lưới (VfxLibrary.Sheet) trên SpriteRenderer.
/// Cắt khung bằng Sprite.Create lúc chạy (không phụ thuộc cách cắt sprite trong Inspector), lưu cache dùng lại.
/// Một lần (oneShot) thì tự huỷ khi hết khung; lặp thì chạy mãi tới khi bị huỷ / FadeOut.
/// </summary>
public class SheetFx : MonoBehaviour
{
    private static readonly Dictionary<Texture2D, Sprite[]> cache = new Dictionary<Texture2D, Sprite[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => cache.Clear();

    public SpriteRenderer Renderer { get; private set; }

    private Sprite[] frames;
    private float fps;
    private bool loop;
    private float t;
    private float alpha = 1f;
    private float fadeSpeed;          // > 0: đang mờ dần rồi tự huỷ
    private Color baseColor = Color.white;

    /// <summary>Cắt sheet thành các khung (cache theo texture). null nếu sheet thiếu.</summary>
    public static Sprite[] Frames(VfxLibrary.Sheet s)
    {
        if (s == null || s.texture == null) return null;
        if (cache.TryGetValue(s.texture, out Sprite[] f) && f != null) return f;

        int fw = s.texture.width / s.columns, fh = s.texture.height / s.rows;
        int n = Mathf.Min(s.frames, s.columns * s.rows);
        f = new Sprite[n];
        for (int i = 0; i < n; i++)
        {
            int cx = i % s.columns, cy = i / s.columns;
            var rect = new Rect(cx * fw, s.texture.height - (cy + 1) * fh, fw, fh);   // hàng 0 ở trên cùng
            f[i] = Sprite.Create(s.texture, rect, s.pivot, 100f, 0, SpriteMeshType.FullRect);
        }
        cache[s.texture] = f;
        return f;
    }

    /// <summary>
    /// Tạo hiệu ứng tại <paramref name="pos"/>. worldWidth = bề rộng 1 khung (đơn vị thế giới).
    /// sortingFrom: lấy lớp vẽ; orderOffset cộng thêm vào thứ tự (âm = vẽ sau lưng).
    /// </summary>
    public static SheetFx Spawn(VfxLibrary.Sheet s, Vector3 pos, float worldWidth, bool loop,
                                string sortingLayer, int sortingOrder, Color tint, Transform parent = null)
    {
        Sprite[] f = Frames(s);
        if (f == null || f.Length == 0) return null;

        var go = new GameObject("Fx_" + s.texture.name);
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = pos;

        var fx = go.AddComponent<SheetFx>();
        fx.Renderer = go.AddComponent<SpriteRenderer>();
        fx.Renderer.sortingLayerName = sortingLayer;
        fx.Renderer.sortingOrder = sortingOrder;
        fx.Renderer.sprite = f[0];
        fx.baseColor = tint;
        fx.Renderer.color = tint;
        fx.frames = f;
        fx.fps = s.fps;
        fx.loop = loop;
        fx.t = loop ? Random.Range(0f, f.Length / s.fps) : 0f;      // các hiệu ứng lặp không chạy trùng khung

        float spriteW = f[0].bounds.size.x;
        float scale = spriteW > 0.0001f ? worldWidth / spriteW : 1f;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        return fx;
    }

    /// <summary>Đặt độ trong (0-1) – dùng cho hiệu ứng lặp đổi theo trạng thái (vd. nghi thức yếu dần).</summary>
    public void SetAlpha(float a) => alpha = Mathf.Clamp01(a);

    /// <summary>Mờ dần trong <paramref name="seconds"/> giây rồi tự huỷ.</summary>
    public void FadeOut(float seconds) => fadeSpeed = seconds > 0f ? 1f / seconds : 999f;

    private void Update()
    {
        if (frames == null) return;

        t += Time.deltaTime;
        int i = (int)(t * fps);
        if (!loop && i >= frames.Length) { Destroy(gameObject); return; }
        Renderer.sprite = frames[loop ? i % frames.Length : i];

        if (fadeSpeed > 0f)
        {
            alpha -= fadeSpeed * Time.deltaTime;
            if (alpha <= 0f) { Destroy(gameObject); return; }
        }

        Color c = baseColor;
        c.a *= alpha;
        Renderer.color = c;
    }
}
