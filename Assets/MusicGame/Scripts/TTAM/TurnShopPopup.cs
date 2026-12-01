using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup "HẾT LƯỢT CHƠI" tự tạo bằng code (không cần kéo thả trong scene).
/// Bật khi PlayerDataManager.OnNotEnoughTurns phát ra (vào màn mà hết lượt) ở BẤT KỲ scene nào.
/// Chỗ tiêu Kim cương: hồi đầy lượt ngay với giá refillDiamondCost.
/// Không thay đổi luồng trừ lượt / hoàn lượt / RecordLevelResult: chỉ gọi SpendDiamond + RefillTurns có sẵn.
/// </summary>
public class TurnShopPopup : MonoBehaviour
{
    /// <summary>Giá hồi đầy lượt (kim cương). Gói nạp nhỏ nhất = 20 kim cương.</summary>
    public const int RefillDiamondCost = 20;

    private static TurnShopPopup instance;

    private PlayerDataManager subscribedTo;
    private GameObject root;
    private TMP_Text timerText, diamondText, infoText;
    private Button refillButton;
    private Image refillImage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("TurnShopPopup (auto)");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TurnShopPopup>();
    }

    private void Update()
    {
        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm != subscribedTo)
        {
            if (subscribedTo != null) subscribedTo.OnNotEnoughTurns -= Show;
            subscribedTo = pdm;
            if (pdm != null) pdm.OnNotEnoughTurns += Show;
        }

        if (root != null && root.activeSelf) Refresh();
    }

    private void OnDestroy()
    {
        if (subscribedTo != null) subscribedTo.OnNotEnoughTurns -= Show;
        if (instance == this) instance = null;
    }

    // ---------------------------------------------------------------- UI
    private void Show()
    {
        if (root == null) Build();
        root.SetActive(true);
        infoText.text = "";
        Refresh();
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
    }

    private void Build()
    {
        TMP_FontAsset font = NeonUI.FindGameFont();

        root = new GameObject("TurnShopCanvas");
        root.transform.SetParent(transform, false);
        NeonUI.MakeCanvas(root, 31000);              // dưới SceneFader (32000), trên mọi UI khác

        var dim = NeonUI.Img("Dim", root.transform, null, NeonUI.Dim, Vector2.zero, false);
        NeonUI.Stretch(dim.rectTransform);           // chặn bấm xuyên xuống dưới

        var frame = NeonUI.Img("Frame", root.transform, NeonUI.FrameSprite(), Color.white, new Vector2(860f, 500f));
        Transform p = frame.transform;

        NeonUI.Text("Title", p, "HẾT LƯỢT CHƠI", 60, NeonUI.Pink, new Vector2(0, 175), new Vector2(800, 80), font);
        timerText = NeonUI.Text("Timer", p, "", 36, Color.white, new Vector2(0, 95), new Vector2(800, 50), font);
        diamondText = NeonUI.Text("Diamond", p, "", 34, NeonUI.Cyan, new Vector2(0, 35), new Vector2(800, 50), font);
        infoText = NeonUI.Text("Info", p, "", 28, NeonUI.Yellow, new Vector2(0, -25), new Vector2(800, 40), font);

        RectTransform refill = NeonUI.MakeButton(p, "HỒI ĐẦY - " + RefillDiamondCost + " KIM CƯƠNG",
            NeonUI.Mint, new Vector2(0, -105), new Vector2(620, 90), 34, TryRefill, font);
        refillButton = refill.GetComponent<Button>();
        refillImage = refill.GetComponent<Image>();

        NeonUI.MakeButton(p, "ĐÓNG", NeonUI.Slate, new Vector2(0, -205), new Vector2(300, 74), 32, Hide, font);
    }

    private void Refresh()
    {
        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm == null || pdm.Data == null) return;

        if (pdm.IsTurnFull())
        {
            Hide();                                  // vừa hồi đủ (theo giờ hoặc vừa mua) -> tự đóng
            return;
        }

        TimeSpan t = pdm.GetTimeToNextTurn();
        string time = t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes:00}:{t.Seconds:00}";
        timerText.text = $"Lượt: {pdm.GetTurns()}/{pdm.MaxTurns}   -   lượt tiếp theo sau {time}";

        int diamonds = pdm.Data.currency != null ? pdm.Data.currency.diamond : 0;
        diamondText.text = "Kim cương đang có: " + diamonds.ToString("N0");

        bool enough = diamonds >= RefillDiamondCost;
        refillButton.interactable = enough;
        refillImage.color = enough ? NeonUI.Mint : NeonUI.Slate;
        if (!enough && string.IsNullOrEmpty(infoText.text))
            infoText.text = "Không đủ kim cương - nhận thêm ở Thành tựu hoặc Cửa hàng";
    }

    private void TryRefill()
    {
        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm == null || pdm.IsTurnFull()) { Hide(); return; }

        if (pdm.SpendDiamond(RefillDiamondCost))
        {
            pdm.RefillTurns();
            Debug.Log($"[TurnShop] Dùng {RefillDiamondCost} kim cương hồi đầy lượt.");
            Hide();
        }
        else
        {
            infoText.text = "Không đủ kim cương!";
        }
    }
}
