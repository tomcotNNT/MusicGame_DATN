using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hiệu ứng nước cho Màn 3 (dưới biển) thay vệt chém: vệt sóng cong quét qua, gợn sóng tròn lan ra,
/// giọt nước bắn và bong bóng nổi lên. Dựng hoàn toàn bằng code (ảnh vẽ lúc chạy), tự huỷ sau ~0.9 s.
/// </summary>
public class WaterSplashFx : MonoBehaviour
{
    private static Sprite ringSprite, dropSprite, bubbleSprite, waveSprite;
    private static int alive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { ringSprite = dropSprite = bubbleSprite = waveSprite = null; alive = 0; }

    /// <summary>Số cụm nước đang chạy (để giới hạn cho nhẹ máy).</summary>
    public static int Alive => alive;

    private class Part
    {
        public SpriteRenderer sr; public Vector3 pos, vel, scale0, scale1;
        public float delay, life, gravity, wobble, spin, alpha0;
    }

    private readonly List<Part> parts = new List<Part>();
    private float t;
    private float duration;

    private static readonly Color Foam = new Color(0.85f, 0.97f, 1f, 1f);
    private static readonly Color Water = new Color(0.45f, 0.85f, 1f, 1f);

    /// <param name="size">Cỡ chuẩn (đơn vị thế giới), thường = bề ngang thân boss</param>
    /// <param name="big">true = chiêu kết: nhiều gợn, nhiều giọt hơn</param>
    public static void Spawn(Vector3 pos, float size, string sortingLayer, int sortingOrder, bool strong, bool big = false)
    {
        var go = new GameObject("WaterSplash");
        go.transform.position = pos;
        var fx = go.AddComponent<WaterSplashFx>();
        alive++;

        float k = big ? 1.8f : strong ? 1f : 0.75f;

        // Vệt sóng cong quét qua (thay vệt chém)
        float ang = Random.Range(-30f, 30f) + (Random.value < 0.5f ? 0f : 180f);
        fx.Add(WaveSprite(), Foam, sortingLayer, sortingOrder + 3, pos, Vector3.zero,
               new Vector3(size * 0.5f * k, size * 0.5f * k, 1f), new Vector3(size * 1.05f * k, size * 1.05f * k, 1f),
               0f, 0.32f, 0f, 0f, 0f, 0.95f).sr.transform.rotation = Quaternion.Euler(0, 0, ang);

        // Gợn sóng tròn (ellipse dẹt) lan ra
        int rings = big ? 3 : strong ? 2 : 1;
        for (int i = 0; i < rings; i++)
            fx.Add(RingSprite(), Water, sortingLayer, sortingOrder + 1, pos, Vector3.zero,
                   new Vector3(size * 0.3f * k, size * 0.14f * k, 1f), new Vector3(size * 1.3f * k, size * 0.6f * k, 1f),
                   i * 0.09f, 0.5f, 0f, 0f, 0f, 0.85f);

        // Giọt nước bắn ra rồi rơi
        int drops = big ? 16 : strong ? 9 : 6;
        for (int i = 0; i < drops; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            Vector3 v = new Vector3(d.x, Mathf.Abs(d.y) + 0.4f, 0f) * size * Random.Range(1.6f, 2.6f) * k;
            float s = size * Random.Range(0.05f, 0.09f);
            fx.Add(DropSprite(), i % 3 == 0 ? Foam : Water, sortingLayer, sortingOrder + 2, pos, v,
                   new Vector3(s, s, 1f), new Vector3(s * 0.6f, s * 0.6f, 1f), Random.Range(0f, 0.05f), Random.Range(0.4f, 0.6f),
                   size * 6f, 0f, 0f, 1f);
        }

        // Bong bóng nổi lên, lắc lư
        int bubbles = big ? 12 : strong ? 6 : 4;
        for (int i = 0; i < bubbles; i++)
        {
            Vector3 p = pos + new Vector3(Random.Range(-0.4f, 0.4f) * size * k, Random.Range(-0.2f, 0.2f) * size, 0f);
            Vector3 v = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 1.6f), 0f) * size * k;
            float s = size * Random.Range(0.06f, 0.12f);
            fx.Add(BubbleSprite(), Foam, sortingLayer, sortingOrder + 2, p, v,
                   new Vector3(s * 0.5f, s * 0.5f, 1f), new Vector3(s, s, 1f), Random.Range(0.02f, 0.15f), Random.Range(0.6f, 0.9f),
                   -size * 0.4f, size * 0.12f, 0f, 0.9f);
        }

        fx.duration = 1.1f;
    }

    private Part Add(Sprite s, Color c, string layer, int order, Vector3 pos, Vector3 vel, Vector3 s0, Vector3 s1,
                     float delay, float life, float gravity, float wobble, float spin, float alpha)
    {
        var go = new GameObject("p");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.color = new Color(c.r, c.g, c.b, 0f);
        go.transform.position = pos;
        go.transform.localScale = s0;

        var p = new Part { sr = sr, pos = pos, vel = vel, scale0 = s0, scale1 = s1, delay = delay, life = life,
                           gravity = gravity, wobble = wobble, spin = spin, alpha0 = alpha };
        parts.Add(p);
        return p;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        t += dt;

        foreach (Part p in parts)
        {
            float a = t - p.delay;
            if (a < 0f || p.sr == null) continue;
            float k = Mathf.Clamp01(a / p.life);

            p.vel.y -= p.gravity * dt;
            p.pos += p.vel * dt;
            Vector3 shown = p.pos + new Vector3(Mathf.Sin(a * 9f) * p.wobble, 0f, 0f);
            p.sr.transform.position = shown;

            float e = 1f - (1f - k) * (1f - k);                       // nở nhanh rồi chậm lại
            p.sr.transform.localScale = Vector3.Lerp(p.scale0, p.scale1, e);

            Color c = p.sr.color;
            c.a = p.alpha0 * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
            p.sr.color = c;
        }

        if (t >= duration) Destroy(gameObject);
    }

    private void OnDestroy() => alive = Mathf.Max(0, alive - 1);

    // ------------------------------------------------------------------ ảnh vẽ bằng code (mềm, nhuộm được)
    private static Sprite Make(int n, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(u, v))));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);   // 1 đơn vị thế giới ở scale 1
    }

    private static Sprite RingSprite() => ringSprite != null ? ringSprite : ringSprite = Make(64, (u, v) =>
    {
        float r = Mathf.Sqrt(u * u + v * v);
        return Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.08f, 2f));               // vòng mảnh, mép mềm
    });

    private static Sprite DropSprite() => dropSprite != null ? dropSprite : dropSprite = Make(16, (u, v) =>
        1f - Mathf.SmoothStep(0.55f, 1f, Mathf.Sqrt(u * u + v * v)));

    private static Sprite BubbleSprite() => bubbleSprite != null ? bubbleSprite : bubbleSprite = Make(32, (u, v) =>
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float rim = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.12f, 2f));
        float shine = Mathf.Exp(-((u + 0.35f) * (u + 0.35f) + (v - 0.35f) * (v - 0.35f)) / 0.02f);   // đốm sáng góc trên
        return Mathf.Max(rim, shine * 0.9f) + (r < 0.8f ? 0.08f : 0f);
    });

    // Vệt sóng: cung trăng khuyết (như ngọn sóng cuộn), dày ở giữa, mảnh hai đầu
    private static Sprite WaveSprite() => waveSprite != null ? waveSprite : waveSprite = Make(64, (u, v) =>
    {
        float r = Mathf.Sqrt(u * u + v * v);
        if (v < -0.15f) return 0f;                                        // chỉ nửa trên
        float thick = 0.06f + 0.12f * Mathf.Clamp01(v + 0.15f);           // dày dần lên đỉnh
        float band = Mathf.Exp(-Mathf.Pow((r - 0.75f) / thick, 2f));
        float fadeEnds = Mathf.Clamp01((v + 0.15f) / 0.35f);
        return band * fadeEnds;
    });
}
