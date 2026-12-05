using UnityEngine;

/// <summary>
/// Ảnh khung / nút dùng chung cho mọi bảng dựng bằng code (NeonUI).
/// Sửa ở Assets/Resources/UiTheme.asset: kéo ảnh khác vào ô Sprite là đổi đồng loạt.
/// Để trống ô Sprite = quay về khung vẽ bằng code. Ảnh gốc không bị sửa (cắt 9 mảnh lúc chạy).
/// </summary>
[CreateAssetMenu(menuName = "MusicGame/UI Theme", fileName = "UiTheme")]
public class UiTheme : ScriptableObject
{
    [System.Serializable]
    public class Skin
    {
        public Sprite sprite;
        [Header("Phần rìa trống cần bỏ (tỉ lệ 0-1 của ảnh)")]
        [Range(0f, 0.45f)] public float trimLeft;
        [Range(0f, 0.45f)] public float trimRight;
        [Range(0f, 0.45f)] public float trimTop;
        [Range(0f, 0.45f)] public float trimBottom;
        [Header("Góc giữ nguyên, không kéo giãn (tỉ lệ 0-1 sau khi bỏ rìa)")]
        [Range(0.02f, 0.49f)] public float cornerX = 0.2f;
        [Range(0.02f, 0.49f)] public float cornerY = 0.3f;
        [Tooltip("Chiều cao góc trên màn hình (canvas 1920x1080). Nhỏ hơn = viền mảnh hơn")]
        [Min(4f)] public float cornerSize = 60f;

        [System.NonSerialized] private Sprite built;

        public void ClearCache() { built = null; }

        /// <summary>Sprite 9 mảnh; null nếu chưa gán ảnh.</summary>
        public Sprite Build()
        {
            if (sprite == null) return null;
            if (built != null) return built;
            Rect r = sprite.rect;
            float x = Mathf.Round(r.x + r.width * trimLeft);
            float y = Mathf.Round(r.y + r.height * trimBottom);
            float w = Mathf.Max(4f, Mathf.Round(r.width * (1f - trimLeft - trimRight)));
            float h = Mathf.Max(4f, Mathf.Round(r.height * (1f - trimTop - trimBottom)));
            w = Mathf.Min(w, sprite.texture.width - x);
            h = Mathf.Min(h, sprite.texture.height - y);
            float bx = Mathf.Floor(w * cornerX), by = Mathf.Max(1f, Mathf.Floor(h * cornerY));
            // NeonUI.Img dùng pixelsPerUnitMultiplier 0.25 -> viền hiển thị = by * 100 / ppu / 0.25
            float ppu = by * 400f / Mathf.Max(4f, cornerSize);
            built = Sprite.Create(sprite.texture, new Rect(x, y, w, h), new Vector2(0.5f, 0.5f), ppu, 0,
                                  SpriteMeshType.FullRect, new Vector4(bx, by, bx, by));
            built.name = sprite.name + " (UiTheme)";
            return built;
        }
    }

    [Header("Khung bảng (tạm dừng, kết quả, đăng nhập, admin...)")]
    public Skin panel = new Skin();

    [Header("Nút bấm")]
    public Skin button = new Skin();

    private static UiTheme cached;

    public static UiTheme Load()
    {
        if (cached == null) cached = Resources.Load<UiTheme>("UiTheme");
        return cached;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // vào Play lại thì cắt lại theo số mới chỉnh
        if (cached != null) { cached.panel.ClearCache(); cached.button.ClearCache(); }
        cached = null;
    }

    private void OnValidate()
    {
        panel.ClearCache();
        button.ClearCache();
    }
}
