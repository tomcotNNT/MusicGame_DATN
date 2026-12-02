using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Nút "LUYỆN TẬP" ở sảnh (SelectSong).
///   - Gắn component này vào 1 Button bất kỳ (vd. nút ảnh trong UIPack/New) -> bấm vào Phòng luyện tập.
///   - Nếu sảnh chưa có nút nào gắn component này, code tự tạo 1 nút neon ở hàng dưới, giữa SETTING và PLAY.
/// </summary>
[RequireComponent(typeof(Button))]
public class PracticeButton : MonoBehaviour
{
    private const string LobbyScene = "SelectSong";

    private void Awake()
    {
        // Đã gán sự kiện trong Inspector (ô OnClick -> PracticeButton.Open) thì thôi, không gắn trùng
        Button b = GetComponent<Button>();
        if (b.onClick.GetPersistentEventCount() == 0)
            b.onClick.AddListener(Open);
    }

    /// <summary>Gán vào ô OnClick của Button: vào Phòng luyện tập.</summary>
    public void Open() => PracticeMode.OpenPractice();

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
        if (FindFirstObjectByType<PracticeButton>(FindObjectsInactive.Include) != null) return;

        // Canvas chính của sảnh (object gốc tên "Canvas" có nhóm "Buttons")
        Transform canvas = null, buttons = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.GetComponent<Canvas>() == null) continue;
            Transform b = go.transform.Find("Buttons");
            if (b != null) { canvas = go.transform; buttons = b; break; }
            if (canvas == null && go.name == "Canvas") canvas = go.transform;
        }
        if (canvas == null) return;

        RectTransform btn = NeonUI.MakeButton(canvas, "PRACTICE", NeonUI.Violet, Vector2.zero, new Vector2(270, 92), 40,
                                              null, NeonUI.FindGameFont());
        btn.name = "PracticeButton (auto)";
        btn.anchorMin = btn.anchorMax = new Vector2(0.5f, 0f);
        btn.anchoredPosition = new Vector2(-370f, 120f);
        btn.gameObject.AddComponent<PracticeButton>();          // Awake gắn sự kiện bấm

        // Ngay sau nhóm nút có sẵn: các bảng popup (Purchase, Setting...) đứng sau vẫn vẽ đè lên nút này
        if (buttons != null) btn.SetSiblingIndex(buttons.GetSiblingIndex() + 1);
    }
}
