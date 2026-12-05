using UnityEngine;

/// <summary>Ảnh dùng cho cơ chế Màn 2. Sửa ở Assets/Resources/Man2Art.asset; ô trống = dùng hình vẽ bằng code / tắt vật phẩm đó.</summary>
public class Man2Art : ScriptableObject
{
    public Sprite candle, flame, soul, bloodMoon;
    [Header("Vật phẩm đặc biệt")]
    public Sprite holyCross;

    private static Man2Art cached;
    public static Man2Art Load() => cached != null ? cached : cached = Resources.Load<Man2Art>("Man2Art");
}
