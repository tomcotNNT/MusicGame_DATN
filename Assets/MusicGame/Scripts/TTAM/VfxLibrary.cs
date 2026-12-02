using UnityEngine;

/// <summary>
/// Danh sách sprite sheet VFX (pixelfx.io, MIT). Asset nằm ở Assets/Resources/VfxLibrary.asset
/// để code tự tải (Resources.Load) – không cần kéo thả vào scene.
/// Mỗi sheet là lưới đều: cột x hàng, đọc theo hàng từ trên xuống, trái sang phải.
/// </summary>
[CreateAssetMenu(menuName = "MusicGame/VFX Library", fileName = "VfxLibrary")]
public class VfxLibrary : ScriptableObject
{
    [System.Serializable]
    public class Sheet
    {
        public Texture2D texture;
        [Min(1)] public int columns = 1;
        [Min(1)] public int rows = 1;
        [Tooltip("Số khung có hình (bỏ các ô trống cuối sheet)")]
        [Min(1)] public int frames = 1;
        [Min(1f)] public float fps = 24f;
        [Tooltip("Điểm neo trong khung (0-1): chỗ này đặt trùng vị trí hiệu ứng")]
        public Vector2 pivot = new Vector2(0.5f, 0.5f);
    }

    [Header("Đòn trúng boss / chiêu kết / hạ boss (Màn 1–4)")]
    public Sheet swordSlash;
    public Sheet arcaneMissiles;
    public Sheet blinkOut;

    [Header("Màn 2 – nghi thức phù thủy")]
    public Sheet runeCircle;
    public Sheet necroSkulls;

    [Header("Màn 3 – nền đáy biển")]
    public Sheet fishSchool;
    public Sheet jellyfish;

    private static VfxLibrary cached;

    public static VfxLibrary Load()
    {
        if (cached == null) cached = Resources.Load<VfxLibrary>("VfxLibrary");
        return cached;
    }
}
