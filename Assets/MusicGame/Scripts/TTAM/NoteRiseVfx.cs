using UnityEngine;

/// <summary>
/// Nốt nhạc bay lên rồi mờ dần tại chỗ đánh trúng (Màn 1: "âm thanh được giải phóng khỏi món đồ").
/// Không cần prefab: tạo SpriteRenderer bằng code, tự huỷ khi xong.
/// </summary>
public class NoteRiseVfx : MonoBehaviour
{
    private SpriteRenderer sr;
    private Vector3 start;
    private Vector3 drift;
    private float rise;
    private float duration;
    private float spin;
    private float baseScale;
    private float t;

    /// <summary>
    /// Bắn <paramref name="count"/> nốt từ <paramref name="position"/>.
    /// width = bề rộng mỗi nốt (đơn vị thế giới). sortingFrom: lấy layer/order để vẽ đè lên món đồ.
    /// </summary>
    public static void Spawn(Sprite[] sprites, int count, Vector3 position, float width,
                             float riseHeight, float riseTime, SpriteRenderer sortingFrom, Sprite forceFirst = null)
    {
        if (sprites == null || sprites.Length == 0 || count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            Sprite s = i == 0 && forceFirst != null ? forceFirst : sprites[Random.Range(0, sprites.Length)];
            if (s == null) continue;

            var go = new GameObject("NoteRise");
            var v = go.AddComponent<NoteRiseVfx>();
            v.sr = go.AddComponent<SpriteRenderer>();
            v.sr.sprite = s;
            if (sortingFrom != null)
            {
                v.sr.sortingLayerID = sortingFrom.sortingLayerID;
                v.sr.sortingOrder = sortingFrom.sortingOrder + 5;
            }

            float spread = count > 1 ? Mathf.Lerp(-0.6f, 0.6f, i / (float)(count - 1)) : 0f;
            v.start = position + new Vector3(spread * width * 0.6f, 0f, 0f);
            v.drift = new Vector3(spread * width * 0.8f + Random.Range(-0.15f, 0.15f) * width, 0f, 0f);
            v.rise = riseHeight * Random.Range(0.85f, 1.15f);
            v.duration = riseTime * Random.Range(0.9f, 1.1f);
            v.spin = Random.Range(-25f, 25f);

            float spriteW = s.bounds.size.x;
            v.baseScale = spriteW > 0.0001f ? width / spriteW : 1f;
            go.transform.position = v.start;
            go.transform.localScale = Vector3.one * v.baseScale * 0.4f;
        }
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duration);

        // Bay lên nhanh rồi chậm dần, lắc nhẹ hai bên
        float up = 1f - (1f - k) * (1f - k);
        Vector3 p = start + drift * k + Vector3.up * rise * up;
        p.x += Mathf.Sin(k * Mathf.PI * 2f) * 0.06f * rise;
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, 0f, spin * k);

        // Bật to ra (0.4 -> 1.1 -> 1.0) rồi mờ dần ở nửa sau
        float pop = k < 0.2f ? Mathf.Lerp(0.4f, 1.1f, k / 0.2f) : Mathf.Lerp(1.1f, 1f, (k - 0.2f) / 0.8f);
        transform.localScale = Vector3.one * baseScale * pop;

        Color c = sr.color;
        c.a = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
        sr.color = c;

        if (k >= 1f) Destroy(gameObject);
    }
}
