using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút ADMIN ở màn TAP TO START (scene trước sảnh): mở bảng nhỏ để xoá cờ "đã xem hướng dẫn",
/// lần vào sảnh kế tiếp sẽ tự chạy lại hướng dẫn chơi. Không đụng tới vàng / sao / màn đã mở.
/// </summary>
[RequireComponent(typeof(Button))]
public class MainMenuAdmin : MonoBehaviour
{
    [Tooltip("Bật = bản phát hành (không tick Development Build) tự ẩn nút này. Đang test chéo thì để tắt")]
    [SerializeField] private bool onlyInDebugBuild = false;

    private GameObject panel;
    private TMPro.TMP_Text status;

    private void Awake()
    {
        if (onlyInDebugBuild && !Debug.isDebugBuild)
        {
            gameObject.SetActive(false);
            return;
        }

        GetComponent<Button>().onClick.AddListener(Open);
    }

    private void Open()
    {
        if (panel == null) Build();
        panel.SetActive(true);
        Refresh();
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }

    private void Build()
    {
        TMPro.TMP_FontAsset font = NeonUI.FindGameFont();

        panel = new GameObject("MainMenuAdminPanel (auto)");
        NeonUI.MakeCanvas(panel, 100);

        // Nền có Button: MainMenuController bỏ qua chạm trúng Selectable -> không lỡ "TAP TO START"
        Image dim = NeonUI.Img("Dim", panel.transform, null, NeonUI.Dim, Vector2.zero, false);
        NeonUI.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        Image card = NeonUI.Img("Card", panel.transform, NeonUI.FrameSprite(), Color.white, new Vector2(860, 480));
        NeonUI.Text("Title", card.transform, "ADMIN", 72, NeonUI.Yellow, new Vector2(0, 150), new Vector2(760, 90), font);
        status = NeonUI.Text("Status", card.transform, "", 34, Color.white, new Vector2(0, 65), new Vector2(780, 60), font);
        NeonUI.MakeButton(card.transform, "RESET TUTORIAL", NeonUI.Pink, new Vector2(0, -35), new Vector2(520, 100), 44, ResetTutorial, font);
        NeonUI.MakeButton(card.transform, "CLOSE", NeonUI.Slate, new Vector2(0, -150), new Vector2(300, 84), 36, () => panel.SetActive(false), font);
    }

    private void ResetTutorial()
    {
        PracticeMode.ResetTutorial();
        Refresh();
    }

    private void Refresh()
    {
        bool done = PracticeMode.TutorialDone;
        status.text = done ? "TUTORIAL: COMPLETED" : "TUTORIAL WILL START IN THE LOBBY";
        status.color = done ? Color.white : NeonUI.Mint;
    }
}
