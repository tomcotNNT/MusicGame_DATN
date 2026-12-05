using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gắn chức năng cho các nút ở sảnh (SelectSong) chưa có sự kiện, không sửa scene:
///   - Energy "+": mở bảng hồi lượt.
///   - VIP BUY, Discount BUY, Share: chưa làm -> báo COMING SOON thay vì bấm không phản hồi.
///   - Rate: cảm ơn.
/// Nút đã gán OnClick trong Inspector thì bỏ qua.
/// </summary>
public static class LobbyButtons
{
    private const string LobbyScene = "SelectSong";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != LobbyScene) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Canvas>() == null) continue;
            Transform c = root.transform;
            Bind(c, "Energy/BuyButton", TurnShopPopup.Open);
            Bind(c, "VIPPackPanel/BuyButton", ComingSoon);
            Bind(c, "DailyDiscountPanel/BuyButton", ComingSoon);
            Bind(c, "SettingPanel/Share", ComingSoon);
            Bind(c, "SettingPanel/RatePanel/RateButton", ThankYou);
        }
    }

    private static void Bind(Transform canvas, string path, UnityAction action)
    {
        Transform t = canvas.Find(path);                 // tìm được cả khi bảng đang tắt
        Button b = t != null ? t.GetComponent<Button>() : null;
        if (b == null || b.onClick.GetPersistentEventCount() > 0) return;

        b.onClick.RemoveListener(action);                // AfterSceneLoad + sceneLoaded có thể gọi 2 lần
        b.onClick.AddListener(action);
    }

    private static void ComingSoon() => NeonToast.Show("COMING SOON!");

    private static void ThankYou() => NeonToast.Show("THANK YOU FOR RATING!");
}
